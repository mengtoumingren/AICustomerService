using Conversation.Host.Application.Dispatch;
using Conversation.Host.Application.Events;
using Conversation.Host.Domain.Enums;
using Conversation.Host.Infrastructure.Data;
using Frameworks.AuditLog.Abstractions.Constants;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.EventBus.Abstractions;
using Frameworks.Redis.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Conversation.Host.Infrastructure.BackgroundJobs;

public class ConversationAutoDispatchBackgroundService : BackgroundService
{
    private const string LockKeyPrefix = "conversation:auto-dispatch:";
    private static readonly TimeSpan LockExpiry = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ConversationAutoDispatchBackgroundService> _logger;

    public ConversationAutoDispatchBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ConversationAutoDispatchBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ConversationAutoDispatchBackgroundService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ConversationDbContext>();
                var dispatchStrategy = scope.ServiceProvider.GetRequiredService<IDispatchStrategy>();
                var lockProvider = scope.ServiceProvider.GetRequiredService<IDistributedLockProvider>();
                var broadcastEventBus = scope.ServiceProvider.GetService<IBroadcastEventBus>();
                var eventBus = scope.ServiceProvider.GetService<IEventBus>();

                var appIds = await dbContext.HumanServiceQueueEntries
                    .Where(e => e.DispatchStatus == HumanServiceDispatchStatus.PendingDispatch)
                    .Select(e => e.AppId)
                    .Distinct()
                    .ToListAsync(stoppingToken);

                foreach (var appId in appIds)
                {
                    await using var lockHandle = await lockProvider.TryAcquireAsync(
                        $"{LockKeyPrefix}{appId}", LockExpiry, stoppingToken);

                    if (lockHandle == null)
                    {
                        _logger.LogDebug("Auto-dispatch lock held by another instance for app {AppId}, skipping", appId);
                        continue;
                    }

                    _logger.LogInformation("Running auto-dispatch for conversation queue in app {AppId}", appId);

                    var pendingEntries = await dbContext.HumanServiceQueueEntries
                        .Where(e => e.AppId == appId && e.DispatchStatus == HumanServiceDispatchStatus.PendingDispatch)
                        .OrderBy(e => e.RequestedAtUtc)
                        .ToListAsync(stoppingToken);

                    foreach (var entry in pendingEntries)
                    {
                        try
                        {
                            var assignedAgentUserId = await dispatchStrategy.SelectAgentAsync(appId, stoppingToken);
                            if (assignedAgentUserId != null)
                            {
                                entry.MarkDispatched(assignedAgentUserId);
                                _logger.LogInformation(
                                    "Dispatched queue entry {QueueEntryId} to agent {AgentUserId}",
                                    entry.Id, assignedAgentUserId);
                            }
                            else
                            {
                                entry.MarkPendingManualDispatch();
                                _logger.LogInformation(
                                    "No agent available for queue entry {QueueEntryId}, marked for manual dispatch",
                                    entry.Id);

                                if (broadcastEventBus != null)
                                {
                                    try
                                    {
                                        await broadcastEventBus.PublishAsync(
                                            new HumanServicePendingManualDispatchEvent(appId, entry.Id, entry.CustomerId));
                                    }
                                    catch
                                    {
                                        // Non-critical — ignore publish failures
                                    }
                                }

                                if (eventBus != null)
                                {
                                    try
                                    {
                                        await eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                                        {
                                            ServiceName = "conversation-service",
                                            ActionType = "HumanServiceAutoDispatchFailed",
                                            ResourceType = "HumanServiceQueueEntry",
                                            ResourceId = entry.Id.ToString(),
                                            AppId = appId,
                                            CustomerId = entry.CustomerId,
                                            Description = "自动分派失败，已将队列条目标记为待手工分派。",
                                            Result = "Failed",
                                        });
                                    }
                                    catch
                                    {
                                        // Non-critical — ignore audit log failures
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error dispatching queue entry {QueueEntryId}", entry.Id);
                        }
                    }

                    await dbContext.SaveChangesAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ConversationAutoDispatchBackgroundService.");
            }
        }
    }
}

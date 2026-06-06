using Conversation.Host.Application;
using Conversation.Host.Domain.Enums;
using Conversation.Host.Infrastructure.Data;
using Frameworks.Redis.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Conversation.Host.Infrastructure.BackgroundJobs;

public class ConversationInactivityMonitorBackgroundService : BackgroundService
{
    private const string LockKeyPrefix = "conversation:inactivity-monitor:";
    private static readonly TimeSpan LockExpiry = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan InactivityThreshold = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ConversationInactivityMonitorBackgroundService> _logger;

    public ConversationInactivityMonitorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ConversationInactivityMonitorBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ConversationInactivityMonitorBackgroundService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(PollingInterval, stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ConversationDbContext>();
                var lockProvider = scope.ServiceProvider.GetRequiredService<IDistributedLockProvider>();
                var conversationService = scope.ServiceProvider.GetRequiredService<IConversationService>();

                var cutoff = DateTime.UtcNow - InactivityThreshold;

                var appIds = await dbContext.ConversationSessions
                    .Where(s => s.Status == ConversationSessionStatus.Active
                             && s.AccessState == ConversationAccessState.InService
                             && s.LastConversationAtUtc < cutoff)
                    .Select(s => s.AppId)
                    .Distinct()
                    .ToListAsync(stoppingToken);

                foreach (var appId in appIds)
                {
                    await using var lockHandle = await lockProvider.TryAcquireAsync(
                        $"{LockKeyPrefix}{appId}", LockExpiry, stoppingToken);

                    if (lockHandle == null)
                    {
                        _logger.LogDebug("Inactivity monitor lock held by another instance for app {AppId}, skipping", appId);
                        continue;
                    }

                    var inactiveSessionIds = await dbContext.ConversationSessions
                        .Where(s => s.AppId == appId
                                 && s.Status == ConversationSessionStatus.Active
                                 && s.AccessState == ConversationAccessState.InService
                                 && s.LastConversationAtUtc < cutoff)
                        .Select(s => s.Id)
                        .ToListAsync(stoppingToken);

                    foreach (var sessionId in inactiveSessionIds)
                    {
                        try
                        {
                            await conversationService.EndServiceAsync(
                                sessionId,
                                ServiceEndType.SystemEnded,
                                endReasonContent: "长时间无响应",
                                cancellationToken: stoppingToken);

                            _logger.LogInformation(
                                "Ended inactive service for session {SessionId} (app {AppId})",
                                sessionId, appId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex,
                                "Error ending inactive service for session {SessionId}", sessionId);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ConversationInactivityMonitorBackgroundService.");
            }
        }
    }
}

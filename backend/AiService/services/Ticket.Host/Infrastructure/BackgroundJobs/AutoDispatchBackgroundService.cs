using Frameworks.Redis.Abstractions;
using Microsoft.EntityFrameworkCore;
using Ticket.Host.Application;
using Ticket.Host.Domain.Enums;
using Ticket.Host.Infrastructure.Data;

namespace Ticket.Host.Infrastructure.BackgroundJobs;

public class AutoDispatchBackgroundService : BackgroundService
{
    private const string LockKeyPrefix = "ticket:auto-dispatch:";
    private static readonly TimeSpan LockExpiry = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AutoDispatchBackgroundService> _logger;

    public AutoDispatchBackgroundService(IServiceScopeFactory scopeFactory, ILogger<AutoDispatchBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AutoDispatchBackgroundService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<TicketDbContext>();
                var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();
                var lockProvider = scope.ServiceProvider.GetRequiredService<IDistributedLockProvider>();

                var appIds = await dbContext.Tickets
                    .Where(t => t.Status == TicketStatus.PendingAutoDispatch)
                    .Select(t => t.AppId)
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

                    _logger.LogInformation("Running auto-dispatch for app {AppId}", appId);
                    await ticketService.AutoDispatchAsync(appId, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AutoDispatchBackgroundService.");
            }
        }
    }
}

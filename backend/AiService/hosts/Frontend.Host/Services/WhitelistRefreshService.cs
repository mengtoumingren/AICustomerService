using Applications.InternalClient;

namespace Frontend.Host.Services;

public class WhitelistRefreshService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WhitelistCache _cache;
    private readonly ILogger<WhitelistRefreshService> _logger;
    private readonly TimeSpan _interval;

    public WhitelistRefreshService(
        IServiceScopeFactory scopeFactory,
        WhitelistCache cache,
        IConfiguration configuration,
        ILogger<WhitelistRefreshService> logger)
    {
        _scopeFactory = scopeFactory;
        _cache = cache;
        _logger = logger;
        _interval = TimeSpan.FromSeconds(
            configuration.GetValue<int>("WhitelistCache:RefreshIntervalSeconds", 300));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initial fetch on startup
        await RefreshAsync(stoppingToken);

        // Periodic refresh (fallback in case events are missed)
        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RefreshAsync(stoppingToken);
        }
    }

    private async Task RefreshAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var client = scope.ServiceProvider.GetRequiredService<IApplicationsInternalClient>();
            var result = await client.GetAggregatedFramingDomainsAsync(ct);

            if (result?.Domains is { Count: > 0 })
            {
                _cache.SetDomains(result.Domains.ToArray());
                _logger.LogInformation(
                    "Framing domains whitelist refreshed via polling: {Count} domains",
                    result.Domains.Count);
            }
            else
            {
                _logger.LogDebug("No framing domains configured; using default (self only)");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to refresh framing domains whitelist; using last known values");
        }
    }
}

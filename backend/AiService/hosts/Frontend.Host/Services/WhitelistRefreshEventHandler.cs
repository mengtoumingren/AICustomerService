using Applications.Host.Events;
using Applications.InternalClient;
using Frameworks.EventBus.Abstractions;

namespace Frontend.Host.Services;

public class WhitelistRefreshEventHandler : IIntegrationEventHandler<FramingDomainsChangedBroadcastEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WhitelistCache _cache;
    private readonly ILogger<WhitelistRefreshEventHandler> _logger;

    public WhitelistRefreshEventHandler(
        IServiceScopeFactory scopeFactory,
        WhitelistCache cache,
        ILogger<WhitelistRefreshEventHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task Handle(FramingDomainsChangedBroadcastEvent @event)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var client = scope.ServiceProvider.GetRequiredService<IApplicationsInternalClient>();
            var result = await client.GetAggregatedFramingDomainsAsync();

            if (result?.Domains is { Count: > 0 })
            {
                _cache.SetDomains(result.Domains.ToArray());
                _logger.LogInformation(
                    "Framing domains whitelist refreshed via event: {Count} domains",
                    result.Domains.Count);
            }
            else
            {
                _logger.LogInformation("Framing domains whitelist cleared via event; using default (self only)");
                _cache.SetDomains([]);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh whitelist on event; next polling cycle will retry");
        }
    }
}

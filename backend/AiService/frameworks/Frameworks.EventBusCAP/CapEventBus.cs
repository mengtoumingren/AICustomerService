using DotNetCore.CAP;
using Frameworks.EventBus.Abstractions;
using Frameworks.EventBus.Events;
using Microsoft.Extensions.Logging;

namespace Frameworks.EventBusCAP;

public sealed class CapEventBus : IEventBus, IBroadcastEventBus
{
    private readonly ICapPublisher _capPublisher;
    private readonly ILogger<CapEventBus> _logger;

    public CapEventBus(
        ICapPublisher capPublisher,
        ILogger<CapEventBus> logger)
    {
        _capPublisher = capPublisher;
        _logger = logger;
    }

    Task IEventBus.PublishAsync(IntegrationEvent @event) =>
        PublishCoreAsync(@event, "event.p2p");

    Task IBroadcastEventBus.PublishAsync(IntegrationEvent @event) =>
        PublishCoreAsync(@event, "event.broadcast");

    private async Task PublishCoreAsync(IntegrationEvent @event, string prefix)
    {
        var eventName = @event.GetType().Name;
        var routingKey = $"{prefix}.{eventName}";

        if (_logger.IsEnabled(LogLevel.Trace))
        {
            _logger.LogTrace("Publishing CAP event: {EventId} ({RoutingKey})", @event.Id, routingKey);
        }

        await _capPublisher.PublishAsync(routingKey, @event, new Dictionary<string, string>
        {
            ["eventname"] = eventName
        });
    }
}

namespace Frameworks.EventBus.Abstractions;

public interface IBroadcastEventBus
{
    Task PublishAsync(IntegrationEvent @event);
}

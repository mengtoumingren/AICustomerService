using Frameworks.EventBus.Events;

namespace Conversation.Host.Events;

public record CustomerConnectedIntegrationEvent : IntegrationEvent
{
    public string AppId { get; init; } = string.Empty;
    public string CustomerId { get; init; } = string.Empty;
}

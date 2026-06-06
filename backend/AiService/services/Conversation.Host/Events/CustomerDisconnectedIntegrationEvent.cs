using Frameworks.EventBus.Events;

namespace Conversation.Host.Events;

public record CustomerDisconnectedIntegrationEvent : IntegrationEvent
{
    public string AppId { get; init; } = string.Empty;
    public string CustomerId { get; init; } = string.Empty;
}

using Frameworks.EventBus.Events;

namespace Conversation.Host.Events;

public record CustomerMessageIntegrationEvent : IntegrationEvent
{
    public string AppId { get; init; } = string.Empty;
    public Guid ConversationSessionId { get; init; }
    public string CustomerId { get; init; } = string.Empty;
    public long MessageId { get; init; }
    public string MessageContent { get; init; } = string.Empty;
}
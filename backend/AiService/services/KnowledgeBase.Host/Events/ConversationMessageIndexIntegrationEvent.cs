using Frameworks.EventBus.Events;

namespace KnowledgeBase.Host.Events;

public record ConversationMessageIndexIntegrationEvent : IntegrationEvent
{
    public string AppId { get; init; } = string.Empty;
    public Guid ConversationSessionId { get; init; }
    public long MessageId { get; init; }
    public string Role { get; init; } = string.Empty;
    public string MessageContent { get; init; } = string.Empty;
    public DateTime SentAtUtc { get; init; }
}

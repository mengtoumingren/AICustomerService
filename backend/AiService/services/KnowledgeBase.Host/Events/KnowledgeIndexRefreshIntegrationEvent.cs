using Frameworks.EventBus.Events;

namespace KnowledgeBase.Host.Events;

public record KnowledgeIndexRefreshIntegrationEvent : IntegrationEvent
{
    public string AppId { get; init; } = string.Empty;
    public KnowledgeIndexOperation Operation { get; init; }
    public IReadOnlyCollection<Guid> EntryIds { get; init; } = Array.Empty<Guid>();
}

public enum KnowledgeIndexOperation
{
    Upsert = 1,
    Delete = 2,
    MoveCategory = 3,
    Rebuild = 4
}
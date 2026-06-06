namespace KnowledgeBase.Host.Domain.Entities;

public class KnowledgeEntryTag
{
    public Guid Id { get; set; }

    public Guid KnowledgeEntryId { get; set; }

    public string AppId { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string NormalizedValue { get; set; } = string.Empty;

    public KnowledgeEntry? KnowledgeEntry { get; set; }
}
namespace KnowledgeBase.Host.Application;

public class KnowledgeEntrySegment
{
    public string PointId { get; set; } = string.Empty;
    public Guid EntryId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string CategoryCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime UpdatedAt { get; set; }
    public string Snippet { get; set; } = string.Empty;
    public string EmbeddingText { get; set; } = string.Empty;
    public int StartLine { get; set; } = -1;
    public int EndLine { get; set; } = -1;
}

namespace KnowledgeBase.InternalClient.Models;

public class KnowledgeBaseStatusDto
{
    public string ServiceName { get; set; } = string.Empty;
    public string? DatabaseProvider { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime InitializedAt { get; set; }
}

public class KnowledgeSearchRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public string? CategoryCode { get; set; }
    public string Query { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public int Top { get; set; } = 10;
}

public class KnowledgeSearchResultDto
{
    public Guid EntryId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string CategoryCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public List<string> Tags { get; set; } = new();
    public string Snippet { get; set; } = string.Empty;
    public double Score { get; set; }
    public IndexUpdateStatusClient IndexStatus { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int StartLine { get; set; } = -1;
    public int EndLine { get; set; } = -1;
}

public enum IndexUpdateStatusClient
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4
}

public class VectorIndexSyncRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public string CollectionSuffix { get; set; } = string.Empty;
    public string EmbeddingText { get; set; } = string.Empty;
    public Dictionary<string, object?> Payload { get; set; } = new();
}

public class VectorIndexSearchRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public string CollectionSuffix { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public int Top { get; set; } = 10;
}

public class VectorIndexSearchResultDto
{
    public string Id { get; set; } = string.Empty;
    public double Score { get; set; }
    public Dictionary<string, object?> Payload { get; set; } = new();
}

namespace KnowledgeBase.Host.Application.Dtos;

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

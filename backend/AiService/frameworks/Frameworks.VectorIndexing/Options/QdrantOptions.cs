namespace Frameworks.VectorIndexing.Options;

public class QdrantOptions
{
    public const string SectionName = "Qdrant";

    public string BaseUrl { get; set; } = string.Empty;

    public string CollectionName { get; set; } = "knowledgebase_entries";

    public int VectorSize { get; set; }

    public string Distance { get; set; } = "Cosine";

    public string? ApiKey { get; set; }
}
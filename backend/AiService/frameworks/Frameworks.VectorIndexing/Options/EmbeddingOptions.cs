namespace Frameworks.VectorIndexing.Options;

public class EmbeddingOptions
{
    public const string SectionName = "Embedding";

    public string Provider { get; set; } = "Ollama";

    public string BaseUrl { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string? ApiKey { get; set; }

    public int? Dimensions { get; set; }

    public bool UseOpenAiCompatibleApi { get; set; }
}
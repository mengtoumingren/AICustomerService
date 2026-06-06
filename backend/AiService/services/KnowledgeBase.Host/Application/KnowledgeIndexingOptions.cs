namespace KnowledgeBase.Host.Application;

public class KnowledgeIndexingOptions
{
    public const string SectionName = "KnowledgeIndexing";

    public bool Enabled { get; set; }

    public int ChunkSize { get; set; } = 1200;

    public int ChunkOverlap { get; set; } = 200;

    public int MaxSearchResults { get; set; } = 10;

    public bool EnableConversationIndexing { get; set; }
}
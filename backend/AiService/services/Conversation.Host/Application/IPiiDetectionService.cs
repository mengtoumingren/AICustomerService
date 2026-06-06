namespace Conversation.Host.Application;

public class PiiDetectionResult
{
    public bool IsSensitive { get; set; }
    public string? ProcessedContent { get; set; }
    public List<string> MatchedTypes { get; set; } = new();
    public string? OriginalContent { get; set; }
}

public interface IPiiDetectionService
{
    Task<PiiDetectionResult> DetectAsync(string appId, string messageContent, CancellationToken cancellationToken = default);
}

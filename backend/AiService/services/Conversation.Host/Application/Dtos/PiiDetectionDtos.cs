namespace Conversation.Host.Application.Dtos;

public enum PiiDetectionMethod
{
    Regex = 0,
    Keyword = 1,
    LLM = 2
}

public enum PiiProcessingMethod
{
    Detect = 0,
    Desensitize = 1
}

public class PiiDetectionRuleSummaryDto
{
    public Guid Id { get; set; }
    public string SensitiveType { get; set; } = string.Empty;
    public PiiDetectionMethod DetectionMethod { get; set; }
    public string DetectionContent { get; set; } = string.Empty;
    public PiiProcessingMethod ProcessingMethod { get; set; }
    public string? ReplacementText { get; set; }
}

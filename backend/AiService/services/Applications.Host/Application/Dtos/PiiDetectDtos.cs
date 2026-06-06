namespace Applications.Host.Application.Dtos;

public class PiiDetectRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class PiiDetectResponseDto
{
    public bool IsSensitive { get; set; }
    public string? ProcessedContent { get; set; }
    public List<string> MatchedTypes { get; set; } = new();
    public string? OriginalContent { get; set; }
}

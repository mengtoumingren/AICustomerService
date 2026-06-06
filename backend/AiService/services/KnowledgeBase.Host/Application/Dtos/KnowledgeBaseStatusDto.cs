namespace KnowledgeBase.Host.Application.Dtos;

public class KnowledgeBaseStatusDto
{
    public string ServiceName { get; set; } = string.Empty;

    public string? DatabaseProvider { get; set; }

    public string Message { get; set; } = string.Empty;

    public DateTime InitializedAt { get; set; }
}
namespace Agents.Host.Application.Dtos;

public class GeneratePluginRequestDto
{
    public string Description { get; set; } = string.Empty;
}

public class GeneratePluginResponseDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public string SourceCode { get; set; } = string.Empty;
    public List<string> MessageTypes { get; set; } = new();
}

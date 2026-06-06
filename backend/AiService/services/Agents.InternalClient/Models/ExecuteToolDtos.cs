using System.Text.Json;

namespace Agents.InternalClient.Models;

public class ExecuteToolRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public Guid? RequesterAccountId { get; set; }
    public string? Account { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string? ExternalPlatform { get; set; }
    public string? ExternalUserId { get; set; }
    public Dictionary<string, JsonElement> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string>? ExtensionParams { get; set; }
}

public class ToolExecutionResultDto
{
    public bool Success { get; set; }
    public string? Content { get; set; }
    public object? Data { get; set; }
    public string? ErrorMessage { get; set; }
}

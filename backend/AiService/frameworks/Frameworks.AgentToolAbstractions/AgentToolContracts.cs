using System.Text.Json;

namespace Frameworks.AgentToolAbstractions;

public interface IAgentTool
{
    string Name { get; }
    string Description { get; }
    string InputDescription { get; }
    Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken);
}

public class AgentToolContext
{
    public string AppId { get; set; } = string.Empty;
    public Guid? RequesterAccountId { get; set; }
    public string? Account { get; set; }
    public string? ExternalPlatform { get; set; }
    public string? ExternalUserId { get; set; }
    public IReadOnlyDictionary<string, string> AgentToolVariables { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> ExtensionData { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class AgentToolExecutionResult
{
    public bool Success { get; init; }
    public string? Content { get; init; }
    public object? Data { get; init; }
    public string? ErrorMessage { get; init; }

    public static AgentToolExecutionResult Ok(string? content, object? data = null)
    {
        return new AgentToolExecutionResult
        {
            Success = true,
            Content = content,
            Data = data
        };
    }

    public static AgentToolExecutionResult Fail(string errorMessage)
    {
        return new AgentToolExecutionResult
        {
            Success = false,
            ErrorMessage = errorMessage
        };
    }
}

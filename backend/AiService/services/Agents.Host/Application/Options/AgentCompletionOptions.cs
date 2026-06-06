namespace Agents.Host.Application.Options;

public class AgentCompletionOptions
{
    public const string SectionName = "AgentCompletion";

    public string Provider { get; set; } = "OpenAICompatible";

    public string Model { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public string? ApiKey { get; set; }

    public string? OrganizationId { get; set; }

    public string? ServiceId { get; set; } = "agent-chat";

    public int MaxIterations { get; set; } = 8;

    public bool DisableThinkingMode { get; set; } = true;

    public string SystemPrompt { get; set; } = "You are the platform agent for an AI customer service system. Follow the active skills, use tools only when needed, and return concise, grounded answers.";
}
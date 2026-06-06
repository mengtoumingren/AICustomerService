namespace Agents.InternalClient.Models;

public class InvokeAgentRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public AgentSkillScopeClient Scope { get; set; }
    public string Input { get; set; } = string.Empty;
    public string? Account { get; set; }
    public string? ExternalPlatform { get; set; }
    public string? ExternalUserId { get; set; }
    public int? MaxIterations { get; set; }
    public double? Temperature { get; set; }
    public Guid? RequesterAccountId { get; set; }
    public List<AgentConversationMessageDto> History { get; set; } = new();
    public Dictionary<string, string>? ExtensionParams { get; set; }
    public bool LoadSkills { get; set; } = true;
    public bool DisableTools { get; set; }
}

public class AgentConversationMessageDto
{
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
}

public class AgentInvocationResponseDto
{
    public string AppId { get; set; } = string.Empty;
    public AgentSkillScopeClient Scope { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int MaxIterations { get; set; }
    public IReadOnlyCollection<string> AppliedSkillNames { get; set; } = Array.Empty<string>();
    public DateTime TimestampUtc { get; set; }
}

namespace Agents.InternalClient.Models;

public class SkillSummaryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public AgentSkillStatusClient Status { get; set; }
    public AgentSkillScopeClient AvailableScopes { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class SkillDto : SkillSummaryDto
{
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

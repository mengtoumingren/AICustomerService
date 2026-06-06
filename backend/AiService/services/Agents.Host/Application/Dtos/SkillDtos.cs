using Agents.Host.Domain.Enums;

namespace Agents.Host.Application.Dtos;

public class CreateSkillDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Content { get; set; } = string.Empty;
    public AgentSkillScope AvailableScopes { get; set; }
}

public class UpdateSkillDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Content { get; set; } = string.Empty;
    public AgentSkillScope AvailableScopes { get; set; }
}

public class ChangeSkillStatusDto
{
    public bool Enable { get; set; }
}

public class SkillSummaryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public AgentSkillStatus Status { get; set; }
    public AgentSkillScope AvailableScopes { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class SkillDto : SkillSummaryDto
{
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
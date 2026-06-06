using System.ComponentModel.DataAnnotations;
using Agents.Host.Domain.Enums;

namespace Agents.Host.Domain.Entities;

public class AgentSkill
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; private set; } = string.Empty;

    [Required]
    public string Content { get; private set; } = string.Empty;

    public AgentSkillStatus Status { get; private set; } = AgentSkillStatus.Enabled;

    public AgentSkillScope AvailableScopes { get; private set; } = AgentSkillScope.Agent;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    protected AgentSkill()
    {
    }

    public static AgentSkill Create(string appId, string name, string? description, string content, AgentSkillScope availableScopes)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Skill name is required.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("Skill content is required.");
        }

        if (availableScopes == AgentSkillScope.None)
        {
            throw new InvalidOperationException("At least one skill scope is required.");
        }

        return new AgentSkill
        {
            AppId = appId.Trim(),
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Content = content.Trim(),
            AvailableScopes = availableScopes,
            Status = AgentSkillStatus.Enabled,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateInfo(string name, string? description, string content, AgentSkillScope availableScopes)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Skill name is required.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("Skill content is required.");
        }

        if (availableScopes == AgentSkillScope.None)
        {
            throw new InvalidOperationException("At least one skill scope is required.");
        }

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        Content = content.Trim();
        AvailableScopes = availableScopes;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Enable()
    {
        Status = AgentSkillStatus.Enabled;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Disable()
    {
        Status = AgentSkillStatus.Disabled;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
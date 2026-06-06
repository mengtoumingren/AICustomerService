using Agents.Host.Domain.Enums;

namespace Agents.Host.Application.Skills;

/// <summary>
/// Abstract base for built-in skills that provide system-level instructions
/// alongside user-defined skills from the database. Subclasses are auto-discovered
/// by <see cref="BuiltInSkillResolver"/> and merged into the agent's system prompt.
/// </summary>
public abstract class BuiltInSkill
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract string Content { get; }
    public virtual AgentSkillScope AvailableScopes => AgentSkillScope.Agent;
}

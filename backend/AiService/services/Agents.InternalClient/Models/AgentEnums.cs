namespace Agents.InternalClient.Models;

[Flags]
public enum AgentSkillScopeClient
{
    None = 0,
    Customer = 1,
    Agent = 2
}

public enum AgentSkillStatusClient
{
    Disabled = 0,
    Enabled = 1
}

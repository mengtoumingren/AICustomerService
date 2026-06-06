namespace Frameworks.AgentToolAbstractions;

[Flags]
public enum AgentToolScope
{
    None = 0,
    Customer = 1,
    Agent = 2,
    All = Customer | Agent
}

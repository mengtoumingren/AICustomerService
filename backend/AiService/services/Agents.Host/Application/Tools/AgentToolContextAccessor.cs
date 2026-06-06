using Frameworks.AgentToolAbstractions;

namespace Agents.Host.Application.Tools;

public class AgentToolContextAccessor
{
    public AgentToolContext Current { get; set; } = new();
}
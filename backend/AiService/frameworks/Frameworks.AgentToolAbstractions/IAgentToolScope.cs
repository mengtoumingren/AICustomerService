namespace Frameworks.AgentToolAbstractions;

/// <summary>
/// 可选接口，工具实现此接口可声明其适用的调用范围。
/// 如果工具未实现此接口，则默认在所有范围（Agent + Customer）下可用（向后兼容）。
/// </summary>
public interface IAgentToolScope
{
    AgentToolScope Scope { get; }
}

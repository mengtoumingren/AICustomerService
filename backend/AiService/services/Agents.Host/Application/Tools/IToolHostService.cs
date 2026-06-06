using Frameworks.AgentToolAbstractions;

namespace Agents.Host.Application.Tools;

public interface IToolHostService
{
    IReadOnlyCollection<IAgentTool> GetLoadedTools();
    IReadOnlyDictionary<string, IReadOnlyList<IAgentTool>> GetToolsGroupedByAppId();
    Task LoadToolAsync(Guid toolId, CancellationToken cancellationToken);
    Task UnloadToolAsync(Guid toolId);
    Task InitializeAsync(CancellationToken cancellationToken);
}

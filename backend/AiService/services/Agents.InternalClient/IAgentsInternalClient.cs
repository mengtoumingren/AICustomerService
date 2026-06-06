using Agents.InternalClient.Models;

namespace Agents.InternalClient;

public interface IAgentsInternalClient
{
    Task<AgentInitializationStatusDto?> GetStatusAsync(CancellationToken cancellationToken = default);

    Task<ToolExecutionResultDto?> ExecuteToolAsync(ExecuteToolRequestDto dto, CancellationToken cancellationToken = default);

    Task<List<SkillDto>?> GetEnabledSkillsAsync(string appId, AgentSkillScopeClient scope, CancellationToken cancellationToken = default);

    Task<AgentInvocationResponseDto?> InvokeAgentAsync(InvokeAgentRequestDto dto, CancellationToken cancellationToken = default);

    Task<List<AgentAvailableToolDto>?> GetAvailableToolsAsync(CancellationToken cancellationToken = default);

    Task<byte[]?> DownloadPackageAsync(Guid id, CancellationToken cancellationToken = default);
}

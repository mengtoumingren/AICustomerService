using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Enums;

namespace Agents.Host.Application;

public interface IAgentService
{
    Task<AgentInitializationStatusDto> GetInitializationStatusAsync(CancellationToken cancellationToken = default);
    Task<AgentWorkspaceDto> GetWorkspaceAsync(Guid currentUserId, string currentAccount, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ToolDescriptorDto>> GetToolsAsync(string? appId = null, CancellationToken cancellationToken = default);
    Task<ToolExecutionResultDto> ExecuteToolAsync(ExecuteToolRequestDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AgentToolVariableDto>> GetAgentToolVariablesAsync(Guid requesterAccountId, string appId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AgentToolVariableDto>> GetAgentToolVariablesForExecutionAsync(string appId, CancellationToken cancellationToken = default);
    Task<AgentToolVariableDto?> CreateAgentToolVariableAsync(Guid requesterAccountId, string appId, CreateAgentToolVariableDto dto, CancellationToken cancellationToken = default);
    Task<AgentToolVariableDto?> UpdateAgentToolVariableAsync(Guid requesterAccountId, Guid variableId, UpdateAgentToolVariableDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAgentToolVariableAsync(Guid requesterAccountId, Guid variableId, CancellationToken cancellationToken = default);
    Task<PagedResultDto<SkillSummaryDto>> GetSkillsAsync(Guid requesterAccountId, string appId, AgentSkillScope? scope, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<SkillDto?> GetSkillAsync(Guid requesterAccountId, Guid skillId, CancellationToken cancellationToken = default);
    Task<SkillDto?> CreateSkillAsync(Guid requesterAccountId, string appId, CreateSkillDto dto, CancellationToken cancellationToken = default);
    Task<SkillDto?> UpdateSkillAsync(Guid requesterAccountId, Guid skillId, UpdateSkillDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteSkillAsync(Guid requesterAccountId, Guid skillId, CancellationToken cancellationToken = default);
    Task<bool> ChangeSkillStatusAsync(Guid requesterAccountId, Guid skillId, bool enable, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<SkillDto>> GetEnabledSkillsAsync(string appId, AgentSkillScope scope, CancellationToken cancellationToken = default);
}
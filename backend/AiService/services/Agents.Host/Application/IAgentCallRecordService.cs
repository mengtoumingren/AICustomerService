using Agents.Host.Application.Dtos;

namespace Agents.Host.Application;

public interface IAgentCallRecordService
{
    Task<AgentCallRecordDto?> GetUsageAsync(string appId, CancellationToken cancellationToken = default);
    Task<AgentCallUsageDto> GetUsageForDisplayAsync(string appId, CancellationToken cancellationToken = default);
    Task<bool> TryIncrementCallAsync(string appId, int? quotaOverride = null, CancellationToken cancellationToken = default);
}

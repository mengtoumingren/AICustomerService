using Agents.Host.Application.Dtos;

namespace Agents.Host.Application;

public interface IAgentInvocationService
{
    Task<AgentInvocationResponseDto?> InvokeAgentAsync(Guid? requesterAccountId, InvokeAgentRequestDto dto, CancellationToken cancellationToken = default);
    IAsyncEnumerable<AgentStreamChunkDto> InvokeAgentStreamingAsync(Guid? requesterAccountId, InvokeAgentRequestDto dto, CancellationToken cancellationToken = default);
}
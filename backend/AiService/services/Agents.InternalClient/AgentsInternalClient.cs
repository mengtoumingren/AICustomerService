using Agents.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Agents.InternalClient;

public class AgentsInternalClient : ServiceClientBase, IAgentsInternalClient
{
    public const string OptionsName = "RemoteServices:AgentsService";

    public AgentsInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<AgentsInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<AgentInitializationStatusDto?> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<AgentInitializationStatusDto>("api/internal/InternalAgents/status");
    }

    public Task<ToolExecutionResultDto?> ExecuteToolAsync(ExecuteToolRequestDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<ExecuteToolRequestDto, ToolExecutionResultDto>("api/internal/InternalAgents/tools/execute", dto);
    }

    public Task<List<SkillDto>?> GetEnabledSkillsAsync(string appId, AgentSkillScopeClient scope, CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string>
        {
            ["appId"] = appId,
            ["scope"] = ((int)scope).ToString()
        };
        return GetAsync<List<SkillDto>>("api/internal/InternalAgents/skills/enabled", query);
    }

    public Task<AgentInvocationResponseDto?> InvokeAgentAsync(InvokeAgentRequestDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<InvokeAgentRequestDto, AgentInvocationResponseDto>("api/internal/InternalAgents/invoke", dto);
    }

    public Task<List<AgentAvailableToolDto>?> GetAvailableToolsAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<List<AgentAvailableToolDto>>("api/internal/Agents/custom-tools");
    }

    public async Task<byte[]?> DownloadPackageAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, $"api/internal/Agents/custom-tools/{id}/download");
        using var response = await HttpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }
}

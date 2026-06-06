using System.Net.Http.Json;
using KnowledgeBase.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KnowledgeBase.InternalClient;

public class KnowledgeBaseInternalClient : ServiceClientBase, IKnowledgeBaseInternalClient
{
    public const string OptionsName = "RemoteServices:KnowledgeBaseService";

    public KnowledgeBaseInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<KnowledgeBaseInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<KnowledgeBaseStatusDto?> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<KnowledgeBaseStatusDto>("api/internal/InternalKnowledgeBase/status");
    }

    public Task<List<KnowledgeSearchResultDto>?> SearchAsync(KnowledgeSearchRequestDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<KnowledgeSearchRequestDto, List<KnowledgeSearchResultDto>>("api/internal/InternalKnowledgeBase/search", dto);
    }

    public async Task SyncVectorIndexAsync(VectorIndexSyncRequestDto dto, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Post, "api/internal/InternalKnowledgeBase/vector-index/sync");
        request.Content = System.Net.Http.Json.JsonContent.Create(dto);
        using var response = await HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public Task<List<VectorIndexSearchResultDto>?> SearchVectorIndexAsync(VectorIndexSearchRequestDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<VectorIndexSearchRequestDto, List<VectorIndexSearchResultDto>>("api/internal/InternalKnowledgeBase/vector-index/search", dto);
    }
}

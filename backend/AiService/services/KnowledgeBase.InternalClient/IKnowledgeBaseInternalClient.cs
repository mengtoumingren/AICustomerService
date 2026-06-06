using KnowledgeBase.InternalClient.Models;

namespace KnowledgeBase.InternalClient;

public interface IKnowledgeBaseInternalClient
{
    Task<KnowledgeBaseStatusDto?> GetStatusAsync(CancellationToken cancellationToken = default);
    Task<List<KnowledgeSearchResultDto>?> SearchAsync(KnowledgeSearchRequestDto dto, CancellationToken cancellationToken = default);
    Task SyncVectorIndexAsync(VectorIndexSyncRequestDto dto, CancellationToken cancellationToken = default);
    Task<List<VectorIndexSearchResultDto>?> SearchVectorIndexAsync(VectorIndexSearchRequestDto dto, CancellationToken cancellationToken = default);
}

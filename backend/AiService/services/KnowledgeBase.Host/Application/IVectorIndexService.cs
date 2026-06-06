using KnowledgeBase.Host.Application.Dtos;

namespace KnowledgeBase.Host.Application;

public interface IVectorIndexService
{
    bool IsEnabled { get; }

    Task SyncAsync(
        string appId,
        string collectionSuffix,
        string embeddingText,
        Dictionary<string, object?> payload,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<VectorIndexSearchResultDto>> SearchAsync(
        string appId,
        string collectionSuffix,
        string query,
        int top = 10,
        CancellationToken cancellationToken = default);
}

using Frameworks.VectorIndexing;
using Frameworks.VectorIndexing.Abstractions;
using KnowledgeBase.Host.Application.Dtos;
using Microsoft.Extensions.Options;

namespace KnowledgeBase.Host.Application;

public class VectorIndexService : IVectorIndexService
{
    private readonly IEmbeddingProvider _embeddingProvider;
    private readonly IVectorStoreClient _vectorStoreClient;
    private readonly KnowledgeIndexingOptions _options;

    public VectorIndexService(
        IEmbeddingProvider embeddingProvider,
        IVectorStoreClient vectorStoreClient,
        IOptions<KnowledgeIndexingOptions> options)
    {
        _embeddingProvider = embeddingProvider;
        _vectorStoreClient = vectorStoreClient;
        _options = options.Value;
    }

    public bool IsEnabled => _options.Enabled;

    public async Task SyncAsync(
        string appId,
        string collectionSuffix,
        string embeddingText,
        Dictionary<string, object?> payload,
        CancellationToken cancellationToken = default)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(embeddingText))
        {
            return;
        }

        await _vectorStoreClient.EnsureCollectionAsync(appId, collectionSuffix, cancellationToken);

        var pointId = Guid.NewGuid().ToString("N");
        var embeddings = await _embeddingProvider.GenerateEmbeddingsAsync(new[] { embeddingText.Trim() }, cancellationToken);

        var point = new VectorPoint
        {
            Id = pointId,
            Vector = embeddings[0],
            Payload = payload
        };

        await _vectorStoreClient.UpsertAsync(appId, new[] { point }, collectionSuffix, cancellationToken);
    }

    public async Task<IReadOnlyCollection<VectorIndexSearchResultDto>> SearchAsync(
        string appId,
        string collectionSuffix,
        string query,
        int top = 10,
        CancellationToken cancellationToken = default)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(query))
        {
            return Array.Empty<VectorIndexSearchResultDto>();
        }

        await _vectorStoreClient.EnsureCollectionAsync(appId, collectionSuffix, cancellationToken);

        var embeddings = await _embeddingProvider.GenerateEmbeddingsAsync(new[] { query.Trim() }, cancellationToken);
        var results = await _vectorStoreClient.SearchAsync(
            appId,
            embeddings[0],
            Math.Clamp(top, 1, 50),
            filter: null,
            collectionSuffix,
            cancellationToken);

        return results
            .Select(r => new VectorIndexSearchResultDto
            {
                Id = r.Id,
                Score = r.Score,
                Payload = r.Payload
            })
            .ToList();
    }
}

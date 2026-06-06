namespace Frameworks.VectorIndexing.Abstractions;

public interface IVectorStoreClient
{
    Task EnsureCollectionAsync(string appId, string? collectionSuffix = null, CancellationToken cancellationToken = default);

    Task UpsertAsync(string appId, IReadOnlyCollection<VectorPoint> points, string? collectionSuffix = null, CancellationToken cancellationToken = default);

    Task DeleteAsync(string appId, IReadOnlyCollection<string> ids, string? collectionSuffix = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<VectorSearchResult>> SearchAsync(string appId, IReadOnlyList<float> vector, int top, VectorFilter? filter = null, string? collectionSuffix = null, CancellationToken cancellationToken = default);
}
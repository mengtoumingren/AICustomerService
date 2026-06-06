namespace Frameworks.VectorIndexing.Abstractions;

public interface IEmbeddingProvider
{
    Task<IReadOnlyList<IReadOnlyList<float>>> GenerateEmbeddingsAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken = default);
}
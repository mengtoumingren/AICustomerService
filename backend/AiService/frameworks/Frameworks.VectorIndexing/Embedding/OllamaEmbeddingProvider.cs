using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Frameworks.VectorIndexing.Abstractions;
using Frameworks.VectorIndexing.Options;
using Microsoft.Extensions.Options;

namespace Frameworks.VectorIndexing.Embedding;

public class OllamaEmbeddingProvider : IEmbeddingProvider
{
    private readonly HttpClient _httpClient;
    private readonly EmbeddingOptions _options;

    public OllamaEmbeddingProvider(HttpClient httpClient, IOptions<EmbeddingOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey);
    }

    public async Task<IReadOnlyList<IReadOnlyList<float>>> GenerateEmbeddingsAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/embed")
        {
            Content = JsonContent.Create(new OllamaEmbedRequest
            {
                Model = _options.Model,
                Input = inputs.Count == 1 ? inputs[0] : inputs,
                Dimensions = _options.Dimensions
            })
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<OllamaEmbedResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Ollama embedding response is empty.");

        return payload.Embeddings;
    }

    private class OllamaEmbedRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("input")]
        public object Input { get; set; } = string.Empty;

        [JsonPropertyName("dimensions")]
        public int? Dimensions { get; set; }
    }

    private class OllamaEmbedResponse
    {
        [JsonPropertyName("embeddings")]
        public List<List<float>> Embeddings { get; set; } = new();
    }
}
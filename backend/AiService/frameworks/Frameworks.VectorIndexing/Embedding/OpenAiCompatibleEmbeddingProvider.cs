using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Frameworks.VectorIndexing.Abstractions;
using Frameworks.VectorIndexing.Options;
using Microsoft.Extensions.Options;

namespace Frameworks.VectorIndexing.Embedding;

public class OpenAiCompatibleEmbeddingProvider : IEmbeddingProvider
{
    private readonly HttpClient _httpClient;
    private readonly EmbeddingOptions _options;

    public OpenAiCompatibleEmbeddingProvider(HttpClient httpClient, IOptions<EmbeddingOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<IReadOnlyList<float>>> GenerateEmbeddingsAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/embeddings")
        {
            Content = JsonContent.Create(new OpenAiEmbeddingRequest
            {
                Model = _options.Model,
                Input = inputs.Count == 1 ? inputs[0] : inputs,
                EncodingFormat = "float",
                Dimensions = _options.Dimensions
            })
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<OpenAiEmbeddingResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("OpenAI-compatible embedding response is empty.");

        return payload.Data
            .OrderBy(x => x.Index)
            .Select(x => (IReadOnlyList<float>)x.Embedding)
            .ToList();
    }

    private class OpenAiEmbeddingRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("input")]
        public object Input { get; set; } = string.Empty;

        [JsonPropertyName("encoding_format")]
        public string EncodingFormat { get; set; } = "float";

        [JsonPropertyName("dimensions")]
        public int? Dimensions { get; set; }
    }

    private class OpenAiEmbeddingResponse
    {
        [JsonPropertyName("data")]
        public List<OpenAiEmbeddingItem> Data { get; set; } = new();
    }

    private class OpenAiEmbeddingItem
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("embedding")]
        public List<float> Embedding { get; set; } = new();
    }
}
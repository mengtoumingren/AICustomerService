using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Frameworks.VectorIndexing.Abstractions;
using Frameworks.VectorIndexing.Options;
using Microsoft.Extensions.Options;

namespace Frameworks.VectorIndexing.Qdrant;

public class QdrantVectorStoreClient : IVectorStoreClient
{
    private readonly HttpClient _httpClient;
    private readonly QdrantOptions _options;

    public QdrantVectorStoreClient(HttpClient httpClient, IOptions<QdrantOptions> options)
    {
        _httpClient = httpClient;       
        _options = options.Value;
         _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey);
    }

    public async Task EnsureCollectionAsync(string appId, string? collectionSuffix = null, CancellationToken cancellationToken = default)
    {
        var collectionName = GetCollectionName(appId, collectionSuffix);
        var getResponse = await _httpClient.GetAsync($"/collections/{collectionName}", cancellationToken);
        if (getResponse.IsSuccessStatusCode)
        {
            return;
        }

        var createResponse = await _httpClient.PutAsJsonAsync($"/collections/{collectionName}", new
        {
            vectors = new
            {
                size = _options.VectorSize,
                distance = _options.Distance
            }
        }, cancellationToken);

        createResponse.EnsureSuccessStatusCode();
    }

    public async Task UpsertAsync(string appId, IReadOnlyCollection<VectorPoint> points, string? collectionSuffix = null, CancellationToken cancellationToken = default)
    {
        if (points.Count == 0)
        {
            return;
        }

        var collectionName = GetCollectionName(appId, collectionSuffix);

        var response = await _httpClient.PutAsJsonAsync($"/collections/{collectionName}/points?wait=true", new
        {
            points = points.Select(x => new
            {
                id = x.Id,
                vector = x.Vector,
                payload = x.Payload
            })
        }, cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(string appId, IReadOnlyCollection<string> ids, string? collectionSuffix = null, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return;
        }

        var collectionName = GetCollectionName(appId, collectionSuffix);

        var response = await _httpClient.PostAsJsonAsync($"/collections/{collectionName}/points/delete?wait=true", new
        {
            filter = new
            {
                should = ids.Select(x => new
                {
                    key = "entryId",
                    match = new { value = x }
                })
            }
        }, cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyCollection<VectorSearchResult>> SearchAsync(string appId, IReadOnlyList<float> vector, int top, VectorFilter? filter = null, string? collectionSuffix = null, CancellationToken cancellationToken = default)
    {
        var collectionName = GetCollectionName(appId, collectionSuffix);
        var requestBody = new Dictionary<string, object?>
        {
            ["vector"] = vector,
            ["limit"] = top,
            ["with_payload"] = true
        };

        var qdrantFilter = BuildFilter(filter);
        if (qdrantFilter != null)
        {
            requestBody["filter"] = qdrantFilter;
        }

        var response = await _httpClient.PostAsJsonAsync($"/collections/{collectionName}/points/search", requestBody, cancellationToken);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<QdrantSearchResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Qdrant search response is empty.");

        return payload.Result.Select(x => new VectorSearchResult
        {
            Id = x.Id,
            Score = x.Score,
            Payload = x.Payload ?? new Dictionary<string, object?>()
        }).ToList();
    }

    private object? BuildFilter(VectorFilter? filter)
    {
        if (filter == null)
        {
            return null;
        }

        var must = new List<object>();
        if (!string.IsNullOrWhiteSpace(filter.AppId))
        {
            must.Add(new
            {
                key = "appId",
                match = new { value = filter.AppId }
            });
        }

        var categoryCodes = filter.CategoryCodes
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (categoryCodes.Count == 1)
        {
            must.Add(new
            {
                key = "categoryCode",
                match = new { value = categoryCodes[0] }
            });
        }
        else if (categoryCodes.Count > 1)
        {
            must.Add(new
            {
                should = categoryCodes.Select(categoryCode => new
                {
                    key = "categoryCode",
                    match = new { value = categoryCode }
                }).ToList()
            });
        }

        foreach (var tag in filter.Tags.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            must.Add(new
            {
                key = "tags",
                match = new { value = tag }
            });
        }

        return must.Count == 0 ? null : new { must };
    }

    private string GetCollectionName(string appId, string? suffix = null)
    {
        var sanitizedAppId = Sanitize(appId);
        var baseName = $"{_options.CollectionName}_{sanitizedAppId}";

        return string.IsNullOrWhiteSpace(suffix) ? baseName : $"{baseName}_{Sanitize(suffix)}";
    }

    private static string Sanitize(string value)
    {
        return string.Join(
            string.Empty,
            value.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? char.ToLowerInvariant(ch) : '_'));
    }

    private class QdrantSearchResponse
    {
        [JsonPropertyName("result")]
        public List<QdrantSearchItem> Result { get; set; } = new();
    }

    private class QdrantSearchItem
    {
        [JsonPropertyName("id")]
        public JsonElement IdValue { get; set; }

        [JsonIgnore]
        public string Id => IdValue.ValueKind == JsonValueKind.String ? IdValue.GetString() ?? string.Empty : IdValue.ToString();

        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("payload")]
        public Dictionary<string, object?>? Payload { get; set; }
    }
}
using Frameworks.VectorIndexing;
using Frameworks.VectorIndexing.Abstractions;
using KnowledgeBase.Host.Application.Dtos;
using KnowledgeBase.Host.Domain.Entities;
using KnowledgeBase.Host.Events;
using KnowledgeBase.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KnowledgeBase.Host.Application;

public class KnowledgeVectorIndexService : IKnowledgeVectorIndexService
{
    private readonly KnowledgeBaseDbContext _dbContext;
    private readonly IEmbeddingProvider _embeddingProvider;
    private readonly IVectorStoreClient _vectorStoreClient;
    private readonly KnowledgeIndexingOptions _options;
    private readonly ISegmentBuilderResolver _builderResolver;

    public KnowledgeVectorIndexService(
        KnowledgeBaseDbContext dbContext,
        IEmbeddingProvider embeddingProvider,
        IVectorStoreClient vectorStoreClient,
        IOptions<KnowledgeIndexingOptions> options,
        ISegmentBuilderResolver builderResolver)
    {
        _dbContext = dbContext;
        _embeddingProvider = embeddingProvider;
        _vectorStoreClient = vectorStoreClient;
        _options = options.Value;
        _builderResolver = builderResolver;
    }

    public bool IsEnabled => _options.Enabled;

    public async Task SyncAsync(string appId, IReadOnlyCollection<Guid> entryIds, KnowledgeIndexOperation operation, CancellationToken cancellationToken = default)
    {
        if (entryIds.Count == 0)
        {
            return;
        }

        if (!IsEnabled)
        {
            throw new InvalidOperationException("索引库没启用");
        }

        await _vectorStoreClient.EnsureCollectionAsync(appId, collectionSuffix: null, cancellationToken);

        var normalizedIds = entryIds.Select(x => x.ToString("N")).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        await _vectorStoreClient.DeleteAsync(appId, normalizedIds, collectionSuffix: null, cancellationToken);

        if (operation == KnowledgeIndexOperation.Delete)
        {
            return;
        }

        var entries = await _dbContext.KnowledgeEntries
            .AsNoTracking()
            .Include(x => x.EntryTags)
            .Where(x => x.AppId == appId && entryIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        var segments = BuildSegments(entries);
        if (segments.Count == 0)
        {
            return;
        }

        var embeddings = await _embeddingProvider.GenerateEmbeddingsAsync(segments.Select(x => x.EmbeddingText).ToList(), cancellationToken);
        var points = new List<VectorPoint>(segments.Count);

        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            points.Add(new VectorPoint
            {
                Id = segment.PointId,
                Vector = embeddings[index],
                Payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["appId"] = segment.AppId,
                    ["entryId"] = segment.EntryId.ToString("N"),
                    ["categoryCode"] = segment.CategoryCode,
                    ["title"] = segment.Title,
                    ["remark"] = segment.Remark,
                    ["snippet"] = segment.Snippet,
                    ["tags"] = segment.Tags,
                    ["updatedAt"] = segment.UpdatedAt,
                    ["startLine"] = segment.StartLine,
                    ["endLine"] = segment.EndLine
                }
            });
        }

        await _vectorStoreClient.UpsertAsync(appId, points, collectionSuffix: null, cancellationToken);
    }

    public async Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchAsync(
        KnowledgeSearchRequestDto dto,
        IReadOnlyCollection<string>? categoryCodes = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(dto.Query))
        {
            return Array.Empty<KnowledgeSearchResultDto>();
        }

        await _vectorStoreClient.EnsureCollectionAsync(dto.AppId, collectionSuffix: null, cancellationToken);

        var embedding = await _embeddingProvider.GenerateEmbeddingsAsync(new[] { dto.Query.Trim() }, cancellationToken);
        var results = await _vectorStoreClient.SearchAsync(
            dto.AppId,
            embedding[0],
            Math.Clamp(dto.Top, 1, Math.Max(_options.MaxSearchResults, 1)),
            new VectorFilter
            {
                AppId = dto.AppId,
                CategoryCodes = categoryCodes ?? Array.Empty<string>(),
                Tags = NormalizeTags(dto.Tags)
            },
            null,
            cancellationToken);

        return results
            .Select(MapSearchResult)
            .Take(Math.Clamp(dto.Top, 1, 50))
            .ToList();
    }
    private List<KnowledgeEntrySegment> BuildSegments(IReadOnlyCollection<KnowledgeEntry> entries)
    {
        var segments = new List<KnowledgeEntrySegment>(entries.Count * 2);
        var groups = entries.GroupBy(x => x.SegmentBuilderType ?? string.Empty);

        foreach (var group in groups)
        {
            var builder = _builderResolver.GetBuilder(group.Key);
            segments.AddRange(builder.BuildSegments(group.ToList()));
        }

        return segments;
    }

    private static IReadOnlyCollection<string> NormalizeTags(IEnumerable<string>? tags)
    {
        return (tags ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static KnowledgeSearchResultDto MapSearchResult(VectorSearchResult result)
    {
        return new KnowledgeSearchResultDto
        {
            EntryId = TryGetGuid(result.Payload, "entryId"),
            AppId = GetString(result.Payload, "appId"),
            CategoryCode = GetString(result.Payload, "categoryCode"),
            Title = GetString(result.Payload, "title"),
            Remark = GetNullableString(result.Payload, "remark"),
            Tags = GetStringList(result.Payload, "tags"),
            Snippet = GetString(result.Payload, "snippet"),
            Score = result.Score,
            UpdatedAt = TryGetDateTime(result.Payload, "updatedAt"),
            IndexStatus = Domain.Enums.IndexUpdateStatus.Completed,
            StartLine = TryGetInt(result.Payload, "startLine", -1),
            EndLine = TryGetInt(result.Payload, "endLine", -1)
        };
    }

    private static Guid TryGetGuid(Dictionary<string, object?> payload, string key)
    {
        var text = GetString(payload, key);
        return Guid.TryParse(text, out var value) ? value : Guid.Empty;
    }

    private static DateTime TryGetDateTime(Dictionary<string, object?> payload, string key)
    {
        var text = GetString(payload, key);
        return DateTime.TryParse(text, out var value) ? value : DateTime.UtcNow;
    }

    private static int TryGetInt(Dictionary<string, object?> payload, string key, int defaultValue = -1)
    {
        if (!payload.TryGetValue(key, out var value) || value == null)
        {
            return defaultValue;
        }

        if (value is int intVal)
        {
            return intVal;
        }

        if (value is long longVal)
        {
            return (int)longVal;
        }

        return int.TryParse(value.ToString(), out var parsed) ? parsed : defaultValue;
    }

    private static string GetString(Dictionary<string, object?> payload, string key)
    {
        return payload.TryGetValue(key, out var value) ? value?.ToString() ?? string.Empty : string.Empty;
    }

    private static string? GetNullableString(Dictionary<string, object?> payload, string key)
    {
        var value = GetString(payload, key);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static List<string> GetStringList(Dictionary<string, object?> payload, string key)
    {
        if (!payload.TryGetValue(key, out var value) || value == null)
        {
            return new List<string>();
        }

        if (value is IEnumerable<object> objectValues)
        {
            return objectValues.Select(x => x?.ToString()).Where(x => !string.IsNullOrWhiteSpace(x)).Cast<string>().ToList();
        }

        return value.ToString()?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList() ?? new List<string>();
    }

}
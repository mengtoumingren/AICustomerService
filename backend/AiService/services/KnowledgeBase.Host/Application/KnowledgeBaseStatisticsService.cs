using Frameworks.Redis;
using KnowledgeBase.Host.Application.Dtos;
using KnowledgeBase.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace KnowledgeBase.Host.Application;

public class KnowledgeBaseStatisticsService : IKnowledgeBaseStatisticsService
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
    };

    private readonly KnowledgeBaseDbContext _context;
    private readonly IDistributedCache _cache;

    public KnowledgeBaseStatisticsService(KnowledgeBaseDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<KnowledgeBaseAppStatsDto> GetAppSummaryAsync(string appId)
    {
        var cacheKey = $"statistics:knowledge:app-summary:{appId}";
        var cached = await _cache.GetJsonAsync<KnowledgeBaseAppStatsDto>(cacheKey);
        if (cached != null) return cached;

        var totalEntries = await _context.KnowledgeEntries.CountAsync(e => e.AppId == appId);

        var totalCategories = await _context.KnowledgeCategories.CountAsync(c => c.AppId == appId);

        var result = new KnowledgeBaseAppStatsDto
        {
            TotalEntries = totalEntries,
            TotalCategories = totalCategories,
        };

        await _cache.SetJsonAsync(cacheKey, result, CacheOptions);
        return result;
    }
}

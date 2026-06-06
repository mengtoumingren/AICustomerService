using Applications.Host.Application.Dtos;
using Applications.Host.Infrastructure.Data;
using Frameworks.Redis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Applications.Host.Application;

public class ApplicationStatisticsService : IApplicationStatisticsService
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
    };

    private readonly ApplicationsDbContext _context;
    private readonly IDistributedCache _cache;

    public ApplicationStatisticsService(ApplicationsDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<ApplicationSummaryStatsDto> GetSummaryAsync(Guid accountId)
    {
        var cacheKey = $"statistics:application:summary:{accountId}";

        var cached = await _cache.GetJsonAsync<ApplicationSummaryStatsDto>(cacheKey);
        if (cached != null) return cached;

        var ownedCount = await _context.Applications
            .CountAsync(a => a.OwnerAccountId == accountId);

        var joinedCount = await _context.ApplicationMembers
            .CountAsync(m => m.MemberAccountId == accountId && !m.IsOwner);

        var result = new ApplicationSummaryStatsDto
        {
            OwnedCount = ownedCount,
            JoinedCount = joinedCount,
        };

        await _cache.SetJsonAsync(cacheKey, result, CacheOptions);
        return result;
    }
}

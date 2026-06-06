using Conversation.Host.Application.Dtos;
using Conversation.Host.Domain.Enums;
using Conversation.Host.Infrastructure.Data;
using Frameworks.Redis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Conversation.Host.Application;

public class ConversationStatisticsService : IConversationStatisticsService
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
    };

    private readonly ConversationDbContext _context;
    private readonly IDistributedCache _cache;

    public ConversationStatisticsService(ConversationDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<ConversationAppStatsDto> GetAppSummaryAsync(string appId)
    {
        var cacheKey = $"statistics:conversation:app-summary:{appId}";
        var cached = await _cache.GetJsonAsync<ConversationAppStatsDto>(cacheKey);
        if (cached != null) return cached;

        var todayStart = DateTime.UtcNow.Date;

        var activeSessionCount = await _context.ConversationSessions
            .CountAsync(s => s.AppId == appId && s.Status == ConversationSessionStatus.Active);

        var todayConversationCount = await _context.ConversationSessions
            .CountAsync(s => s.AppId == appId && s.CreatedAtUtc >= todayStart);

        var queueLength = await _context.HumanServiceQueueEntries
            .CountAsync(q => q.AppId == appId);

        var result = new ConversationAppStatsDto
        {
            ActiveSessionCount = activeSessionCount,
            TodayConversationCount = todayConversationCount,
            QueueLength = queueLength,
        };

        await _cache.SetJsonAsync(cacheKey, result, CacheOptions);
        return result;
    }
}

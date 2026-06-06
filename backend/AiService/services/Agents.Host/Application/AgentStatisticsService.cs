using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Enums;
using Agents.Host.Infrastructure.Data;
using Frameworks.Redis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Agents.Host.Application;

public class AgentStatisticsService : IAgentStatisticsService
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
    };

    private readonly AgentsDbContext _context;
    private readonly IDistributedCache _cache;

    public AgentStatisticsService(AgentsDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<AgentSkillAppStatsDto> GetSkillSummaryAsync(string appId)
    {
        var cacheKey = $"statistics:agent:skill-summary:{appId}";
        var cached = await _cache.GetJsonAsync<AgentSkillAppStatsDto>(cacheKey);
        if (cached != null) return cached;

        var totalSkills = await _context.AgentSkills.CountAsync(s => s.AppId == appId);

        var enabledSkills = await _context.AgentSkills
            .CountAsync(s => s.AppId == appId && s.Status == AgentSkillStatus.Enabled);

        var result = new AgentSkillAppStatsDto
        {
            TotalSkills = totalSkills,
            EnabledSkills = enabledSkills,
        };

        await _cache.SetJsonAsync(cacheKey, result, CacheOptions);
        return result;
    }
}

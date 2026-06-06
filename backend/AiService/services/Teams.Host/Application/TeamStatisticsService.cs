using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Frameworks.Redis;
using Teams.Host.Application.Dtos;
using Teams.Host.Domain.Enums;
using Teams.Host.Infrastructure.Data;

namespace Teams.Host.Application;

public class TeamStatisticsService : ITeamStatisticsService
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
    };

    private readonly TeamsDbContext _context;
    private readonly IDistributedCache _cache;

    public TeamStatisticsService(TeamsDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<TeamSummaryStatsDto> GetSummaryAsync(Guid accountId)
    {
        var cacheKey = $"statistics:team:summary:{accountId}";
        var cached = await _cache.GetJsonAsync<TeamSummaryStatsDto>(cacheKey);
        if (cached != null) return cached;

        var result = await ComputeSummaryAsync(accountId);
        await _cache.SetJsonAsync(cacheKey, result, CacheOptions);
        return result;
    }

    public async Task<IReadOnlyCollection<TeamMemberOverviewDto>> GetMembersAsync(Guid accountId)
    {
        var cacheKey = $"statistics:team:members:{accountId}";
        var cached = await _cache.GetJsonAsync<IReadOnlyCollection<TeamMemberOverviewDto>>(cacheKey);
        if (cached != null) return cached;

        var result = await ComputeMembersAsync(accountId);
        await _cache.SetJsonAsync(cacheKey, result, CacheOptions);
        return result;
    }

    private async Task<TeamSummaryStatsDto> ComputeSummaryAsync(Guid accountId)
    {
        var team = await _context.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.OwnerAccountId == accountId);
        if (team == null)
        {
            var membership = await _context.TeamMembers
                .AsNoTracking()
                .Include(tm => tm.Team)
                .FirstOrDefaultAsync(tm =>
                    tm.MemberAccountId == accountId &&
                    tm.JoinStatus == JoinStatus.Joined &&
                    tm.Team != null &&
                    tm.Team.OwnerAccountId != accountId);

            if (membership?.Team == null)
                return new TeamSummaryStatsDto();

            var memberCount = await _context.TeamMembers
                .CountAsync(tm => tm.TeamId == membership.Team.Id && tm.JoinStatus == JoinStatus.Joined);

            return new TeamSummaryStatsDto
            {
                TotalMembers = memberCount,
                IsTeamOwner = false,
            };
        }

        var totalMembers = await _context.TeamMembers
            .CountAsync(tm => tm.TeamId == team.Id && tm.JoinStatus == JoinStatus.Joined);

        var pendingInvitations = await _context.TeamMembers
            .CountAsync(tm => tm.TeamId == team.Id && tm.JoinStatus == JoinStatus.Invited);

        var pendingApplications = await _context.TeamMembers
            .CountAsync(tm => tm.TeamId == team.Id && tm.JoinStatus == JoinStatus.Applying);

        return new TeamSummaryStatsDto
        {
            TotalMembers = totalMembers,
            PendingInvitations = pendingInvitations,
            PendingApplications = pendingApplications,
            IsTeamOwner = true,
        };
    }

    private async Task<IReadOnlyCollection<TeamMemberOverviewDto>> ComputeMembersAsync(Guid accountId)
    {
        var team = await _context.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.OwnerAccountId == accountId);
        if (team == null)
        {
            var membership = await _context.TeamMembers
                .AsNoTracking()
                .Include(tm => tm.Team)
                .FirstOrDefaultAsync(tm =>
                    tm.MemberAccountId == accountId &&
                    tm.JoinStatus == JoinStatus.Joined &&
                    tm.Team != null &&
                    tm.Team.OwnerAccountId != accountId);

            if (membership?.Team == null)
                return Array.Empty<TeamMemberOverviewDto>();

            team = membership.Team;
        }

        var ownerId = team.OwnerAccountId;

        return await _context.TeamMembers
            .AsNoTracking()
            .Where(tm => tm.TeamId == team.Id)
            .OrderBy(tm => tm.JoinStatus)
            .ThenBy(tm => tm.MemberEmail)
            .Select(tm => new TeamMemberOverviewDto
            {
                Id = tm.Id,
                MemberAccountId = tm.MemberAccountId,
                MemberEmail = tm.MemberEmail,
                Status = (int)tm.Status,
                JoinStatus = (int)tm.JoinStatus,
                IsOwner = tm.MemberAccountId == ownerId,
            })
            .ToListAsync();
    }
}

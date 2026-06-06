using Teams.Host.Application.Dtos;

namespace Teams.Host.Application;

public interface ITeamStatisticsService
{
    Task<TeamSummaryStatsDto> GetSummaryAsync(Guid accountId);
    Task<IReadOnlyCollection<TeamMemberOverviewDto>> GetMembersAsync(Guid accountId);
}

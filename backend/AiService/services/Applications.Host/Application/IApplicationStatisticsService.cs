using Applications.Host.Application.Dtos;

namespace Applications.Host.Application;

public interface IApplicationStatisticsService
{
    Task<ApplicationSummaryStatsDto> GetSummaryAsync(Guid accountId);
}

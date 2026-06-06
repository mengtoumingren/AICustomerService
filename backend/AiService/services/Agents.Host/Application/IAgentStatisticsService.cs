using Agents.Host.Application.Dtos;

namespace Agents.Host.Application;

public interface IAgentStatisticsService
{
    Task<AgentSkillAppStatsDto> GetSkillSummaryAsync(string appId);
}

using KnowledgeBase.Host.Application.Dtos;

namespace KnowledgeBase.Host.Application;

public interface IKnowledgeBaseStatisticsService
{
    Task<KnowledgeBaseAppStatsDto> GetAppSummaryAsync(string appId);
}

using Conversation.Host.Application.Dtos;

namespace Conversation.Host.Application;

public interface IConversationStatisticsService
{
    Task<ConversationAppStatsDto> GetAppSummaryAsync(string appId);
}

namespace Conversation.Host.Application.Dtos;

public class ConversationAppStatsDto
{
    public int ActiveSessionCount { get; set; }
    public int TodayConversationCount { get; set; }
    public int QueueLength { get; set; }
}

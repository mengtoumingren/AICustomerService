namespace Conversation.Host.Infrastructure.SignalR;

public static class ConversationHubGroups
{
    public static string ForApplication(string appId) => $"conversation:app:{appId}";

    public static string ForSession(Guid sessionId) => $"conversation:session:{sessionId:N}";
}
using Conversation.Host.Infrastructure.Hubs;
using Frameworks.SignalR;

namespace Conversation.Host.Infrastructure.SignalR;

public class ConversationNotificationManager : IConversationNotificationManager
{
    public const string ConversationMessageMethod = "ConversationMessage";

    private readonly HubNotificationManager<ConversationHub> _notificationManager;

    public ConversationNotificationManager(HubNotificationManager<ConversationHub> notificationManager)
    {
        _notificationManager = notificationManager;
    }

    public Task NotifyUserAsync(string completeUserId, string message, CancellationToken cancellationToken = default)
    {
        return _notificationManager.NotifyUserAsync(
            completeUserId,
            ConversationMessageMethod,
            [message],
            cancellationToken);
    }

    public Task NotifySessionAsync(Guid sessionId, string message, CancellationToken cancellationToken = default)
    {
        return _notificationManager.NotifyGroupAsync(
            ConversationHubGroups.ForSession(sessionId),
            ConversationMessageMethod,
            [message],
            cancellationToken);
    }

        public Task AddUserToApplicationAsync(string completeUserId, string appId, CancellationToken cancellationToken = default)
    {
        return _notificationManager.AddUserToGroupAsync(
            completeUserId,
            ConversationHubGroups.ForApplication(appId),
            cancellationToken);
    }

        public Task RemoveUserFromApplicationAsync(string completeUserId, string appId, CancellationToken cancellationToken = default)
    {
        return _notificationManager.RemoveUserFromGroupAsync(
            completeUserId,
            ConversationHubGroups.ForApplication(appId),
            cancellationToken);
    }

        public Task AddUserToSessionAsync(string completeUserId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        return _notificationManager.AddUserToGroupAsync(
            completeUserId,
            ConversationHubGroups.ForSession(sessionId),
            cancellationToken);
    }

        public Task RemoveUserFromSessionAsync(string completeUserId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        return _notificationManager.RemoveUserFromGroupAsync(
            completeUserId,
            ConversationHubGroups.ForSession(sessionId),
            cancellationToken);
    }
}
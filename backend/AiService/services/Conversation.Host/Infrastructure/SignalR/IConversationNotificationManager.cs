namespace Conversation.Host.Infrastructure.SignalR;

public interface IConversationNotificationManager
{
    Task NotifyUserAsync(string completeUserId, string message, CancellationToken cancellationToken = default);

    Task NotifySessionAsync(Guid sessionId, string message, CancellationToken cancellationToken = default);

    Task AddUserToApplicationAsync(string completeUserId, string appId, CancellationToken cancellationToken = default);

    Task RemoveUserFromApplicationAsync(string completeUserId, string appId, CancellationToken cancellationToken = default);

    Task AddUserToSessionAsync(string completeUserId, Guid sessionId, CancellationToken cancellationToken = default);

    Task RemoveUserFromSessionAsync(string completeUserId, Guid sessionId, CancellationToken cancellationToken = default);
}
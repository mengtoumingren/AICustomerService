using Conversation.Host.Events;
using Conversation.Host.Infrastructure.SignalR;
using Frameworks.Authentication;
using Frameworks.EventBus.Abstractions;
using Frameworks.SignalR;
using Frameworks.SignalR.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Conversation.Host.Infrastructure.Hubs;

[Authorize]
public class ConversationHub : ManagedSignalRHub
{
    private readonly ILogger<ConversationHub> _logger;
    private readonly IBroadcastEventBus _broadcastEventBus;
    private readonly ISignalRConnectionRegistry _connectionRegistry;
    private readonly IConnectionIdentityResolver _identityResolver;

    public ConversationHub(
        ISignalRConnectionRegistry connectionRegistry,
        IConnectionIdentityResolver identityResolver,
        ILoggerFactory loggerFactory,
        IOptions<SignalRConnectionOptions> options,
        IBroadcastEventBus broadcastEventBus)
        : base(connectionRegistry, identityResolver, loggerFactory, options)
    {
        _logger = loggerFactory.CreateLogger<ConversationHub>();
        _broadcastEventBus = broadcastEventBus;
        _connectionRegistry = connectionRegistry;
        _identityResolver = identityResolver;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation(
            "ConversationHub OnConnectedAsync start. ConnectionId={ConnectionId}",
            Context.ConnectionId);

        await base.OnConnectedAsync();

        _logger.LogInformation(
            "ConversationHub OnConnectedAsync base done. ConnectionId={ConnectionId}",
            Context.ConnectionId);

        var identity = _identityResolver.Resolve(Context);
        if (identity is null)
        {
            _logger.LogWarning(
                "ConversationHub OnConnectedAsync identity is null. ConnectionId={ConnectionId}",
                Context.ConnectionId);
            return;
        }

        _logger.LogInformation(
            "ConversationHub OnConnectedAsync identity resolved. UserId={UserId}",
            identity.UserId);

        if (!TryParseUserIdentity(identity.UserId, out var appId, out var userSource, out var customerId))
        {
            _logger.LogWarning(
                "ConversationHub OnConnectedAsync failed to parse identity. UserId={UserId}",
                identity.UserId);
            return;
        }

        _logger.LogInformation(
            "ConversationHub OnConnectedAsync parsed. AppId={AppId}, UserSource={UserSource}, CustomerId={CustomerId}",
            appId, userSource, customerId);

        if (userSource != AiUserSources.Application) return;

        await _broadcastEventBus.PublishAsync(new CustomerConnectedIntegrationEvent
        {
            AppId = appId,
            CustomerId = customerId
        });

        _logger.LogInformation(
            "ConversationHub OnConnectedAsync published CustomerConnected. AppId={AppId}, CustomerId={CustomerId}",
            appId, customerId);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation(
            "ConversationHub OnDisconnectedAsync start. ConnectionId={ConnectionId}, Exception={Exception}",
            Context.ConnectionId,
            exception?.Message);

        var identity = _identityResolver.Resolve(Context);

        _logger.LogInformation(
            "ConversationHub OnDisconnectedAsync identity resolved={HasIdentity}. ConnectionId={ConnectionId}",
            identity is not null,
            Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);

        _logger.LogInformation(
            "ConversationHub OnDisconnectedAsync base done. ConnectionId={ConnectionId}",
            Context.ConnectionId);

        if (identity is null)
        {
            _logger.LogWarning(
                "ConversationHub OnDisconnectedAsync identity is null — early return. ConnectionId={ConnectionId}",
                Context.ConnectionId);
            return;
        }

        if (!TryParseUserIdentity(identity.UserId, out var appId, out var userSource, out var customerId))
        {
            _logger.LogWarning(
                "ConversationHub OnDisconnectedAsync failed to parse identity. UserId={UserId}",
                identity.UserId);
            return;
        }

        if (userSource != AiUserSources.Application) return;

        var remainingConnections = _connectionRegistry.GetUserConnections(identity.UserId);
        _logger.LogInformation(
            "ConversationHub OnDisconnectedAsync remaining connections count={Count}, ConnectionIds={ConnectionIds}. UserId={UserId}",
            remainingConnections.Count,
            string.Join(", ", remainingConnections),
            identity.UserId);

        if (remainingConnections.Count == 0)
        {
            await _broadcastEventBus.PublishAsync(new CustomerDisconnectedIntegrationEvent
            {
                AppId = appId,
                CustomerId = customerId
            });

            _logger.LogInformation(
                "ConversationHub OnDisconnectedAsync published CustomerDisconnected. AppId={AppId}, CustomerId={CustomerId}",
                appId, customerId);
        }
    }

    private static bool TryParseUserIdentity(string completeUserId, out string appId, out string userSource, out string customerId)
    {
        appId = string.Empty;
        userSource = string.Empty;
        customerId = string.Empty;

        // Format: {appId}:{userSource}:{subjectId}
        var parts = completeUserId.Split(':');
        if (parts.Length < 3) return false;

        appId = parts[0];
        userSource = parts[1];
        // Rejoin rest in case subjectId contains colons
        customerId = string.Join(":", parts.Skip(2));

        return !string.IsNullOrWhiteSpace(appId)
            && !string.IsNullOrWhiteSpace(userSource)
            && !string.IsNullOrWhiteSpace(customerId);
    }

    public Task JoinApplicationAsync(string appId)
    {
        _logger.LogInformation(
            "ConversationHub JoinApplicationAsync called. ConnectionId={ConnectionId}, AppId={AppId}, CancellationRequested={CancellationRequested}",
            Context.ConnectionId,
            appId,
            Context.ConnectionAborted.IsCancellationRequested);
        return JoinGroupAsync(ConversationHubGroups.ForApplication(appId), Context.ConnectionAborted);
    }

    public Task LeaveApplicationAsync(string appId)
    {
        _logger.LogInformation(
            "ConversationHub LeaveApplicationAsync called. ConnectionId={ConnectionId}, AppId={AppId}, CancellationRequested={CancellationRequested}",
            Context.ConnectionId,
            appId,
            Context.ConnectionAborted.IsCancellationRequested);
        return LeaveGroupAsync(ConversationHubGroups.ForApplication(appId), Context.ConnectionAborted);
    }

    public Task JoinSessionAsync(Guid sessionId)
    {
        _logger.LogInformation(
            "ConversationHub JoinSessionAsync called. ConnectionId={ConnectionId}, SessionId={SessionId}, CancellationRequested={CancellationRequested}",
            Context.ConnectionId,
            sessionId,
            Context.ConnectionAborted.IsCancellationRequested);
        return JoinGroupAsync(ConversationHubGroups.ForSession(sessionId), Context.ConnectionAborted);
    }

    public Task LeaveSessionAsync(Guid sessionId)
    {
        _logger.LogInformation(
            "ConversationHub LeaveSessionAsync called. ConnectionId={ConnectionId}, SessionId={SessionId}, CancellationRequested={CancellationRequested}",
            Context.ConnectionId,
            sessionId,
            Context.ConnectionAborted.IsCancellationRequested);
        return LeaveGroupAsync(ConversationHubGroups.ForSession(sessionId), Context.ConnectionAborted);
    }
}

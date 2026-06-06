using Frameworks.SignalR.Abstractions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Frameworks.SignalR;

public abstract class ManagedSignalRHub : Hub
{
    private readonly ISignalRConnectionRegistry _connectionRegistry;
    private readonly IConnectionIdentityResolver _identityResolver;
    private readonly ILogger _logger;
    private readonly IOptions<SignalRConnectionOptions> _options;

    protected ManagedSignalRHub(
        ISignalRConnectionRegistry connectionRegistry,
        IConnectionIdentityResolver identityResolver,
        ILoggerFactory loggerFactory,
        IOptions<SignalRConnectionOptions> options)
    {
        _connectionRegistry = connectionRegistry;
        _identityResolver = identityResolver;
        _logger = loggerFactory.CreateLogger(GetType());
        _options = options;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation(
            "SignalR OnConnectedAsync start. Hub={Hub}, ConnectionId={ConnectionId}, UserAuthenticated={UserAuthenticated}",
            GetType().Name,
            Context.ConnectionId,
            Context.User?.Identity?.IsAuthenticated == true);

        var identity = _identityResolver.Resolve(Context);
        if (identity is null)
        {
            _logger.LogWarning(
                "SignalR identity resolve failed. Hub={Hub}, ConnectionId={ConnectionId}",
                GetType().Name,
                Context.ConnectionId);
            Context.Abort();
            return;
        }

        _logger.LogInformation(
            "SignalR identity resolved. Hub={Hub}, ConnectionId={ConnectionId}, UserId={UserId}, DeviceId={DeviceId}",
            GetType().Name,
            Context.ConnectionId,
            identity.UserId,
            identity.DeviceId);

        var options = _options.Value;
        var existingConnectionId = options.EnforceSingleConnectionPerDevice
            ? _connectionRegistry.GetUserDeviceConnection(identity.UserId, identity.DeviceId)
            : null;

        // If no DeviceId but single-connection enforcement is on, find and
        // disconnect any existing connections for this user (e.g. stale
        // LongPolling connections that never received a DELETE).
        if (options.EnforceSingleConnectionPerDevice &&
            string.IsNullOrWhiteSpace(identity.DeviceId))
        {
            var userConnections = _connectionRegistry.GetUserConnections(identity.UserId);
            foreach (var staleConnectionId in userConnections)
            {
                if (string.Equals(staleConnectionId, Context.ConnectionId, StringComparison.Ordinal))
                {
                    continue;
                }

                _connectionRegistry.RemoveConnection(staleConnectionId);

                _logger.LogWarning(
                    "SignalR force-disconnecting stale user connection. Hub={Hub}, StaleConnectionId={StaleConnectionId}, NewConnectionId={NewConnectionId}, UserId={UserId}",
                    GetType().Name,
                    staleConnectionId,
                    Context.ConnectionId,
                    identity.UserId);

                await Clients.Client(staleConnectionId).SendCoreAsync(
                    options.ForceDisconnectMethodName,
                    Array.Empty<object?>(),
                    Context.ConnectionAborted);
            }
        }

        _connectionRegistry.AddConnection(identity, Context.ConnectionId);

        if (!string.IsNullOrWhiteSpace(existingConnectionId) &&
            !string.Equals(existingConnectionId, Context.ConnectionId, StringComparison.Ordinal))
        {
            _connectionRegistry.RemoveConnection(existingConnectionId);

            _logger.LogWarning(
                "SignalR force-disconnecting existing device connection. Hub={Hub}, OldConnectionId={OldConnectionId}, NewConnectionId={NewConnectionId}, UserId={UserId}",
                GetType().Name,
                existingConnectionId,
                Context.ConnectionId,
                identity.UserId);

            await Clients.Client(existingConnectionId).SendCoreAsync(
                options.ForceDisconnectMethodName,
                Array.Empty<object?>(),
                Context.ConnectionAborted);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation(
            "SignalR disconnected. Hub={Hub}, ConnectionId={ConnectionId}, HasException={HasException}, Message={Message}",
            GetType().Name,
            Context.ConnectionId,
            exception is not null,
            exception?.Message);

        var groups = _connectionRegistry.GetConnectionGroups(Context.ConnectionId);
        foreach (var group in groups)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        }

        _connectionRegistry.RemoveConnection(Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }

    protected async Task JoinGroupAsync(string group, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        _logger.LogInformation(
            "SignalR join group start. Hub={Hub}, ConnectionId={ConnectionId}, Group={Group}, CancellationRequested={CancellationRequested}",
            GetType().Name,
            Context.ConnectionId,
            group,
            cancellationToken.IsCancellationRequested);

        try
        {
            _connectionRegistry.AddConnectionToGroup(Context.ConnectionId, group);
            await Groups.AddToGroupAsync(Context.ConnectionId, group, cancellationToken);

            _logger.LogInformation(
                "SignalR join group success. Hub={Hub}, ConnectionId={ConnectionId}, Group={Group}",
                GetType().Name,
                Context.ConnectionId,
                group);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "SignalR join group failed. Hub={Hub}, ConnectionId={ConnectionId}, Group={Group}, CancellationRequested={CancellationRequested}",
                GetType().Name,
                Context.ConnectionId,
                group,
                cancellationToken.IsCancellationRequested);
            throw;
        }
    }

    protected async Task LeaveGroupAsync(string group, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        _logger.LogInformation(
            "SignalR leave group start. Hub={Hub}, ConnectionId={ConnectionId}, Group={Group}, CancellationRequested={CancellationRequested}",
            GetType().Name,
            Context.ConnectionId,
            group,
            cancellationToken.IsCancellationRequested);

        try
        {
            _connectionRegistry.RemoveConnectionFromGroup(Context.ConnectionId, group);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group, cancellationToken);

            _logger.LogInformation(
                "SignalR leave group success. Hub={Hub}, ConnectionId={ConnectionId}, Group={Group}",
                GetType().Name,
                Context.ConnectionId,
                group);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "SignalR leave group failed. Hub={Hub}, ConnectionId={ConnectionId}, Group={Group}, CancellationRequested={CancellationRequested}",
                GetType().Name,
                Context.ConnectionId,
                group,
                cancellationToken.IsCancellationRequested);
            throw;
        }
    }
}
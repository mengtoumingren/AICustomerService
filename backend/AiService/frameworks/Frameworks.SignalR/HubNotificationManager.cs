using Frameworks.SignalR.Abstractions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Frameworks.SignalR;

public class HubNotificationManager<THub> where THub : Hub
{
    private readonly IHubContext<THub> _hubContext;
    private readonly ISignalRConnectionRegistry _connectionRegistry;
    private readonly ILogger<HubNotificationManager<THub>> _logger;

    public HubNotificationManager(IHubContext<THub> hubContext, ISignalRConnectionRegistry connectionRegistry, ILogger<HubNotificationManager<THub>> logger)
    {
        _hubContext = hubContext;
        _connectionRegistry = connectionRegistry;
        _logger = logger;
    }

    public Task NotifyUserAsync(string userId, string method, IEnumerable<object?>? args = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);

        try
        {
            var connections = _connectionRegistry.GetUserConnections(userId);
            if (connections.Count == 0)
            {
                return Task.CompletedTask;
            }

            return _hubContext.Clients.Clients(connections).SendCoreAsync(method, args?.ToArray() ?? Array.Empty<object?>(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to notify user {UserId} via {Method}.", userId, method);
            return Task.CompletedTask;
        }
    }

    public Task NotifyGroupAsync(string group, string method, IEnumerable<object?>? args = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);

        return _hubContext.Clients.Group(group).SendCoreAsync(method, args?.ToArray() ?? Array.Empty<object?>(), cancellationToken);
    }

    public async Task AddUserToGroupAsync(string userId, string group, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        try
        {
            foreach (var connectionId in _connectionRegistry.GetUserConnections(userId))
            {
                _connectionRegistry.AddConnectionToGroup(connectionId, group);
                await _hubContext.Groups.AddToGroupAsync(connectionId, group, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to add user {UserId} to group {Group}.", userId, group);
        }
    }

    public async Task RemoveUserFromGroupAsync(string userId, string group, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        try
        {
            foreach (var connectionId in _connectionRegistry.GetUserConnections(userId))
            {
                _connectionRegistry.RemoveConnectionFromGroup(connectionId, group);
                await _hubContext.Groups.RemoveFromGroupAsync(connectionId, group, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to remove user {UserId} from group {Group}.", userId, group);
        }
    }
}
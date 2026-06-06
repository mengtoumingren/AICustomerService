using Frameworks.SignalR.Abstractions;

namespace Frameworks.SignalR.Infrastructure;

public sealed class InMemorySignalRConnectionRegistry : ISignalRConnectionRegistry
{
    private readonly object _syncRoot = new();
    private readonly Dictionary<string, HashSet<string>> _userConnections = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, string>> _userDeviceConnections = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ConnectionEntry> _connections = new(StringComparer.Ordinal);

    public string? GetUserDeviceConnection(string userId, string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        lock (_syncRoot)
        {
            if (_userDeviceConnections.TryGetValue(userId, out var deviceConnections) &&
                deviceConnections.TryGetValue(deviceId, out var connectionId))
            {
                return connectionId;
            }

            return null;
        }
    }

    public IReadOnlyCollection<string> GetUserConnections(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<string>();
        }

        lock (_syncRoot)
        {
            if (_userConnections.TryGetValue(userId, out var connections))
            {
                return connections.ToArray();
            }

            return Array.Empty<string>();
        }
    }

    public IReadOnlyCollection<string> GetConnectionGroups(string connectionId)
    {
        lock (_syncRoot)
        {
            if (_connections.TryGetValue(connectionId, out var entry))
            {
                return entry.Groups.ToArray();
            }

            return Array.Empty<string>();
        }
    }

    public void AddConnection(SignalRConnectionIdentity identity, string connectionId)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        lock (_syncRoot)
        {
            if (!string.IsNullOrWhiteSpace(identity.DeviceId) &&
                _userDeviceConnections.TryGetValue(identity.UserId, out var deviceConnections) &&
                deviceConnections.TryGetValue(identity.DeviceId, out var existingConnectionId) &&
                _userConnections.TryGetValue(identity.UserId, out var existingUserConnections))
            {
                existingUserConnections.Remove(existingConnectionId);
                if (existingUserConnections.Count == 0)
                {
                    _userConnections.Remove(identity.UserId);
                }
            }

            if (!_userConnections.TryGetValue(identity.UserId, out var userConnections))
            {
                userConnections = new HashSet<string>(StringComparer.Ordinal);
                _userConnections[identity.UserId] = userConnections;
            }

            userConnections.Add(connectionId);

            if (!string.IsNullOrWhiteSpace(identity.DeviceId))
            {
                if (!_userDeviceConnections.TryGetValue(identity.UserId, out var userDeviceConnections))
                {
                    userDeviceConnections = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    _userDeviceConnections[identity.UserId] = userDeviceConnections;
                }

                userDeviceConnections[identity.DeviceId] = connectionId;
            }

            _connections[connectionId] = new ConnectionEntry(identity.UserId, identity.DeviceId);
        }
    }

    public SignalRConnectionState? RemoveConnection(string connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        lock (_syncRoot)
        {
            if (!_connections.Remove(connectionId, out var entry))
            {
                return null;
            }

            if (_userConnections.TryGetValue(entry.UserId, out var userConnections))
            {
                userConnections.Remove(connectionId);
                if (userConnections.Count == 0)
                {
                    _userConnections.Remove(entry.UserId);
                }
            }

            if (!string.IsNullOrWhiteSpace(entry.DeviceId) &&
                _userDeviceConnections.TryGetValue(entry.UserId, out var deviceConnections) &&
                deviceConnections.TryGetValue(entry.DeviceId, out var mappedConnectionId) &&
                string.Equals(mappedConnectionId, connectionId, StringComparison.Ordinal))
            {
                deviceConnections.Remove(entry.DeviceId);
                if (deviceConnections.Count == 0)
                {
                    _userDeviceConnections.Remove(entry.UserId);
                }
            }

            return new SignalRConnectionState(connectionId, entry.UserId, entry.DeviceId, entry.Groups.ToArray());
        }
    }

    public void AddConnectionToGroup(string connectionId, string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        lock (_syncRoot)
        {
            if (_connections.TryGetValue(connectionId, out var entry))
            {
                entry.Groups.Add(group);
            }
        }
    }

    public void RemoveConnectionFromGroup(string connectionId, string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        lock (_syncRoot)
        {
            if (_connections.TryGetValue(connectionId, out var entry))
            {
                entry.Groups.Remove(group);
            }
        }
    }

    private sealed class ConnectionEntry
    {
        public ConnectionEntry(string userId, string? deviceId)
        {
            UserId = userId;
            DeviceId = deviceId;
            Groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public string UserId { get; }

        public string? DeviceId { get; }

        public HashSet<string> Groups { get; }
    }
}
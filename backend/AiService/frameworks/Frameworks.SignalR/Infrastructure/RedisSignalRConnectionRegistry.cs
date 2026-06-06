using Frameworks.SignalR.Abstractions;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Frameworks.SignalR.Infrastructure;

public sealed class RedisSignalRConnectionRegistry : ISignalRConnectionRegistry
{
    private readonly IDatabase _database;
    private readonly string _keyPrefix;
    private readonly ILogger<RedisSignalRConnectionRegistry> _logger;

    public RedisSignalRConnectionRegistry(IConnectionMultiplexer connectionMultiplexer, ILogger<RedisSignalRConnectionRegistry> logger, string? keyPrefix = null)
    {
        _database = connectionMultiplexer.GetDatabase();
        _keyPrefix = string.IsNullOrWhiteSpace(keyPrefix) ? "signalr:" : $"{keyPrefix}signalr:";
        _logger = logger;
    }

    public string? GetUserDeviceConnection(string userId, string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        try
        {
            var value = _database.HashGet(GetUserDeviceKey(userId), NormalizeLookup(deviceId));
            return value.IsNullOrEmpty ? null : value.ToString();
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in GetUserDeviceConnection. UserId={UserId}", userId);
            return null;
        }
    }

    public IReadOnlyCollection<string> GetUserConnections(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<string>();
        }

        try
        {
            return _database.SetMembers(GetUserConnectionsKey(userId))
                .Select(static x => (string)x!)
                .ToArray();
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in GetUserConnections. UserId={UserId}", userId);
            return Array.Empty<string>();
        }
    }

    public IReadOnlyCollection<string> GetConnectionGroups(string connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        try
        {
            return _database.SetMembers(GetConnectionGroupsKey(connectionId))
                .Select(static x => (string)x!)
                .ToArray();
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in GetConnectionGroups. ConnectionId={ConnectionId}", connectionId);
            return Array.Empty<string>();
        }
    }

    public void AddConnection(SignalRConnectionIdentity identity, string connectionId)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        try
        {
            if (!string.IsNullOrWhiteSpace(identity.DeviceId))
            {
                var existingConnectionId = GetUserDeviceConnection(identity.UserId, identity.DeviceId);
                if (!string.IsNullOrWhiteSpace(existingConnectionId) &&
                    !string.Equals(existingConnectionId, connectionId, StringComparison.Ordinal))
                {
                    RemoveConnection(existingConnectionId);
                }
            }

            _database.SetAdd(GetUserConnectionsKey(identity.UserId), connectionId);

            if (!string.IsNullOrWhiteSpace(identity.DeviceId))
            {
                _database.HashSet(GetUserDeviceKey(identity.UserId), NormalizeLookup(identity.DeviceId), connectionId);
            }

            _database.HashSet(
                GetConnectionKey(connectionId),
                [
                    new HashEntry("userId", identity.UserId),
                    new HashEntry("deviceId", identity.DeviceId ?? string.Empty)
                ]);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in AddConnection. ConnectionId={ConnectionId}, UserId={UserId}", connectionId, identity.UserId);
        }
    }

    public SignalRConnectionState? RemoveConnection(string connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        try
        {
            var connectionKey = GetConnectionKey(connectionId);
            var entries = _database.HashGetAll(connectionKey);
            if (entries.Length == 0)
            {
                return null;
            }

            var values = entries.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase);
            if (!values.TryGetValue("userId", out var userId) || string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            values.TryGetValue("deviceId", out var deviceId);
            var groups = GetConnectionGroups(connectionId);

            _database.KeyDelete(connectionKey);
            _database.KeyDelete(GetConnectionGroupsKey(connectionId));
            _database.SetRemove(GetUserConnectionsKey(userId), connectionId);

            if (_database.SetLength(GetUserConnectionsKey(userId)) == 0)
            {
                _database.KeyDelete(GetUserConnectionsKey(userId));
            }

            if (!string.IsNullOrWhiteSpace(deviceId))
            {
                var userDeviceKey = GetUserDeviceKey(userId);
                var mappedConnectionId = _database.HashGet(userDeviceKey, NormalizeLookup(deviceId));
                if (string.Equals(mappedConnectionId.ToString(), connectionId, StringComparison.Ordinal))
                {
                    _database.HashDelete(userDeviceKey, NormalizeLookup(deviceId));
                    if (_database.HashLength(userDeviceKey) == 0)
                    {
                        _database.KeyDelete(userDeviceKey);
                    }
                }
            }

            return new SignalRConnectionState(connectionId, userId, string.IsNullOrWhiteSpace(deviceId) ? null : deviceId, groups);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in RemoveConnection. ConnectionId={ConnectionId}", connectionId);
            return null;
        }
    }

    public void AddConnectionToGroup(string connectionId, string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        try
        {
            _database.SetAdd(GetConnectionGroupsKey(connectionId), group);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in AddConnectionToGroup. ConnectionId={ConnectionId}, Group={Group}", connectionId, group);
        }
    }

    public void RemoveConnectionFromGroup(string connectionId, string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(group);

        try
        {
            _database.SetRemove(GetConnectionGroupsKey(connectionId), group);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error in RemoveConnectionFromGroup. ConnectionId={ConnectionId}, Group={Group}", connectionId, group);
        }
    }

    private string GetConnectionKey(string connectionId) => $"{_keyPrefix}connection:{connectionId}";

    private string GetConnectionGroupsKey(string connectionId) => $"{_keyPrefix}connection-groups:{connectionId}";

    private string GetUserConnectionsKey(string userId) => $"{_keyPrefix}user-connections:{NormalizeLookup(userId)}";

    private string GetUserDeviceKey(string userId) => $"{_keyPrefix}user-device:{NormalizeLookup(userId)}";

    private static string NormalizeLookup(string value) => value.Trim().ToUpperInvariant();
}
namespace Frameworks.SignalR.Abstractions;

public interface ISignalRConnectionRegistry
{
    string? GetUserDeviceConnection(string userId, string? deviceId);

    IReadOnlyCollection<string> GetUserConnections(string userId);

    IReadOnlyCollection<string> GetConnectionGroups(string connectionId);

    void AddConnection(SignalRConnectionIdentity identity, string connectionId);

    SignalRConnectionState? RemoveConnection(string connectionId);

    void AddConnectionToGroup(string connectionId, string group);

    void RemoveConnectionFromGroup(string connectionId, string group);
}
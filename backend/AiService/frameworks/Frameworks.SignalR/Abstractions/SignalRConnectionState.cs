namespace Frameworks.SignalR.Abstractions;

public sealed class SignalRConnectionState
{
    public SignalRConnectionState(string connectionId, string userId, string? deviceId, IReadOnlyCollection<string> groups)
    {
        ConnectionId = connectionId;
        UserId = userId;
        DeviceId = deviceId;
        Groups = groups;
    }

    public string ConnectionId { get; }

    public string UserId { get; }

    public string? DeviceId { get; }

    public IReadOnlyCollection<string> Groups { get; }
}
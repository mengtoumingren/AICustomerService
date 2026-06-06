namespace Frameworks.SignalR.Abstractions;

public sealed class SignalRConnectionIdentity
{
    public SignalRConnectionIdentity(string userId, string? deviceId)
    {
        UserId = userId;
        DeviceId = deviceId;
    }

    public string UserId { get; }

    public string? DeviceId { get; }
}
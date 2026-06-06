using System.Security.Claims;

namespace Frameworks.SignalR;

public class SignalRConnectionOptions
{
    public string UserIdClaimType { get; set; } = "sub";

    public string[] FallbackUserIdClaimTypes { get; set; } = [ClaimTypes.NameIdentifier];

    public string DeviceIdClaimType { get; set; } = "device_id";

    public bool AllowDeviceIdFromQueryString { get; set; } = true;

    public string DeviceIdQueryStringKey { get; set; } = "device";

    public bool EnforceSingleConnectionPerDevice { get; set; } = true;

    public string ForceDisconnectMethodName { get; set; } = "ForceDisconnect";
}
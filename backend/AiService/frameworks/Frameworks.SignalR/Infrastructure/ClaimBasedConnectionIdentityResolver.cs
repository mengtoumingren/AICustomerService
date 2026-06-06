using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Frameworks.SignalR.Abstractions;
using Frameworks.Authentication;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace Frameworks.SignalR.Infrastructure;

public sealed class ClaimBasedConnectionIdentityResolver : IConnectionIdentityResolver
{
    private readonly IOptions<SignalRConnectionOptions> _options;

    public ClaimBasedConnectionIdentityResolver(IOptions<SignalRConnectionOptions> options)
    {
        _options = options;
    }

    public SignalRConnectionIdentity? Resolve(HubCallerContext context)
    {
        var principal = context.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var options = _options.Value;
        var subjectId = ResolveSubjectId(principal, options);
        if (string.IsNullOrWhiteSpace(subjectId))
        {
            return null;
        }

        var appId = principal.FindFirst(AiClaimTypes.AppId)?.Value
            ?? principal.FindFirst(AiClaimTypes.ApplicationId)?.Value;
        var userSource = principal.FindFirst(AiClaimTypes.UserSource)?.Value;
        var completeUserId = CurrentUser.BuildCompleteUserId(appId, userSource, subjectId);

        var deviceId = principal.FindFirst(options.DeviceIdClaimType)?.Value;
        if (string.IsNullOrWhiteSpace(deviceId) && options.AllowDeviceIdFromQueryString)
        {
            deviceId = context.GetHttpContext()?.Request.Query[options.DeviceIdQueryStringKey].ToString();
        }

        return new SignalRConnectionIdentity(
            completeUserId,
            string.IsNullOrWhiteSpace(deviceId) ? null : deviceId);
    }

    private static string ResolveSubjectId(ClaimsPrincipal principal, SignalRConnectionOptions options)
    {
        var claimTypes = new[] { options.UserIdClaimType, JwtRegisteredClaimNames.Sub, ClaimTypes.NameIdentifier }
            .Concat(options.FallbackUserIdClaimTypes ?? [])
            .Where(static claimType => !string.IsNullOrWhiteSpace(claimType))
            .Distinct(StringComparer.Ordinal);

        foreach (var claimType in claimTypes)
        {
            var value = principal.FindFirst(claimType)?.Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }
}
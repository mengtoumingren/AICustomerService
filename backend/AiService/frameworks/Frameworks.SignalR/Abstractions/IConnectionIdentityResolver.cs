using Microsoft.AspNetCore.SignalR;

namespace Frameworks.SignalR.Abstractions;

public interface IConnectionIdentityResolver
{
    SignalRConnectionIdentity? Resolve(HubCallerContext context);
}
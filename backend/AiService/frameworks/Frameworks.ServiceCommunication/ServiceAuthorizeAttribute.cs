using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Frameworks.ServiceCommunication;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ServiceAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (IsDevelopmentLocalRequest(context))
        {
            return;
        }

        var options = context.HttpContext.RequestServices.GetService<IOptions<ServiceAuthOptions>>()?.Value;
        if (options == null || string.IsNullOrEmpty(options.SecretKey))
        {
            context.Result = new StatusCodeResult(500); // Misconfigured
            return;
        }

        var request = context.HttpContext.Request;
        
        if (!request.Headers.TryGetValue("X-S2S-Timestamp", out var timestampValues) ||
            !request.Headers.TryGetValue("X-S2S-Nonce", out var nonceValues) ||
            !request.Headers.TryGetValue("X-S2S-Signature", out var signatureValues))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var timestampStr = timestampValues.ToString();
        if (!long.TryParse(timestampStr, out var timestamp))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // Prevent replay attacks (e.g. within 5 minutes)
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (Math.Abs(now - timestamp) > 300)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var nonce = nonceValues.ToString();
        var signature = signatureValues.ToString();
        var path = request.Path.Value ?? string.Empty;
        var queryString = request.QueryString.Value ?? string.Empty;
        var fullPath = $"{path}{queryString}";
        var expectedSignature = SignatureHelper.GenerateSignature(options.SecretKey, timestampStr, nonce, fullPath);

        if (signature != expectedSignature)
        {
            context.Result = new UnauthorizedResult();
            return;
        }
    }

    private static bool IsDevelopmentLocalRequest(AuthorizationFilterContext context)
    {
        var environment = context.HttpContext.RequestServices.GetService<IHostEnvironment>();
        if (environment?.IsDevelopment() != true)
        {
            return false;
        }

        var host = context.HttpContext.Request.Host.Host;
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
               host == "127.0.0.1" ||
             host == "::1" ||
               host == "0.0.0.0";
    }
}

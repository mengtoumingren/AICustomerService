using System.Security.Cryptography;
using System.Text;
using Applications.InternalClient;
using Applications.InternalClient.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Portal.Host.Models;

namespace Portal.Host.Controllers.Api;

[ApiController]
[Route("api/launch")]
public class LaunchController : ControllerBase
{
    private static readonly TimeSpan TicketTtl = TimeSpan.FromMinutes(30);
    private readonly IMemoryCache _memoryCache;
    private readonly IApplicationsInternalClient _applicationsClient;

    public LaunchController(IMemoryCache memoryCache, IApplicationsInternalClient applicationsClient)
    {
        _memoryCache = memoryCache;
        _applicationsClient = applicationsClient;
    }

    [HttpPost]
    public async Task<IActionResult> Launch([FromBody] LaunchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AppId) ||
            string.IsNullOrWhiteSpace(request.Account) ||
            string.IsNullOrWhiteSpace(request.UserName))
        {
            return BadRequest(new { error = "缺少必要参数（AppId、Account、UserName）" });
        }

        var appConfig = await _applicationsClient.GetConfigAsync(request.AppId);
        if (appConfig == null)
        {
            return BadRequest(new { error = "未找到应用的配置信息。" });
        }

        // Set CORS header if Origin matches allowed framing domains
        SetCorsOriginIfAllowed(appConfig);

        var credentialCode = (request.CredentialCode ?? appConfig.ClientCode ?? string.Empty).Trim();
        var clientSecret = (request.ClientSecret ?? appConfig.ClientSecret ?? string.Empty).Trim();
        var clientPageBaseUrl = (request.ClientPageBaseUrl ?? appConfig.ClientPageBaseUrl ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(credentialCode) ||
            string.IsNullOrWhiteSpace(clientSecret) ||
            string.IsNullOrWhiteSpace(clientPageBaseUrl))
        {
            return BadRequest(new { error = "缺少必要参数（CredentialCode、ClientSecret、ClientPageBaseUrl），且未在服务端配置中找到对应应用的配置。请检查应用客户登录配置或补齐请求参数。" });
        }

        var cacheEntry = new CustomerPortalAuthTicket
        {
            AppId = request.AppId.Trim(),
            CredentialCode = credentialCode,
            ClientSecret = clientSecret,
            CustomerId = request.Account.Trim(),
            CustomerName = request.UserName.Trim()
        };

        var cacheKey = $"portal:client-auth:{cacheEntry.AppId}:{cacheEntry.CredentialCode}";
        _memoryCache.Set(cacheKey, cacheEntry, TicketTtl);

        var signaturePayload = $"{cacheEntry.AppId}:{cacheEntry.CredentialCode}";
        var signature = GenerateSignature(cacheEntry.ClientSecret, signaturePayload);

        var normalizedClientPageBaseUrl = clientPageBaseUrl.TrimEnd('/');
        var redirectUrl = $"{normalizedClientPageBaseUrl}/{Uri.EscapeDataString(cacheEntry.AppId)}/login?credentialCode={Uri.EscapeDataString(cacheEntry.CredentialCode)}&signature={Uri.EscapeDataString(signature)}";

        return Ok(new { redirectUrl });
    }

    [HttpOptions]
    public IActionResult Preflight()
    {
        var origin = Request.Headers["Origin"].FirstOrDefault();
        if (!string.IsNullOrEmpty(origin))
        {
            Response.Headers["Access-Control-Allow-Origin"] = origin;
            Response.Headers["Access-Control-Allow-Methods"] = "POST, OPTIONS";
            Response.Headers["Access-Control-Allow-Headers"] = "Content-Type";
            Response.Headers["Access-Control-Max-Age"] = "86400";
        }
        return Ok();
    }

    private void SetCorsOriginIfAllowed(ApplicationConfigDto appConfig)
    {
        var origin = Request.Headers["Origin"].FirstOrDefault();
        if (string.IsNullOrEmpty(origin) || appConfig.AllowedFramingDomains.Count == 0)
            return;

        var isAllowed = appConfig.AllowedFramingDomains.Any(allowed => OriginMatchesDomain(origin, allowed));
        if (!isAllowed)
            return;

        Response.Headers["Access-Control-Allow-Origin"] = origin;
        Response.Headers["Access-Control-Allow-Methods"] = "POST, OPTIONS";
        Response.Headers["Access-Control-Allow-Headers"] = "Content-Type";
    }

    private static bool OriginMatchesDomain(string origin, string allowedDomain)
    {
        // Exact match
        if (string.Equals(origin, allowedDomain, StringComparison.OrdinalIgnoreCase))
            return true;

        // Wildcard subdomain: https://*.example.com
        if (allowedDomain.Contains("*."))
        {
            var parts = allowedDomain.Split("*.");
            if (parts.Length == 2)
            {
                var suffix = parts[1].TrimEnd('/');
                return origin.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    && origin.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase);
            }
        }

        return false;
    }

    private static string GenerateSignature(string secret, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}

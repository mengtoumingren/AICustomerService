using System.Security.Cryptography;
using System.Text;
using Applications.InternalClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Portal.Host.Models;

namespace Portal.Host.Controllers;

public class HomeController : Controller
{
    private static readonly TimeSpan TicketTtl = TimeSpan.FromMinutes(30);
    private readonly ILogger<HomeController> _logger;
    private readonly IMemoryCache _memoryCache;
    private readonly IApplicationsInternalClient _applicationsClient;

    public HomeController(IMemoryCache memoryCache, ILogger<HomeController> logger, IApplicationsInternalClient applicationsClient)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _applicationsClient = applicationsClient;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(CreateDefaultModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Launch(CustomerPortalLaunchModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var appConfig = await _applicationsClient.GetConfigAsync(model.AppId);
        if (appConfig == null)
        {
            ModelState.AddModelError(nameof(model.AppId), "未找到应用的配置信息。");
            return View("Index", model);
        }

        // Resolve config: form fields override server-side config
        var credentialCode = (model.CredentialCode ?? appConfig.ClientCode ?? string.Empty).Trim();
        var clientSecret = (model.ClientSecret ?? appConfig.ClientSecret ?? string.Empty).Trim();
        var clientPageBaseUrl = (model.ClientPageBaseUrl ?? appConfig.ClientPageBaseUrl ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(credentialCode))
        {
            ModelState.AddModelError(nameof(model.CredentialCode), "凭证编号不能为空，且未在服务端配置中找到对应应用的配置。");
            return View("Index", model);
        }

        if (string.IsNullOrWhiteSpace(clientSecret))
        {
            ModelState.AddModelError(nameof(model.ClientSecret), "客户端密钥不能为空，且未在服务端配置中找到对应应用的配置。");
            return View("Index", model);
        }

        if (string.IsNullOrWhiteSpace(clientPageBaseUrl))
        {
            ModelState.AddModelError(nameof(model.ClientPageBaseUrl), "客户页面地址不能为空，且未在服务端配置中找到对应应用的配置。");
            return View("Index", model);
        }

        var cacheEntry = new CustomerPortalAuthTicket
        {
            AppId = model.AppId.Trim(),
            CredentialCode = credentialCode,
            ClientSecret = clientSecret,
            CustomerId = model.Account.Trim(),
            CustomerName = model.UserName.Trim()
        };

        _memoryCache.Set(GetTicketCacheKey(cacheEntry.AppId, cacheEntry.CredentialCode), cacheEntry, TicketTtl);

        var signaturePayload = $"{cacheEntry.AppId}:{cacheEntry.CredentialCode}";
        var signature = GenerateSignature(cacheEntry.ClientSecret, signaturePayload);
        var redirectUrl = $"{clientPageBaseUrl}/{Uri.EscapeDataString(cacheEntry.AppId)}/login?credentialCode={Uri.EscapeDataString(cacheEntry.CredentialCode)}&signature={Uri.EscapeDataString(signature)}";

        _logger.LogInformation(
            "Portal launch redirect created. payload={SignaturePayload}, signature={Signature}, redirectUrl={RedirectUrl}",
            signaturePayload,
            signature,
            redirectUrl);

        return Redirect(redirectUrl);
    }

    private CustomerPortalLaunchModel CreateDefaultModel()
    {
        return new CustomerPortalLaunchModel
        {
            Account = "demo-user-001",
            UserName = "演示客户",
            AppId = "app_a1042c6d0deb476abe891a914d1f38e2"
        };
    }

    private static string GetTicketCacheKey(string appId, string credentialCode)
    {
        return $"portal:client-auth:{appId}:{credentialCode}";
    }

    private static string GenerateSignature(string secret, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}

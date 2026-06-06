using Frontend.Host.Services;

namespace Frontend.Host.Middleware;

public class CspHeaderMiddleware
{
    private readonly RequestDelegate _next;
    private readonly WhitelistCache _whitelistCache;
    private readonly ILogger<CspHeaderMiddleware> _logger;

    private static readonly HashSet<string> HtmlContentTypes =
        ["text/html", "application/xhtml+xml"];

    public CspHeaderMiddleware(
        RequestDelegate next,
        WhitelistCache whitelistCache,
        ILogger<CspHeaderMiddleware> logger)
    {
        _next = next;
        _whitelistCache = whitelistCache;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only inject CSP on HTML responses (browser navigations to SPA routes)
        var accept = context.Request.Headers.Accept.ToString();
        var path = context.Request.Path.Value ?? "";
        var isHtmlRequest = HtmlContentTypes.Any(t => accept.Contains(t, StringComparison.OrdinalIgnoreCase));
        var isSpaRoute = string.IsNullOrEmpty(Path.GetExtension(path)) || path.EndsWith(".html", StringComparison.OrdinalIgnoreCase);

        if (isHtmlRequest || isSpaRoute)
        {
            var domains = _whitelistCache.GetDomains();
            var csp = $"frame-ancestors {string.Join(" ", domains)}";
            context.Response.Headers["Content-Security-Policy"] = csp;
        }

        await _next(context);
    }
}

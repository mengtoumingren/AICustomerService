using Applications.Host.Events;
using Applications.InternalClient;
using Frontend.Host.Middleware;
using Frontend.Host.Services;
using Frameworks.EventBusCAP;

var builder = WebApplication.CreateBuilder(args);

// Memory cache for whitelist
builder.Services.AddMemoryCache();

// Whitelist cache and periodic refresh
builder.Services.AddSingleton<WhitelistCache>();
builder.Services.AddHostedService<WhitelistRefreshService>();

// Applications InternalClient (S2S authenticated HTTP client)
builder.Services.AddApplicationsInternalClient(builder.Configuration);

// CAP event bus for receiving FramingDomainsChangedBroadcastEvent
if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
{
    builder.AddCapEventBus("DefaultConnection")
        .AddDynamicBroadcastSubscription<FramingDomainsChangedBroadcastEvent, WhitelistRefreshEventHandler>();
}

var app = builder.Build();

// CSP header middleware (must run before static files)
app.UseMiddleware<CspHeaderMiddleware>();

// Serve SPA static files
var spaPath = builder.Configuration.GetValue<string>("Spa:StaticFilesPath");
if (!string.IsNullOrEmpty(spaPath) && Directory.Exists(spaPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(spaPath)
    });

    // SPA fallback — all unknown routes serve index.html
    var indexFile = Path.Combine(spaPath, "index.html");
    if (File.Exists(indexFile))
    {
        app.MapFallbackToFile("/index.html", new StaticFileOptions
        {
            FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(spaPath)
        });
    }
}

app.Run();

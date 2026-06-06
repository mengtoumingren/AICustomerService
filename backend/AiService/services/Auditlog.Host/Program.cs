using Auditlog.Host.Application;
using Auditlog.Host.EventHandlers;
using Auditlog.Host.Infrastructure.Data;
using Frameworks.Api;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.Authentication;
using Frameworks.Consul;
using Frameworks.EventBus.Extensions;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Microsoft.EntityFrameworkCore;

namespace Auditlog.Host;

public class Program
{
    public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
    {
        builder.Services.AddUnifiedApiControllers("auditlog-service");

        var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
        // DbContext
        builder.Services.AddDbContext<AuditlogDbContext>(options =>
            options.UseNpgsql(connStr));

        // Application Services
        builder.Services.AddScoped<IAuditlogService, AuditlogService>();

        // EventBus - subscribe to audit events from other services
        if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
        {
            builder.AddCapEventBus("DefaultConnection")
                .AddDynamicP2pSubscription<AuditLogCreatedIntegrationEvent, AuditLogCreatedIntegrationEventHandler>();
        }
    }

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddConsulConfig(builder.Configuration);
        builder.Services.AddAuthenticationConfig(builder.Configuration);
        builder.Services.AddServiceAuth(options => builder.Configuration.GetSection("ServiceAuth").Bind(options));
        builder.Services.AddOpenTelemetryTracing(builder.Configuration);
        builder.Services.AddRedisInfrastructure(builder.Configuration);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddAddSwaggerGenWithSecurity("Auditlog.Host API", "v1");

        ConfigureServices(builder);

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        app.UseConsul(app.Configuration);

        app.Run();
    }
}

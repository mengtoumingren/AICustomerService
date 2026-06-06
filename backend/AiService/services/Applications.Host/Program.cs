using Applications.Host.Application;
using Applications.Host.EventHandlers;
using Applications.Host.Events;
using Applications.Host.Infrastructure.Data;
using Applications.Host.Infrastructure.Security;
using Frameworks.Authentication;
using Frameworks.Api;
using Frameworks.Consul;
using Frameworks.EventBus.Extensions;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Microsoft.EntityFrameworkCore;
using Identity.InternalClient;
using Teams.InternalClient;
using Agents.InternalClient;

namespace Applications.Host
{
    public class Program
    {
        public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
        {
            builder.Services.AddUnifiedApiControllers("applications-service");

            var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
            // DbContext
            builder.Services.AddDbContext<ApplicationsDbContext>(options =>
                options.UseNpgsql(connStr));

            // Application Services
            builder.Services.AddScoped<IApplicationService, ApplicationService>();
            builder.Services.AddScoped<IApplicationsTokenService, ApplicationsTokenService>();
            builder.Services.AddScoped<IApplicationStatisticsService, ApplicationStatisticsService>();
            builder.Services.AddScoped<IPiiDetectionConfigurationService, PiiDetectionConfigurationService>();
            builder.Services.AddScoped<IPiiDetectionService, PiiDetectionService>();

            // Setup HttpClient for InternalClient
            builder.Services.AddHttpClient("ClientLoginAuth");
            builder.Services.AddIdentityInternalClient(builder.Configuration);
            builder.Services.AddTeamsInternalClient(builder.Configuration);
            builder.Services.AddAgentsInternalClient(builder.Configuration);

            if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
            {
                builder.AddCapEventBus("DefaultConnection")
                    .AddDynamicP2pSubscription<TeamMemberRemovedIntegrationEvent, TeamMemberRemovedIntegrationEventHandler>();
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
            builder.Services.AddAddSwaggerGenWithSecurity("Applications.Host API", "v1");

            ConfigureServices(builder);

            var app = builder.Build();

            // Configure the HTTP request pipeline.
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
}

using Frameworks.Authentication;
using Frameworks.Api;
using Frameworks.Consul;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Identity.InternalClient;
using Teams.Host.Application;
using Teams.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Teams.Host
{
    public class Program
    {
        public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
        {
            builder.Services.AddUnifiedApiControllers("teams-service");

            var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
            // DbContext
            builder.Services.AddDbContext<TeamsDbContext>(options =>
                options.UseNpgsql(connStr));

            // Application Services
            builder.Services.AddScoped<ITeamService, TeamService>();
            builder.Services.AddScoped<ITeamStatisticsService, TeamStatisticsService>();

            // Setup HttpClient for Identity.InternalClient
            builder.Services.AddIdentityInternalClient(builder.Configuration);

            if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
            {
                builder.AddCapEventBus("DefaultConnection");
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
            builder.Services.AddAddSwaggerGenWithSecurity("Teams.Host API", "v1");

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

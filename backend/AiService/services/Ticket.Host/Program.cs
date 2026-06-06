using Frameworks.Api;
using Frameworks.Authentication;
using Frameworks.Consul;
using Frameworks.EventBus.Extensions;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Microsoft.EntityFrameworkCore;
using Ticket.Host.Application;
using Ticket.Host.Application.Dispatch;
using Ticket.Host.EventHandlers;
using Ticket.Host.Events;
using Ticket.Host.Infrastructure.BackgroundJobs;
using Ticket.Host.Infrastructure.Data;
using Applications.InternalClient;
using Agents.InternalClient;
using Conversation.InternalClient;

namespace Ticket.Host;

public class Program
{
    public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
    {
        builder.Services.AddUnifiedApiControllers("ticket-service");

        var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<TicketDbContext>(options =>
            options.UseNpgsql(connStr));

        // Application Services
        builder.Services.AddScoped<ITicketService, TicketService>();
        builder.Services.AddScoped<ITicketDispatchStrategy, TagMatchDispatchStrategy>();

        // HttpClient for InternalClient
        builder.Services.AddApplicationsInternalClient(builder.Configuration);
        builder.Services.AddConversationInternalClient(builder.Configuration);
        builder.Services.AddAgentsInternalClient(builder.Configuration);

        // Background Services
        builder.Services.AddHostedService<AutoDispatchBackgroundService>();

        // Event Bus
        if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
        {
            builder.AddCapEventBus("DefaultConnection")
                .AddDynamicP2pSubscription<TicketCreatedIntegrationEvent, TicketAutoDispatchHandler>()
                .AddDynamicP2pSubscription<TicketAutoDispatchFailedIntegrationEvent, TicketAutoDispatchFailedHandler>()
                .AddDynamicP2pSubscription<TicketProcessedIntegrationEvent, TicketProcessedEventHandler>();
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
        builder.Services.AddAddSwaggerGenWithSecurity("Ticket.Host API", "v1");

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

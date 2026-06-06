using Conversation.Host.Application;
using Conversation.Host.Application.Dispatch;
using Conversation.Host.Application.Events;
using Conversation.Host.EventHandlers;
using Conversation.Host.Events;
using Conversation.Host.Infrastructure.Data;
using Conversation.Host.Infrastructure.BackgroundJobs;
using Conversation.Host.Infrastructure.Hubs;
using Conversation.Host.Infrastructure.SignalR;
using Frameworks.Authentication;
using Frameworks.Api;
using Frameworks.Consul;
using Frameworks.EventBus.Extensions;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.SignalR;
using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Applications.InternalClient;
using Agents.InternalClient;
using Identity.InternalClient;

namespace Conversation.Host;

public class Program
{
     public static string  conversationHubPath ="/hubs/conversations";
    public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
    {
        conversationHubPath = builder.Configuration["SignalR:HubPath"] ?? "/hubs/conversations";

        builder.Services.AddUnifiedApiControllers("conversation-service");

        var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<ConversationDbContext>(options =>
            options.UseNpgsql(connStr));

        builder.Services.Configure<SignalRConnectionOptions>(builder.Configuration.GetSection("SignalR:Connections"));
        builder.Services.Configure<HubOptions<ConversationHub>>(options =>
        {
            // ClientTimeoutInterval controls how long the server waits without
            // receiving any message from the client before timing out the
            // connection. Only applies to WebSocket; LongPolling relies on
            // explicit DELETE or stale-connection cleanup in ManagedSignalRHub.
            options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
        });

        builder.Services.AddScoped<IConversationService, ConversationService>();
        builder.Services.AddScoped<IDispatchStrategy, TagMatchDispatchStrategy>();
        builder.Services.AddScoped<IConversationStatisticsService, ConversationStatisticsService>();
        builder.Services.AddScoped<IConversationPluginService, ConversationPluginService>();
        builder.Services.AddScoped<IPiiDetectionService, PiiDetectionService>();
        builder.Services.AddSingleton<IConversationNotificationManager, ConversationNotificationManager>();

        // Background Services
        builder.Services.AddHostedService<ConversationAutoDispatchBackgroundService>();
        builder.Services.AddHostedService<ConversationInactivityMonitorBackgroundService>();

        var gatewayUrl = builder.Configuration["RemoteServices:GatewayUrl"];
        builder.Services.AddApplicationsInternalClient(builder.Configuration);
        builder.Services.AddAgentsInternalClient(builder.Configuration);
        builder.Services.AddIdentityInternalClient(builder.Configuration);

        if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
        {
            builder.AddCapEventBus("DefaultConnection")
                .AddDynamicP2pSubscription<CustomerMessageIntegrationEvent, CustomerMessageIntegrationEventHandler>()
                .AddDynamicBroadcastSubscription<CustomerConnectedIntegrationEvent, CustomerConnectedIntegrationEventHandler>()
                .AddDynamicBroadcastSubscription<CustomerDisconnectedIntegrationEvent, CustomerDisconnectedIntegrationEventHandler>()
                .AddDynamicBroadcastSubscription<HumanServiceQueueEntryCreatedEvent, HumanServiceQueueEntryCreatedEventHandler>();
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
        builder.Services.AddSignalRInfrastructure();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddAddSwaggerGenWithSecurity("Conversation.Host API", "v1");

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
        app.MapHub<ConversationHub>(Program.conversationHubPath).RequireAuthorization();

        app.UseConsul(app.Configuration);

        app.Run();
    }
}

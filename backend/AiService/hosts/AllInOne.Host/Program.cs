using Agents.InternalClient;
using Agents.Host.Application.Tools;
using Applications.InternalClient;
using Conversation.InternalClient;
using Identity.InternalClient;
using KnowledgeBase.InternalClient;
using Ticket.InternalClient;
using Frameworks.Api;
using Frameworks.Authentication;
using Frameworks.Consul;
using Frameworks.EventBus.Extensions;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Frameworks.SignalR;
using Frameworks.VectorIndexing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Conversation.Host.Infrastructure.Hubs;
using Conversation.Host.Infrastructure.SignalR;

// Event types & handlers
using Agents.Host.Events;
using Agents.Host.EventHandlers;
using Ticket.Host.Events;
using Ticket.Host.EventHandlers;
using Applications.Host.Events;
using Applications.Host.EventHandlers;
using KnowledgeBase.Host.Events;
using KnowledgeBase.Host.EventHandlers;
using Auditlog.Host.EventHandlers;
using Frameworks.AuditLog.Abstractions.Events;
using Conversation.Host.Events;
using Conversation.Host.EventHandlers;
using Conversation.Host.Application.Events;

// Aliases to disambiguate event types duplicated across hosts
using ConversationEvents_MessageIndex = Conversation.Host.Events.ConversationMessageIndexIntegrationEvent;
using KnowledgeBaseEvents_MessageIndex = KnowledgeBase.Host.Events.ConversationMessageIndexIntegrationEvent;

namespace AllInOne.Host;

public class Program
{
    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;

        // ── Shared framework services (registered once) ──
        builder.Services.AddConsulConfig(config);
        builder.Services.AddAuthenticationConfig(config);
        builder.Services.AddServiceAuth(options => config.GetSection("ServiceAuth").Bind(options));
        builder.Services.AddOpenTelemetryTracing(config);
        builder.Services.AddRedisInfrastructure(config);
        builder.Services.AddVectorIndexing(config);

        // ── SignalR (from Conversation.Host) ──
        builder.Services.AddSignalRInfrastructure();
        builder.Services.Configure<SignalRConnectionOptions>(config.GetSection("SignalR:Connections"));
        builder.Services.Configure<HubOptions<ConversationHub>>(options =>
        {
            options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
        });

        // ── CAP EventBus (registered once, subscriptions from all hosts) ──
        if (!string.IsNullOrWhiteSpace(config["EventBus:SubscriptionClientName"]))
        {
            var eventBus = builder.AddCapEventBus("DefaultConnection");

            // Agents.Host subscriptions
            eventBus
                .AddDynamicBroadcastSubscription<CustomToolAddedIntegrationEvent, CustomToolAddedEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolUpdatedIntegrationEvent, CustomToolUpdatedEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolDeletedIntegrationEvent, CustomToolDeletedEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolEnabledIntegrationEvent, CustomToolEnabledEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolDisabledIntegrationEvent, CustomToolDisabledEventHandler>();

            // Ticket.Host subscriptions
            eventBus
                .AddDynamicP2pSubscription<TicketCreatedIntegrationEvent, TicketAutoDispatchHandler>()
                .AddDynamicP2pSubscription<TicketAutoDispatchFailedIntegrationEvent, TicketAutoDispatchFailedHandler>()
                .AddDynamicP2pSubscription<TicketProcessedIntegrationEvent, TicketProcessedEventHandler>();

            // Applications.Host subscriptions
            eventBus
                .AddDynamicP2pSubscription<TeamMemberRemovedIntegrationEvent, TeamMemberRemovedIntegrationEventHandler>();

            // KnowledgeBase.Host subscriptions
            eventBus
                .AddDynamicP2pSubscription<KnowledgeBaseEvents_MessageIndex, KnowledgeBase.Host.EventHandlers.ConversationMessageIndexIntegrationEventHandler>()
                .AddDynamicP2pSubscription<KnowledgeIndexRefreshIntegrationEvent, KnowledgeIndexRefreshIntegrationEventHandler>();

            // Auditlog.Host subscriptions
            eventBus
                .AddDynamicP2pSubscription<AuditLogCreatedIntegrationEvent, AuditLogCreatedIntegrationEventHandler>();

            // Conversation.Host subscriptions
            eventBus
                .AddDynamicP2pSubscription<CustomerMessageIntegrationEvent, CustomerMessageIntegrationEventHandler>()
                .AddDynamicBroadcastSubscription<CustomerConnectedIntegrationEvent, CustomerConnectedIntegrationEventHandler>()
                .AddDynamicBroadcastSubscription<CustomerDisconnectedIntegrationEvent, CustomerDisconnectedIntegrationEventHandler>()
                .AddDynamicBroadcastSubscription<HumanServiceQueueEntryCreatedEvent, HumanServiceQueueEntryCreatedEventHandler>();
        }

        // ── Suppress EventBus in individual Host ConfigureServices ──
        var savedEventBusConfig = config["EventBus:SubscriptionClientName"];
        config["EventBus:SubscriptionClientName"] = null;

        // ── Agents.Host ──
        Agents.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("AgentsDb"));

        // ── Ticket.Host ──
        Ticket.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("TicketDb"));

        // ── Identity.Host ──
        Identity.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("IdentityDb"));

        // ── Teams.Host ──
        Teams.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("TeamsDb"));

        // ── Applications.Host ──
        Applications.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("ApplicationsDb"));

        // ── Auditlog.Host ──
        Auditlog.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("AuditlogDb"));

        // ── Conversation.Host ──
        Conversation.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("ConversationDb"));

        // ── KnowledgeBase.Host ──
        KnowledgeBase.Host.Program.ConfigureServices(builder, connectionString: config.GetConnectionString("KnowledgeBaseDb"));

        // ── Replace piled-up route conventions with combined convention ──
        builder.Services.PostConfigure<MvcOptions>(options =>
        {
            // Remove all ServiceNameRouteConvention instances added by individual Hosts
            var toRemove = options.Conventions
                .OfType<ServiceNameRouteConvention>()
                .ToList();
            foreach (var c in toRemove)
                options.Conventions.Remove(c);

            // Add combined convention that routes by controller namespace
            options.Conventions.Add(new CombinedServiceNameRouteConvention());
        });

        // ── Swagger ──
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddAddSwaggerGenWithSecurity("AllInOne.Host API", "v1");
    }

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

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
        app.MapHub<ConversationHub>($"/conversation-service{Conversation.Host.Program.conversationHubPath}").RequireAuthorization();

        // Pre-load custom tools (from Agents.Host startup logic)
        var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
        lifetime.ApplicationStarted.Register(() =>
        {
            _ = Task.Run(async () =>
            {
                using var scope = app.Services.CreateScope();
                var toolHost = scope.ServiceProvider.GetRequiredService<IToolHostService>();
                await toolHost.InitializeAsync(CancellationToken.None);
            });
        });

        app.UseConsul(app.Configuration);

        app.Run();
    }
}

using Agents.Host.Application;
using Agents.Host.Application.Skills;
using Agents.Host.Application.Options;
using Agents.Host.Application.Tools;
using Agents.Host.Application.Tools.BuiltIn;
using Agents.Host.Events;
using Agents.Host.EventHandlers;
using Agents.Host.Infrastructure.Data;
using Applications.InternalClient;
using Identity.InternalClient;
using Conversation.InternalClient;
using KnowledgeBase.InternalClient;
using Ticket.InternalClient;
using Agents.InternalClient;
using Frameworks.AgentToolAbstractions;
using Frameworks.Authentication;
using Frameworks.Api;
using Frameworks.Consul;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace Agents.Host;

public class Program
{
    public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
    {
        builder.Services.AddUnifiedApiControllers("agents-service");

        var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<AgentsDbContext>(options =>
            options.UseNpgsql(connStr));

        builder.Services.Configure<AgentCompletionOptions>(builder.Configuration.GetSection(AgentCompletionOptions.SectionName));

        var agentCompletionOptions = builder.Configuration
            .GetSection(AgentCompletionOptions.SectionName)
            .Get<AgentCompletionOptions>() ?? new AgentCompletionOptions();

        if (!string.IsNullOrWhiteSpace(agentCompletionOptions.Model) && !string.IsNullOrWhiteSpace(agentCompletionOptions.BaseUrl))
        {
            if (agentCompletionOptions.Provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
            {
#pragma warning disable SKEXP0070
                builder.Services.AddOllamaChatCompletion(
                    modelId: agentCompletionOptions.Model,
                    endpoint: new Uri(agentCompletionOptions.BaseUrl),
                    serviceId: agentCompletionOptions.ServiceId);
#pragma warning restore SKEXP0070
            }
            else
            {
                builder.Services.AddOpenAIChatCompletion(
                    modelId: agentCompletionOptions.Model,
                    endpoint: new Uri(agentCompletionOptions.BaseUrl),
                    apiKey: agentCompletionOptions.ApiKey ?? string.Empty,
                    orgId: agentCompletionOptions.OrganizationId,
                    serviceId: agentCompletionOptions.ServiceId);
            }
        }

        builder.Services.AddScoped<IAgentService, AgentService>();
        builder.Services.AddScoped<IAgentStatisticsService, AgentStatisticsService>();
        builder.Services.AddScoped<IAgentInvocationService, AgentInvocationService>();
        builder.Services.AddScoped<AgentToolContextAccessor>();
        builder.Services.AddScoped<IAgentTool, KnowledgeBaseSearchTool>();
        builder.Services.AddScoped<IAgentTool, HttpRequestTool>();
        builder.Services.AddScoped<IAgentTool, ConversationMessageSearchTool>();
        builder.Services.AddScoped<IAgentTool, EmailSenderTool>();
        builder.Services.AddScoped<IAgentTool, TransferToHumanServiceTool>();
        builder.Services.AddScoped<IAgentTool, CreateTicketTool>();
        builder.Services.AddScoped<IAgentTool, GetTicketDetailTool>();
        builder.Services.AddScoped<AgentToolRegistry>();

        builder.Services.AddScoped<ICustomToolService, CustomToolService>();
        builder.Services.AddScoped<IModelProviderService, ModelProviderService>();
        builder.Services.AddScoped<IAgentCallRecordService, AgentCallRecordService>();
        builder.Services.AddSingleton<IToolHostService, ToolHostService>();
        builder.Services.Configure<ToolPackageOptions>(builder.Configuration.GetSection(ToolPackageOptions.SectionName));

        builder.Services.AddSingleton<BuiltInSkill, KnowledgeBaseSearchSkill>();
        builder.Services.AddSingleton<BuiltInSkill, ConversationMessageSearchSkill>();
        builder.Services.AddSingleton<BuiltInSkillResolver>();

        builder.Services.AddApplicationsInternalClient(builder.Configuration);
        builder.Services.AddKnowledgeBaseInternalClient(builder.Configuration);
        builder.Services.AddAgentsInternalClient(builder.Configuration);
        builder.Services.AddIdentityInternalClient(builder.Configuration);
        builder.Services.AddConversationInternalClient(builder.Configuration);
        builder.Services.AddTicketInternalClient(builder.Configuration);
        builder.Services.AddHttpClient("AgentToolHttpClient", client =>
        {
            var timeoutSeconds = builder.Configuration.GetValue<int?>("AgentTools:HttpRequest:TimeoutSeconds") ?? 30;
            client.Timeout = TimeSpan.FromSeconds(Math.Max(timeoutSeconds, 1));
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            UseDefaultCredentials = true
        });
        if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
        {
            builder.AddCapEventBus("DefaultConnection")
                .AddDynamicBroadcastSubscription<CustomToolAddedIntegrationEvent, CustomToolAddedEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolUpdatedIntegrationEvent, CustomToolUpdatedEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolDeletedIntegrationEvent, CustomToolDeletedEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolEnabledIntegrationEvent, CustomToolEnabledEventHandler>()
                .AddDynamicBroadcastSubscription<CustomToolDisabledIntegrationEvent, CustomToolDisabledEventHandler>();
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
        builder.Services.AddAddSwaggerGenWithSecurity("Agents.Host API", "v1");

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

        // Pre-load all enabled custom tools on startup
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

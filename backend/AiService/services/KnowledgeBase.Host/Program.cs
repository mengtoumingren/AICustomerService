using Frameworks.Authentication;
using Frameworks.Api;
using Frameworks.Consul;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;
using Frameworks.VectorIndexing;
using Applications.InternalClient;
using Identity.InternalClient;
using KnowledgeBase.Host.Application;
using KnowledgeBase.Host.EventHandlers;
using KnowledgeBase.Host.Events;
using KnowledgeBase.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeBase.Host
{
    public class Program
    {
        public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
        {
            builder.Services.AddUnifiedApiControllers("knowledgebase-service");

            var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<KnowledgeBaseDbContext>(options =>
                options.UseNpgsql(connStr));
            builder.Services.Configure<KnowledgeIndexingOptions>(builder.Configuration.GetSection(KnowledgeIndexingOptions.SectionName));
            builder.Services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
            builder.Services.AddScoped<IKnowledgeBaseStatisticsService, KnowledgeBaseStatisticsService>();
            builder.Services.AddScoped<IKnowledgeVectorIndexService, KnowledgeVectorIndexService>();
            builder.Services.AddScoped<IVectorIndexService, VectorIndexService>();
            builder.Services.AddScoped<ISegmentBuilderResolver, SegmentBuilderResolver>();
            builder.Services.AddScoped<KnowledgeEntrySegmentBuilder, KnowledgeBase.Host.Application.SegmentBuilders.DefaultTextSplitSegmentBuilder>();

            builder.Services.AddApplicationsInternalClient(builder.Configuration);
            builder.Services.AddIdentityInternalClient(builder.Configuration);

            if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
            {
                builder.AddCapEventBus("DefaultConnection")
                    .AddDynamicP2pSubscription<KnowledgeIndexRefreshIntegrationEvent, KnowledgeIndexRefreshIntegrationEventHandler>()
                    .AddDynamicP2pSubscription<ConversationMessageIndexIntegrationEvent, ConversationMessageIndexIntegrationEventHandler>();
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
            builder.Services.AddVectorIndexing(builder.Configuration);
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddAddSwaggerGenWithSecurity("KnowledgeBase.Host API", "v1");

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
}

using DotNetCore.CAP;
using Frameworks.EventBus.Abstractions;
using Frameworks.EventBusCAP;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Microsoft.Extensions.Hosting;

public static class CapDependencyInjectionExtensions
{
    private const string SectionName = "EventBus";

    public static IEventBusBuilder AddCapEventBus(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<CapOptions>? configureCap = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var connectionString = builder.Configuration.GetConnectionString(connectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Missing CAP storage connection string: ConnectionStrings:{connectionName}");
        }

        var eventBusSection = builder.Configuration.GetSection(SectionName);
        builder.Services.Configure<CapEventBusOptions>(eventBusSection);

        var subscriptionClientName = eventBusSection["SubscriptionClientName"]
            ?? throw new InvalidOperationException("Missing EventBus:SubscriptionClientName configuration");

        var rabbitConnectionString = builder.Configuration.GetConnectionString("rabbitmq");
        if (string.IsNullOrWhiteSpace(rabbitConnectionString))
        {
            throw new InvalidOperationException("Missing RabbitMQ connection string: ConnectionStrings:rabbitmq");
        }
        var rabbitUri = new Uri(rabbitConnectionString);

        // Use Consul:ServiceId as the broadcast group so each service instance
        // gets a unique CAP consumer group — guaranteeing all instances receive
        // every broadcast event instead of competing on a single queue.
        var serviceId = builder.Configuration["Consul:ServiceId"];
        if (!string.IsNullOrWhiteSpace(serviceId))
        {
            DynamicCapSubscriberGenerator.SetBroadcastGroup(serviceId);
        }

        var capBuilder = builder.Services.AddCap(x =>
        {
            x.DefaultGroupName = subscriptionClientName;

            x.UsePostgreSql(opt =>
            {
                opt.DataSource = NpgsqlDataSource.Create(connectionString);
            });

            x.UseRabbitMQ(mq =>
               {
                   mq.HostName = rabbitUri.Host;
                   mq.Port = rabbitUri.Port > 0 ? rabbitUri.Port : 5672;
                   var userInfo = rabbitUri.UserInfo ?? "";
                   var colonIndex = userInfo.IndexOf(':');
                   mq.UserName = colonIndex > 0 ? userInfo[..colonIndex] : (userInfo ?? "guest");
                   mq.Password = colonIndex > 0 ? userInfo[(colonIndex + 1)..] : "guest";
                   var vhost = rabbitUri.AbsolutePath.TrimStart('/');
                   mq.VirtualHost = string.IsNullOrEmpty(vhost) ? "/" : vhost;
               });

            configureCap?.Invoke(x);
        });

        // Register the dynamic subscriber assembly so CAP discovers
        // all ICapSubscribe types generated via DynamicCapSubscriberGenerator.
        capBuilder.AddSubscriberAssembly(DynamicCapSubscriberGenerator.Assembly);

        builder.Services.AddSingleton<CapEventBus>();
        builder.Services.AddSingleton<IEventBus>(sp => sp.GetRequiredService<CapEventBus>());
        builder.Services.AddSingleton<IBroadcastEventBus>(sp => sp.GetRequiredService<CapEventBus>());

        builder.Services.Configure<EventBusSubscriptionInfo>(o => { });
        builder.Services.Configure<BroadcastSubscriptionInfo>(o => { });

        return new EventBusBuilder(builder.Services);
    }

    private class EventBusBuilder(IServiceCollection services) : IEventBusBuilder
    {
        public IServiceCollection Services => services;
    }
}

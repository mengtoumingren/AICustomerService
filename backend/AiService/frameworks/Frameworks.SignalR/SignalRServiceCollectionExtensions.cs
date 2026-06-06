using Frameworks.SignalR.Abstractions;
using Frameworks.Redis;
using Frameworks.SignalR.Infrastructure;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Frameworks.SignalR;

internal sealed class ConfigureSignalRRedisOptions : IConfigureOptions<RedisOptions>
{
    private readonly IServiceProvider _serviceProvider;
    public ConfigureSignalRRedisOptions(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public void Configure(RedisOptions options)
    {
        var connectionMultiplexer = _serviceProvider.GetRequiredService<IConnectionMultiplexer>();

        options.ConnectionFactory = async _ =>
        {
            // Ping to ensure the connection is established before handing
            // the multiplexer to RedisHubLifetimeManager — otherwise it
            // logs "Not connected to Redis" at startup and drops messages.
            // asyncTimeout is set to 15s in RedisServiceCollectionExtensions,
            // giving PingAsync enough time to wait for remote connection.
            await connectionMultiplexer.GetDatabase().PingAsync();
            return (ConnectionMultiplexer)connectionMultiplexer;
        };

        var redisOptions = _serviceProvider.GetService<IOptions<RedisInfrastructureOptions>>()?.Value;
        options.Configuration.ChannelPrefix = new RedisChannel(
            redisOptions?.InstanceName ?? "AiService", RedisChannel.PatternMode.Literal);
    }
}

public static class SignalRServiceCollectionExtensions
{
    public static IServiceCollection AddSignalRInfrastructure(
        this IServiceCollection services,
        Action<SignalRConnectionOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var signalRBuilder = services.AddSignalR();

        if (configure is not null)
        {
            services.Configure(configure);
        }

        // Redis backplane for SignalR scale-out — IConnectionMultiplexer
        // is resolved lazily from the final service provider
        signalRBuilder.AddStackExchangeRedis();
        // Must be AddSingleton, not TryAddSingleton: AddStackExchangeRedis internally
        // registers a no-op IConfigureOptions<RedisOptions> via services.Configure(),
        // which causes TryAddSingleton to skip ConfigureSignalRRedisOptions entirely.
        // Without this, the ConnectionFactory from ConfigureSignalRRedisOptions is never
        // applied, and RedisHubLifetimeManager creates a default connection to localhost:6379
        // instead of reusing the application's IConnectionMultiplexer.
        services.AddSingleton<IConfigureOptions<RedisOptions>, ConfigureSignalRRedisOptions>();

        services.TryAddScoped<IConnectionIdentityResolver, ClaimBasedConnectionIdentityResolver>();
        services.TryAddSingleton<ISignalRConnectionRegistry>(serviceProvider =>
        {
            var connectionMultiplexer = serviceProvider.GetService<IConnectionMultiplexer>();
            if (connectionMultiplexer is null)
            {
                return new InMemorySignalRConnectionRegistry();
            }

            var redisOptions = serviceProvider.GetService<IOptions<RedisInfrastructureOptions>>()?.Value;
            var logger = serviceProvider.GetRequiredService<ILogger<RedisSignalRConnectionRegistry>>();
            return new RedisSignalRConnectionRegistry(connectionMultiplexer, logger, redisOptions?.InstanceName);
        });
        services.TryAddSingleton(typeof(HubNotificationManager<>));

        return services;
    }
}

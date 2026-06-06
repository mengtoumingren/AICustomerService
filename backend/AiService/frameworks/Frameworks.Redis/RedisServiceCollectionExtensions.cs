using Microsoft.Extensions.Configuration;
using Frameworks.Redis.Abstractions;
using Frameworks.Redis.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Frameworks.Redis;

public static class RedisServiceCollectionExtensions
{
    public static IServiceCollection AddRedisInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var redisOptions = configuration.GetSection(RedisInfrastructureOptions.SectionName).Get<RedisInfrastructureOptions>()
            ?? new RedisInfrastructureOptions();

        services.AddSingleton<IOptions<RedisInfrastructureOptions>>(Options.Create(redisOptions));

        var resolvedConfiguration = ResolveConfiguration(configuration, redisOptions);
        var resolvedInstanceName = ResolveInstanceName(configuration, redisOptions);

        // Parse the configuration to ensure abortConnect=false so transient
        // connection issues don't prevent the multiplexer from retrying in
        // the background — especially important for remote Redis hosts.
        // Increase timeouts for remote Redis:
        //   - connectTimeout: TCP connection establishment (default 5000ms)
        //   - syncTimeout: synchronous operations (default 1000ms)
        //   - asyncTimeout: async operations (default = syncTimeout)
        // Also set exponential backoff retry so the multiplexer actively
        // reconnects rather than giving up after the initial attempt.
        var parsedConfig = ConfigurationOptions.Parse(resolvedConfiguration);
        parsedConfig.AbortOnConnectFail = false;
        parsedConfig.ConnectRetry = 5;
        parsedConfig.ReconnectRetryPolicy = new ExponentialRetry(1000);
        if (parsedConfig.ConnectTimeout == 5000)
        {
            parsedConfig.ConnectTimeout = 15000;
        }
        if (parsedConfig.SyncTimeout == 1000)
        {
            parsedConfig.SyncTimeout = 5000;
        }
        if (parsedConfig.AsyncTimeout == 0)
        {
            parsedConfig.AsyncTimeout = 5000;
        }

        services.TryAddSingleton<IConnectionMultiplexer>(sp =>
        {
            // Wire up a logger factory so that DistributedCacheExtensions
            // can log cache failures without modifying every caller.
            DistributedCacheExtensions.LoggerFactory = sp.GetRequiredService<ILoggerFactory>();
            return ConnectionMultiplexer.Connect(parsedConfig);
        });

        services.AddStackExchangeRedisCache(cacheOptions =>
        {
            cacheOptions.Configuration = parsedConfig.ToString();
            cacheOptions.InstanceName = resolvedInstanceName;
        });

        services.TryAddSingleton<IDistributedLockProvider>(sp =>
        {
            var multiplexer = sp.GetRequiredService<IConnectionMultiplexer>();
            var logger = sp.GetRequiredService<ILogger<RedisDistributedLockProvider>>();
            var instanceName = sp.GetRequiredService<IOptions<RedisInfrastructureOptions>>().Value.InstanceName;
            return new RedisDistributedLockProvider(multiplexer, logger, instanceName);
        });

        return services;
    }

    private static string ResolveConfiguration(IConfiguration configuration, RedisInfrastructureOptions options)
    {
        var redisConfiguration = options.Configuration;
        if (!string.IsNullOrWhiteSpace(redisConfiguration))
        {
            return redisConfiguration;
        }

        var connectionString = configuration.GetConnectionString(options.ConnectionStringName);
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        throw new InvalidOperationException("Redis configuration is missing. Configure Redis:Configuration or ConnectionStrings:redis.");
    }

    private static string ResolveInstanceName(IConfiguration configuration, RedisInfrastructureOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.InstanceName))
        {
            return options.InstanceName;
        }

        var serviceName = configuration["Consul:ServiceName"]
            ?? configuration["ServiceAuth:ServiceName"]
            ?? AppDomain.CurrentDomain.FriendlyName;

        return $"{serviceName}:";
    }
}
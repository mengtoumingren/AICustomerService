using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agents.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAgentsInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];

        services.AddHttpClient<IAgentsInternalClient, AgentsInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });

        services.Configure<RemoteServiceOptions>(
            AgentsInternalClient.OptionsName,
            configuration.GetSection(AgentsInternalClient.OptionsName));

        return services;
    }
}

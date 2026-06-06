using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Teams.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTeamsInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<ITeamsInternalClient, TeamsInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(TeamsInternalClient.OptionsName,
            configuration.GetSection(TeamsInternalClient.OptionsName));
        return services;
    }
}

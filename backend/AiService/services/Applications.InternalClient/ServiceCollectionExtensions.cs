using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Applications.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationsInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<IApplicationsInternalClient, ApplicationsInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(ApplicationsInternalClient.OptionsName,
            configuration.GetSection(ApplicationsInternalClient.OptionsName));
        return services;
    }
}

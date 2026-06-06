using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<IIdentityInternalClient, IdentityInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(IdentityInternalClient.OptionsName,
            configuration.GetSection(IdentityInternalClient.OptionsName));
        return services;
    }
}

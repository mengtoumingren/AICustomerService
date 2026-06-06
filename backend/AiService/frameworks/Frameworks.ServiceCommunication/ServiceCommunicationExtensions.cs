using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Frameworks.ServiceCommunication;

public static class ServiceCommunicationExtensions
{
    public static IServiceCollection AddServiceAuth(this IServiceCollection services, Action<ServiceAuthOptions> configure)
    {
        services.Configure(configure);
        return services;
    }
}
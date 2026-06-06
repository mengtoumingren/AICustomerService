using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Auditlog.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAuditlogInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<IAuditlogInternalClient, AuditlogInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(AuditlogInternalClient.OptionsName,
            configuration.GetSection(AuditlogInternalClient.OptionsName));
        return services;
    }
}

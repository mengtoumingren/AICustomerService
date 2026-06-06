using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KnowledgeBase.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKnowledgeBaseInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<IKnowledgeBaseInternalClient, KnowledgeBaseInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(KnowledgeBaseInternalClient.OptionsName,
            configuration.GetSection(KnowledgeBaseInternalClient.OptionsName));
        return services;
    }
}

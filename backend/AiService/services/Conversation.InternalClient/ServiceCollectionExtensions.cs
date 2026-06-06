using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Conversation.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddConversationInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<IConversationInternalClient, ConversationInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(ConversationInternalClient.OptionsName,
            configuration.GetSection(ConversationInternalClient.OptionsName));
        return services;
    }
}

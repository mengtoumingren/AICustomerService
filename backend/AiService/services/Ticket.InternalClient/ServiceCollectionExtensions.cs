using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ticket.InternalClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTicketInternalClient(this IServiceCollection services, IConfiguration configuration)
    {
        var gatewayUrl = configuration["RemoteServices:GatewayUrl"];
        services.AddHttpClient<ITicketInternalClient, TicketInternalClient>(client =>
        {
            if (!string.IsNullOrEmpty(gatewayUrl))
                client.BaseAddress = new Uri(gatewayUrl);
        });
        services.Configure<RemoteServiceOptions>(TicketInternalClient.OptionsName,
            configuration.GetSection(TicketInternalClient.OptionsName));
        return services;
    }
}

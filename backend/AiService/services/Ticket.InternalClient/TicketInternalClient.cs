using Ticket.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ticket.InternalClient;

public class TicketInternalClient : ServiceClientBase, ITicketInternalClient
{
    public const string OptionsName = "RemoteServices:TicketService";

    public TicketInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<TicketInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<PagedResultDto<TicketListItemDto>?> GetPendingDispatchAsync(string appId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        return GetAsync<PagedResultDto<TicketListItemDto>>(
            "api/internal/InternalTickets/pending-dispatch",
            new() { ["appId"] = appId, ["page"] = page.ToString(), ["pageSize"] = pageSize.ToString() });
    }

    public async Task AutoDispatchAsync(string appId, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Post, $"api/internal/InternalTickets/auto-dispatch?appId={appId}");
        using var response = await HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public Task<TicketDto?> GetByNumberAsync(string ticketNumber, string? customerId = null, CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string>();
        if (!string.IsNullOrEmpty(customerId))
            query["customerId"] = customerId;
        return GetAsync<TicketDto>($"api/internal/InternalTickets/by-number/{ticketNumber}", query);
    }

    public Task<TicketDto?> CreateAsync(CreateTicketDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<CreateTicketDto, TicketDto>("api/internal/InternalTickets/create", dto);
    }
}

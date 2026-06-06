using Frameworks.EventBus.Abstractions;
using Ticket.Host.Application;
using Ticket.Host.Events;

namespace Ticket.Host.EventHandlers;

public class TicketAutoDispatchHandler : IIntegrationEventHandler<TicketCreatedIntegrationEvent>
{
    private readonly ITicketService _ticketService;

    public TicketAutoDispatchHandler(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    public async Task Handle(TicketCreatedIntegrationEvent @event)
    {
        await _ticketService.AutoDispatchAsync(@event.AppId);
    }
}

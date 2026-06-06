using Frameworks.EventBus.Abstractions;
using Ticket.Host.Events;

namespace Ticket.Host.EventHandlers;

public class TicketAutoDispatchFailedHandler : IIntegrationEventHandler<TicketAutoDispatchFailedIntegrationEvent>
{
    private readonly ILogger<TicketAutoDispatchFailedHandler> _logger;

    public TicketAutoDispatchFailedHandler(ILogger<TicketAutoDispatchFailedHandler> logger)
    {
        _logger = logger;
    }

    public async Task Handle(TicketAutoDispatchFailedIntegrationEvent @event)
    {
        _logger.LogWarning(
            "Ticket {TicketId} in app {AppId} failed to auto-dispatch after {AttemptCount} attempts. Moved to manual dispatch.",
            @event.TicketId, @event.AppId, @event.AttemptCount);

        await Task.CompletedTask;
    }
}

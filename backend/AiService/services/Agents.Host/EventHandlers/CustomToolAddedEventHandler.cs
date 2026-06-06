using Agents.Host.Application.Tools;
using Agents.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Agents.Host.EventHandlers;

public class CustomToolAddedEventHandler(IToolHostService toolHostService)
    : IIntegrationEventHandler<CustomToolAddedIntegrationEvent>
{
    public async Task Handle(CustomToolAddedIntegrationEvent @event)
    {
        await toolHostService.LoadToolAsync(@event.ToolId, CancellationToken.None);
    }
}

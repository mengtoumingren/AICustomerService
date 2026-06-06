using Agents.Host.Application.Tools;
using Agents.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Agents.Host.EventHandlers;

public class CustomToolDisabledEventHandler(IToolHostService toolHostService)
    : IIntegrationEventHandler<CustomToolDisabledIntegrationEvent>
{
    public async Task Handle(CustomToolDisabledIntegrationEvent @event)
    {
        await toolHostService.UnloadToolAsync(@event.ToolId);
    }
}

using Agents.Host.Application.Tools;
using Agents.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Agents.Host.EventHandlers;

public class CustomToolDeletedEventHandler(IToolHostService toolHostService)
    : IIntegrationEventHandler<CustomToolDeletedIntegrationEvent>
{
    public async Task Handle(CustomToolDeletedIntegrationEvent @event)
    {
        await toolHostService.UnloadToolAsync(@event.ToolId);
    }
}

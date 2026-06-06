using Agents.Host.Application.Tools;
using Agents.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Agents.Host.EventHandlers;

public class CustomToolUpdatedEventHandler(IToolHostService toolHostService)
    : IIntegrationEventHandler<CustomToolUpdatedIntegrationEvent>
{
    public async Task Handle(CustomToolUpdatedIntegrationEvent @event)
    {
        await toolHostService.UnloadToolAsync(@event.ToolId);
        await toolHostService.LoadToolAsync(@event.ToolId, CancellationToken.None);
    }
}

using Agents.Host.Application.Tools;
using Agents.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Agents.Host.EventHandlers;

public class CustomToolEnabledEventHandler(IToolHostService toolHostService)
    : IIntegrationEventHandler<CustomToolEnabledIntegrationEvent>
{
    public async Task Handle(CustomToolEnabledIntegrationEvent @event)
    {
        await toolHostService.LoadToolAsync(@event.ToolId, CancellationToken.None);
    }
}

using Frameworks.EventBus.Events;

namespace Agents.Host.Events;

public record CustomToolDisabledIntegrationEvent : IntegrationEvent
{
    public Guid ToolId { get; init; }
    public string AppId { get; init; } = string.Empty;
}

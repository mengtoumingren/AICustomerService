using Frameworks.EventBus.Events;

namespace Agents.Host.Events;

public record CustomToolAddedIntegrationEvent : IntegrationEvent
{
    public Guid ToolId { get; init; }
    public string AppId { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
}

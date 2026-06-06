using Frameworks.EventBus.Events;

namespace Agents.Host.Events;

public record CustomToolUpdatedIntegrationEvent : IntegrationEvent
{
    public Guid ToolId { get; init; }
    public string AppId { get; init; } = string.Empty;
    public string NewVersion { get; init; } = string.Empty;
}

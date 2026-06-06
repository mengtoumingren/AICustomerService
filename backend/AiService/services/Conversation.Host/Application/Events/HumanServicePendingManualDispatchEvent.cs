using Frameworks.EventBus.Events;

namespace Conversation.Host.Application.Events;

public record HumanServicePendingManualDispatchEvent(
    string AppId,
    Guid QueueEntryId,
    string CustomerId) : IntegrationEvent;

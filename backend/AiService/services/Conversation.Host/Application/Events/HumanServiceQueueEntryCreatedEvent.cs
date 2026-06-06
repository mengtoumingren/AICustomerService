using Frameworks.EventBus.Events;

namespace Conversation.Host.Application.Events;

public record HumanServiceQueueEntryCreatedEvent(
    string AppId,
    Guid QueueEntryId,
    string CustomerId) : IntegrationEvent;

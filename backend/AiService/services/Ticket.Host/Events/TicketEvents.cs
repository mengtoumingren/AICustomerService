using Frameworks.EventBus.Events;

namespace Ticket.Host.Events;

public record TicketCreatedIntegrationEvent(string AppId, Guid TicketId) : IntegrationEvent;

public record TicketAutoDispatchFailedIntegrationEvent(string AppId, Guid TicketId, int AttemptCount) : IntegrationEvent;

public record TicketProcessedIntegrationEvent(string AppId, Guid TicketId, Guid? ConversationSessionId, string CustomerId, string ReplyContent, string AgentUserId) : IntegrationEvent;

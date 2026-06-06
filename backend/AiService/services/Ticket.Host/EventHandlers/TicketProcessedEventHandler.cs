using Frameworks.EventBus.Abstractions;
using Ticket.Host.Events;
using Conversation.InternalClient;
using Conversation.InternalClient.Models;

namespace Ticket.Host.EventHandlers;

public class TicketProcessedEventHandler : IIntegrationEventHandler<TicketProcessedIntegrationEvent>
{
    private readonly IConversationInternalClient _conversationClient;
    private readonly ILogger<TicketProcessedEventHandler> _logger;

    public TicketProcessedEventHandler(IConversationInternalClient conversationClient, ILogger<TicketProcessedEventHandler> logger)
    {
        _conversationClient = conversationClient;
        _logger = logger;
    }

    public async Task Handle(TicketProcessedIntegrationEvent @event)
    {
        if (!@event.ConversationSessionId.HasValue || string.IsNullOrWhiteSpace(@event.ReplyContent))
            return;

        try
        {
            await _conversationClient.SendAgentMessageAsync(new SendAgentMessageDto
            {
                ConversationSessionId = @event.ConversationSessionId.Value,
                MessageContent = @event.ReplyContent,
                AgentUserId = @event.AgentUserId,
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to send agent message for processed ticket {TicketId} in app {AppId}.",
                @event.TicketId, @event.AppId);
        }
    }
}

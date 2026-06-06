using Conversation.Host.Application;
using Conversation.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Conversation.Host.EventHandlers;

public class CustomerDisconnectedIntegrationEventHandler : IIntegrationEventHandler<CustomerDisconnectedIntegrationEvent>
{
    private readonly IConversationService _conversationService;

    public CustomerDisconnectedIntegrationEventHandler(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    public Task Handle(CustomerDisconnectedIntegrationEvent @event)
    {
        return _conversationService.HandleCustomerDisconnectedAsync(@event.AppId, @event.CustomerId);
    }
}

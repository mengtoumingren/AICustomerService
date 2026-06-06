using Conversation.Host.Application;
using Conversation.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Conversation.Host.EventHandlers;

public class CustomerConnectedIntegrationEventHandler : IIntegrationEventHandler<CustomerConnectedIntegrationEvent>
{
    private readonly IConversationService _conversationService;

    public CustomerConnectedIntegrationEventHandler(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    public Task Handle(CustomerConnectedIntegrationEvent @event)
    {
        return _conversationService.HandleCustomerConnectedAsync(@event.AppId, @event.CustomerId);
    }
}

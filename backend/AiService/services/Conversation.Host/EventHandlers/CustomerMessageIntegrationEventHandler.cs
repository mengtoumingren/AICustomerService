using Conversation.Host.Application;
using Conversation.Host.Events;
using Frameworks.EventBus.Abstractions;

namespace Conversation.Host.EventHandlers;

public class CustomerMessageIntegrationEventHandler : IIntegrationEventHandler<CustomerMessageIntegrationEvent>
{
    private readonly IConversationService _conversationService;

    public CustomerMessageIntegrationEventHandler(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    public Task Handle(CustomerMessageIntegrationEvent @event)
    {
        return _conversationService.HandleCustomerMessageAsync(@event);
    }
}
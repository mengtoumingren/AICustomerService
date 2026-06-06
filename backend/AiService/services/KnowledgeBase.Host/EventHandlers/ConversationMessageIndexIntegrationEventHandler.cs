using Frameworks.EventBus.Abstractions;
using KnowledgeBase.Host.Application;
using KnowledgeBase.Host.Events;
using Microsoft.Extensions.Options;

namespace KnowledgeBase.Host.EventHandlers;

public class ConversationMessageIndexIntegrationEventHandler : IIntegrationEventHandler<ConversationMessageIndexIntegrationEvent>
{
    private readonly IVectorIndexService _vectorIndexService;
    private readonly KnowledgeIndexingOptions _options;

    public ConversationMessageIndexIntegrationEventHandler(
        IVectorIndexService vectorIndexService,
        IOptions<KnowledgeIndexingOptions> options)
    {
        _vectorIndexService = vectorIndexService;
        _options = options.Value;
    }

    public async Task Handle(ConversationMessageIndexIntegrationEvent @event)
    {
        if (!_options.EnableConversationIndexing)
        {
            return;
        }
        var collectionSuffix = $"conversation_message_{@event.ConversationSessionId:N}";

        var payload = new Dictionary<string, object?>
        {
            ["messageId"] = @event.MessageId,
            ["role"] = @event.Role,
            ["sessionId"] = @event.ConversationSessionId.ToString("N"),
            ["sentAtUtc"] = @event.SentAtUtc.ToString("O"),
            ["messageContent"] = @event.MessageContent
        };

        await _vectorIndexService.SyncAsync(
            @event.AppId,
            collectionSuffix,
            @event.MessageContent,
            payload);
    }
}

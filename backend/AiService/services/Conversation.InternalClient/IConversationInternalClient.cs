using Conversation.InternalClient.Models;

namespace Conversation.InternalClient;

public interface IConversationInternalClient
{
    Task<ConversationServiceInfoDto?> GetServiceInfoAsync(CancellationToken cancellationToken = default);
    Task<HumanServiceQueueEntryDto?> RequestHumanServiceAsync(RequestHumanServiceDto dto, CancellationToken cancellationToken = default);
    Task<ConversationMessageDto?> SendSystemMessageAsync(SendSystemMessageDto dto, CancellationToken cancellationToken = default);
    Task<ConversationMessageDto?> SendAgentMessageAsync(SendAgentMessageDto dto, CancellationToken cancellationToken = default);
}

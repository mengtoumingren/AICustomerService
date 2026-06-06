using Conversation.InternalClient.Models;
using Frameworks.ServiceCommunication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Conversation.InternalClient;

public class ConversationInternalClient : ServiceClientBase, IConversationInternalClient
{
    public const string OptionsName = "RemoteServices:ConversationService";

    public ConversationInternalClient(
        HttpClient httpClient,
        IOptionsMonitor<RemoteServiceOptions> options,
        ILogger<ConversationInternalClient> logger)
        : base(httpClient, options.Get(OptionsName), logger)
    {
    }

    public Task<ConversationServiceInfoDto?> GetServiceInfoAsync(CancellationToken cancellationToken = default)
    {
        return GetAsync<ConversationServiceInfoDto>("api/internal/InternalConversations/service-info");
    }

    public Task<HumanServiceQueueEntryDto?> RequestHumanServiceAsync(RequestHumanServiceDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<RequestHumanServiceDto, HumanServiceQueueEntryDto>("api/internal/InternalConversations/request-human-service", dto);
    }

    public Task<ConversationMessageDto?> SendSystemMessageAsync(SendSystemMessageDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<SendSystemMessageDto, ConversationMessageDto>("api/internal/InternalConversations/send-system-message", dto);
    }

    public Task<ConversationMessageDto?> SendAgentMessageAsync(SendAgentMessageDto dto, CancellationToken cancellationToken = default)
    {
        return PostAsync<SendAgentMessageDto, ConversationMessageDto>("api/internal/InternalConversations/send-agent-message", dto);
    }
}

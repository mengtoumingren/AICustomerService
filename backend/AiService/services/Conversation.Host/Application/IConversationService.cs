using Conversation.Host.Application.Dtos;
using Conversation.Host.Events;
using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Application;

public interface IConversationService
{
    ConversationServiceInfoDto GetServiceInfo();

    Task<ConversationSessionDto> GetOrCreateConversationAsync(string appId, string customerId, CancellationToken cancellationToken = default);

    Task<ConversationSessionDto?> GetSessionAsync(Guid conversationSessionId, CancellationToken cancellationToken = default);

    Task NotifyCustomerConnectedAsync(string appId, string customerId, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ConversationMessageDto>> GetMessagesAsync(Guid conversationSessionId, GetConversationMessagesRequestDto request, CancellationToken cancellationToken = default);

    Task<ConversationReadStateDto> UpdateReadStateAsync(UpdateReadStateDto dto, CancellationToken cancellationToken = default);

    Task<ConversationMessageDto> SendCustomerMessageAsync(SendCustomerMessageDto dto, CancellationToken cancellationToken = default);

    Task<HumanServiceQueueEntryDto> RequestHumanServiceAsync(RequestHumanServiceDto dto, CancellationToken cancellationToken = default);

    Task<PagedResultDto<HumanServiceQueueEntryDto>> GetQueueAsync(string appId, string? agentUserId, HumanServiceDispatchStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<HumanServiceQueueEntryDto> ManualDispatchAsync(string appId, Guid queueEntryId, string agentUserId, CancellationToken cancellationToken = default);

    Task<ConversationSessionDto?> ClaimHumanServiceAsync(ClaimHumanServiceDto dto, CancellationToken cancellationToken = default);

    Task<ConversationSessionDto?> ClaimNextHumanServiceAsync(ClaimNextHumanServiceDto dto, CancellationToken cancellationToken = default);

    Task<ConversationMessageDto?> SendAgentMessageAsync(SendAgentMessageDto dto, CancellationToken cancellationToken = default);
    Task<ConversationMessageDto?> SendAgentMessageTrustedAsync(SendAgentMessageDto dto, CancellationToken cancellationToken = default);

    Task<ConversationSessionDto?> EndServiceAsync(Guid conversationSessionId, ServiceEndType endType, ServiceEndReasonType? endReasonType = null, string? endReasonContent = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ConversationSessionDto>> GetActiveAgentSessionsAsync(string appId, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ConversationServiceRecordDto>> GetAppServiceRecordsAsync(string appId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ConversationSessionListItemDto>> GetAppConversationSessionsAsync(string? appId, int page, int pageSize, string? status = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ConversationServiceRecordDto>> GetServiceRecordsAsync(Guid conversationSessionId, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ConversationMessageDto>> GetServiceRecordMessagesAsync(Guid serviceRecordId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<AiAnalysisResultDto?> AnalyzeMessageAsync(AnalyzeConversationMessageDto dto, CancellationToken cancellationToken = default);

    Task HandleCustomerMessageAsync(CustomerMessageIntegrationEvent @event, CancellationToken cancellationToken = default);

    Task HandleCustomerConnectedAsync(string appId, string customerId, CancellationToken cancellationToken = default);

    Task HandleCustomerDisconnectedAsync(string appId, string customerId, CancellationToken cancellationToken = default);
}
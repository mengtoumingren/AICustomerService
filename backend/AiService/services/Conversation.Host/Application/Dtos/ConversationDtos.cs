using Conversation.Host.Domain.Enums;

namespace Conversation.Host.Application.Dtos;

public class ConversationSessionDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime LastConversationAtUtc { get; set; }
    public DateTime? LastServedAtUtc { get; set; }
    public ConversationAccessState AccessState { get; set; }
    public Guid? LatestServiceRecordId { get; set; }
    public ConversationSessionStatus Status { get; set; }
    public string AgentUserId { get; set; } = string.Empty;
    public bool IsCustomerOnline { get; set; }
    public DateTime? LastOnlineAtUtc { get; set; }
    public DateTime? LastOfflineAtUtc { get; set; }
}

public class ConversationMessageDto
{
    public long Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public ConversationParticipantType SenderType { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string MessageContent { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
    public bool IsRead { get; set; }
}

public class ConversationReadStateDto
{
    public ConversationParticipantType UserType { get; set; }
    public string UserId { get; set; } = string.Empty;
    public long LatestReadMessageId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class ConversationServiceRecordDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string AgentUserId { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public ServiceEndType? EndType { get; set; }
    public ServiceEndReasonType? EndReasonType { get; set; }
    public string? EndReasonContent { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class HumanServiceQueueEntryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public HumanServiceDispatchStatus DispatchStatus { get; set; }
    public string? AssignedAgentUserId { get; set; }
    public DateTime? DispatchedAtUtc { get; set; }
}

public class AiAssistantMessageDto
{
    public long Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public AiAssistantRole Role { get; set; }
    public string RoleId { get; set; } = string.Empty;
    public string MessageContent { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public class GetConversationRequestDto
{
    public string? AppId { get; set; }
    public string? CustomerId { get; set; }
}

public enum ConversationMessageQueryDirection
{
    Backward = 0,
    Forward = 1,
}

public class GetConversationMessagesRequestDto
{
    public long? StartMessageId { get; set; }
    public ConversationMessageQueryDirection Direction { get; set; } = ConversationMessageQueryDirection.Backward;
    public int PageSize { get; set; } = 20;
}

public class UpdateReadStateDto
{
    public Guid ConversationSessionId { get; set; }
    public long LatestReadMessageId { get; set; }
    public ConversationParticipantType? UserType { get; set; }
    public string? UserId { get; set; }
}

public class SendCustomerMessageDto
{
    public string? AppId { get; set; }
    public string? CustomerId { get; set; }
    public string MessageContent { get; set; } = string.Empty;
}

public class RequestHumanServiceDto
{
    public string? AppId { get; set; }
    public Guid? ConversationSessionId { get; set; }
    public string? CustomerId { get; set; }
}

public class ClaimHumanServiceDto
{
    public Guid QueueEntryId { get; set; }
    public string? AppId { get; set; }
}

public class ClaimNextHumanServiceDto
{
    public string AppId { get; set; } = string.Empty;
}

public class ManualDispatchRequestDto
{
    public string AppId { get; set; } = string.Empty;
    public Guid QueueEntryId { get; set; }
    public string AgentUserId { get; set; } = string.Empty;
}

public class SendAgentMessageDto
{
    public Guid ConversationSessionId { get; set; }
    public string MessageContent { get; set; } = string.Empty;
    public string? AgentUserId { get; set; }
}

public class EndConversationServiceDto
{
    public ServiceEndType EndType { get; set; }
    public ServiceEndReasonType? EndReasonType { get; set; }
    public string? EndReasonContent { get; set; }
}

public class AnalyzeConversationMessageDto
{
    public string? AppId { get; set; }
    public Guid ConversationSessionId { get; set; }
    public string MessageContent { get; set; } = string.Empty;
    public AiAssistantRole? SourceRole { get; set; }
    public string? SourceRoleId { get; set; }
}

public class ConversationSessionListItemDto
{
    public Guid SessionId { get; set; }
    public string AppId { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string? CustomerDescription { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime LastConversationAtUtc { get; set; }
    public string Status { get; set; } = string.Empty;
    public string AccessState { get; set; } = string.Empty;
    public bool IsCustomerOnline { get; set; }
    public string? AgentUserId { get; set; }
    public int MessageCount { get; set; }
}

public class AiAnalysisResultDto
{
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public AiAssistantMessageDto InputMessage { get; set; } = new();
    public AiAssistantMessageDto OutputMessage { get; set; } = new();
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
}

public class StreamChunkDto
{
    public string Type { get; set; } = "content";
    public string Content { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public DateTime TimestampUtc { get; set; }
}
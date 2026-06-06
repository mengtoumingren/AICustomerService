namespace Conversation.InternalClient.Models;

public class ConversationServiceInfoDto
{
    public string ServiceName { get; set; } = string.Empty;
    public bool EventBusEnabled { get; set; }
    public bool SignalREnabled { get; set; }
    public string SignalRHubPath { get; set; } = string.Empty;
    public DateTime UtcNow { get; set; }
}

public class RequestHumanServiceDto
{
    public string? AppId { get; set; }
    public Guid? ConversationSessionId { get; set; }
    public string? CustomerId { get; set; }
}

public class HumanServiceQueueEntryDto
{
    public Guid Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public int DispatchStatus { get; set; }
    public string? AssignedAgentUserId { get; set; }
    public DateTime? DispatchedAtUtc { get; set; }
}

public class SendSystemMessageDto
{
    public string AppId { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string MessageContent { get; set; } = string.Empty;
}

public class SendAgentMessageDto
{
    public Guid ConversationSessionId { get; set; }
    public string MessageContent { get; set; } = string.Empty;
    public string? AgentUserId { get; set; }
}

public class ConversationMessageDto
{
    public long Id { get; set; }
    public string AppId { get; set; } = string.Empty;
    public Guid ConversationSessionId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public int SenderType { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string MessageContent { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
    public bool IsRead { get; set; }
}

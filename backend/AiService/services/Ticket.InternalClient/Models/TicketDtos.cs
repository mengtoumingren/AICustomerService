namespace Ticket.InternalClient.Models;

public enum TicketContentTypeClient
{
    PlainText = 0,
    FormData = 1,
    Custom = 2
}

public enum TicketPriorityClient
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

public class CreateTicketDto
{
    public string AppId { get; set; } = string.Empty;
    public Guid? ConversationSessionId { get; set; }
    public string? CustomerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public TicketContentTypeClient ContentType { get; set; } = TicketContentTypeClient.PlainText;
    public TicketPriorityClient Priority { get; set; } = TicketPriorityClient.Medium;
}

public class TicketDto
{
    public Guid Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string? AssignedAgentUserId { get; set; }
    public string? AssignedAgentName { get; set; }
    public string? CustomerId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<TicketReplyDto> Replies { get; set; } = new();
}

public class TicketReplyDto
{
    public Guid Id { get; set; }
    public string? Content { get; set; }
    public string? Note { get; set; }
    public string AgentUserId { get; set; } = string.Empty;
    public bool IsFromSystem { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class TicketListItemDto
{
    public Guid Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string? AssignedAgentUserId { get; set; }
    public string? AssignedAgentName { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public int ReplyCount { get; set; }
}

public class PagedResultDto<T>
{
    public int TotalCount { get; set; }
    public IReadOnlyCollection<T> Items { get; set; } = Array.Empty<T>();
}

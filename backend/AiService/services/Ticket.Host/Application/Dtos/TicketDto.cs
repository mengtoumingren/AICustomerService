namespace Ticket.Host.Application.Dtos;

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

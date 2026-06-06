namespace Ticket.Host.Application.Dtos;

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

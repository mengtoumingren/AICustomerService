namespace Ticket.Host.Application.Dtos;

public class TicketReplyDto
{
    public Guid Id { get; set; }
    public string? Content { get; set; }
    public string? Note { get; set; }
    public string AgentUserId { get; set; } = string.Empty;
    public bool IsFromSystem { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

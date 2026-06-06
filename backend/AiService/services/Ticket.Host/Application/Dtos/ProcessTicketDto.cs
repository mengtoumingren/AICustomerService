namespace Ticket.Host.Application.Dtos;

public class ProcessTicketDto
{
    public Guid TicketId { get; set; }
    public string? ReplyContent { get; set; }
    public string? Note { get; set; }
    public string? AgentUserId { get; set; }
}

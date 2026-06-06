namespace Ticket.Host.Application.Dtos;

public class AddTicketReplyDto
{
    public Guid TicketId { get; set; }
    public string? Content { get; set; }
    public string? Note { get; set; }
}

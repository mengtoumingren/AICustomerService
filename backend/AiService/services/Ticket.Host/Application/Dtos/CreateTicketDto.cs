using Ticket.Host.Domain.Enums;

namespace Ticket.Host.Application.Dtos;

public class CreateTicketDto
{
    public string AppId { get; set; } = string.Empty;
    public Guid? ConversationSessionId { get; set; }
    public string? CustomerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public TicketContentType ContentType { get; set; } = TicketContentType.PlainText;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
}

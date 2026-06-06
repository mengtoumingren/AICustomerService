namespace Ticket.Host.Domain.Entities;

public class TicketReply
{
    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public Ticket Ticket { get; private set; } = null!;
    public string? Content { get; private set; }
    public string? Note { get; private set; }
    public string AgentUserId { get; private set; } = string.Empty;
    public bool IsFromSystem { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    protected TicketReply() { }

    public static TicketReply Create(Ticket ticket, string? content, string agentUserId, bool isFromSystem, string? note = null)
    {
        return new TicketReply
        {
            Id = Guid.NewGuid(),
            TicketId = ticket.Id,
            Ticket = ticket,
            Content = content,
            Note = note,
            AgentUserId = agentUserId,
            IsFromSystem = isFromSystem,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }
}

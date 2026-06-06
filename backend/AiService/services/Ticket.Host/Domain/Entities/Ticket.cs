using Ticket.Host.Domain.Enums;

namespace Ticket.Host.Domain.Entities;

public class Ticket
{
    public Guid Id { get; private set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public string AppId { get; private set; } = string.Empty;
    public Guid? ConversationSessionId { get; private set; }
    public string CustomerId { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public TicketContentType ContentType { get; private set; }
    public TicketStatus Status { get; private set; }
    public TicketPriority Priority { get; private set; }
    public string? AssignedAgentUserId { get; private set; }
    public int DispatchAttemptCount { get; private set; }
    public DateTime? LastDispatchedAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public ICollection<TicketReply> Replies { get; private set; } = new List<TicketReply>();

    protected Ticket() { }

    public static Ticket Create(string appId, string customerId, string title, string content,
        TicketContentType contentType, Guid? conversationSessionId, TicketPriority priority)
    {
        var now = DateTime.UtcNow;
        return new Ticket
        {
            Id = Guid.NewGuid(),
            TicketNumber = $"{now:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}",
            AppId = appId,
            CustomerId = customerId,
            ConversationSessionId = conversationSessionId,
            Title = title,
            Content = content,
            ContentType = contentType,
            Priority = priority,
            Status = TicketStatus.PendingAutoDispatch,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
    }

    public void AssignToAgent(string agentUserId)
    {
        AssignedAgentUserId = agentUserId;
        Status = TicketStatus.PendingProcess;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetPendingAutoDispatch()
    {
        AssignedAgentUserId = null;
        Status = TicketStatus.PendingAutoDispatch;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetPendingManualDispatch()
    {
        Status = TicketStatus.PendingManualDispatch;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void StartProcess()
    {
        if (Status != TicketStatus.PendingProcess)
            throw new InvalidOperationException("Ticket must be in PendingProcess status to start processing.");
        Status = TicketStatus.Processing;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void CompleteProcess()
    {
        if (Status != TicketStatus.Processing)
            throw new InvalidOperationException("Ticket must be in Processing status to complete.");
        Status = TicketStatus.Processed;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Close()
    {
        if (Status != TicketStatus.Processed)
            throw new InvalidOperationException("Ticket must be in Processed status to close.");
        Status = TicketStatus.Closed;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status is TicketStatus.Closed or TicketStatus.Cancelled)
            throw new InvalidOperationException("Cannot cancel a closed or already cancelled ticket.");
        Status = TicketStatus.Cancelled;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void AddReply(string? content, string agentUserId, string? note = null)
    {
        var reply = TicketReply.Create(this, content, agentUserId, false, note);
        Replies.Add(reply);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void IncrementDispatchAttempt()
    {
        DispatchAttemptCount++;
        LastDispatchedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}

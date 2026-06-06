namespace Ticket.Host.Domain.Enums;

public enum TicketStatus
{
    PendingAutoDispatch = 0,    // 待自动分派
    PendingManualDispatch = 1,  // 待手工分派
    PendingProcess = 2,         // 待处理
    Processing = 3,             // 处理中
    Processed = 4,              // 已处理
    Closed = 5,                 // 已关闭
    Cancelled = 6,              // 已取消
}

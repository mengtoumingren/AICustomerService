using Conversation.Host.Application.Dispatch;
using Conversation.Host.Application.Events;
using Conversation.Host.Infrastructure.Data;
using Frameworks.AuditLog.Abstractions.Constants;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.EventBus.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Conversation.Host.EventHandlers;

public class HumanServiceQueueEntryCreatedEventHandler : IIntegrationEventHandler<HumanServiceQueueEntryCreatedEvent>
{
    private readonly ConversationDbContext _dbContext;
    private readonly IDispatchStrategy _dispatchStrategy;
    private readonly IBroadcastEventBus _broadcastEventBus;
    private readonly IEventBus _eventBus;

    public HumanServiceQueueEntryCreatedEventHandler(
        ConversationDbContext dbContext,
        IDispatchStrategy dispatchStrategy,
        IBroadcastEventBus broadcastEventBus,
        IEventBus eventBus)
    {
        _dbContext = dbContext;
        _dispatchStrategy = dispatchStrategy;
        _broadcastEventBus = broadcastEventBus;
        _eventBus = eventBus;
    }

    public async Task Handle(HumanServiceQueueEntryCreatedEvent @event)
    {
        var entry = await _dbContext.HumanServiceQueueEntries
            .FirstOrDefaultAsync(x => x.Id == @event.QueueEntryId);

        if (entry is null) return;

        var assignedAgentUserId = await _dispatchStrategy.SelectAgentAsync(@event.AppId);
        if (assignedAgentUserId != null)
        {
            entry.MarkDispatched(assignedAgentUserId);
        }
        else
        {
            entry.MarkPendingManualDispatch();

            try
            {
                await _broadcastEventBus.PublishAsync(new HumanServicePendingManualDispatchEvent(
                    @event.AppId, entry.Id, @event.CustomerId));
            }
            catch
            {
                // Non-critical — ignore publish failures
            }

            try
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "conversation-service",
                    ActionType = "HumanServiceAutoDispatchFailed",
                    ResourceType = "HumanServiceQueueEntry",
                    ResourceId = entry.Id.ToString(),
                    AppId = @event.AppId,
                    CustomerId = @event.CustomerId,
                    Description = "自动分派失败，已将队列条目标记为待手工分派。",
                    Result = "Failed",
                });
            }
            catch
            {
                // Non-critical — ignore audit log failures
            }
        }

        await _dbContext.SaveChangesAsync();
    }
}

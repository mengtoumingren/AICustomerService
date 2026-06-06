using Frameworks.EventBus.Abstractions;
using KnowledgeBase.Host.Application;
using KnowledgeBase.Host.Domain.Enums;
using KnowledgeBase.Host.Events;
using KnowledgeBase.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeBase.Host.EventHandlers;

public class KnowledgeIndexRefreshIntegrationEventHandler : IIntegrationEventHandler<KnowledgeIndexRefreshIntegrationEvent>
{
    private readonly KnowledgeBaseDbContext _dbContext;
    private readonly IKnowledgeVectorIndexService _knowledgeVectorIndexService;

    public KnowledgeIndexRefreshIntegrationEventHandler(KnowledgeBaseDbContext dbContext, IKnowledgeVectorIndexService knowledgeVectorIndexService)
    {
        _dbContext = dbContext;
        _knowledgeVectorIndexService = knowledgeVectorIndexService;
    }

    public async Task Handle(KnowledgeIndexRefreshIntegrationEvent @event)
    {
        if (@event.EntryIds.Count == 0)
        {
            return;
        }

        if (@event.Operation == KnowledgeIndexOperation.Delete)
        {
            await _knowledgeVectorIndexService.SyncAsync(@event.AppId, @event.EntryIds.ToList(), @event.Operation);
            return;
        }

        var entries = await _dbContext.KnowledgeEntries
            .Where(x => x.AppId == @event.AppId && @event.EntryIds.Contains(x.Id))
            .ToListAsync();

        foreach (var entry in entries)
        {
            entry.IndexStatus = IndexUpdateStatus.Processing;
            entry.IndexErrorMessage = null;
        }

        await _dbContext.SaveChangesAsync();

        try
        {
            await _knowledgeVectorIndexService.SyncAsync(@event.AppId, @event.EntryIds.ToList(), @event.Operation);

            foreach (var entry in entries)
            {
                entry.IndexStatus = IndexUpdateStatus.Completed;
                entry.IndexErrorMessage = null;
                entry.UpdatedAt = DateTime.UtcNow;
            }
        }
        catch (Exception ex)
        {
            foreach (var entry in entries)
            {
                entry.IndexStatus = IndexUpdateStatus.Failed;
                entry.IndexErrorMessage = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
                entry.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _dbContext.SaveChangesAsync();
    }
}
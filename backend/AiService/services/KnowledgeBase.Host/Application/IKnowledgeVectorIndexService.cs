using KnowledgeBase.Host.Application.Dtos;
using KnowledgeBase.Host.Events;

namespace KnowledgeBase.Host.Application;

public interface IKnowledgeVectorIndexService
{
    bool IsEnabled { get; }

    Task SyncAsync(string appId, IReadOnlyCollection<Guid> entryIds, KnowledgeIndexOperation operation, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchAsync(
        KnowledgeSearchRequestDto dto,
        IReadOnlyCollection<string>? categoryCodes = null,
        CancellationToken cancellationToken = default);
}
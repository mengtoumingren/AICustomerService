using KnowledgeBase.Host.Application.Dtos;

namespace KnowledgeBase.Host.Application;

public interface IKnowledgeBaseService
{
    Task<KnowledgeBaseStatusDto> GetInitializationStatusAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<KnowledgeCategoryTreeDto>> GetCategoryTreeAsync(Guid currentUserId, string appId, CancellationToken cancellationToken = default);

    Task<KnowledgeCategoryDto> CreateCategoryAsync(Guid currentUserId, CreateKnowledgeCategoryDto dto, CancellationToken cancellationToken = default);

    Task<KnowledgeCategoryDto?> UpdateCategoryAsync(Guid currentUserId, Guid categoryId, UpdateKnowledgeCategoryDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteCategoryAsync(Guid currentUserId, string appId, Guid categoryId, CancellationToken cancellationToken = default);

    Task<PagedResultDto<KnowledgeEntryDto>> GetKnowledgeEntriesAsync(Guid currentUserId, string appId, string? categoryCode, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<KnowledgeEntryDto?> GetKnowledgeEntryAsync(Guid currentUserId, string appId, Guid entryId, CancellationToken cancellationToken = default);

    Task<BatchOperationResultDto<KnowledgeEntryDto>> AddKnowledgeEntriesAsync(Guid currentUserId, BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken = default);

    Task<BatchOperationResultDto<KnowledgeEntryDto>> ImportKnowledgeEntriesAsync(Guid currentUserId, BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken = default);

    Task<KnowledgeEntryDto?> UpdateKnowledgeEntryAsync(Guid currentUserId, Guid entryId, UpdateKnowledgeEntryDto dto, CancellationToken cancellationToken = default);

    Task<BatchOperationResultDto<KnowledgeEntryDto>> ChangeKnowledgeEntryCategoryAsync(Guid currentUserId, ChangeKnowledgeEntryCategoryDto dto, CancellationToken cancellationToken = default);

    Task<BatchOperationResultDto<Guid>> DeleteKnowledgeEntriesAsync(Guid currentUserId, DeleteKnowledgeEntriesDto dto, CancellationToken cancellationToken = default);

    Task<int> RebuildKnowledgeIndexAsync(Guid currentUserId, RebuildKnowledgeIndexDto dto, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<string>> GetKnowledgeTagsAsync(Guid currentUserId, string appId, string? categoryCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchKnowledgeAsync(Guid currentUserId, KnowledgeSearchRequestDto dto, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchKnowledgeInternalAsync(KnowledgeSearchRequestDto dto, CancellationToken cancellationToken = default);
}
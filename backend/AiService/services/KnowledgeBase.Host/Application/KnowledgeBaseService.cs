using KnowledgeBase.Host.Application.Dtos;
using Applications.InternalClient;
using Identity.InternalClient;
using KnowledgeBase.Host.Domain.Entities;
using KnowledgeBase.Host.Domain.Enums;
using KnowledgeBase.Host.Events;
using KnowledgeBase.Host.Infrastructure.Data;
using Frameworks.EventBus.Abstractions;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.AuditLog.Abstractions.Constants;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeBase.Host.Application;

public class KnowledgeBaseService : IKnowledgeBaseService
{
    private const int MaxCategoryDepth = 5;

    private readonly KnowledgeBaseDbContext _dbContext;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IIdentityInternalClient _identityClient;
    private readonly IKnowledgeVectorIndexService _knowledgeVectorIndexService;
    private readonly IEventBus? _eventBus;

    public KnowledgeBaseService(KnowledgeBaseDbContext dbContext, IApplicationsInternalClient applicationsClient, IIdentityInternalClient identityClient, IKnowledgeVectorIndexService knowledgeVectorIndexService, IServiceProvider serviceProvider)
    {
        _dbContext = dbContext;
        _applicationsClient = applicationsClient;
        _identityClient = identityClient;
        _knowledgeVectorIndexService = knowledgeVectorIndexService;
        _eventBus = serviceProvider.GetService<IEventBus>();
    }

    public Task<KnowledgeBaseStatusDto> GetInitializationStatusAsync(CancellationToken cancellationToken = default)
    {
        var status = new KnowledgeBaseStatusDto
        {
            ServiceName = "knowledgebase-service",
            DatabaseProvider = _dbContext.Database.ProviderName,
            Message = "KnowledgeBase.Host has been initialized.",
            InitializedAt = DateTime.UtcNow
        };

        return Task.FromResult(status);
    }

    public async Task<IReadOnlyCollection<KnowledgeCategoryTreeDto>> GetCategoryTreeAsync(Guid currentUserId, string appId, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, appId);

        var categories = await _dbContext.KnowledgeCategories
            .AsNoTracking()
            .Where(x => x.AppId == appId)
            .OrderBy(x => x.HierarchyCode)
            .ToListAsync(cancellationToken);

        var nodeMap = categories.ToDictionary(
            x => x.Code,
            x => new KnowledgeCategoryTreeDto
            {
                Id = x.Id,
                AppId = x.AppId,
                Code = x.Code,
                Name = x.Name,
                HierarchyCode = x.HierarchyCode,
                ParentHierarchyCode = x.ParentHierarchyCode,
                Description = x.Description,
                UpdatedAt = x.UpdatedAt
            },
            StringComparer.OrdinalIgnoreCase);

        var roots = new List<KnowledgeCategoryTreeDto>();
        foreach (var category in categories)
        {
            var node = nodeMap[category.Code];
            var parentCode = GetLastHierarchySegment(category.ParentHierarchyCode);
            if (!string.IsNullOrEmpty(parentCode) && nodeMap.TryGetValue(parentCode, out var parent))
            {
                parent.Children.Add(node);
            }
            else
            {
                roots.Add(node);
            }
        }

        return roots;
    }

    public async Task<KnowledgeCategoryDto> CreateCategoryAsync(Guid currentUserId, CreateKnowledgeCategoryDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        KnowledgeCategory? parent = null;
        if (!string.IsNullOrWhiteSpace(dto.ParentCode))
        {
            parent = await _dbContext.KnowledgeCategories
                .FirstOrDefaultAsync(x => x.AppId == dto.AppId && x.Code == dto.ParentCode, cancellationToken)
                ?? throw new InvalidOperationException("Parent category not found.");

            var parentDepth = GetHierarchyDepth(parent.HierarchyCode);
            if (parentDepth >= MaxCategoryDepth)
            {
                throw new InvalidOperationException($"Knowledge categories support up to {MaxCategoryDepth} levels.");
            }
        }

        var code = Guid.NewGuid().ToString("N")[..12];
        var now = DateTime.UtcNow;
        var category = new KnowledgeCategory
        {
            Id = Guid.NewGuid(),
            AppId = dto.AppId,
            Code = code,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            ParentHierarchyCode = parent?.HierarchyCode,
            HierarchyCode = parent == null ? $",{code}" : $"{parent.HierarchyCode},{code}",
            UpdatedAt = now
        };

        _dbContext.KnowledgeCategories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "knowledgebase-service",
                ActionType = AuditActionTypes.KnowledgeBaseCreated,
                ResourceType = "KnowledgeCategory",
                ResourceId = category.Id.ToString(),
                AppId = dto.AppId,
                Description = $"Category '{category.Name}' created in app {dto.AppId}",
                AccountId = currentUserId,
                OperatorName = currentUserId.ToString(),
                Result = "Success",
            });
        }

        return MapCategory(category);
    }

    public async Task<KnowledgeCategoryDto?> UpdateCategoryAsync(Guid currentUserId, Guid categoryId, UpdateKnowledgeCategoryDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        var category = await _dbContext.KnowledgeCategories
            .FirstOrDefaultAsync(x => x.Id == categoryId && x.AppId == dto.AppId, cancellationToken);

        if (category == null)
        {
            return null;
        }

        category.Name = dto.Name.Trim();
        category.Description = dto.Description?.Trim();
        category.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapCategory(category);
    }

    public async Task<bool> DeleteCategoryAsync(Guid currentUserId, string appId, Guid categoryId, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, appId);

        var category = await _dbContext.KnowledgeCategories
            .FirstOrDefaultAsync(x => x.Id == categoryId && x.AppId == appId, cancellationToken);

        if (category == null)
        {
            return false;
        }

        var subtree = await _dbContext.KnowledgeCategories
            .Where(x => x.AppId == appId && (x.HierarchyCode == category.HierarchyCode || x.HierarchyCode.StartsWith(category.HierarchyCode + ",")))
            .ToListAsync(cancellationToken);

        var categoryCodes = subtree.Select(x => x.Code).ToList();
        var hasEntries = await _dbContext.KnowledgeEntries
            .AnyAsync(x => x.AppId == appId && categoryCodes.Contains(x.CategoryCode), cancellationToken);

        if (hasEntries)
        {
            throw new InvalidOperationException("Category tree contains knowledge entries and cannot be deleted.");
        }

        _dbContext.KnowledgeCategories.RemoveRange(subtree);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "knowledgebase-service",
                ActionType = AuditActionTypes.KnowledgeBaseDeleted,
                ResourceType = "KnowledgeCategory",
                ResourceId = category.Id.ToString(),
                AppId = appId,
                Description = $"Category '{category.Name}' and {subtree.Count - 1} subcategories deleted",
                AccountId = currentUserId,
                OperatorName = currentUserId.ToString(),
                Result = "Success",
            });
        }

        return true;
    }

    public async Task<PagedResultDto<KnowledgeEntryDto>> GetKnowledgeEntriesAsync(Guid currentUserId, string appId, string? categoryCode, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, appId);

        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var categoryCodes = await ResolveCategoryScopeAsync(appId, categoryCode, cancellationToken);

        var query = _dbContext.KnowledgeEntries
            .AsNoTracking()
            .Include(x => x.EntryTags)
            .Where(x => x.AppId == appId);

        if (categoryCodes.Count > 0)
        {
            query = query.Where(x => categoryCodes.Contains(x.CategoryCode));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<KnowledgeEntryDto>
        {
            TotalCount = totalCount,
            Items = items.Select(MapEntry).ToList()
        };
    }

    public async Task<KnowledgeEntryDto?> GetKnowledgeEntryAsync(Guid currentUserId, string appId, Guid entryId, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, appId);

        var entry = await _dbContext.KnowledgeEntries
            .AsNoTracking()
            .Include(x => x.EntryTags)
            .FirstOrDefaultAsync(x => x.Id == entryId && x.AppId == appId, cancellationToken);

        return entry == null ? null : MapEntry(entry);
    }

    public Task<BatchOperationResultDto<KnowledgeEntryDto>> AddKnowledgeEntriesAsync(Guid currentUserId, BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken = default)
    {
        return CreateEntriesInternalAsync(currentUserId, dto, cancellationToken);
    }

    public Task<BatchOperationResultDto<KnowledgeEntryDto>> ImportKnowledgeEntriesAsync(Guid currentUserId, BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken = default)
    {
        return CreateEntriesInternalAsync(currentUserId, dto, cancellationToken);
    }

    public async Task<KnowledgeEntryDto?> UpdateKnowledgeEntryAsync(Guid currentUserId, Guid entryId, UpdateKnowledgeEntryDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        var entry = await _dbContext.KnowledgeEntries
            .Include(x => x.EntryTags)
            .FirstOrDefaultAsync(x => x.Id == entryId && x.AppId == dto.AppId, cancellationToken);

        if (entry == null)
        {
            return null;
        }

        // Check entry content size limit
        var maxEntrySize = await _identityClient.GetIntConfigAsync(currentUserId, "knowledgebase.max-entry-size", 5120);
        if (dto.Content?.Length > maxEntrySize)
            throw new InvalidOperationException($"单条知识内容超过大小限制（{maxEntrySize}字符），需要更大限制请联系管理员。");

        entry.Title = dto.Title.Trim();
        entry.Content = dto.Content;
        entry.Remark = dto.Remark?.Trim();
        entry.SegmentBuilderType = dto.SegmentBuilderType;
        ResetIndexStatus(entry);
        ReplaceTags(entry, dto.Tags);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await PublishIndexRefreshAsync(dto.AppId, KnowledgeIndexOperation.Upsert, new[] { entry.Id }, cancellationToken);
        return MapEntry(entry);
    }

    public async Task<BatchOperationResultDto<KnowledgeEntryDto>> ChangeKnowledgeEntryCategoryAsync(Guid currentUserId, ChangeKnowledgeEntryCategoryDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        var targetCategory = await _dbContext.KnowledgeCategories
            .FirstOrDefaultAsync(x => x.AppId == dto.AppId && x.Code == dto.TargetCategoryCode, cancellationToken)
            ?? throw new InvalidOperationException("Target category not found.");

        var distinctIds = dto.EntryIds.Distinct().ToList();
        var entries = await _dbContext.KnowledgeEntries
            .Include(x => x.EntryTags)
            .Where(x => x.AppId == dto.AppId && distinctIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        var result = new BatchOperationResultDto<KnowledgeEntryDto>();
        foreach (var entryId in distinctIds)
        {
            var entry = entries.FirstOrDefault(x => x.Id == entryId);
            if (entry == null)
            {
                result.FailedKeys.Add(entryId.ToString());
                continue;
            }

            entry.CategoryId = targetCategory.Id;
            entry.CategoryCode = targetCategory.Code;
            ResetIndexStatus(entry);
            result.SuccessItems.Add(MapEntry(entry));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        if (result.SuccessItems.Count > 0)
        {
            await PublishIndexRefreshAsync(dto.AppId, KnowledgeIndexOperation.MoveCategory, result.SuccessItems.Select(x => x.Id), cancellationToken);
        }

        return result;
    }

    public async Task<BatchOperationResultDto<Guid>> DeleteKnowledgeEntriesAsync(Guid currentUserId, DeleteKnowledgeEntriesDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        var result = new BatchOperationResultDto<Guid>();
        var distinctIds = dto.EntryIds.Distinct().ToList();
        var entries = await _dbContext.KnowledgeEntries
            .Where(x => x.AppId == dto.AppId && distinctIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        foreach (var entryId in distinctIds)
        {
            var entry = entries.FirstOrDefault(x => x.Id == entryId);
            if (entry == null)
            {
                result.FailedKeys.Add(entryId.ToString());
                continue;
            }

            _dbContext.KnowledgeEntries.Remove(entry);
            result.SuccessItems.Add(entryId);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        if (result.SuccessItems.Count > 0)
        {
            await PublishIndexRefreshAsync(dto.AppId, KnowledgeIndexOperation.Delete, result.SuccessItems, cancellationToken);

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "knowledgebase-service",
                    ActionType = AuditActionTypes.KnowledgeBaseDeleted,
                    ResourceType = "KnowledgeEntry",
                    Description = $"{result.SuccessItems.Count} knowledge entries deleted from app {dto.AppId}",
                    AppId = dto.AppId,
                    AccountId = currentUserId,
                    OperatorName = currentUserId.ToString(),
                    Result = "Success",
                });
            }
        }

        return result;
    }

    public async Task<int> RebuildKnowledgeIndexAsync(Guid currentUserId, RebuildKnowledgeIndexDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        var targetIds = await ResolveEntryIdsForRebuildAsync(dto, cancellationToken);
        if (targetIds.Count == 0)
        {
            return 0;
        }

        var entries = await _dbContext.KnowledgeEntries
            .Where(x => x.AppId == dto.AppId && targetIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        foreach (var entry in entries)
        {
            ResetIndexStatus(entry);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await PublishIndexRefreshAsync(dto.AppId, KnowledgeIndexOperation.Rebuild, targetIds, cancellationToken);
        return targetIds.Count;
    }

    public async Task<IReadOnlyCollection<string>> GetKnowledgeTagsAsync(Guid currentUserId, string appId, string? categoryCode, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, appId);

        var categoryCodes = await ResolveCategoryScopeAsync(appId, categoryCode, cancellationToken);
        var entryQuery = _dbContext.KnowledgeEntries
            .AsNoTracking()
            .Where(x => x.AppId == appId);

        if (categoryCodes.Count > 0)
        {
            entryQuery = entryQuery.Where(x => categoryCodes.Contains(x.CategoryCode));
        }

        var entryIds = entryQuery.Select(x => x.Id);

        return await _dbContext.KnowledgeEntryTags
            .AsNoTracking()
            .Where(x => x.AppId == appId && entryIds.Contains(x.KnowledgeEntryId))
            .Select(x => x.Value)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchKnowledgeAsync(Guid currentUserId, KnowledgeSearchRequestDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);
        return await SearchInternalCoreAsync(dto, cancellationToken);
    }

    public async Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchKnowledgeInternalAsync(KnowledgeSearchRequestDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureApplicationExistsAsync(dto.AppId);
        return await SearchInternalCoreAsync(dto, cancellationToken);
    }

    private async Task<BatchOperationResultDto<KnowledgeEntryDto>> CreateEntriesInternalAsync(Guid currentUserId, BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken)
    {
        await EnsureApplicationAccessAsync(currentUserId, dto.AppId);

        // Get max entry size limit from user configuration
        var maxEntrySize = await _identityClient.GetIntConfigAsync(currentUserId, "knowledgebase.max-entry-size", 5120);

        var categoryCodes = dto.Items.Select(x => x.CategoryCode).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var categories = await _dbContext.KnowledgeCategories
            .Where(x => x.AppId == dto.AppId && categoryCodes.Contains(x.Code))
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var result = new BatchOperationResultDto<KnowledgeEntryDto>();
        foreach (var item in dto.Items)
        {
            if (!categories.TryGetValue(item.CategoryCode, out var category))
            {
                result.FailedKeys.Add($"{item.Title} (分类未找到)");
                continue;
            }

            if (item.Content?.Length > maxEntrySize)
            {
                result.FailedKeys.Add($"{item.Title} (内容超出大小限制（{maxEntrySize} 字符），需要更大限制请联系管理员)");
                continue;
            }

            var entry = new KnowledgeEntry
            {
                Id = Guid.NewGuid(),
                AppId = dto.AppId,
                CategoryId = category.Id,
                CategoryCode = category.Code,
                Title = item.Title.Trim(),
                Content = item.Content,
                Remark = item.Remark?.Trim(),
                SegmentBuilderType = item.SegmentBuilderType,
                UpdatedAt = DateTime.UtcNow
            };
            ResetIndexStatus(entry);
            ReplaceTags(entry, item.Tags);

            _dbContext.KnowledgeEntries.Add(entry);
            result.SuccessItems.Add(MapEntry(entry));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        if (result.SuccessItems.Count > 0)
        {
            await PublishIndexRefreshAsync(dto.AppId, KnowledgeIndexOperation.Upsert, result.SuccessItems.Select(x => x.Id), cancellationToken);

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "knowledgebase-service",
                    ActionType = AuditActionTypes.KnowledgeBaseCreated,
                    ResourceType = "KnowledgeEntry",
                    Description = $"{result.SuccessItems.Count} knowledge entries created in app {dto.AppId}",
                    AppId = dto.AppId,
                    AccountId = currentUserId,
                    OperatorName = currentUserId.ToString(),
                    Result = "Success",
                });
            }
        }

        return result;
    }

    private async Task<IReadOnlyCollection<KnowledgeSearchResultDto>> SearchInternalCoreAsync(KnowledgeSearchRequestDto dto, CancellationToken cancellationToken)
    {
        var categoryCodes = await ResolveCategoryScopeAsync(dto.AppId, dto.CategoryCode, cancellationToken);

        if (_knowledgeVectorIndexService.IsEnabled && !string.IsNullOrWhiteSpace(dto.Query))
        {
            var vectorResults = await _knowledgeVectorIndexService.SearchAsync(dto, categoryCodes, cancellationToken);
            if (vectorResults.Count > 0)
            {
                return vectorResults;
            }
        }

        var queryText = dto.Query.Trim();
        var top = Math.Clamp(dto.Top, 1, 50);
        var query = _dbContext.KnowledgeEntries
            .AsNoTracking()
            .Include(x => x.EntryTags)
            .Where(x => x.AppId == dto.AppId);

        if (categoryCodes.Count > 0)
        {
            query = query.Where(x => categoryCodes.Contains(x.CategoryCode));
        }

        if (!string.IsNullOrWhiteSpace(queryText))
        {
            query = query.Where(x =>
                EF.Functions.ILike(x.Title, $"%{queryText}%") ||
                EF.Functions.ILike(x.Content, $"%{queryText}%") ||
                (x.Remark != null && EF.Functions.ILike(x.Remark, $"%{queryText}%")));
        }

        var normalizedTags = NormalizeTags(dto.Tags);
        foreach (var tag in normalizedTags)
        {
            var normalizedTag = tag;
            query = query.Where(x => x.EntryTags.Any(t => t.NormalizedValue == normalizedTag));
        }

        var entries = await query
            .OrderByDescending(x => x.UpdatedAt)
            .Take(top)
            .ToListAsync(cancellationToken);

        return entries.Select(x => new KnowledgeSearchResultDto
        {
            EntryId = x.Id,
            AppId = x.AppId,
            CategoryCode = x.CategoryCode,
            Title = x.Title,
            Remark = x.Remark,
            Tags = x.EntryTags.Select(t => t.Value).ToList(),
            Snippet = BuildSnippet(x.Content),
            Score = 0,
            IndexStatus = x.IndexStatus,
            UpdatedAt = x.UpdatedAt
        }).ToList();
    }

    private async Task EnsureApplicationAccessAsync(Guid currentUserId, string appId)
    {
        var access = await _applicationsClient.GetAccessAsync(appId, currentUserId);
        if (access == null || !access.IsEnabled || !access.HasAccess)
        {
            throw new InvalidOperationException("Application access denied.");
        }
    }

    private async Task EnsureApplicationExistsAsync(string appId)
    {
        var access = await _applicationsClient.GetAccessAsync(appId, null);
        if (access == null || !access.IsEnabled)
        {
            throw new InvalidOperationException("Application not found or disabled.");
        }
    }

    private async Task<List<string>> ResolveCategoryScopeAsync(string appId, string? categoryCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(categoryCode))
        {
            return new List<string>();
        }

        var category = await _dbContext.KnowledgeCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppId == appId && x.Code == categoryCode, cancellationToken)
            ?? throw new InvalidOperationException("Category not found.");

        return await _dbContext.KnowledgeCategories
            .AsNoTracking()
            .Where(x => x.AppId == appId && (x.HierarchyCode == category.HierarchyCode || x.HierarchyCode.StartsWith(category.HierarchyCode + ",")))
            .Select(x => x.Code)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<Guid>> ResolveEntryIdsForRebuildAsync(RebuildKnowledgeIndexDto dto, CancellationToken cancellationToken)
    {
        var entryIds = dto.EntryIds.Distinct().ToList();
        if (!string.IsNullOrWhiteSpace(dto.CategoryCode))
        {
            var categoryCodes = await ResolveCategoryScopeAsync(dto.AppId, dto.CategoryCode, cancellationToken);
            var categoryEntryIds = await _dbContext.KnowledgeEntries
                .Where(x => x.AppId == dto.AppId && categoryCodes.Contains(x.CategoryCode))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            entryIds = entryIds.Union(categoryEntryIds).ToList();
        }

        return entryIds;
    }

    private void ReplaceTags(KnowledgeEntry entry, IEnumerable<string>? tags)
    {
        entry.EntryTags.Clear();
        foreach (var tag in NormalizeTags(tags))
        {
            entry.EntryTags.Add(new KnowledgeEntryTag
            {
                Id = Guid.NewGuid(),
                KnowledgeEntryId = entry.Id,
                AppId = entry.AppId,
                Value = tag,
                NormalizedValue = tag.ToLowerInvariant()
            });
        }
    }

    private static List<string> NormalizeTags(IEnumerable<string>? tags)
    {
        return (tags ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? GetLastHierarchySegment(string? hierarchyCode)
    {
        if (string.IsNullOrWhiteSpace(hierarchyCode))
        {
            return null;
        }

        return hierarchyCode.Split(',', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
    }

    private static int GetHierarchyDepth(string? hierarchyCode)
    {
        if (string.IsNullOrWhiteSpace(hierarchyCode))
        {
            return 0;
        }

        return hierarchyCode.Split(',', StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private static void ResetIndexStatus(KnowledgeEntry entry)
    {
        entry.IndexStatus = IndexUpdateStatus.Pending;
        entry.IndexErrorMessage = null;
        entry.UpdatedAt = DateTime.UtcNow;
    }

    private async Task PublishIndexRefreshAsync(string appId, KnowledgeIndexOperation operation, IEnumerable<Guid> entryIds, CancellationToken cancellationToken)
    {
        if (_eventBus == null)
        {
            return;
        }

        var ids = entryIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return;
        }

        await _eventBus.PublishAsync(new KnowledgeIndexRefreshIntegrationEvent
        {
            AppId = appId,
            Operation = operation,
            EntryIds = ids
        });
    }

    private static KnowledgeCategoryDto MapCategory(KnowledgeCategory category)
    {
        return new KnowledgeCategoryDto
        {
            Id = category.Id,
            AppId = category.AppId,
            Code = category.Code,
            Name = category.Name,
            HierarchyCode = category.HierarchyCode,
            ParentHierarchyCode = category.ParentHierarchyCode,
            Description = category.Description,
            UpdatedAt = category.UpdatedAt
        };
    }

    private static KnowledgeEntryDto MapEntry(KnowledgeEntry entry)
    {
        return new KnowledgeEntryDto
        {
            Id = entry.Id,
            AppId = entry.AppId,
            CategoryId = entry.CategoryId,
            CategoryCode = entry.CategoryCode,
            Title = entry.Title,
            Content = entry.Content,
            Remark = entry.Remark,
            Tags = entry.EntryTags.Select(x => x.Value).ToList(),
            IndexStatus = entry.IndexStatus,
            IndexErrorMessage = entry.IndexErrorMessage,
            SegmentBuilderType = entry.SegmentBuilderType,
            UpdatedAt = entry.UpdatedAt
        };
    }

    private static string BuildSnippet(string content)
    {
        if (content.Length <= 200)
        {
            return content;
        }

        return content[..200];
    }
}
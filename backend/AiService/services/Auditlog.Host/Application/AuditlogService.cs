using Auditlog.Host.Application.Dtos;
using Auditlog.Host.Domain.Entities;
using Auditlog.Host.Infrastructure.Data;
using Frameworks.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Auditlog.Host.Application;

public class AuditlogService : IAuditlogService
{
    private readonly AuditlogDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public AuditlogService(AuditlogDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<PagedResultDto<AuditLogEntryDto>> QueryAsync(AuditLogQueryDto query)
    {
        var q = _dbContext.AuditLogEntries.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.ServiceName))
            q = q.Where(e => e.ServiceName == query.ServiceName);
        if (!string.IsNullOrWhiteSpace(query.ActionType))
            q = q.Where(e => e.ActionType == query.ActionType);
        if (!string.IsNullOrWhiteSpace(query.ResourceType))
            q = q.Where(e => e.ResourceType == query.ResourceType);
        if (!string.IsNullOrWhiteSpace(query.Result))
            q = q.Where(e => e.Result == query.Result);
        if (!string.IsNullOrWhiteSpace(query.AppId))
            q = q.Where(e => e.AppId == query.AppId);
        if (query.TargetUserId.HasValue)
            q = q.Where(e => e.TargetUserId == query.TargetUserId.Value);
        if (query.StartTime.HasValue)
            q = q.Where(e => e.ActionTime >= query.StartTime.Value);
        if (query.EndTime.HasValue)
            q = q.Where(e => e.ActionTime <= query.EndTime.Value);

        // Self-scope: restrict to current user's own actions + their owned apps
        if (query.SelfScope && _currentUser.IsAuthenticated)
        {
            var userId = _currentUser.Id;

            if (query.OwnedAppIds?.Count > 0)
            {
                var ownedAppIds = query.OwnedAppIds;
                q = q.Where(e => e.AccountId == userId ||
                    (e.AppId != null && ownedAppIds.Contains(e.AppId)));
            }
            else
            {
                q = q.Where(e => e.AccountId == userId);
            }
        }
        else if (query.AccountId.HasValue)
        {
            q = q.Where(e => e.AccountId == query.AccountId.Value);
        }

        var totalCount = await q.CountAsync();

        var items = await q
            .OrderByDescending(e => e.ActionTime)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(e => new AuditLogEntryDto
            {
                Id = e.Id,
                AccountId = e.AccountId,
                CustomerId = e.CustomerId,
                OperatorName = e.OperatorName,
                OperatorSource = e.OperatorSource,
                TargetUserId = e.TargetUserId,
                ResourceType = e.ResourceType,
                ResourceId = e.ResourceId,
                ServiceName = e.ServiceName,
                ActionType = e.ActionType,
                Result = e.Result,
                ActionTime = e.ActionTime,
                Description = e.Description,
                Remarks = e.Remarks,
                Detail = e.Detail,
                ClientIp = e.ClientIp,
                UserAgent = e.UserAgent,
                CorrelationId = e.CorrelationId,
                TenantId = e.TenantId,
                AppId = e.AppId,
                DurationMs = e.DurationMs,
                CreatedAt = e.CreatedAt,
                OperatorId = e.OperatorId,
            })
            .ToListAsync();

        return new PagedResultDto<AuditLogEntryDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
        };
    }

    public async Task<AuditLogEntryDto?> GetByIdAsync(Guid id)
    {
        var entry = await _dbContext.AuditLogEntries.FindAsync(id);
        if (entry == null) return null;

        return MapToDto(entry);
    }

    public async Task<AuditLogEntryDto> CreateAsync(CreateAuditLogDto dto)
    {
        var entity = new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            ServiceName = dto.ServiceName,
            ActionType = dto.ActionType,
            ResourceType = dto.ResourceType,
            ResourceId = dto.ResourceId,
            Description = dto.Description,
            AccountId = dto.AccountId,
            TargetUserId = dto.TargetUserId,
            OperatorId = dto.OperatorId,
            CustomerId = dto.CustomerId,
            OperatorName = dto.OperatorName,
            OperatorSource = dto.OperatorSource,
            Detail = dto.Detail,
            ClientIp = dto.ClientIp,
            UserAgent = dto.UserAgent,
            Result = dto.Result,
            Remarks = dto.Remarks,
            CorrelationId = dto.CorrelationId,
            TenantId = dto.TenantId,
            AppId = dto.AppId,
            DurationMs = dto.DurationMs,
            ActionTime = dto.ActionTime ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        };

        _dbContext.AuditLogEntries.Add(entity);
        await _dbContext.SaveChangesAsync();

        return MapToDto(entity);
    }

    private static AuditLogEntryDto MapToDto(AuditLogEntry e) => new()
    {
        Id = e.Id,
        AccountId = e.AccountId,
        CustomerId = e.CustomerId,
        OperatorName = e.OperatorName,
        OperatorSource = e.OperatorSource,
        TargetUserId = e.TargetUserId,
        ResourceType = e.ResourceType,
        ResourceId = e.ResourceId,
        ServiceName = e.ServiceName,
        ActionType = e.ActionType,
        Result = e.Result,
        ActionTime = e.ActionTime,
        Description = e.Description,
        Remarks = e.Remarks,
        Detail = e.Detail,
        ClientIp = e.ClientIp,
        UserAgent = e.UserAgent,
        CorrelationId = e.CorrelationId,
        TenantId = e.TenantId,
        AppId = e.AppId,
        DurationMs = e.DurationMs,
        CreatedAt = e.CreatedAt,
        OperatorId = e.OperatorId,
    };
}

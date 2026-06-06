using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Entities;
using Agents.Host.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Agents.Host.Application;

public class ModelProviderService : IModelProviderService
{
    private readonly AgentsDbContext _dbContext;

    public ModelProviderService(AgentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResultDto<ModelProviderDto>> GetListAsync(string? appId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ModelProviders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(appId))
        {
            query = query.Where(x => x.AppId == appId);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ModelProviderDto
            {
                Id = x.Id,
                AppId = x.AppId,
                ProviderName = x.ProviderName,
                ProviderCode = x.ProviderCode,
                ProviderType = x.ProviderType,
                ConfigContent = x.ConfigContent,
                IsEnabled = x.IsEnabled,
                CreatedAtUtc = x.CreatedAtUtc,
                UpdatedAtUtc = x.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ModelProviderDto>
        {
            TotalCount = totalCount,
            Items = items
        };
    }

    public async Task<ModelProviderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ModelProviders.FindAsync([id], cancellationToken);
        return entity == null ? null : MapToDto(entity);
    }

    public async Task<ModelProviderDto?> CreateAsync(CreateModelProviderPayload payload, CancellationToken cancellationToken = default)
    {
        var entity = ModelProvider.Create(
            payload.AppId,
            payload.ProviderName,
            payload.ProviderCode,
            payload.ProviderType,
            payload.ConfigContent);

        _dbContext.ModelProviders.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ModelProviderDto?> UpdateAsync(Guid id, UpdateModelProviderPayload payload, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ModelProviders.FindAsync([id], cancellationToken);
        if (entity == null) return null;

        entity.UpdateInfo(payload.ProviderName, payload.ProviderCode, payload.ProviderType, payload.ConfigContent);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ModelProviders.FindAsync([id], cancellationToken);
        if (entity == null) return false;

        if (entity.IsEnabled)
        {
            throw new InvalidOperationException("Cannot delete an enabled model provider. Disable it first.");
        }

        _dbContext.ModelProviders.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ChangeStatusAsync(Guid id, bool enable, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ModelProviders.FindAsync([id], cancellationToken);
        if (entity == null) return false;

        if (enable)
        {
            // Disable all other enabled providers for the same app
            var enabledProviders = await _dbContext.ModelProviders
                .Where(x => x.AppId == entity.AppId && x.IsEnabled && x.Id != id)
                .ToListAsync(cancellationToken);

            foreach (var provider in enabledProviders)
            {
                provider.Disable();
            }

            entity.Enable();
        }
        else
        {
            entity.Disable();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ModelProviderDto?> GetEnabledProviderAsync(string appId, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ModelProviders
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppId == appId && x.IsEnabled, cancellationToken);

        return entity == null ? null : MapToDto(entity);
    }

    private static ModelProviderDto MapToDto(ModelProvider entity)
    {
        return new ModelProviderDto
        {
            Id = entity.Id,
            AppId = entity.AppId,
            ProviderName = entity.ProviderName,
            ProviderCode = entity.ProviderCode,
            ProviderType = entity.ProviderType,
            ConfigContent = entity.ConfigContent,
            IsEnabled = entity.IsEnabled,
            CreatedAtUtc = entity.CreatedAtUtc,
            UpdatedAtUtc = entity.UpdatedAtUtc
        };
    }
}

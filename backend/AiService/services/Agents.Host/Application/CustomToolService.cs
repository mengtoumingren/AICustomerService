using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Entities;
using Agents.Host.Events;
using Agents.Host.Infrastructure.Data;
using Applications.InternalClient;
using Applications.InternalClient.Models;
using Identity.InternalClient;
using Frameworks.EventBus.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Agents.Host.Application;

public class CustomToolService : ICustomToolService
{
    private readonly AgentsDbContext _dbContext;
    private readonly IBroadcastEventBus _broadcastEventBus;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IIdentityInternalClient _identityClient;
    private readonly string _storagePath;

    public CustomToolService(AgentsDbContext dbContext, IBroadcastEventBus broadcastEventBus, IApplicationsInternalClient applicationsClient, IIdentityInternalClient identityClient, IOptions<Options.ToolPackageOptions> options)
    {
        _dbContext = dbContext;
        _broadcastEventBus = broadcastEventBus;
        _applicationsClient = applicationsClient;
        _identityClient = identityClient;
        _storagePath = options.Value.StoragePath;
    }

    public async Task<PagedResultDto<CustomToolDto>> GetListAsync(string? appId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _dbContext.CustomTools.AsQueryable();

        if (!string.IsNullOrWhiteSpace(appId))
        {
            query = query.Where(x => x.AppId == appId);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CustomToolDto
            {
                Id = x.Id,
                AppId = x.AppId,
                Name = x.Name,
                Description = x.Description,
                PackageFileName = x.PackageFileName,
                EntryDllName = x.EntryDllName,
                Version = x.Version,
                IsEnabled = x.IsEnabled,
                CreatedAtUtc = x.CreatedAtUtc,
                UpdatedAtUtc = x.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new PagedResultDto<CustomToolDto>
        {
            TotalCount = totalCount,
            Items = items
        };
    }

    public async Task<CustomToolDto?> CreateAsync(CreateCustomToolPayload payload, byte[] packageFile, string packageFileName, CancellationToken cancellationToken)
    {
        // Check custom tool quota
        var access = await _applicationsClient.GetAccessAsync(payload.AppId, null);
        if (access == null || !access.IsEnabled)
            throw new InvalidOperationException("应用不存在或已禁用。");

        var maxTools = await _identityClient.GetIntConfigAsync(access.OwnerAccountId, "agents.max-custom-tools", 0);
        if (maxTools == 0)
            throw new InvalidOperationException("系统未开放自定义工具上传功能，需要更大限制请联系管理员。");

        var currentCount = await _dbContext.CustomTools
            .CountAsync(x => x.AppId == payload.AppId, cancellationToken);
        if (currentCount >= maxTools)
            throw new InvalidOperationException($"已达到自定义工具数量上限（{maxTools}个），需要更大限制请联系管理员。");

        var entity = CustomTool.Create(payload.AppId, payload.Name, payload.Description, packageFileName, payload.EntryDllName, payload.Version);

        _dbContext.CustomTools.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await SavePackageFileAsync(entity.Id, packageFile, packageFileName);

        await _broadcastEventBus.PublishAsync(new CustomToolAddedIntegrationEvent
        {
            ToolId = entity.Id,
            AppId = entity.AppId,
            Version = entity.Version
        });

        return MapToDto(entity);
    }

    public async Task<CustomToolDto?> UpdateInfoAsync(Guid id, UpdateCustomToolInfoPayload payload, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.CustomTools.FindAsync([id], cancellationToken);
        if (entity == null) return null;

        entity.UpdateInfo(payload.Name, payload.Description);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<CustomToolDto?> UpdatePackageAsync(Guid id, UpdateCustomToolPackagePayload payload, byte[] packageFile, string packageFileName, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.CustomTools.FindAsync([id], cancellationToken);
        if (entity == null) return null;

        var oldVersion = entity.Version;

        entity.UpdatePackage(packageFileName, payload.EntryDllName, payload.Version);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Delete old package file
        DeletePackageFile(id, oldVersion, packageFileName);
        // Save new package file
        await SavePackageFileAsync(id, packageFile, packageFileName);

        await _broadcastEventBus.PublishAsync(new CustomToolUpdatedIntegrationEvent
        {
            ToolId = entity.Id,
            AppId = entity.AppId,
            NewVersion = entity.Version
        });

        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.CustomTools.FindAsync([id], cancellationToken);
        if (entity == null) return false;

        _dbContext.CustomTools.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Delete all version directories
        var toolDir = GetToolStorageDirectory(id);
        if (Directory.Exists(toolDir))
        {
            Directory.Delete(toolDir, recursive: true);
        }

        await _broadcastEventBus.PublishAsync(new CustomToolDeletedIntegrationEvent
        {
            ToolId = entity.Id,
            AppId = entity.AppId
        });

        return true;
    }

    public async Task<bool> ChangeStatusAsync(Guid id, bool enable, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.CustomTools.FindAsync([id], cancellationToken);
        if (entity == null) return false;

        if (enable)
        {
            entity.Enable();
        }
        else
        {
            entity.Disable();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (enable)
        {
            await _broadcastEventBus.PublishAsync(new CustomToolEnabledIntegrationEvent
            {
                ToolId = entity.Id,
                AppId = entity.AppId,
                Version = entity.Version
            });
        }
        else
        {
            await _broadcastEventBus.PublishAsync(new CustomToolDisabledIntegrationEvent
            {
                ToolId = entity.Id,
                AppId = entity.AppId
            });
        }

        return true;
    }

    private async Task SavePackageFileAsync(Guid toolId, byte[] fileContent, string packageFileName)
    {
        var dir = Path.Combine(_storagePath, toolId.ToString());
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, packageFileName);
        await File.WriteAllBytesAsync(filePath, fileContent);
    }

    private void DeletePackageFile(Guid toolId, string version, string packageFileName)
    {
        var dir = Path.Combine(_storagePath, toolId.ToString());
        var filePath = Path.Combine(dir, packageFileName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }

    private static string GetToolStorageDirectory(Guid toolId)
    {
        return Path.Combine(AppContext.BaseDirectory, "ToolPackageStorage", toolId.ToString());
    }

    private static CustomToolDto MapToDto(CustomTool entity)
    {
        return new CustomToolDto
        {
            Id = entity.Id,
            AppId = entity.AppId,
            Name = entity.Name,
            Description = entity.Description,
            PackageFileName = entity.PackageFileName,
            EntryDllName = entity.EntryDllName,
            Version = entity.Version,
            IsEnabled = entity.IsEnabled,
            CreatedAtUtc = entity.CreatedAtUtc,
            UpdatedAtUtc = entity.UpdatedAtUtc
        };
    }
}

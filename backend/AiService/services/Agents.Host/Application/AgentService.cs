using Agents.Host.Application.Dtos;
using Agents.Host.Application.Tools;
using Agents.Host.Domain.Entities;
using Agents.Host.Domain.Enums;
using Agents.Host.Infrastructure.Data;
using Applications.InternalClient;
using Applications.InternalClient.Models;
using Identity.InternalClient;
using Frameworks.AgentToolAbstractions;
using Frameworks.Redis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.EntityFrameworkCore;

namespace Agents.Host.Application;

public class AgentService : IAgentService
{
    private readonly IConfiguration _configuration;
    private readonly AgentsDbContext _context;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IIdentityInternalClient _identityClient;
    private readonly AgentToolRegistry _toolRegistry;
    private readonly IDistributedCache _distributedCache;

    private static readonly DistributedCacheEntryOptions AgentToolVariableCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    public AgentService(
        IConfiguration configuration,
        AgentsDbContext context,
        IApplicationsInternalClient applicationsClient,
        IIdentityInternalClient identityClient,
        AgentToolRegistry toolRegistry,
        IDistributedCache distributedCache)
    {
        _configuration = configuration;
        _context = context;
        _applicationsClient = applicationsClient;
        _identityClient = identityClient;
        _toolRegistry = toolRegistry;
        _distributedCache = distributedCache;
    }

    public Task<AgentInitializationStatusDto> GetInitializationStatusAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dto = new AgentInitializationStatusDto
        {
            ServiceName = _configuration["Consul:ServiceName"] ?? _configuration["ServiceAuth:ServiceName"] ?? "agents-service",
            HasDatabaseConfigured = !string.IsNullOrWhiteSpace(_configuration.GetConnectionString("DefaultConnection")),
            HasJwtConfigured = !string.IsNullOrWhiteSpace(_configuration["Jwt:SecretKey"]),
            HasServiceAuthConfigured = !string.IsNullOrWhiteSpace(_configuration["ServiceAuth:SecretKey"]),
            HasGatewayConfigured = !string.IsNullOrWhiteSpace(_configuration["RemoteServices:GatewayUrl"]),
            HasEventBusConfigured = !string.IsNullOrWhiteSpace(_configuration["EventBus:SubscriptionClientName"]),
            TimestampUtc = DateTime.UtcNow
        };

        return Task.FromResult(dto);
    }

    public Task<AgentWorkspaceDto> GetWorkspaceAsync(Guid currentUserId, string currentAccount, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dto = new AgentWorkspaceDto
        {
            CurrentUserId = currentUserId,
            CurrentAccount = currentAccount,
            ServiceName = _configuration["Consul:ServiceName"] ?? "agents-service",
            GatewayUrl = _configuration["RemoteServices:GatewayUrl"],
            TimestampUtc = DateTime.UtcNow
        };

        return Task.FromResult(dto);
    }

    public Task<IReadOnlyCollection<ToolDescriptorDto>> GetToolsAsync(string? appId = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyCollection<ToolDescriptorDto> result = _toolRegistry
            .GetTools()
            .Where(x => appId == null || x.AppId == null || x.AppId == appId)
            .Select(x => new ToolDescriptorDto
            {
                Name = x.Name,
                Description = x.Description,
                InputDescription = x.InputDescription
                    ,
                    Scope = x.Scope switch
                    {
                        AgentToolScope.Customer => "Customer",
                        AgentToolScope.Agent => "Agent",
                        AgentToolScope.All => "All",
                        _ => "None"
                    },
                    Parameters = x.Parameters.Select(p => new ToolParameterDto
                    {
                        Name = p.Name,
                        TypeName = p.TypeName,
                        Description = p.Description,
                        IsRequired = p.IsRequired
                    }).ToArray()
            })
            .ToArray();

        return Task.FromResult(result);
    }

    public async Task<ToolExecutionResultDto> ExecuteToolAsync(ExecuteToolRequestDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var access = await _applicationsClient.GetAccessAsync(dto.AppId, dto.RequesterAccountId);
        if (access == null || !access.IsEnabled || (dto.RequesterAccountId.HasValue && !access.HasAccess))
        {
            return new ToolExecutionResultDto
            {
                Success = false,
                ErrorMessage = "Application access validation failed."
            };
        }

        var toolVariables = await GetAgentToolVariableLookupAsync(dto.AppId, cancellationToken);

        var result = await _toolRegistry.ExecuteAsync(
            dto.ToolName,
            new AgentToolContext
            {
                AppId = dto.AppId,
                RequesterAccountId = dto.RequesterAccountId,
                Account = dto.Account,
                ExternalPlatform = dto.ExternalPlatform,
                ExternalUserId = dto.ExternalUserId,
                AgentToolVariables = toolVariables,
                ExtensionData = dto.ExtensionParams != null
                    ? new Dictionary<string, string>(dto.ExtensionParams, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            },
            dto.Parameters,
            cancellationToken);

        return new ToolExecutionResultDto
        {
            Success = result.Success,
            Content = result.Content,
            Data = result.Data,
            ErrorMessage = result.ErrorMessage
        };
    }

    public async Task<IReadOnlyCollection<AgentToolVariableDto>> GetAgentToolVariablesAsync(Guid requesterAccountId, string appId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await CanManageApplicationAsync(appId, requesterAccountId))
        {
            return Array.Empty<AgentToolVariableDto>();
        }

        var items = await GetAgentToolVariablesForExecutionAsync(appId, cancellationToken);

        foreach (var item in items.Where(x => x.IsConfidential))
        {
            item.Value = string.Empty;
        }

        return items;
    }

    public async Task<IReadOnlyCollection<AgentToolVariableDto>> GetAgentToolVariablesForExecutionAsync(string appId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(appId))
        {
            return Array.Empty<AgentToolVariableDto>();
        }

        var cacheKey = BuildAgentToolVariableCacheKey(appId);
        var cached = await _distributedCache.GetJsonAsync<List<AgentToolVariableDto>>(cacheKey, cancellationToken: cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var items = await _context.AgentToolVariables
            .AsNoTracking()
            .Where(x => x.AppId == appId)
            .OrderBy(x => x.Name)
            .Select(x => MapAgentToolVariable(x))
            .ToListAsync(cancellationToken);

        await _distributedCache.SetJsonAsync(cacheKey, items, AgentToolVariableCacheOptions, cancellationToken: cancellationToken);
        return items;
    }

    public async Task<AgentToolVariableDto?> CreateAgentToolVariableAsync(Guid requesterAccountId, string appId, CreateAgentToolVariableDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await CanManageApplicationAsync(appId, requesterAccountId))
        {
            return null;
        }

        var name = dto.Name.Trim();
        var exists = await _context.AgentToolVariables.AnyAsync(x => x.AppId == appId && x.Name == name, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException($"A tool variable with the name '{name}' already exists in this application.");
        }

        var entity = AgentToolVariable.Create(appId, dto.Name, dto.Value, dto.Description, dto.IsConfidential);
        _context.AgentToolVariables.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        await InvalidateAgentToolVariableCacheAsync(appId, cancellationToken);
        return MapAgentToolVariable(entity);
    }

    public async Task<AgentToolVariableDto?> UpdateAgentToolVariableAsync(Guid requesterAccountId, Guid variableId, UpdateAgentToolVariableDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entity = await _context.AgentToolVariables.FirstOrDefaultAsync(x => x.Id == variableId, cancellationToken);
        if (entity == null || !await CanManageApplicationAsync(entity.AppId, requesterAccountId))
        {
            return null;
        }

        var name = dto.Name.Trim();
        var duplicate = await _context.AgentToolVariables.AnyAsync(
            x => x.AppId == entity.AppId && x.Id != entity.Id && x.Name == name,
            cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException($"A tool variable with the name '{name}' already exists in this application.");
        }

        if (entity.IsConfidential && string.IsNullOrWhiteSpace(dto.Value))
        {
            entity.Update(dto.Name, entity.Value, dto.Description, dto.IsConfidential);
        }
        else
        {
            entity.Update(dto.Name, dto.Value, dto.Description, dto.IsConfidential);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await InvalidateAgentToolVariableCacheAsync(entity.AppId, cancellationToken);
        return MapAgentToolVariable(entity);
    }

    public async Task<bool> DeleteAgentToolVariableAsync(Guid requesterAccountId, Guid variableId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entity = await _context.AgentToolVariables.FirstOrDefaultAsync(x => x.Id == variableId, cancellationToken);
        if (entity == null || !await CanManageApplicationAsync(entity.AppId, requesterAccountId))
        {
            return false;
        }

        _context.AgentToolVariables.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        await InvalidateAgentToolVariableCacheAsync(entity.AppId, cancellationToken);
        return true;
    }

    public async Task<PagedResultDto<SkillSummaryDto>> GetSkillsAsync(Guid requesterAccountId, string appId, AgentSkillScope? scope, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        if (!await CanReadApplicationAsync(appId, requesterAccountId))
        {
            return new PagedResultDto<SkillSummaryDto>();
        }

        var query = _context.AgentSkills
            .AsNoTracking()
            .Where(x => x.AppId == appId);

        if (scope.HasValue)
        {
            var skillScope = scope.Value;
            query = query.Where(x => (x.AvailableScopes & skillScope) != AgentSkillScope.None);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new SkillSummaryDto
            {
                Id = x.Id,
                AppId = x.AppId,
                Name = x.Name,
                Description = x.Description,
                Status = x.Status,
                AvailableScopes = x.AvailableScopes,
                UpdatedAtUtc = x.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new PagedResultDto<SkillSummaryDto>
        {
            TotalCount = totalCount,
            Items = items
        };
    }

    public async Task<SkillDto?> GetSkillAsync(Guid requesterAccountId, Guid skillId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var skill = await _context.AgentSkills
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == skillId, cancellationToken);

        if (skill == null || !await CanReadApplicationAsync(skill.AppId, requesterAccountId))
        {
            return null;
        }

        return MapSkill(skill);
    }

    public async Task<SkillDto?> CreateSkillAsync(Guid requesterAccountId, string appId, CreateSkillDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await CanManageApplicationAsync(appId, requesterAccountId))
        {
            return null;
        }

        // Check skill quota
        var ownerAccess = await _applicationsClient.GetAccessAsync(appId, null);
        if (ownerAccess != null)
        {
            var maxSkills = await _identityClient.GetIntConfigAsync(ownerAccess.OwnerAccountId, "agents.max-skills", 10);
            var currentCount = await _context.AgentSkills
                .CountAsync(x => x.AppId == appId, cancellationToken);
            if (currentCount >= maxSkills)
                throw new InvalidOperationException($"已达到技能数量上限（{maxSkills}个），需要更大限制请联系管理员。");
        }

        var exists = await _context.AgentSkills.AnyAsync(x => x.AppId == appId && x.Name == dto.Name.Trim(), cancellationToken);
        if (exists)
        {
            throw new Exception($"A skill with the name '{dto.Name}' already exists in this application.");
        }

        var skill = AgentSkill.Create(appId, dto.Name, dto.Description, dto.Content, dto.AvailableScopes);
        _context.AgentSkills.Add(skill);
        await _context.SaveChangesAsync(cancellationToken);
        return MapSkill(skill);
    }

    public async Task<SkillDto?> UpdateSkillAsync(Guid requesterAccountId, Guid skillId, UpdateSkillDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var skill = await _context.AgentSkills.FirstOrDefaultAsync(x => x.Id == skillId, cancellationToken);
        if (skill == null || !await CanManageApplicationAsync(skill.AppId, requesterAccountId))
        {
            return null;
        }

        var duplicate = await _context.AgentSkills.AnyAsync(x => x.AppId == skill.AppId && x.Id != skillId && x.Name == dto.Name.Trim(), cancellationToken);
        if (duplicate)
        {
            return null;
        }

        skill.UpdateInfo(dto.Name, dto.Description, dto.Content, dto.AvailableScopes);
        await _context.SaveChangesAsync(cancellationToken);
        return MapSkill(skill);
    }

    public async Task<bool> DeleteSkillAsync(Guid requesterAccountId, Guid skillId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var skill = await _context.AgentSkills.FirstOrDefaultAsync(x => x.Id == skillId, cancellationToken);
        if (skill == null || !await CanManageApplicationAsync(skill.AppId, requesterAccountId))
        {
            return false;
        }

        _context.AgentSkills.Remove(skill);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ChangeSkillStatusAsync(Guid requesterAccountId, Guid skillId, bool enable, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var skill = await _context.AgentSkills.FirstOrDefaultAsync(x => x.Id == skillId, cancellationToken);
        if (skill == null || !await CanManageApplicationAsync(skill.AppId, requesterAccountId))
        {
            return false;
        }

        if (enable)
        {
            skill.Enable();
        }
        else
        {
            skill.Disable();
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyCollection<SkillDto>> GetEnabledSkillsAsync(string appId, AgentSkillScope scope, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var skills = await _context.AgentSkills
            .AsNoTracking()
            .Where(x => x.AppId == appId && x.Status == AgentSkillStatus.Enabled && (x.AvailableScopes & scope) != AgentSkillScope.None)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

        return skills.Select(MapSkill).ToArray();
    }

    private async Task<bool> CanReadApplicationAsync(string appId, Guid requesterAccountId)
    {
        var access = await _applicationsClient.GetAccessAsync(appId, requesterAccountId);
        return access is { IsEnabled: true, HasAccess: true };
    }

    private async Task<bool> CanManageApplicationAsync(string appId, Guid requesterAccountId)
    {
        var access = await _applicationsClient.GetAccessAsync(appId, requesterAccountId);
        return access is { IsEnabled: true, HasAccess: true, IsOwner: true };
    }

    private static SkillDto MapSkill(AgentSkill skill)
    {
        return new SkillDto
        {
            Id = skill.Id,
            AppId = skill.AppId,
            Name = skill.Name,
            Description = skill.Description,
            Content = skill.Content,
            Status = skill.Status,
            AvailableScopes = skill.AvailableScopes,
            CreatedAtUtc = skill.CreatedAtUtc,
            UpdatedAtUtc = skill.UpdatedAtUtc
        };
    }

    private static AgentToolVariableDto MapAgentToolVariable(AgentToolVariable entity)
    {
        return new AgentToolVariableDto
        {
            Id = entity.Id,
            AppId = entity.AppId,
            Name = entity.Name,
            Value = entity.Value,
            Description = entity.Description,
            IsConfidential = entity.IsConfidential,
            CreatedAtUtc = entity.CreatedAtUtc,
            UpdatedAtUtc = entity.UpdatedAtUtc
        };
    }

    private async Task<IReadOnlyDictionary<string, string>> GetAgentToolVariableLookupAsync(string appId, CancellationToken cancellationToken)
    {
        var items = await GetAgentToolVariablesForExecutionAsync(appId, cancellationToken);
        return items.ToDictionary(x => x.Name, x => x.Value, StringComparer.OrdinalIgnoreCase);
    }

    private Task InvalidateAgentToolVariableCacheAsync(string appId, CancellationToken cancellationToken)
    {
        return _distributedCache.RemoveAsync(BuildAgentToolVariableCacheKey(appId), cancellationToken);
    }

    private static string BuildAgentToolVariableCacheKey(string appId)
    {
        return $"agents:tool-vars:{appId.Trim()}";
    }
}
using System.Text;
using System.Text.Json;
using Conversation.Host.Application.Dtos;
using Conversation.Host.Domain.Entities;
using Conversation.Host.Infrastructure.Data;
using Frameworks.Authentication;
using Frameworks.Redis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Applications.InternalClient;
using Identity.InternalClient;

namespace Conversation.Host.Application;

public interface IConversationPluginService
{
    Task<List<ConversationPluginSummaryDto>> GetActivePluginsAsync(string appId, bool includeDisabled = false, CancellationToken cancellationToken = default);
    Task<List<ConversationPluginSourceDto>> GetActivePluginSourcesAsync(string appId, CancellationToken cancellationToken = default);
    Task<ConversationPluginDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<string> BuildPluginsPromptAsync(string appId, CancellationToken cancellationToken = default);
    Task<ConversationPluginDto> CreateAsync(CreateConversationPluginDto dto, CancellationToken cancellationToken = default);
    Task<ConversationPluginDto?> UpdateAsync(Guid id, UpdateConversationPluginDto dto, CancellationToken cancellationToken = default);
    Task<ConversationPluginDto?> UpdateStatusAsync(Guid id, UpdatePluginStatusDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public class ConversationPluginService : IConversationPluginService
{
    private readonly ConversationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IIdentityInternalClient _identityClient;
    private readonly IDistributedCache _cache;

    private static readonly JsonSerializerOptions MessageTypesSerializerOptions = new();
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
    };

    private const string ActivePluginsCacheKeyPrefix = "plugin:active:";
    private const string PluginsPromptCacheKeyPrefix = "plugin:prompt:";

    public ConversationPluginService(ConversationDbContext dbContext, ICurrentUser currentUser, IApplicationsInternalClient applicationsClient, IIdentityInternalClient identityClient, IDistributedCache cache)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _applicationsClient = applicationsClient;
        _identityClient = identityClient;
        _cache = cache;
    }

    public async Task<List<ConversationPluginSummaryDto>> GetActivePluginsAsync(string appId, bool includeDisabled = false, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAccessAsync(appId, cancellationToken);

        var cacheKey = ActivePluginsCacheKeyPrefix + appId;

        if (!includeDisabled)
        {
            var cached = await _cache.GetJsonAsync<List<ConversationPluginSummaryDto>>(cacheKey, cancellationToken: cancellationToken);
            if (cached != null) return cached;
        }

        var query = _dbContext.ConversationPlugins
            .AsNoTracking()
            .Where(x => x.AppId == appId);

        if (!includeDisabled)
        {
            query = query.Where(x => x.IsEnabled);
        }

        var plugins = await query.ToListAsync(cancellationToken);
        var dtos = plugins.Select(MapSummaryDto).ToList();

        if (!includeDisabled)
        {
            await _cache.SetJsonAsync(cacheKey, dtos, CacheOptions, cancellationToken: cancellationToken);
        }

        return dtos;
    }

    public async Task<List<ConversationPluginSourceDto>> GetActivePluginSourcesAsync(string appId, CancellationToken cancellationToken = default)
    {
        var plugins = await _dbContext.ConversationPlugins
            .AsNoTracking()
            .Where(x => x.AppId == appId && x.IsEnabled)
            .Select(x => new ConversationPluginSourceDto
            {
                Id = x.Id,
                SourceCode = x.SourceCode,
            })
            .ToListAsync(cancellationToken);

        return plugins;
    }

    public async Task<ConversationPluginDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ConversationPlugins
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity == null) return null;

        await EnsureOwnerAccessAsync(entity.AppId, cancellationToken);

        return MapDto(entity);
    }

    public async Task<string> BuildPluginsPromptAsync(string appId, CancellationToken cancellationToken = default)
    {
        var cacheKey = PluginsPromptCacheKeyPrefix + appId;

        var cached = await _cache.GetStringSafeAsync(cacheKey, cancellationToken);
        if (cached != null) return cached;

        var plugins = await _dbContext.ConversationPlugins
            .AsNoTracking()
            .Where(x => x.AppId == appId && x.IsEnabled && x.Prompt != null && x.Prompt != string.Empty)
            .ToListAsync(cancellationToken);

        string result;
        if (plugins.Count == 0)
        {
            result = string.Empty;
        }
        else
        {
            var sb = new StringBuilder();
            sb.AppendLine("# 个性化消息格式");
            sb.AppendLine();
            sb.AppendLine("You have the following message plugins available as individual skills. Each plugin defines its own trigger scenarios and instructions.");

            for (var i = 0; i < plugins.Count; i++)
            {
                var plugin = plugins[i];
                var skillName = ToSkillName(plugin.Name);
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine($"name: {skillName}");
                sb.AppendLine($"description: {plugin.Description ?? plugin.Name}");
                sb.AppendLine("when_to_use: When the user's request matches this plugin's scenario");
                sb.AppendLine("---");
                sb.AppendLine(plugin.Prompt);
            }

            sb.AppendLine();
            sb.AppendLine("Important: Only activate a plugin skill when its described scenario matches the current user request. If no plugin scenario matches, respond without applying any plugin instructions.");

            result = sb.ToString();
        }

        return result;
    }

    public async Task<ConversationPluginDto> CreateAsync(CreateConversationPluginDto dto, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAccessAsync(dto.AppId, cancellationToken);

        // Check plugin quota
        var access = await _applicationsClient.GetAccessAsync(dto.AppId, null);
        if (access != null)
        {
            var maxPlugins = await _identityClient.GetIntConfigAsync(_currentUser.Id, "conversation.max-message-plugins", 10);
            var currentCount = await _dbContext.ConversationPlugins
                .CountAsync(x => x.AppId == dto.AppId, cancellationToken);
            if (currentCount >= maxPlugins)
                throw new InvalidOperationException($"已达到消息插件数量上限（{maxPlugins}个），需要更大限制请联系管理员。");
        }

        var messageTypesJson = JsonSerializer.Serialize(dto.MessageTypes, MessageTypesSerializerOptions);
        var entity = ConversationPlugin.Create(
            dto.AppId,
            dto.Name,
            dto.Description,
            dto.Prompt,
            dto.SourceCode,
            messageTypesJson);

        _dbContext.ConversationPlugins.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await InvalidateAppCacheAsync(dto.AppId, cancellationToken);

        return MapDto(entity);
    }

    public async Task<ConversationPluginDto?> UpdateAsync(Guid id, UpdateConversationPluginDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ConversationPlugins.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            return null;
        }

        await EnsureOwnerAccessAsync(entity.AppId, cancellationToken);

        var messageTypesJson = JsonSerializer.Serialize(dto.MessageTypes, MessageTypesSerializerOptions);
        entity.Update(dto.Name, dto.Description, dto.Prompt, dto.SourceCode, messageTypesJson, dto.IsEnabled);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await InvalidateAppCacheAsync(entity.AppId, cancellationToken);

        return MapDto(entity);
    }

    public async Task<ConversationPluginDto?> UpdateStatusAsync(Guid id, UpdatePluginStatusDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ConversationPlugins.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            return null;
        }

        await EnsureOwnerAccessAsync(entity.AppId, cancellationToken);

        entity.UpdateStatus(dto.IsEnabled);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await InvalidateAppCacheAsync(entity.AppId, cancellationToken);

        return MapDto(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ConversationPlugins.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            return false;
        }

        await EnsureOwnerAccessAsync(entity.AppId, cancellationToken);

        _dbContext.ConversationPlugins.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await InvalidateAppCacheAsync(entity.AppId, cancellationToken);

        return true;
    }

    private async Task InvalidateAppCacheAsync(string appId, CancellationToken cancellationToken)
    {
        await Task.WhenAll(
            _cache.RemoveAsync(ActivePluginsCacheKeyPrefix + appId, cancellationToken),
            _cache.RemoveAsync(PluginsPromptCacheKeyPrefix + appId, cancellationToken)
        );
    }

    private async Task EnsureOwnerAccessAsync(string appId, CancellationToken cancellationToken = default)
    {
        var access = await _applicationsClient.GetAccessAsync(appId, _currentUser.Id);
        if (access == null || !access.IsEnabled || !access.IsOwner)
        {
            throw new UnauthorizedAccessException("只有应用所有者才能管理插件。");
        }
    }

    private static string ToSkillName(string name)
    {
        return string.Join("-", name.ToLowerInvariant().Split(new[] { ' ', '_', '.' }, StringSplitOptions.RemoveEmptyEntries))
            .Replace("--", "-")
            .Trim('-');
    }

    private static ConversationPluginSummaryDto MapSummaryDto(ConversationPlugin entity)
    {
        string[] messageTypes;
        try
        {
            messageTypes = JsonSerializer.Deserialize<string[]>(entity.MessageTypes, MessageTypesSerializerOptions) ?? [];
        }
        catch
        {
            messageTypes = [];
        }

        return new ConversationPluginSummaryDto
        {
            Id = entity.Id,
            AppId = entity.AppId,
            Name = entity.Name,
            Description = entity.Description,
            MessageTypes = messageTypes,
            IsEnabled = entity.IsEnabled,
            CreatedAtUtc = entity.CreatedAtUtc,
            UpdatedAtUtc = entity.UpdatedAtUtc,
        };
    }

    private static ConversationPluginDto MapDto(ConversationPlugin entity)
    {
        string[] messageTypes;
        try
        {
            messageTypes = JsonSerializer.Deserialize<string[]>(entity.MessageTypes, MessageTypesSerializerOptions) ?? [];
        }
        catch
        {
            messageTypes = [];
        }

        return new ConversationPluginDto
        {
            Id = entity.Id,
            AppId = entity.AppId,
            Name = entity.Name,
            Description = entity.Description,
            Prompt = entity.Prompt,
            SourceCode = entity.SourceCode,
            MessageTypes = messageTypes,
            IsEnabled = entity.IsEnabled,
            CreatedAtUtc = entity.CreatedAtUtc,
            UpdatedAtUtc = entity.UpdatedAtUtc,
        };
    }
}

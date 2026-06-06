using System.Text;
using System.Text.Json;
using Agents.Host.Application.Dtos;
using Agents.Host.Application.Options;
using Agents.Host.Application.Skills;
using Agents.Host.Application.Tools;
using Agents.Host.Domain.Entities;
using Agents.Host.Domain.Enums;
using Agents.Host.Infrastructure.Data;
using Applications.InternalClient;
using Applications.InternalClient.Models;
using Identity.InternalClient;
using Frameworks.AgentToolAbstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace Agents.Host.Application;

public class AgentInvocationService : IAgentInvocationService
{
    private readonly AgentsDbContext _context;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly AgentToolRegistry _toolRegistry;
    private readonly IEnumerable<IAgentTool> _agentTools;
    private readonly AgentToolContextAccessor _toolContextAccessor;
    private readonly IAgentService _agentService;
    private readonly BuiltInSkillResolver _builtInSkillResolver;
    private readonly IServiceProvider _serviceProvider;
    private readonly AgentCompletionOptions _agentCompletionOptions;
    private readonly IModelProviderService _modelProviderService;
    private readonly IAgentCallRecordService _agentCallRecordService;
    private readonly IIdentityInternalClient _identityClient;
    private readonly ILogger<AgentInvocationService> _logger;

    public AgentInvocationService(
        AgentsDbContext context,
        IApplicationsInternalClient applicationsClient,
        AgentToolRegistry toolRegistry,
        IEnumerable<IAgentTool> agentTools,
        AgentToolContextAccessor toolContextAccessor,
        IAgentService agentService,
        BuiltInSkillResolver builtInSkillResolver,
        IServiceProvider serviceProvider,
        IOptions<AgentCompletionOptions> agentCompletionOptions,
        IModelProviderService modelProviderService,
        IAgentCallRecordService agentCallRecordService,
        IIdentityInternalClient identityClient,
        ILogger<AgentInvocationService> logger)
    {
        _context = context;
        _applicationsClient = applicationsClient;
        _toolRegistry = toolRegistry;
        _agentTools = agentTools;
        _toolContextAccessor = toolContextAccessor;
        _agentService = agentService;
        _builtInSkillResolver = builtInSkillResolver;
        _serviceProvider = serviceProvider;
        _agentCompletionOptions = agentCompletionOptions.Value;
        _modelProviderService = modelProviderService;
        _agentCallRecordService = agentCallRecordService;
        _identityClient = identityClient;
        _logger = logger;
    }

    public async Task<AgentInvocationResponseDto?> InvokeAgentAsync(Guid? requesterAccountId, InvokeAgentRequestDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var access = await ValidateInvocationAccessAsync(dto.AppId, requesterAccountId);
        if (access == null)
        {
            return null;
        }

        var skills = await LoadEnabledSkillsAsync(dto, cancellationToken);
        var toolVariables = await _agentService.GetAgentToolVariablesForExecutionAsync(dto.AppId, cancellationToken);

        var (config, provider) = await ResolveCompletionConfigAsync(dto.AppId, cancellationToken);
        if (config == null)
        {
            return null;
        }

        // If no custom model provider (using default system config), check call limits
        if (provider == null)
        {
            var quota = await ResolveCallQuotaAsync(access.OwnerAccountId);
            var canProceed = await _agentCallRecordService.TryIncrementCallAsync(dto.AppId, quota, cancellationToken);
            if (!canProceed)
            {
                _logger.LogWarning("Agent call limit reached for app {AppId}.", dto.AppId);
                return new AgentInvocationResponseDto
                {
                    AppId = dto.AppId,
                    Scope = dto.Scope,
                    Content = "调用额度已用完，请联系管理员。",
                    Provider = config.Provider,
                    Model = config.Model,
                    MaxIterations = dto.MaxIterations ?? config.MaxIterations,
                    AppliedSkillNames = skills.Select(x => x.Name).ToArray(),
                    TimestampUtc = DateTime.UtcNow
                };
            }
        }

        var kernel = provider != null
            ? CreateKernelFromProvider(dto, requesterAccountId, toolVariables, provider, config)
            : CreateKernel(dto, requesterAccountId, toolVariables);

        var chatService = ResolveChatCompletionService(kernel, config);
        var chatHistory = BuildChatHistory(dto, skills, config);
        var executionSettings = BuildExecutionSettings(dto, config);

        _logger.LogInformation(
            "Invoking agent for app {AppId} with scope {Scope} using provider {Provider} and {SkillCount} skills.",
            dto.AppId,
            dto.Scope,
            config.Provider,
            skills.Count);

        if(dto.LoadSkills || !dto.DisableTools)
        {
            var invokeConfirm = new StringBuilder("系统提示:在回复用户之前，请确认以下信息:");
            if(dto.LoadSkills)
            {
                invokeConfirm.Append("确认使用应用匹配的技能，未使用则使用。");
            }
            if(!dto.DisableTools)
            {
                invokeConfirm.Append("确认使用已加载的工具，未使用则使用。");
            }
            chatHistory.AddSystemMessage(invokeConfirm.ToString());
        }

        var response = await chatService.GetChatMessageContentAsync(
            chatHistory,
            executionSettings: executionSettings,
            kernel: kernel,
            cancellationToken: cancellationToken);

        return new AgentInvocationResponseDto
        {
            AppId = dto.AppId,
            Scope = dto.Scope,
            Content = response.Content ?? string.Empty,
            Provider = config.Provider,
            Model = config.Model,
            MaxIterations = dto.MaxIterations ?? config.MaxIterations,
            AppliedSkillNames = skills.Select(x => x.Name).ToArray(),
            TimestampUtc = DateTime.UtcNow
        };
    }

    public async IAsyncEnumerable<AgentStreamChunkDto> InvokeAgentStreamingAsync(Guid? requesterAccountId, InvokeAgentRequestDto dto, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var access = await ValidateInvocationAccessAsync(dto.AppId, requesterAccountId);
        if (access == null)
        {
            yield break;
        }

        var skills = await LoadEnabledSkillsAsync(dto, cancellationToken);
        var toolVariables = await _agentService.GetAgentToolVariablesForExecutionAsync(dto.AppId, cancellationToken);

        var (config, provider) = await ResolveCompletionConfigAsync(dto.AppId, cancellationToken);
        if (config == null)
        {
            yield break;
        }

        // If no custom model provider (using default system config), check call limits
        if (provider == null)
        {
            var quota = await ResolveCallQuotaAsync(access.OwnerAccountId);
            var canProceed = await _agentCallRecordService.TryIncrementCallAsync(dto.AppId, quota, cancellationToken);
            if (!canProceed)
            {
                _logger.LogWarning("Agent call limit reached for app {AppId}.", dto.AppId);
                yield return new AgentStreamChunkDto
                {
                    Type = "error",
                    Content = "调用额度已用完，请联系管理员。",
                    IsCompleted = true,
                    TimestampUtc = DateTime.UtcNow
                };
                yield break;
            }
        }

        var kernel = provider != null
            ? CreateKernelFromProvider(dto, requesterAccountId, toolVariables, provider, config)
            : CreateKernel(dto, requesterAccountId, toolVariables);

        var chatService = ResolveChatCompletionService(kernel, config);
        var chatHistory = BuildChatHistory(dto, skills, config);
        var executionSettings = BuildExecutionSettings(dto, config);
        var buffer = new System.Text.StringBuilder();

        await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(
            chatHistory,
            executionSettings: executionSettings,
            kernel: kernel,
            cancellationToken: cancellationToken))
        {
            if (string.IsNullOrWhiteSpace(chunk.Content))
            {
                continue;
            }

            buffer.Append(chunk.Content);
            yield return new AgentStreamChunkDto
            {
                Type = "content",
                Content = chunk.Content,
                IsCompleted = false,
                TimestampUtc = DateTime.UtcNow
            };
        }

        yield return new AgentStreamChunkDto
        {
            Type = "completed",
            Content = buffer.ToString(),
            IsCompleted = true,
            TimestampUtc = DateTime.UtcNow
        };
    }

    private async Task<(ResolvedCompletionConfig? Config, ModelProviderDto? Provider)> ResolveCompletionConfigAsync(string appId, CancellationToken cancellationToken)
    {
        var enabledProvider = await _modelProviderService.GetEnabledProviderAsync(appId, cancellationToken);
        if (enabledProvider != null)
        {
            ModelProviderConfig? parsedConfig = null;
            try
            {
                parsedConfig = JsonSerializer.Deserialize<ModelProviderConfig>(enabledProvider.ConfigContent);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to parse model provider config for provider {ProviderId}.", enabledProvider.Id);
                return (null, null);
            }

            if (parsedConfig == null || string.IsNullOrWhiteSpace(parsedConfig.Model))
            {
                _logger.LogError("Model provider config for {ProviderId} has no Model configured.", enabledProvider.Id);
                return (null, null);
            }

            return (new ResolvedCompletionConfig
            {
                Provider = parsedConfig.Provider,
                Model = parsedConfig.Model,
                BaseUrl = parsedConfig.BaseUrl,
                ApiKey = parsedConfig.ApiKey,
                OrganizationId = parsedConfig.OrganizationId,
                ServiceId = parsedConfig.ServiceId ?? "agent-chat",
                MaxIterations = parsedConfig.MaxIterations > 0 ? parsedConfig.MaxIterations : 8,
                DisableThinkingMode = parsedConfig.DisableThinkingMode,
                SystemPrompt = parsedConfig.SystemPrompt
            }, enabledProvider);
        }

        return (new ResolvedCompletionConfig
        {
            Provider = _agentCompletionOptions.Provider,
            Model = _agentCompletionOptions.Model,
            BaseUrl = _agentCompletionOptions.BaseUrl,
            ApiKey = _agentCompletionOptions.ApiKey,
            OrganizationId = _agentCompletionOptions.OrganizationId,
            ServiceId = _agentCompletionOptions.ServiceId ?? "agent-chat",
            MaxIterations = _agentCompletionOptions.MaxIterations,
            DisableThinkingMode = _agentCompletionOptions.DisableThinkingMode,
            SystemPrompt = _agentCompletionOptions.SystemPrompt
        }, null);
    }

    private async Task<ApplicationAccessDto?> ValidateInvocationAccessAsync(string appId, Guid? requesterAccountId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return null;
        }

        var normalizedRequesterId = requesterAccountId.HasValue && requesterAccountId.Value != Guid.Empty
            ? requesterAccountId
            : null;

        var access = await _applicationsClient.GetAccessAsync(appId, normalizedRequesterId);
        return access is { IsEnabled: true, HasAccess: true }
            ? access
            : null;
    }

    private async Task<int?> ResolveCallQuotaAsync(Guid ownerAccountId)
    {
        try
        {
            var value = await _identityClient.GetConfigValueAsync(ownerAccountId, "agents.default-monthly-call-quota");
            if (value != null && int.TryParse(value, out var quota))
                return quota;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve call quota for user {UserId}, using default.", ownerAccountId);
        }

        return null;
    }

    private async Task<List<SkillDto>> LoadEnabledSkillsAsync(InvokeAgentRequestDto dto, CancellationToken cancellationToken)
    {
        if (!dto.LoadSkills)
        {
            return new List<SkillDto>();
        }

        var dbSkills = await _context.AgentSkills
            .AsNoTracking()
            .Where(x => x.AppId == dto.AppId && x.Status == AgentSkillStatus.Enabled && (x.AvailableScopes & dto.Scope) != AgentSkillScope.None)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

        var result = dbSkills.Select(MapSkill).ToList();

        var builtInSkills = _builtInSkillResolver.Resolve()
            .Where(x => (x.AvailableScopes & dto.Scope) != AgentSkillScope.None)
            .ToList();

        result.AddRange(builtInSkills);

        return result;
    }

    private Kernel CreateKernel(InvokeAgentRequestDto dto, Guid? requesterAccountId, IReadOnlyCollection<AgentToolVariableDto> toolVariables)
    {
        EnsureCompletionConfigured();

        var toolVariableLookup = toolVariables.ToDictionary(x => x.Name, x => x.Value, StringComparer.OrdinalIgnoreCase);

        _toolContextAccessor.Current = new AgentToolContext
        {
            AppId = dto.AppId,
            RequesterAccountId = requesterAccountId,
            Account = dto.Account,
            ExternalPlatform = dto.ExternalPlatform,
            ExternalUserId = dto.ExternalUserId,
            AgentToolVariables = toolVariableLookup,
            ExtensionData = ToExtensionData(dto.ExtensionParams)
        };

        var pluginCollection = BuildPluginCollection(!dto.DisableTools, (AgentToolScope)dto.Scope, dto.AppId);
        return new Kernel(_serviceProvider, pluginCollection);
    }

    private Kernel CreateKernelFromProvider(InvokeAgentRequestDto dto, Guid? requesterAccountId, IReadOnlyCollection<AgentToolVariableDto> toolVariables, ModelProviderDto provider, ResolvedCompletionConfig config)
    {
        var toolVariableLookup = toolVariables.ToDictionary(x => x.Name, x => x.Value, StringComparer.OrdinalIgnoreCase);

        _toolContextAccessor.Current = new AgentToolContext
        {
            AppId = dto.AppId,
            RequesterAccountId = requesterAccountId,
            Account = dto.Account,
            ExternalPlatform = dto.ExternalPlatform,
            ExternalUserId = dto.ExternalUserId,
            AgentToolVariables = toolVariableLookup,
            ExtensionData = ToExtensionData(dto.ExtensionParams)
        };

        if (!string.IsNullOrWhiteSpace(config.BaseUrl))
        {
            var providerType = provider.ProviderType ?? config.Provider;
            var services = new ServiceCollection();

            if (providerType.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
            {
#pragma warning disable SKEXP0070
                services.AddOllamaChatCompletion(
                    modelId: config.Model,
                    endpoint: new Uri(config.BaseUrl),
                    serviceId: config.ServiceId);
#pragma warning restore SKEXP0070
            }
            else
            {
                services.AddOpenAIChatCompletion(
                    modelId: config.Model,
                    endpoint: new Uri(config.BaseUrl),
                    apiKey: config.ApiKey ?? string.Empty,
                    orgId: config.OrganizationId,
                    serviceId: config.ServiceId);
            }

            var tempProvider = services.BuildServiceProvider();
            var pluginCollection = BuildPluginCollection(!dto.DisableTools, (AgentToolScope)dto.Scope, dto.AppId);
            return new Kernel(tempProvider, pluginCollection);
        }

        // Fallback: use default kernel if no BaseUrl
        return CreateKernel(dto, requesterAccountId, toolVariables);
    }

    private KernelPluginCollection BuildPluginCollection(bool includeTools, AgentToolScope scope, string? appId)
    {
        if (!includeTools)
        {
            return new KernelPluginCollection();
        }

        var pluginCollection = new KernelPluginCollection();

        foreach (var toolGroup in _toolRegistry.GetFunctions(scope, appId).GroupBy(x => x.PluginName, StringComparer.OrdinalIgnoreCase))
        {
            var toolInstance = toolGroup.First().ToolInstance;
            pluginCollection.AddFromObject(toolInstance, toolGroup.Key);
        }

        return pluginCollection;
    }

    private ChatHistory BuildChatHistory(InvokeAgentRequestDto dto, IReadOnlyCollection<SkillDto> skills, ResolvedCompletionConfig config)
    {
        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(BuildSystemPrompt(dto, skills, config));

        foreach (var message in dto.History)
        {
            if (string.IsNullOrWhiteSpace(message.Content))
            {
                continue;
            }

            switch (message.Role.Trim().ToLowerInvariant())
            {
                case "assistant":
                    chatHistory.AddAssistantMessage(message.Content.Trim());
                    break;
                case "system":
                    chatHistory.AddSystemMessage(message.Content.Trim());
                    break;
                default:
                    chatHistory.AddUserMessage(message.Content.Trim());
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(dto.Input))
        {
            chatHistory.AddUserMessage(dto.Input.Trim());
        }

        return chatHistory;
    }

    private PromptExecutionSettings BuildExecutionSettings(InvokeAgentRequestDto dto, ResolvedCompletionConfig config)
    {
        var settings = new PromptExecutionSettings
        {
            ServiceId = config.ServiceId,
            ModelId = config.Model,
            FunctionChoiceBehavior = dto.DisableTools
                ? FunctionChoiceBehavior.None()
                : FunctionChoiceBehavior.Auto(
                    autoInvoke: true,
                    options: new FunctionChoiceBehaviorOptions
                    {
                        AllowParallelCalls = false,
                        AllowConcurrentInvocation = false
                    })
        };

        if (ShouldDisableThinkingMode(config))
        {
            settings.ExtensionData ??= new Dictionary<string, object>();
            settings.ExtensionData["extra_body"] = new Dictionary<string, object>
            {
                ["thinking"] = new Dictionary<string, object>
                {
                    ["type"] = "disabled"
                }
            };
        }

        if (dto.Temperature.HasValue)
        {
            settings.ExtensionData ??= new Dictionary<string, object>();
            settings.ExtensionData["temperature"] = dto.Temperature.Value;
        }

        return settings;
    }

    private static bool ShouldDisableThinkingMode(ResolvedCompletionConfig config)
    {
        if (!config.DisableThinkingMode)
        {
            return false;
        }

        if (!config.Provider.Equals("OpenAICompatible", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return config.Model.StartsWith("deepseek-v4", StringComparison.OrdinalIgnoreCase);
    }

    private IChatCompletionService ResolveChatCompletionService(Kernel kernel, ResolvedCompletionConfig config)
    {
        var serviceKey = GetChatServiceKey(config);

        if (serviceKey != null)
        {
            try
            {
                return kernel.GetRequiredService<IChatCompletionService>(serviceKey);
            }
            catch (InvalidOperationException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Chat completion service with key {ServiceKey} was not resolved from kernel services. Falling back to the first available chat completion service.",
                    serviceKey);
            }
        }

        var fallbackService = kernel.GetAllServices<IChatCompletionService>().FirstOrDefault();
        if (fallbackService != null)
        {
            return fallbackService;
        }

        throw new InvalidOperationException(
            $"No {nameof(IChatCompletionService)} is registered for Agents.Host. Check AgentCompletion configuration and service registration.");
    }

    private static object? GetChatServiceKey(ResolvedCompletionConfig config)
    {
        return string.IsNullOrWhiteSpace(config.ServiceId)
            ? null
            : config.ServiceId;
    }

    private string BuildSystemPrompt(InvokeAgentRequestDto dto, IReadOnlyCollection<SkillDto> skills, ResolvedCompletionConfig config)
    {
        if (dto.DisableTools)
        {
            return $"""
{config.SystemPrompt}

Current invocation context:
- app_id: {dto.AppId}
- account: {dto.Account ?? string.Empty}

Instructions: Respond directly to the user's input. No tools or skills are available for this invocation.
Keep the answer concise and factual.
""";
        }

        var functions = _toolRegistry.GetFunctions((AgentToolScope)dto.Scope, dto.AppId);
        var toolLines = functions.Count == 0
            ? "- No tools are currently available."
            : string.Join(
                Environment.NewLine,
                functions.Select(x =>
                    $"- {x.PluginName}.{x.FunctionName}: {x.Description}. Inputs: {x.ToInputDescription()}"));

        var skillLines = skills.Count == 0
            ? "- No enabled skills are currently available for this scope."
            : string.Join(
                Environment.NewLine + Environment.NewLine,
                skills.Select(x => $"## {x.Name}{Environment.NewLine}Description: {x.Description}{Environment.NewLine}Content:{Environment.NewLine}{x.Content}"));

        return $"""
{config.SystemPrompt}

Current invocation context:
- app_id: {dto.AppId}
- scope: {dto.Scope}
- account: {dto.Account ?? string.Empty}
- external_platform: {dto.ExternalPlatform ?? string.Empty}
- external_user_id: {dto.ExternalUserId ?? string.Empty}
- configured_max_iterations: {dto.MaxIterations ?? config.MaxIterations}

Available tool catalog:
{toolLines}

Active skills for this invocation:
{skillLines}

Execution rules:
- Prefer answering directly when the skills and available context are sufficient.
- If you need a tool, call the exact plugin/function shown in the available tool catalog.
- Use only the documented function parameters. Do not invent hidden arguments such as app_id or account context.
- Keep the final answer concise, factual, and based on the available skills and tool results.
""";
    }

    private void EnsureCompletionConfigured()
    {
        if (string.IsNullOrWhiteSpace(_agentCompletionOptions.Model))
        {
            throw new InvalidOperationException("AgentCompletion:Model is required.");
        }

        if ((_agentCompletionOptions.Provider.Equals("OpenAICompatible", StringComparison.OrdinalIgnoreCase)
                || _agentCompletionOptions.Provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
            && string.IsNullOrWhiteSpace(_agentCompletionOptions.BaseUrl))
        {
            throw new InvalidOperationException("AgentCompletion:BaseUrl is required for the configured provider.");
        }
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

    private static Dictionary<string, string> ToExtensionData(Dictionary<string, string>? extensionParams)
    {
        return extensionParams != null
            ? new Dictionary<string, string>(extensionParams, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    private class ResolvedCompletionConfig
    {
        public string Provider { get; init; } = "OpenAICompatible";
        public string Model { get; init; } = string.Empty;
        public string BaseUrl { get; init; } = string.Empty;
        public string? ApiKey { get; init; }
        public string? OrganizationId { get; init; }
        public string ServiceId { get; init; } = "agent-chat";
        public int MaxIterations { get; init; } = 8;
        public bool DisableThinkingMode { get; init; } = true;
        public string SystemPrompt { get; init; } = string.Empty;
    }
}

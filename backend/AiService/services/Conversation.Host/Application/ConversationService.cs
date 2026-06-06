using System.Text.Json;
using Conversation.Host.Application.Dtos;
using Conversation.Host.Application.Events;
using Conversation.Host.Domain.Entities;
using Conversation.Host.Domain.Enums;
using Conversation.Host.Events;
using Conversation.Host.Infrastructure.Data;
using Conversation.Host.Infrastructure.SignalR;
using Frameworks.Authentication;
using Frameworks.EventBus.Abstractions;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.AuditLog.Abstractions.Constants;
using Frameworks.Redis;
using Frameworks.Redis.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Agents.InternalClient;
using Agents.InternalClient.Models;
using Applications.InternalClient;
using Applications.InternalClient.Models;

namespace Conversation.Host.Application;

public class ConversationService : IConversationService
{
    private const int AnalysisHistoryMessageCount = 12;
    private const string AnalysisAssistantSystemPrompt = "你是客服工作台里的解析助手，专门为人工客服提供支持。用户可能会把客户对话内容以引用格式附在消息中，请基于这些引用内容和用户输入的补充问题，分析客户诉求、风险点与关键信息，并给出适合客服直接参考的回复建议。若已有技能或上下文可用于检索更合适的回答，请优先利用这些能力后再输出建议。输出要简洁、可执行，避免把自己当成直接面向客户的回复主体。";
    private static readonly JsonSerializerOptions ConversationMessageContentSerializerOptions = new(JsonSerializerDefaults.Web);

    private static readonly DistributedCacheEntryOptions HumanServiceQueueCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
    };

    private static readonly DistributedCacheEntryOptions HumanServiceQueueVersionCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12)
    };

    private readonly IConfiguration _configuration;
    private readonly ConversationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IConversationNotificationManager _notificationManager;
    private readonly IAgentsInternalClient _agentsClient;
    private readonly IDistributedCache _distributedCache;
    private readonly IDistributedLockProvider _distributedLockProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConversationPluginService _pluginService;
    private readonly IApplicationsInternalClient _applicationsClient;
    private readonly IPiiDetectionService _piiDetectionService;
    private readonly IBroadcastEventBus _broadcastEventBus;

    public ConversationService(
        IConfiguration configuration,
        ConversationDbContext dbContext,
        ICurrentUser currentUser,
        IConversationNotificationManager notificationManager,
        IAgentsInternalClient agentsClient,
        IDistributedCache distributedCache,
        IDistributedLockProvider distributedLockProvider,
        IServiceProvider serviceProvider,
        IConversationPluginService pluginService,
        IApplicationsInternalClient applicationsClient,
        IPiiDetectionService piiDetectionService,
        IBroadcastEventBus broadcastEventBus)
    {
        _configuration = configuration;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _notificationManager = notificationManager;
        _agentsClient = agentsClient;
        _distributedCache = distributedCache;
        _distributedLockProvider = distributedLockProvider;
        _serviceProvider = serviceProvider;
        _pluginService = pluginService;
        _applicationsClient = applicationsClient;
        _piiDetectionService = piiDetectionService;
        _broadcastEventBus = broadcastEventBus;
    }

    public ConversationServiceInfoDto GetServiceInfo()
    {
        return new ConversationServiceInfoDto
        {
            ServiceName = _configuration["Consul:ServiceName"] ?? _configuration["ServiceAuth:ServiceName"] ?? "conversation-service",
            EventBusEnabled = !string.IsNullOrWhiteSpace(_configuration["EventBus:SubscriptionClientName"]),
            SignalREnabled = true,
            SignalRHubPath = _configuration["SignalR:HubPath"] ?? "/hubs/conversations",
            UtcNow = DateTime.UtcNow
        };
    }

    public async Task<ConversationSessionDto> GetOrCreateConversationAsync(string appId, string customerId, CancellationToken cancellationToken = default)
    {
        var resolvedAppId = ResolveAppId(appId);
        var resolvedCustomerId = ResolveCustomerId(customerId);

        EnsureApplicationUserMatchesRequestedAppId(appId);
        EnsureApplicationUserMatchesRequestedCustomerId(customerId);

        var session = await GetOrCreateSessionEntityAsync(resolvedAppId, resolvedCustomerId, cancellationToken);
        EnsureConversationSessionAccess(session);

        // Auto-trigger connect event for AI conversations
        await NotifyCustomerConnectedInternalAsync(session, cancellationToken);

        return MapSession(session);
    }

    public async Task<ConversationSessionDto?> GetSessionAsync(Guid conversationSessionId, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.Id == conversationSessionId, cancellationToken);
        if (session is null) return null;

        EnsureConversationSessionAccess(session);
        return MapSession(session);
    }

    public async Task NotifyCustomerConnectedAsync(string appId, string customerId, CancellationToken cancellationToken = default)
    {
        var resolvedAppId = ResolveAppId(appId);
        var resolvedCustomerId = ResolveCustomerId(customerId);

        EnsureApplicationUserMatchesRequestedAppId(appId);
        EnsureApplicationUserMatchesRequestedCustomerId(customerId);

        var session = await GetOrCreateSessionEntityAsync(resolvedAppId, resolvedCustomerId, cancellationToken);
        EnsureConversationSessionAccess(session);

        await NotifyCustomerConnectedInternalAsync(session, cancellationToken);
    }

    private async Task NotifyCustomerConnectedInternalAsync(ConversationSession session, CancellationToken cancellationToken)
    {
        if (session.AccessState == ConversationAccessState.InService)
        {
            return;
        }

        // 如果最近一小时内已有消息，不重复推送"客户已连线"事件
        var lastMessage = await _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => x.ConversationSessionId == session.Id)
            .OrderByDescending(x => x.SentAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastMessage?.SentAtUtc > DateTime.UtcNow.AddHours(-1))
        {
            return;
        }

        var connectMessage = "系统提示：用户已连线，等待客服响应中...";

        var eventBus = _serviceProvider.GetService<IEventBus>();
        if (eventBus != null)
        {
            await eventBus.PublishAsync(new CustomerMessageIntegrationEvent
            {
                AppId = session.AppId,
                ConversationSessionId = session.Id,
                CustomerId = session.CustomerId,
                MessageId = 0,
                MessageContent = connectMessage
            });
        }
    }

    public async Task<PagedResultDto<ConversationMessageDto>> GetMessagesAsync(Guid conversationSessionId, GetConversationMessagesRequestDto request, CancellationToken cancellationToken = default)
    {
        var session = await GetAccessibleConversationSessionAsync(conversationSessionId, cancellationToken);
        var (viewerType, viewerId) = ResolveAuthorizedViewer();
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => x.ConversationSessionId == session.Id);

        if (request.StartMessageId.HasValue && request.StartMessageId.Value > 0)
        {
            query = request.Direction == ConversationMessageQueryDirection.Forward
                ? query.Where(x => x.Id > request.StartMessageId.Value)
                : query.Where(x => x.Id < request.StartMessageId.Value);
        }

        var orderedQuery = request.Direction == ConversationMessageQueryDirection.Forward
            ? query.OrderBy(x => x.Id)
            : query.OrderByDescending(x => x.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var messages = await orderedQuery
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        if (request.Direction == ConversationMessageQueryDirection.Backward)
        {
            messages.Reverse();
        }

        long latestReadMessageId = 0;
        if (!string.IsNullOrWhiteSpace(viewerId))
        {
            latestReadMessageId = await _dbContext.ConversationReadStates
                .AsNoTracking()
            .Where(x => x.ConversationSessionId == session.Id && x.UserType == viewerType && x.UserId == viewerId)
                .Select(x => x.LatestReadMessageId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new PagedResultDto<ConversationMessageDto>
        {
            TotalCount = totalCount,
            Items = messages.Select(x => MapMessage(x, latestReadMessageId)).ToArray()
        };
    }

    public async Task<ConversationReadStateDto> UpdateReadStateAsync(UpdateReadStateDto dto, CancellationToken cancellationToken = default)
    {
        var session = await GetAccessibleConversationSessionAsync(dto.ConversationSessionId, cancellationToken);
        var (userType, userId) = ResolveAuthorizedViewer();

        if (dto.UserType.HasValue && dto.UserType.Value != userType)
        {
            throw new UnauthorizedAccessException("Current user cannot update read-state for another participant type.");
        }

        if (!string.IsNullOrWhiteSpace(dto.UserId) && !string.Equals(dto.UserId.Trim(), userId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Current user cannot update read-state for another participant.");
        }

        var state = await _dbContext.ConversationReadStates
            .FirstOrDefaultAsync(
                x => x.ConversationSessionId == dto.ConversationSessionId && x.UserType == userType && x.UserId == userId,
                cancellationToken);

        if (state == null)
        {
            state = ConversationReadState.Create(session.AppId, dto.ConversationSessionId, userType, userId, dto.LatestReadMessageId);
            _dbContext.ConversationReadStates.Add(state);
        }
        else
        {
            state.UpdateLatestReadMessageId(dto.LatestReadMessageId);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapReadState(state);
    }

    public async Task<ConversationMessageDto> SendCustomerMessageAsync(SendCustomerMessageDto dto, CancellationToken cancellationToken = default)
    {
        var appId = ResolveAppId(dto.AppId);
        var customerId = ResolveCustomerId(dto.CustomerId);
        EnsureApplicationUserMatchesRequestedAppId(dto.AppId);
        EnsureApplicationUserMatchesRequestedCustomerId(dto.CustomerId);
        var session = await GetOrCreateSessionEntityAsync(appId, customerId, cancellationToken);
        EnsureConversationSessionAccess(session);

        // PII detection before saving
        var messageContent = dto.MessageContent;
        var piiResult = await _piiDetectionService.DetectAsync(appId, messageContent, cancellationToken);
        if (piiResult.IsSensitive)
        {
            if (piiResult.ProcessedContent == null)
            {
                // Detect mode: don't persist to DB, frontend displays locally
                var rejectMessage = ConversationMessage.Create(
                    appId, session.Id, customerId,
                    ConversationParticipantType.System, SystemSenderId,
                    "您的输入包含违规内容，请重新描述",
                    session.LatestServiceRecordId);

                var eventBus = _serviceProvider.GetService<IEventBus>();
                if (eventBus != null)
                {
                    await eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                    {
                        ServiceName = "conversation-service",
                        ActionType = AuditActionTypes.MessageSensitiveDetected,
                        ResourceType = "ConversationMessage",
                        ResourceId = session.Id.ToString(),
                        AppId = appId,
                        CustomerId = customerId,
                        AccountId = _currentUser.UserSource == AiUserSources.Platform ? _currentUser.Id : null,
                        OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : null,
                        OperatorSource = _currentUser.UserSource,
                        Description = "Customer message rejected due to sensitive content",
                        Result = "Rejected",
                        Remarks = messageContent
                    });
                }

                return MapMessage(rejectMessage, rejectMessage.Id);
            }

            // Desensitize mode: use processed content
            messageContent = piiResult.ProcessedContent;
        }

        session.TouchConversation();

        var message = ConversationMessage.Create(appId, session.Id, customerId, ConversationParticipantType.Customer, customerId, messageContent, session.LatestServiceRecordId);
        _dbContext.ConversationMessages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await UpsertReadStateAsync(session, ConversationParticipantType.Customer, customerId, message.Id, cancellationToken);
        if (session.AccessState != ConversationAccessState.InService)
        {
            await UpsertReadStateAsync(session, ConversationParticipantType.System, SystemSenderId, message.Id, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifySessionAsync(session.Id, new
        {
            Type = "customer-message",
            SessionId = session.Id,
            MessageId = message.Id,
            AppId = appId,
            CustomerId = customerId
        }, cancellationToken);

        if (session.AccessState != ConversationAccessState.InService)
        {
            var eventBus = _serviceProvider.GetService<IEventBus>();
            if (eventBus != null)
            {
                await eventBus.PublishAsync(new CustomerMessageIntegrationEvent
                {
                    AppId = appId,
                    ConversationSessionId = session.Id,
                    CustomerId = customerId,
                    MessageId = message.Id,
                    MessageContent = message.MessageContent
                });
            }
        }

        await PublishConversationMessageIndexEventAsync(appId, session.Id, message, "user");

        return MapMessage(message, message.Id);
    }

    public async Task<HumanServiceQueueEntryDto> RequestHumanServiceAsync(RequestHumanServiceDto dto, CancellationToken cancellationToken = default)
    {
        var appId = ResolveAppId(dto.AppId);
        var customerId = ResolveCustomerId(dto.CustomerId);
        EnsureApplicationUserMatchesRequestedAppId(dto.AppId);
        EnsureApplicationUserMatchesRequestedCustomerId(dto.CustomerId);
        var session = dto.ConversationSessionId.HasValue && dto.ConversationSessionId.Value != Guid.Empty
            ? await _dbContext.ConversationSessions.FirstOrDefaultAsync(x => x.Id == dto.ConversationSessionId.Value, cancellationToken)
            : null;

        session ??= await GetOrCreateSessionEntityAsync(appId, customerId, cancellationToken);
        EnsureConversationSessionAccess(session);
        EnsureApplicationUserMatchesConversation(session, appId, customerId);

        if (session.AccessState == ConversationAccessState.InService)
        {
            throw new InvalidOperationException("当前会话已有人工服务处理中，不支持重复申请。");
        }

        var existingEntry = await _dbContext.HumanServiceQueueEntries
            .FirstOrDefaultAsync(x => x.ConversationSessionId == session.Id, cancellationToken);
        if (existingEntry != null)
        {
            return MapQueueEntry(existingEntry);
        }

        session.TouchConversation();
        session.MarkQueued();

        var entry = HumanServiceQueueEntry.Create(session.AppId, session.Id, session.CustomerId);
        _dbContext.HumanServiceQueueEntries.Add(entry);

        var queueingTip = ResolveHumanServiceQueueingTip();
        var queueingMessage = ConversationMessage.Create(
            session.AppId,
            session.Id,
            session.CustomerId,
            ConversationParticipantType.System,
            SystemSenderId,
            ResolveHumanServiceQueueingMessageType(),
            queueingTip,
            session.LatestServiceRecordId,
            session.UpdatedAtUtc);
        _dbContext.ConversationMessages.Add(queueingMessage);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateHumanServiceQueueCacheAsync(session.AppId, cancellationToken);

        // Publish event for async auto-dispatch
        try
        {
            await _broadcastEventBus.PublishAsync(new HumanServiceQueueEntryCreatedEvent(
                session.AppId, entry.Id, session.CustomerId));
        }
        catch
        {
            // Non-critical — ignore publish failures
        }

        await NotifySessionAsync(session.Id, new
        {
            Type = "human-service-requested",
            SessionId = session.Id,
            QueueEntryId = entry.Id,
            MessageId = queueingMessage.Id,
            Tip = queueingTip,
            TimestampUtc = queueingMessage.SentAtUtc
        }, cancellationToken);

        return MapQueueEntry(entry);
    }

    public async Task<PagedResultDto<HumanServiceQueueEntryDto>> GetQueueAsync(string appId, string? agentUserId, HumanServiceDispatchStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        appId = ResolveAppId(appId);
        EnsurePlatformOperationAllowed(appId);
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Skip cache when filtering by status to avoid stale results
        if (status == null)
        {
            var cacheVersion = await GetHumanServiceQueueCacheVersionAsync(appId, cancellationToken);
            var cacheKey = GetHumanServiceQueueCacheKey(appId, cacheVersion, page, pageSize);
            var cachedResult = await _distributedCache.GetJsonAsync<PagedResultDto<HumanServiceQueueEntryDto>>(cacheKey, cancellationToken: cancellationToken);
            if (cachedResult != null)
            {
                return cachedResult;
            }
        }

        var query = _dbContext.HumanServiceQueueEntries
            .AsNoTracking()
            .Where(x => x.AppId == appId);

        if (status.HasValue)
        {
            query = query.Where(x => x.DispatchStatus == status.Value);

            if (status.Value == HumanServiceDispatchStatus.Dispatched && !string.IsNullOrWhiteSpace(agentUserId))
            {
                query = query.Where(x => x.AssignedAgentUserId == agentUserId);
            }
        }

        query = query.OrderBy(x => x.RequestedAtUtc);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var result = new PagedResultDto<HumanServiceQueueEntryDto>
        {
            TotalCount = totalCount,
            Items = items.Select(MapQueueEntry).ToArray()
        };

        if (status == null)
        {
            await _distributedCache.SetJsonAsync(GetHumanServiceQueueCacheKey(appId, await GetHumanServiceQueueCacheVersionAsync(appId, cancellationToken), page, pageSize), result, HumanServiceQueueCacheOptions, cancellationToken: cancellationToken);
        }

        return result;
    }

    public async Task<ConversationSessionDto?> ClaimHumanServiceAsync(ClaimHumanServiceDto dto, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed(dto.AppId);
        await using var distributedLock = await _distributedLockProvider.TryAcquireAsync(
            $"conversation:human-service-queue:{dto.QueueEntryId:N}",
            TimeSpan.FromSeconds(10),
            cancellationToken);
        if (distributedLock is null)
        {
            return null;
        }

        var agentUserId = NormalizeAgentUserId(null);
        var agentDisplayName = string.IsNullOrWhiteSpace(_currentUser.Username) ? _currentUser.Account : _currentUser.Username;
        var queueEntry = await _dbContext.HumanServiceQueueEntries
            .FirstOrDefaultAsync(x => x.Id == dto.QueueEntryId, cancellationToken);
        if (queueEntry == null)
        {
            return null;
        }

        EnsureAppScopeAccess(queueEntry.AppId);
        EnsureResourceAppConsistency(dto.AppId, queueEntry.AppId, "queue entry");

        if (queueEntry.DispatchStatus != HumanServiceDispatchStatus.Dispatched)
        {
            throw new InvalidOperationException("只能认领已分派的工单。");
        }

        if (!string.Equals(queueEntry.AssignedAgentUserId, agentUserId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("该工单未分派给当前客服。");
        }

        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.Id == queueEntry.ConversationSessionId, cancellationToken);
        if (session == null)
        {
            return null;
        }

        EnsureConversationSessionAccess(session);

        var serviceRecord = ConversationServiceRecord.Create(session.AppId, session.Id, agentUserId);
        _dbContext.ConversationServiceRecords.Add(serviceRecord);
        _dbContext.HumanServiceQueueEntries.Remove(queueEntry);

        session.StartService(agentUserId, serviceRecord.Id);
        var claimedTip = ResolveHumanServiceClaimedTip(agentDisplayName);
        var claimedMessage = ConversationMessage.Create(
            session.AppId,
            session.Id,
            session.CustomerId,
            ConversationParticipantType.System,
            SystemSenderId,
            ResolveHumanServiceClaimedMessageType(),
            claimedTip,
            serviceRecord.Id,
            session.UpdatedAtUtc);
        _dbContext.ConversationMessages.Add(claimedMessage);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateHumanServiceQueueCacheAsync(session.AppId, cancellationToken);

        await NotifySessionAsync(session.Id, new
        {
            Type = "human-service-claimed",
            SessionId = session.Id,
            AgentUserId = agentUserId,
            ServiceRecordId = serviceRecord.Id,
            MessageId = claimedMessage.Id,
            Tip = claimedTip,
            TimestampUtc = claimedMessage.SentAtUtc
        }, cancellationToken);

        return MapSession(session);
    }

    public async Task<ConversationSessionDto?> ClaimNextHumanServiceAsync(ClaimNextHumanServiceDto dto, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed(dto.AppId);
        var agentUserId = NormalizeAgentUserId(null);

        var queueEntry = await _dbContext.HumanServiceQueueEntries
            .Where(x => x.AppId == dto.AppId
                && x.DispatchStatus == HumanServiceDispatchStatus.Dispatched
                && x.AssignedAgentUserId == agentUserId)
            .OrderBy(x => x.RequestedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (queueEntry == null)
        {
            return null;
        }

        return await ClaimHumanServiceAsync(new ClaimHumanServiceDto
        {
            QueueEntryId = queueEntry.Id,
            AppId = dto.AppId,
        }, cancellationToken);
    }

    public async Task<HumanServiceQueueEntryDto> ManualDispatchAsync(string appId, Guid queueEntryId, string agentUserId, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed(appId);

        var queueEntry = await _dbContext.HumanServiceQueueEntries
            .FirstOrDefaultAsync(x => x.Id == queueEntryId && x.AppId == appId, cancellationToken)
            ?? throw new InvalidOperationException("队列条目不存在。");

        if (queueEntry.DispatchStatus != HumanServiceDispatchStatus.PendingManualDispatch)
        {
            throw new InvalidOperationException("只能分派待手工分派的条目。");
        }

        queueEntry.MarkDispatched(agentUserId.Trim());
        await _dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateHumanServiceQueueCacheAsync(appId, cancellationToken);

        return MapQueueEntry(queueEntry);
    }

    public async Task<ConversationMessageDto?> SendAgentMessageAsync(SendAgentMessageDto dto, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed();

        var session = await GetAccessibleConversationSessionAsync(dto.ConversationSessionId, cancellationToken);
        if (session == null)
        {
            return null;
        }

        var currentAgentUserId = NormalizeAgentUserId(null);
        if (!string.IsNullOrWhiteSpace(dto.AgentUserId) && !string.Equals(dto.AgentUserId.Trim(), currentAgentUserId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Current user cannot send messages on behalf of another agent.");
        }

        var agentUserId = currentAgentUserId;
        if (session.AccessState != ConversationAccessState.InService)
        {
            throw new InvalidOperationException("Conversation is not currently in service.");
        }

        if (session.AccessState == ConversationAccessState.InService && !string.IsNullOrWhiteSpace(session.AgentUserId) && !string.Equals(session.AgentUserId, agentUserId, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Conversation is assigned to another agent.");
        }

        var message = ConversationMessage.Create(session.AppId, session.Id, session.CustomerId, ConversationParticipantType.Agent, agentUserId, dto.MessageContent, session.LatestServiceRecordId);
        _dbContext.ConversationMessages.Add(message);
        session.RecordServiceMessage();

        await _dbContext.SaveChangesAsync(cancellationToken);
        await UpsertReadStateAsync(session, ConversationParticipantType.Agent, agentUserId, message.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifySessionAsync(session.Id, new
        {
            Type = "agent-message",
            SessionId = session.Id,
            MessageId = message.Id,
            AgentUserId = agentUserId
        }, cancellationToken);

        await PublishConversationMessageIndexEventAsync(session.AppId, session.Id, message, "agent");

        return MapMessage(message, message.Id);
    }

    public async Task<ConversationMessageDto?> SendAgentMessageTrustedAsync(SendAgentMessageDto dto, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed();

        var session = await GetAccessibleConversationSessionAsync(dto.ConversationSessionId, cancellationToken);
        if (session == null)
            return null;

        var agentUserId = dto.AgentUserId?.Trim();
        if (string.IsNullOrWhiteSpace(agentUserId))
            agentUserId = "system";

        var message = ConversationMessage.Create(session.AppId, session.Id, session.CustomerId, ConversationParticipantType.Agent, agentUserId, dto.MessageContent, session.LatestServiceRecordId);
        _dbContext.ConversationMessages.Add(message);
        session.RecordServiceMessage();

        await _dbContext.SaveChangesAsync(cancellationToken);
        await UpsertReadStateAsync(session, ConversationParticipantType.Agent, agentUserId, message.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifySessionAsync(session.Id, new
        {
            Type = "agent-message",
            SessionId = session.Id,
            MessageId = message.Id,
            AgentUserId = agentUserId
        }, cancellationToken);

        await PublishConversationMessageIndexEventAsync(session.AppId, session.Id, message, "agent");

        return MapMessage(message, message.Id);
    }

    public async Task<ConversationSessionDto?> EndServiceAsync(Guid conversationSessionId, ServiceEndType endType, ServiceEndReasonType? endReasonType = null, string? endReasonContent = null, CancellationToken cancellationToken = default)
    {
        var session = await GetAccessibleConversationSessionAsync(conversationSessionId, cancellationToken);
        if (session == null)
        {
            return null;
        }

        if (IsApplicationUser() && endType != ServiceEndType.CustomerEnded)
        {
            throw new UnauthorizedAccessException("Current customer can only end its own conversation.");
        }

        var queueEntryRemoved = false;

        if (session.LatestServiceRecordId.HasValue)
        {
            var serviceRecord = await _dbContext.ConversationServiceRecords
                .FirstOrDefaultAsync(x => x.Id == session.LatestServiceRecordId.Value, cancellationToken);
            serviceRecord?.Complete(endType, endReasonType, endReasonContent);
        }

        if (endType == ServiceEndType.CustomerEnded)
        {
            var queueEntry = await _dbContext.HumanServiceQueueEntries
                .FirstOrDefaultAsync(x => x.ConversationSessionId == session.Id, cancellationToken);
            if (queueEntry != null)
            {
                _dbContext.HumanServiceQueueEntries.Remove(queueEntry);
                queueEntryRemoved = true;
            }

            session.EndConversation();
        }
        else
        {
            session.CompleteService();
        }

        var serviceEndTip = ResolveServiceEndTip(endType);
        var serviceEndMessage = ConversationMessage.Create(
            session.AppId,
            session.Id,
            session.CustomerId,
            ConversationParticipantType.System,
            SystemSenderId,
            ResolveServiceEndMessageType(endType),
            serviceEndTip,
            session.LatestServiceRecordId,
            session.UpdatedAtUtc);
        _dbContext.ConversationMessages.Add(serviceEndMessage);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var eventBus = _serviceProvider.GetService<IEventBus>();
        if (eventBus != null)
        {
            await eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "conversation-service",
                ActionType = AuditActionTypes.ConversationClosed,
                ResourceType = "Conversation",
                ResourceId = conversationSessionId.ToString(),
                AppId = session.AppId,
                CustomerId = session.CustomerId,
                AccountId = _currentUser.UserSource == AiUserSources.Platform ? _currentUser.Id : null,
                OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : null,
                OperatorSource = _currentUser.UserSource,
                Description = $"会话已结束（{endType}）",
                Result = "Success",
            });
        }

        if (queueEntryRemoved)
        {
            await InvalidateHumanServiceQueueCacheAsync(session.AppId, cancellationToken);
        }

        await NotifySessionAsync(session.Id, new
        {
            Type = "service-ended",
            SessionId = session.Id,
            EndType = endType.ToString(),
            TimestampUtc = session.UpdatedAtUtc,
            EventId = $"{session.Id}:service-ended:{endType}:{session.UpdatedAtUtc:O}",
            Tip = serviceEndTip,
            MessageId = serviceEndMessage.Id
        }, cancellationToken);

        return MapSession(session);
    }

    public async Task<IReadOnlyCollection<ConversationSessionDto>> GetActiveAgentSessionsAsync(string appId, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed(appId);
        var agentUserId = NormalizeAgentUserId(null);

        var sessions = await _dbContext.ConversationSessions
            .AsNoTracking()
            .Where(x => x.AppId == appId && x.AccessState == ConversationAccessState.InService && x.AgentUserId == agentUserId)
            .OrderByDescending(x => x.LastServedAtUtc)
            .ToListAsync(cancellationToken);

        return sessions.Select(MapSession).ToArray();
    }

    public async Task<PagedResultDto<ConversationServiceRecordDto>> GetAppServiceRecordsAsync(string appId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        appId = ResolveAppId(appId);
        EnsurePlatformOperationAllowed(appId);
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query =
            from record in _dbContext.ConversationServiceRecords.AsNoTracking()
            join session in _dbContext.ConversationSessions.AsNoTracking()
                on record.ConversationSessionId equals session.Id
            where record.AppId == appId
            orderby record.StartedAtUtc descending
            select new ConversationServiceRecordDto
            {
                Id = record.Id,
                AppId = record.AppId,
                ConversationSessionId = record.ConversationSessionId,
                CustomerId = session.CustomerId,
                AgentUserId = record.AgentUserId,
                StartedAtUtc = record.StartedAtUtc,
                EndedAtUtc = record.EndedAtUtc,
                EndType = record.EndType,
                EndReasonType = record.EndReasonType,
                EndReasonContent = record.EndReasonContent,
                UpdatedAtUtc = record.UpdatedAtUtc,
            };

        var totalCount = await query.CountAsync(cancellationToken);
        var records = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ConversationServiceRecordDto>
        {
            TotalCount = totalCount,
            Items = records
        };
    }

    public async Task<PagedResultDto<ConversationSessionListItemDto>> GetAppConversationSessionsAsync(string? appId, int page, int pageSize, string? status = null, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed(appId);

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.ConversationSessions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(appId))
        {
            query = query.Where(x => x.AppId == appId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (Enum.TryParse<ConversationSessionStatus>(status, ignoreCase: true, out var parsedStatus))
            {
                query = query.Where(x => x.Status == parsedStatus);
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var sessions = await query
            .OrderByDescending(x => x.LastConversationAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var sessionIds = sessions.Select(x => x.Id).ToList();

        // Get message counts for all sessions in one query
        var messageCounts = await _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => sessionIds.Contains(x.ConversationSessionId))
            .GroupBy(x => x.ConversationSessionId)
            .Select(g => new { SessionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SessionId, x => x.Count, cancellationToken);

        // Get first customer message for each session as description
        var firstMessages = await _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => sessionIds.Contains(x.ConversationSessionId) && x.SenderType == ConversationParticipantType.Customer)
            .GroupBy(x => x.ConversationSessionId)
            .Select(g => new { SessionId = g.Key, Content = g.OrderBy(m => m.Id).Select(m => m.MessageContent).FirstOrDefault() })
            .ToDictionaryAsync(x => x.SessionId, x => x.Content, cancellationToken);

        var items = sessions.Select(s => new ConversationSessionListItemDto
        {
            SessionId = s.Id,
            AppId = s.AppId,
            CustomerId = s.CustomerId,
            CustomerDescription = ExtractTextContent(firstMessages.GetValueOrDefault(s.Id)),
            CreatedAtUtc = s.CreatedAtUtc,
            LastConversationAtUtc = s.LastConversationAtUtc,
            Status = s.Status.ToString(),
            AccessState = s.AccessState.ToString(),
            IsCustomerOnline = s.IsCustomerOnline,
            AgentUserId = string.IsNullOrWhiteSpace(s.AgentUserId) ? null : s.AgentUserId,
            MessageCount = messageCounts.GetValueOrDefault(s.Id)
        }).ToList();

        return new PagedResultDto<ConversationSessionListItemDto>
        {
            TotalCount = totalCount,
            Items = items
        };
    }

    private static string? ExtractTextContent(string? jsonContent)
    {
        if (string.IsNullOrWhiteSpace(jsonContent)) return null;

        try
        {
            using var doc = JsonDocument.Parse(jsonContent);
            if (doc.RootElement.TryGetProperty("Content", out var contentEl))
            {
                return contentEl.GetString();
            }
            return null;
        }
        catch
        {
            return jsonContent;
        }
    }

    public async Task<IReadOnlyCollection<ConversationServiceRecordDto>> GetServiceRecordsAsync(Guid conversationSessionId, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed();
        var session = await GetAccessibleConversationSessionAsync(conversationSessionId, cancellationToken);

        var records = await _dbContext.ConversationServiceRecords
            .AsNoTracking()
            .Where(x => x.ConversationSessionId == session.Id)
            .OrderByDescending(x => x.StartedAtUtc)
            .ToListAsync(cancellationToken);

        return records.Select(MapServiceRecord).ToArray();
    }

    public async Task<PagedResultDto<ConversationMessageDto>> GetServiceRecordMessagesAsync(Guid serviceRecordId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed();
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var serviceRecord = await _dbContext.ConversationServiceRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == serviceRecordId, cancellationToken)
            ?? throw new KeyNotFoundException("Service record not found.");

        EnsureAppScopeAccess(serviceRecord.AppId);
        var (viewerType, viewerId) = ResolveAuthorizedViewer();

        var query = _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => x.RelatedServiceRecordId == serviceRecordId)
            .OrderBy(x => x.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var messages = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        long latestReadMessageId = 0;
        if (!string.IsNullOrWhiteSpace(viewerId))
        {
            var conversationSessionId = messages.FirstOrDefault()?.ConversationSessionId;
            if (conversationSessionId.HasValue)
            {
                latestReadMessageId = await _dbContext.ConversationReadStates
                    .AsNoTracking()
                    .Where(x => x.ConversationSessionId == conversationSessionId.Value && x.UserType == viewerType && x.UserId == viewerId)
                    .Select(x => x.LatestReadMessageId)
                    .FirstOrDefaultAsync(cancellationToken);
            }
        }

        return new PagedResultDto<ConversationMessageDto>
        {
            TotalCount = totalCount,
            Items = messages.Select(x => MapMessage(x, latestReadMessageId)).ToArray()
        };
    }

    public async Task<AiAnalysisResultDto?> AnalyzeMessageAsync(AnalyzeConversationMessageDto dto, CancellationToken cancellationToken = default)
    {
        EnsurePlatformOperationAllowed(dto.AppId);

        var session = await GetAccessibleConversationSessionAsync(dto.ConversationSessionId, cancellationToken);
        if (session == null)
        {
            return null;
        }

        var appId = ResolveAppId(dto.AppId ?? session.AppId);
        EnsureResourceAppConsistency(dto.AppId, session.AppId, "conversation session");
        var sourceRole = dto.SourceRole ?? ResolveAiRole();
        var sourceRoleId = NormalizeAiRoleId(dto.SourceRoleId, sourceRole, session.CustomerId);

        var pluginsPrompt = await _pluginService.BuildPluginsPromptAsync(appId, cancellationToken);

        var history = new List<AgentConversationMessageDto>();
        if (!string.IsNullOrWhiteSpace(pluginsPrompt))
        {
            history.Add(new AgentConversationMessageDto
            {
                Role = "system",
                Content = pluginsPrompt
            });
        }

        history.Add(new AgentConversationMessageDto
        {
            Role = "system",
            Content = AnalysisAssistantSystemPrompt
        });

        var inputMessage = AiAssistantMessage.Create(appId, session.Id, sourceRole, sourceRoleId, dto.MessageContent);
        _dbContext.AiAssistantMessages.Add(inputMessage);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var agentResult = await _agentsClient.InvokeAgentAsync(new InvokeAgentRequestDto
        {
            AppId = appId,
            Scope = ResolveAgentSkillScope(),
            Input = dto.MessageContent,
            Account = _currentUser.Account,
            RequesterAccountId = _currentUser.Id == Guid.Empty ? null : _currentUser.Id,
            History = history
        });

        if (agentResult == null)
        {
            return null;
        }

        var outputMessage = AiAssistantMessage.Create(appId, session.Id, AiAssistantRole.Assistant, SystemSenderId, agentResult.Content);
        _dbContext.AiAssistantMessages.Add(outputMessage);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifySessionAsync(session.Id, new
        {
            Type = "ai-analysis",
            SessionId = session.Id,
            InputMessageId = inputMessage.Id,
            OutputMessageId = outputMessage.Id
        }, cancellationToken);

        return new AiAnalysisResultDto
        {
            AppId = appId,
            ConversationSessionId = session.Id,
            InputMessage = MapAiMessage(inputMessage),
            OutputMessage = MapAiMessage(outputMessage),
            Provider = agentResult.Provider,
            Model = agentResult.Model,
            TimestampUtc = agentResult.TimestampUtc
        };
    }

    public async Task HandleCustomerMessageAsync(CustomerMessageIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.Id == @event.ConversationSessionId, cancellationToken);
        if (session == null || session.AccessState == ConversationAccessState.InService)
        {
            return;
        }

        var pluginsPrompt = await _pluginService.BuildPluginsPromptAsync(@event.AppId, cancellationToken);
        var conversationHistory = await BuildCustomerHistoryAsync(@event.AppId, session.Id, cancellationToken);

        var history = new List<AgentConversationMessageDto>(conversationHistory.Count + 1);
        if (!string.IsNullOrWhiteSpace(pluginsPrompt))
        {
            history.Add(new AgentConversationMessageDto
            {
                Role = "system",
                Content = pluginsPrompt
            });
        }

        history.AddRange(conversationHistory);

        var agentResult = await _agentsClient.InvokeAgentAsync(new InvokeAgentRequestDto
        {
            AppId = @event.AppId,
            Scope = AgentSkillScopeClient.Customer,
            Input = @event.MessageContent,
            Account = @event.CustomerId,
            History = history,
            ExtensionParams = new Dictionary<string, string>
            {
                ["sessionId"] = session.Id.ToString("N")
            }
        });

        if (agentResult == null || string.IsNullOrWhiteSpace(agentResult.Content))
        {
            return;
        }

        var reply = ConversationMessage.Create(@event.AppId, session.Id, session.CustomerId, ConversationParticipantType.System, SystemSenderId, agentResult.Content, session.LatestServiceRecordId);
        _dbContext.ConversationMessages.Add(reply);
        session.RecordServiceMessage();

        await _dbContext.SaveChangesAsync(cancellationToken);
        await UpsertReadStateAsync(session, ConversationParticipantType.System, SystemSenderId, reply.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifySessionAsync(session.Id, new
        {
            Type = "system-message",
            SessionId = session.Id,
            MessageId = reply.Id
        }, cancellationToken);

        await PublishConversationMessageIndexEventAsync(@event.AppId, session.Id, reply, "assistant");
    }

    public async Task HandleCustomerConnectedAsync(string appId, string customerId, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.AppId == appId && x.CustomerId == customerId, cancellationToken);
        if (session is null) return;

        session.SetCustomerOnline(true);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (session.AccessState == ConversationAccessState.InService)
        {
            await NotifySessionAsync(session.Id, new
            {
                Type = ConversationMessageTypes.SystemStatusCustomerOnline,
                SessionId = session.Id,
                CustomerId = session.CustomerId,
                TimestampUtc = DateTime.UtcNow
            }, cancellationToken);
        }
    }

    public async Task HandleCustomerDisconnectedAsync(string appId, string customerId, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.AppId == appId && x.CustomerId == customerId, cancellationToken);
        if (session is null) return;

        session.SetCustomerOnline(false);

        var queueEntry = await _dbContext.HumanServiceQueueEntries
            .FirstOrDefaultAsync(x => x.ConversationSessionId == session.Id, cancellationToken);
        if (queueEntry is not null)
        {
            _dbContext.HumanServiceQueueEntries.Remove(queueEntry);
            session.CancelQueue();

            var cancelMessage = ConversationMessage.Create(
                session.AppId,
                session.Id,
                session.CustomerId,
                ConversationParticipantType.System,
                SystemSenderId,
                ConversationMessageTypes.SystemTipHumanQueueCancelled,
                "已取消人工服务排队",
                session.LatestServiceRecordId,
                session.UpdatedAtUtc);
            _dbContext.ConversationMessages.Add(cancelMessage);

            await _dbContext.SaveChangesAsync(cancellationToken);

            await InvalidateHumanServiceQueueCacheAsync(session.AppId, cancellationToken);

            await NotifySessionAsync(session.Id, new
            {
                Type = "human-service-queue-cancelled",
                SessionId = session.Id,
                Tip = "已取消人工服务排队",
                QueueEntryId = queueEntry.Id,
                TimestampUtc = cancelMessage.SentAtUtc
            }, cancellationToken);

            return;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (session.AccessState == ConversationAccessState.InService)
        {
            await NotifySessionAsync(session.Id, new
            {
                Type = ConversationMessageTypes.SystemStatusCustomerOffline,
                SessionId = session.Id,
                CustomerId = session.CustomerId,
                TimestampUtc = DateTime.UtcNow
            }, cancellationToken);
        }
    }

    private const string SystemSenderId = "system";

    private async Task<int> GetSessionWindowHoursAsync(string appId, CancellationToken cancellationToken)
    {
        const int defaultHours = 24;

        try
        {
            var config = await _applicationsClient.GetConfigAsync(appId);
            if (config == null || config.SessionWindowHours <= 0)
            {
                return defaultHours;
            }

            return config.SessionWindowHours;
        }
        catch
        {
            return defaultHours;
        }
    }

    private async Task<List<AgentConversationMessageDto>> BuildCustomerHistoryAsync(string appId, Guid conversationSessionId, CancellationToken cancellationToken)
    {
        // 1. 获取会话窗口期，计算时间范围
        var sessionWindowHours = await GetSessionWindowHoursAsync(appId, cancellationToken);
        var cutoffTime = DateTime.UtcNow.AddHours(-sessionWindowHours);

        // 2. 查询窗口期内的消息
        var query = _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => x.ConversationSessionId == conversationSessionId)
            .Where(x => x.SentAtUtc >= cutoffTime);

        // 3. 在窗口期内找到最近一条 SystemTipConversationEnded 消息
        var lastEndedMessageId = await query
            .Where(x => x.MessageContent.Contains(ConversationMessageTypes.SystemTipConversationEnded))
            .MaxAsync(x => (long?)x.Id, cancellationToken) ?? 0L;

        // 4. 只取该结束消息之后的记录，按时间正序排列
        var messages = await query
            .Where(x => x.Id > lastEndedMessageId)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        // 5. 解析消息内容，映射为对话历史
        var history = new List<AgentConversationMessageDto>(messages.Count);
        foreach (var message in messages)
        {
            var parsed = TryParseConversationMessageContent(message.MessageContent);
            if (parsed == null || string.IsNullOrWhiteSpace(parsed.Content))
            {
                continue;
            }

            history.Add(new AgentConversationMessageDto
            {
                Role = ResolveAnalysisHistoryRole(message.SenderType),
                Content = parsed.Content.Trim()
            });
        }

        return history;
    }

    private static string ResolveServiceEndTip(ServiceEndType endType)
    {
        return endType switch
        {
            ServiceEndType.CustomerEnded => "客户已退出服务，会话已结束。",
            ServiceEndType.AgentEnded => "客服已结束人工服务，当前会话已切回智能客服。",
            ServiceEndType.SystemEnded => "系统已结束人工服务，当前会话已切回智能客服。",
            _ => "当前人工服务已结束。"
        };
    }

    private static string ResolveHumanServiceQueueingTip()
    {
        return "正在转人工服务，排队中。请保持页面在线，不要关闭当前页面。";
    }

    private static string ResolveHumanServiceQueueingMessageType()
    {
        return ConversationMessageTypes.SystemTipHumanOrdering;
    }

    private static string ResolveHumanServiceClaimedTip(string displayName)
    {
        var resolvedDisplayName = string.IsNullOrWhiteSpace(displayName) ? "当前客服" : displayName.Trim();
        return $"{resolvedDisplayName}正在为您服务。";
    }

    private static string ResolveHumanServiceClaimedMessageType()
    {
        return ConversationMessageTypes.SystemTipHumanServicing;
    }

    private static string ResolveServiceEndMessageType(ServiceEndType endType)
    {
        return endType switch
        {
            ServiceEndType.CustomerEnded => ConversationMessageTypes.SystemTipConversationEnded,
            ServiceEndType.AgentEnded => ConversationMessageTypes.SystemTipHumanServiceEnded,
            ServiceEndType.SystemEnded => ConversationMessageTypes.SystemTipHumanServiceEnded,
            _ => ConversationMessageTypes.SystemTip
        };
    }

    private async Task<ConversationSession> GetOrCreateSessionEntityAsync(string appId, string customerId, CancellationToken cancellationToken)
    {
        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.AppId == appId && x.CustomerId == customerId, cancellationToken);
        if (session != null)
        {
            return session;
        }

        session = ConversationSession.Create(appId, customerId);
        _dbContext.ConversationSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return session;
    }

    private async Task UpsertReadStateAsync(ConversationSession session, ConversationParticipantType userType, string userId, long latestReadMessageId, CancellationToken cancellationToken)
    {
        var state = await _dbContext.ConversationReadStates
            .FirstOrDefaultAsync(
                x => x.ConversationSessionId == session.Id && x.UserType == userType && x.UserId == userId,
                cancellationToken);

        if (state == null)
        {
            state = ConversationReadState.Create(session.AppId, session.Id, userType, userId, latestReadMessageId);
            _dbContext.ConversationReadStates.Add(state);
            return;
        }

        state.UpdateLatestReadMessageId(latestReadMessageId);
    }

    private async Task NotifySessionAsync(Guid sessionId, object payload, CancellationToken cancellationToken)
    {
        await _notificationManager.NotifySessionAsync(sessionId, JsonSerializer.Serialize(payload), cancellationToken);
    }

    private async Task<ConversationSession> GetAccessibleConversationSessionAsync(Guid conversationSessionId, CancellationToken cancellationToken)
    {
        var session = await _dbContext.ConversationSessions
            .FirstOrDefaultAsync(x => x.Id == conversationSessionId, cancellationToken)
            ?? throw new KeyNotFoundException("Conversation not found.");

        EnsureConversationSessionAccess(session);
        return session;
    }

    private void EnsureConversationSessionAccess(ConversationSession session)
    {
        EnsureAppScopeAccess(session.AppId);

        if (IsApplicationUser())
        {
            var currentCustomerId = ResolveAuthenticatedCustomerId();
            if (!string.Equals(session.CustomerId, currentCustomerId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Current customer cannot access another customer's conversation.");
            }
        }
    }

    private void EnsureApplicationUserMatchesConversation(ConversationSession session, string appId, string customerId)
    {
        if (!IsApplicationUser())
        {
            return;
        }

        EnsureResourceAppConsistency(appId, session.AppId, "conversation session");
        if (!string.Equals(customerId, session.CustomerId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Current customer cannot operate another customer's conversation.");
        }
    }

    private void EnsureApplicationUserMatchesRequestedAppId(string? requestedAppId)
    {
        if (!IsApplicationUser())
        {
            return;
        }

        var currentAppId = _currentUser.AppId?.Trim();
        if (string.IsNullOrWhiteSpace(currentAppId))
        {
            throw new UnauthorizedAccessException("Current customer is missing application scope.");
        }

        if (!string.IsNullOrWhiteSpace(requestedAppId) && !string.Equals(requestedAppId.Trim(), currentAppId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Current customer cannot access another application's conversation.");
        }
    }

    private void EnsureApplicationUserMatchesRequestedCustomerId(string? requestedCustomerId)
    {
        if (!IsApplicationUser() || string.IsNullOrWhiteSpace(requestedCustomerId))
        {
            return;
        }

        var currentCustomerId = ResolveAuthenticatedCustomerId();
        if (!string.Equals(requestedCustomerId.Trim(), currentCustomerId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Current customer cannot access another customer's conversation.");
        }
    }

    private void EnsurePlatformOperationAllowed(string? appId = null)
    {
        if (IsApplicationUser())
        {
            throw new UnauthorizedAccessException("Current customer is not allowed to access agent conversation operations.");
        }

        if (!string.IsNullOrWhiteSpace(appId))
        {
            EnsureAppScopeAccess(appId.Trim());
        }
    }

    private void EnsureAppScopeAccess(string resourceAppId)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(resourceAppId))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        if (IsApplicationUser())
        {
            var currentAppId = _currentUser.AppId?.Trim();
            if (string.IsNullOrWhiteSpace(currentAppId) || !string.Equals(currentAppId, resourceAppId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Current customer cannot access another application's resources.");
            }

            return;
        }

        if (!string.IsNullOrWhiteSpace(_currentUser.AppId) && !string.Equals(_currentUser.AppId.Trim(), resourceAppId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Current user cannot access another application's resources.");
        }
    }

    private void EnsureResourceAppConsistency(string? requestedAppId, string resourceAppId, string resourceName)
    {
        if (string.IsNullOrWhiteSpace(requestedAppId))
        {
            return;
        }

        if (!string.Equals(requestedAppId.Trim(), resourceAppId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException($"Requested appId does not match the {resourceName} owner.");
        }
    }

    private string ResolveAuthenticatedCustomerId()
    {
        var customerId = ResolveCustomerId(null);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new UnauthorizedAccessException("Current customer identity is missing.");
        }

        return customerId;
    }

    private (ConversationParticipantType ViewerType, string ViewerId) ResolveAuthorizedViewer()
    {
        if (IsApplicationUser())
        {
            return (ConversationParticipantType.Customer, ResolveAuthenticatedCustomerId());
        }

        return (ConversationParticipantType.Agent, NormalizeAgentUserId(null));
    }

    private bool IsApplicationUser()
    {
        return _currentUser.IsAuthenticated
            && string.Equals(_currentUser.UserSource, AiUserSources.Application, StringComparison.OrdinalIgnoreCase);
    }

    private string ResolveAppId(string? appId)
    {
        var resolved = string.IsNullOrWhiteSpace(appId) ? _currentUser.AppId : appId;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            throw new InvalidOperationException("AppId is required.");
        }

        return resolved.Trim();
    }

    private string ResolveCustomerId(string? customerId)
    {
        var resolved = string.IsNullOrWhiteSpace(customerId) ? _currentUser.SubjectId : customerId;
        resolved = string.IsNullOrWhiteSpace(resolved) ? _currentUser.Account : resolved;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            throw new InvalidOperationException("CustomerId is required.");
        }

        return resolved.Trim();
    }

    private string NormalizeAgentUserId(string? agentUserId)
    {
        var resolved = string.IsNullOrWhiteSpace(agentUserId) ? _currentUser.SubjectId : agentUserId;
        resolved = string.IsNullOrWhiteSpace(resolved) && _currentUser.Id != Guid.Empty ? _currentUser.Id.ToString() : resolved;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            throw new InvalidOperationException("AgentUserId is required.");
        }

        return resolved.Trim();
    }

    private string NormalizeUserId(string? userId, ConversationParticipantType userType)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            return userId.Trim();
        }

        return userType switch
        {
            ConversationParticipantType.System => SystemSenderId,
            ConversationParticipantType.Customer => ResolveCustomerId(null),
            _ => NormalizeAgentUserId(null)
        };
    }

    private ConversationParticipantType ResolveCurrentUserParticipantType()
    {
        return string.Equals(_currentUser.UserSource, AiUserSources.Application, StringComparison.OrdinalIgnoreCase)
            ? ConversationParticipantType.Customer
            : ConversationParticipantType.Agent;
    }

    private AiAssistantRole ResolveAiRole()
    {
        return string.Equals(_currentUser.UserSource, AiUserSources.Application, StringComparison.OrdinalIgnoreCase)
            ? AiAssistantRole.Customer
            : AiAssistantRole.Server;
    }

    private string NormalizeAiRoleId(string? roleId, AiAssistantRole role, string customerId)
    {
        if (!string.IsNullOrWhiteSpace(roleId))
        {
            return roleId.Trim();
        }

        return role switch
        {
            AiAssistantRole.Customer => customerId,
            AiAssistantRole.Server => NormalizeAgentUserId(null),
            _ => SystemSenderId
        };
    }

    private AgentSkillScopeClient ResolveAgentSkillScope()
    {
        return string.Equals(_currentUser.UserSource, AiUserSources.Application, StringComparison.OrdinalIgnoreCase)
            ? AgentSkillScopeClient.Customer
            : AgentSkillScopeClient.Agent;
    }

    private async Task<List<AgentConversationMessageDto>> BuildAnalysisHistoryAsync(Guid conversationSessionId, string currentInput, CancellationToken cancellationToken)
    {
        var recentMessages = await _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(x => x.ConversationSessionId == conversationSessionId)
            .OrderByDescending(x => x.Id)
            .Take(AnalysisHistoryMessageCount)
            .ToListAsync(cancellationToken);

        recentMessages.Reverse();

        var history = new List<AgentConversationMessageDto>(recentMessages.Count + 1)
        {
            new()
            {
                Role = "system",
                Content = AnalysisAssistantSystemPrompt
            }
        };

        foreach (var message in recentMessages)
        {
            var parsed = TryParseConversationMessageContent(message.MessageContent);
            if (parsed == null || string.IsNullOrWhiteSpace(parsed.Content) || IsSystemTipMessageType(parsed.MessageType))
            {
                continue;
            }

            history.Add(new AgentConversationMessageDto
            {
                Role = ResolveAnalysisHistoryRole(message.SenderType),
                Content = parsed.Content.Trim()
            });
        }

        var normalizedCurrentInput = currentInput?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedCurrentInput) && history.Count > 0)
        {
            var lastHistoryMessage = history[^1];
            if (string.Equals(lastHistoryMessage.Role, "user", StringComparison.OrdinalIgnoreCase)
                && string.Equals(lastHistoryMessage.Content, normalizedCurrentInput, StringComparison.Ordinal))
            {
                history.RemoveAt(history.Count - 1);
            }
        }

        return history;
    }

    private static ParsedConversationMessageContent? TryParseConversationMessageContent(string messageContent)
    {
        if (string.IsNullOrWhiteSpace(messageContent))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ParsedConversationMessageContent>(messageContent, ConversationMessageContentSerializerOptions);
        }
        catch (JsonException)
        {
            return new ParsedConversationMessageContent(ConversationMessage.DefaultMessageType, messageContent);
        }
    }

    private static bool IsSystemTipMessageType(string messageType)
    {
        return messageType.StartsWith(ConversationMessageTypes.SystemTip, StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveAnalysisHistoryRole(ConversationParticipantType senderType)
    {
        return senderType == ConversationParticipantType.Customer ? "user" : "assistant";
    }

    private sealed record ParsedConversationMessageContent(string MessageType, string Content);

    private static ConversationSessionDto MapSession(ConversationSession session)
    {
        return new ConversationSessionDto
        {
            Id = session.Id,
            AppId = session.AppId,
            CustomerId = session.CustomerId,
            CreatedAtUtc = session.CreatedAtUtc,
            LastConversationAtUtc = session.LastConversationAtUtc,
            LastServedAtUtc = session.LastServedAtUtc,
            AccessState = session.AccessState,
            LatestServiceRecordId = session.LatestServiceRecordId,
            Status = session.Status,
            AgentUserId = session.AgentUserId,
            IsCustomerOnline = session.IsCustomerOnline,
            LastOnlineAtUtc = session.LastOnlineAtUtc,
            LastOfflineAtUtc = session.LastOfflineAtUtc
        };
    }

    private static ConversationMessageDto MapMessage(ConversationMessage message, long latestReadMessageId)
    {
        return new ConversationMessageDto
        {
            Id = message.Id,
            AppId = message.AppId,
            ConversationSessionId = message.ConversationSessionId,
            CustomerId = message.CustomerId,
            SenderType = message.SenderType,
            SenderId = message.SenderId,
            MessageContent = message.MessageContent,
            SentAtUtc = message.SentAtUtc,
            IsRead = message.Id <= latestReadMessageId
        };
    }

    private static ConversationReadStateDto MapReadState(ConversationReadState state)
    {
        return new ConversationReadStateDto
        {
            UserType = state.UserType,
            UserId = state.UserId,
            LatestReadMessageId = state.LatestReadMessageId,
            UpdatedAtUtc = state.UpdatedAtUtc
        };
    }

    private static HumanServiceQueueEntryDto MapQueueEntry(HumanServiceQueueEntry entry)
    {
        return new HumanServiceQueueEntryDto
        {
            Id = entry.Id,
            AppId = entry.AppId,
            ConversationSessionId = entry.ConversationSessionId,
            CustomerId = entry.CustomerId,
            RequestedAtUtc = entry.RequestedAtUtc,
            DispatchStatus = entry.DispatchStatus,
            AssignedAgentUserId = entry.AssignedAgentUserId,
            DispatchedAtUtc = entry.DispatchedAtUtc
        };
    }

    private async Task<string> GetHumanServiceQueueCacheVersionAsync(string appId, CancellationToken cancellationToken)
    {
        var versionKey = GetHumanServiceQueueVersionKey(appId);
        var version = await _distributedCache.GetStringSafeAsync(versionKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        version = Guid.NewGuid().ToString("N");
        await _distributedCache.SetStringAsync(versionKey, version, HumanServiceQueueVersionCacheOptions, cancellationToken);
        return version;
    }

    private Task InvalidateHumanServiceQueueCacheAsync(string appId, CancellationToken cancellationToken)
    {
        return _distributedCache.SetStringAsync(
            GetHumanServiceQueueVersionKey(appId),
            Guid.NewGuid().ToString("N"),
            HumanServiceQueueVersionCacheOptions,
            cancellationToken);
    }

    private static string GetHumanServiceQueueCacheKey(string appId, string version, int page, int pageSize)
    {
        return $"conversation:human-service-queue:{appId}:v:{version}:p:{page}:s:{pageSize}";
    }

    private static string GetHumanServiceQueueVersionKey(string appId)
    {
        return $"conversation:human-service-queue:{appId}:version";
    }

    private static ConversationServiceRecordDto MapServiceRecord(ConversationServiceRecord record)
    {
        return new ConversationServiceRecordDto
        {
            Id = record.Id,
            AppId = record.AppId,
            ConversationSessionId = record.ConversationSessionId,
            CustomerId = string.Empty,
            AgentUserId = record.AgentUserId,
            StartedAtUtc = record.StartedAtUtc,
            EndedAtUtc = record.EndedAtUtc,
            EndType = record.EndType,
            EndReasonType = record.EndReasonType,
            EndReasonContent = record.EndReasonContent,
            UpdatedAtUtc = record.UpdatedAtUtc
        };
    }

    private static AiAssistantMessageDto MapAiMessage(AiAssistantMessage message)
    {
        return new AiAssistantMessageDto
        {
            Id = message.Id,
            AppId = message.AppId,
            ConversationSessionId = message.ConversationSessionId,
            Role = message.Role,
            RoleId = message.RoleId,
            MessageContent = message.MessageContent,
            CreatedAtUtc = message.CreatedAtUtc
        };
    }

    private async Task PublishConversationMessageIndexEventAsync(string appId, Guid sessionId, ConversationMessage message, string role)
    {
        var eventBus = _serviceProvider.GetService<IEventBus>();
        if (eventBus == null)
        {
            return;
        }

        await eventBus.PublishAsync(new ConversationMessageIndexIntegrationEvent
        {
            AppId = appId,
            ConversationSessionId = sessionId,
            MessageId = message.Id,
            Role = role,
            MessageContent = message.MessageContent,
            SentAtUtc = message.SentAtUtc
        });
    }
}
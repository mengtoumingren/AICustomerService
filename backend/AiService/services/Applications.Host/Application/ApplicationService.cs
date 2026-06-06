using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Applications.Host.Application.Dtos;
using Applications.Host.Domain.Entities;
using Applications.Host.Events;
using Applications.Host.Domain.Enums;
using Applications.Host.Infrastructure.Data;
using Applications.Host.Infrastructure.Security;
using Frameworks.Redis.Abstractions;
using Microsoft.EntityFrameworkCore;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.AuditLog.Abstractions.Constants;
using Frameworks.EventBus.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Identity.InternalClient;
using Identity.InternalClient.Models;
using Teams.InternalClient;
using Teams.InternalClient.Models;

namespace Applications.Host.Application;

public class ApplicationService : IApplicationService
{
    private readonly ApplicationsDbContext _context;
    private readonly IIdentityInternalClient _identityClient;
    private readonly ITeamsInternalClient _teamsClient;
    private readonly IApplicationsTokenService _tokenService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IDistributedLockProvider _distributedLockProvider;
    private readonly IEventBus? _eventBus;
    private readonly IBroadcastEventBus? _broadcastEventBus;

    public ApplicationService(
        ApplicationsDbContext context,
        IIdentityInternalClient identityClient,
        ITeamsInternalClient teamsClient,
        IApplicationsTokenService tokenService,
        IHttpClientFactory httpClientFactory,
        IDistributedLockProvider distributedLockProvider,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _identityClient = identityClient;
        _teamsClient = teamsClient;
        _tokenService = tokenService;
        _httpClientFactory = httpClientFactory;
        _distributedLockProvider = distributedLockProvider;
        _eventBus = serviceProvider.GetService<IEventBus>();
        _broadcastEventBus = serviceProvider.GetService<IBroadcastEventBus>();
    }

    public async Task<ApplicationDto> CreateApplicationAsync(Guid currentUserId, string currentAccount, CreateApplicationDto dto)
    {
        var owner = await _identityClient.GetUserByIdAsync(currentUserId)
            ?? throw new InvalidOperationException("Owner account not found.");

        // Check user quota with distributed lock
        await using var lockHandle = await _distributedLockProvider.TryAcquireAsync(
            $"user-config:app-creation:{currentUserId:N}", TimeSpan.FromSeconds(5));
        if (lockHandle is null)
            throw new InvalidOperationException("操作过于频繁，请稍后重试。");

        var config = await _identityClient.GetUserConfigurationAsync(currentUserId);
        if (config != null)
        {
            var configMap = config.Configurations.ToDictionary(c => c.Key, c => c.Value);
            if (configMap.TryGetValue("applications.max-count", out var maxAppsStr) && int.TryParse(maxAppsStr, out var maxApps))
            {
                var currentCount = await _context.Applications.CountAsync(a => a.OwnerAccountId == currentUserId);
                if (currentCount >= maxApps)
                    throw new InvalidOperationException($"已达到最大应用数量限制（{maxApps}个）。");
            }
        }

        var application = AiApplication.Create(currentUserId, currentAccount, dto.Name, dto.Description);
        _context.Applications.Add(application);
        _context.ApplicationMembers.Add(ApplicationMember.Create(application.Id, owner.Id, owner.Account, owner.Email, true));

        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.ApplicationCreated,
                ResourceType = "Application",
                ResourceId = application.Id.ToString(),
                AppId = application.AppId,
                Description = $"Application '{application.Name}' created",
                AccountId = currentUserId,
                OperatorName = currentAccount,
                Result = "Success",
            });
        }

        return MapApplication(application);
    }

    public async Task<ApplicationDto?> UpdateApplicationAsync(Guid ownerAccountId, Guid applicationId, UpdateApplicationDto dto)
    {
        var application = await GetOwnedApplicationAsync(ownerAccountId, applicationId);
        if (application == null)
        {
            return null;
        }

        application.UpdateInfo(dto.Name, dto.Description);
        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.ApplicationUpdated,
                ResourceType = "Application",
                ResourceId = application.Id.ToString(),
                AppId = application.AppId,
                Description = $"更新应用: {dto.Name}",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return MapApplication(application);
    }

    public async Task<ApplicationDto?> GetApplicationAsync(Guid requesterAccountId, Guid applicationId)
    {
        var application = await _context.Applications
            .AsNoTracking()
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && (x.OwnerAccountId == requesterAccountId || x.Members.Any(m => m.MemberAccountId == requesterAccountId && m.Status == ApplicationMemberStatus.Enabled)));

        if (application == null) return null;

        var dto = MapApplication(application);
        dto.IsAdmin = application.Members.Any(m => m.MemberAccountId == requesterAccountId && m.IsAdmin);
        return dto;
    }

    public async Task<ApplicationConfigDto?> GetApplicationConfigAsync(Guid requesterAccountId, Guid applicationId)
    {
        var application = await _context.Applications
            .Include(x => x.Configuration)
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && (x.OwnerAccountId == requesterAccountId || x.Members.Any(m => m.MemberAccountId == requesterAccountId && m.Status == ApplicationMemberStatus.Enabled)));

        if (application?.Configuration == null)
        {
            return null;
        }

        return MapConfig(application);
    }

    public async Task<ApplicationConfigDto?> GetApplicationConfigByAppIdAsync(string appId)
    {
        var application = await _context.Applications
            .Include(x => x.Configuration)
            .Include(x => x.ClientLoginConfiguration)
            .FirstOrDefaultAsync(x => x.AppId == appId);

        if (application?.Configuration == null)
        {
            return null;
        }

        return MapConfig(application);
    }

    public async Task<ApplicationConfigDto> UpsertApplicationConfigAsync(Guid ownerAccountId, Guid applicationId, UpsertApplicationConfigDto dto)
    {
        var application = await _context.Applications
            .Include(x => x.Configuration)
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId)
            ?? throw new InvalidOperationException("Application not found.");

        var configuration = application.Configuration ?? new ApplicationConfiguration { ApplicationId = applicationId };
        configuration.Update(dto.SessionWindowHours, dto.MaxMemberCount);

        if (application.Configuration == null)
        {
            _context.ApplicationConfigurations.Add(configuration);
            application.Configuration = configuration;
        }

        if (application.Members.Count > configuration.MaxMemberCount)
        {
            throw new InvalidOperationException("Max member count cannot be less than current member count.");
        }

        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.ApplicationConfigUpdated,
                ResourceType = "ApplicationConfiguration",
                ResourceId = applicationId.ToString(),
                AppId = application.AppId,
                Description = "更新应用配置",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return MapConfig(application);
    }

    public async Task<bool> ChangeApplicationStatusAsync(Guid ownerAccountId, Guid applicationId, bool enable)
    {
        var application = await GetOwnedApplicationAsync(ownerAccountId, applicationId);
        if (application == null)
        {
            return false;
        }

        if (enable)
        {
            application.Enable();
        }
        else
        {
            application.Disable();
        }

        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.ApplicationStatusChanged,
                ResourceType = "Application",
                ResourceId = application.Id.ToString(),
                AppId = application.AppId,
                Description = enable ? "启用应用" : "停用应用",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return true;
    }

    public async Task<PagedResultDto<ApplicationMemberDto>> GetApplicationMembersAsync(Guid requesterAccountId, Guid applicationId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var canAccess = await _context.Applications.AnyAsync(x => x.Id == applicationId && (x.OwnerAccountId == requesterAccountId || x.Members.Any(m => m.MemberAccountId == requesterAccountId && m.Status == ApplicationMemberStatus.Enabled)));
        if (!canAccess)
        {
            return new PagedResultDto<ApplicationMemberDto>();
        }

        var query = _context.ApplicationMembers
            .AsNoTracking()
            .Where(x => x.ApplicationId == applicationId)
            .OrderByDescending(x => x.IsOwner)
            .ThenBy(x => x.MemberEmail);

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ApplicationMemberDto
            {
                Id = x.Id,
                MemberAccountId = x.MemberAccountId,
                MemberAccount = x.MemberAccount,
                MemberEmail = x.MemberEmail,
                IsOwner = x.IsOwner,
                IsAdmin = x.IsAdmin,
                Status = x.Status,
                TicketServiceStatus = x.TicketServiceStatus,
                CustomerServiceStatus = x.CustomerServiceStatus,
                Tags = x.Tags.Select(t => new MemberTagDto
                {
                    Id = t.Id,
                    Dimension = t.Dimension,
                    TagValue = t.TagValue
                }).ToList(),
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();

        return new PagedResultDto<ApplicationMemberDto>
        {
            TotalCount = totalCount,
            Items = items
        };
    }

    public async Task<BatchOperationResultDto<ApplicationMemberDto>> AddApplicationMembersAsync(Guid ownerAccountId, Guid applicationId, AddApplicationMembersDto dto)
    {
        var application = await _context.Applications
            .Include(x => x.Configuration)
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId)
            ?? throw new InvalidOperationException("Application not found.");

        var normalizedEmails = dto.MemberEmails
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var result = new BatchOperationResultDto<ApplicationMemberDto>();
        if (normalizedEmails.Count == 0)
        {
            return result;
        }

        var configuration = application.Configuration;
        var configMaxMembers = configuration?.MaxMemberCount ?? int.MaxValue;
        var userConfigMaxMembers = await _identityClient.GetIntConfigAsync(ownerAccountId, "applications.max-member-count", 20);
        var maxMemberCount = Math.Min(configMaxMembers, userConfigMaxMembers);
        var currentCount = application.Members.Count;
        if (currentCount >= maxMemberCount)
        {
            result.FailedKeys.AddRange(normalizedEmails);
            return result;
        }

        var teamMembers = await _teamsClient.GetJoinedMembersByEmailsAsync(new TeamMemberLookupRequestDto
        {
            OwnerAccountId = ownerAccountId,
            Emails = normalizedEmails
        }) ?? new List<TeamMemberLookupDto>();
        var teamMemberMap = teamMembers.ToDictionary(x => x.MemberEmail, StringComparer.OrdinalIgnoreCase);

        foreach (var email in normalizedEmails)
        {
            if (!teamMemberMap.TryGetValue(email, out var teamMember))
            {
                result.FailedKeys.Add($"{email}，无法添加（未找到团队成员）");
                continue;
            }

            if (currentCount >= maxMemberCount)
            {
                result.FailedKeys.Add($"{email}，无法添加（已达到成员数量上限（{maxMemberCount} 个）），需要更大限制请联系管理员。");
                continue;
            }

            var user = await _identityClient.GetUserByIdAsync(teamMember.MemberAccountId);
            if (user == null)
            {
                result.FailedKeys.Add($"{email}，无法添加（未找到用户）");
                continue;
            }

            var existingMember = application.Members.FirstOrDefault(x => x.MemberAccountId == teamMember.MemberAccountId);
            if (existingMember == null)
            {
                existingMember = ApplicationMember.Create(applicationId, teamMember.MemberAccountId, user.Account, teamMember.MemberEmail, false);
                _context.ApplicationMembers.Add(existingMember);
                currentCount++;
            }
            else
            {
                existingMember.Activate(user.Account, teamMember.MemberEmail);
            }

            result.SuccessItems.Add(MapMember(existingMember));
        }

        await _context.SaveChangesAsync();

        if (_eventBus != null && result.SuccessItems.Count > 0)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.AppMemberAdded,
                ResourceType = "ApplicationMember",
                ResourceId = applicationId.ToString(),
                AppId = application.AppId,
                Description = $"添加 {result.SuccessItems.Count} 名成员",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return result;
    }

    public async Task<BatchOperationResultDto<Guid>> RemoveApplicationMembersAsync(Guid ownerAccountId, Guid applicationId, RemoveApplicationMembersDto dto)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId)
            ?? throw new InvalidOperationException("Application not found.");

        var result = new BatchOperationResultDto<Guid>();
        var ids = dto.MemberIds.Distinct().ToList();
        var members = application.Members.Where(x => ids.Contains(x.Id)).ToList();

        foreach (var memberId in ids)
        {
            var member = members.FirstOrDefault(x => x.Id == memberId);
            if (member == null || member.IsOwner)
            {
                result.FailedKeys.Add(memberId.ToString());
                continue;
            }

            _context.ApplicationMembers.Remove(member);
            result.SuccessItems.Add(memberId);
        }

        await _context.SaveChangesAsync();

        if (_eventBus != null && result.SuccessItems.Count > 0)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.AppMemberRemoved,
                ResourceType = "ApplicationMember",
                ResourceId = applicationId.ToString(),
                AppId = application.AppId,
                Description = $"移除 {result.SuccessItems.Count} 名成员",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return result;
    }

    public async Task<bool> ChangeApplicationMemberStatusAsync(Guid ownerAccountId, Guid applicationId, Guid memberId, bool enable)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId);
        if (application == null)
        {
            return false;
        }

        var member = application.Members.FirstOrDefault(x => x.Id == memberId);
        if (member == null)
        {
            return false;
        }

        if (enable)
        {
            member.Enable();
        }
        else
        {
            member.Disable();
        }

        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.AppMemberStatusChanged,
                ResourceType = "ApplicationMember",
                ResourceId = applicationId.ToString(),
                AppId = application.AppId,
                Description = enable ? "启用成员" : "停用成员",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return true;
    }

    public async Task<bool> ChangeMemberAdminStatusAsync(Guid ownerAccountId, Guid applicationId, Guid memberId, bool isAdmin)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId);
        if (application == null)
        {
            return false;
        }

        var member = application.Members.FirstOrDefault(x => x.Id == memberId);
        if (member == null || member.IsOwner)
        {
            return false;
        }

        if (isAdmin) member.SetAdmin();
        else member.RemoveAdmin();

        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.AppMemberAdminChanged,
                ResourceType = "ApplicationMember",
                ResourceId = applicationId.ToString(),
                AppId = application.AppId,
                Description = isAdmin ? "设为管理员" : "取消管理员",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return true;
    }

    public async Task<List<ServiceEnabledMemberDto>> GetAdminMembersAsync(string appId)
    {
        return await _context.ApplicationMembers
            .AsNoTracking()
            .Where(x => x.Application!.AppId == appId
                && x.Status == ApplicationMemberStatus.Enabled
                && (x.IsAdmin || x.IsOwner))
            .Select(x => new ServiceEnabledMemberDto
            {
                MemberAccountId = x.MemberAccountId,
                MemberAccount = x.MemberAccount,
                MemberEmail = x.MemberEmail
            })
            .ToListAsync();
    }

    public async Task<List<ServiceEnabledMemberDto>> GetMembersByAccountIdsAsync(BatchMemberInfoRequest request)
    {
        if (request.AccountIds.Count == 0) return new();

        return await _context.ApplicationMembers
            .AsNoTracking()
            .Where(x => x.Application!.AppId == request.AppId
                && request.AccountIds.Contains(x.MemberAccountId))
            .Select(x => new ServiceEnabledMemberDto
            {
                MemberAccountId = x.MemberAccountId,
                MemberAccount = x.MemberAccount,
                MemberEmail = x.MemberEmail
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyCollection<ApplicationSummaryDto>> GetCreatedApplicationsAsync(Guid ownerAccountId)
    {
        return await _context.Applications
            .AsNoTracking()
            .Where(x => x.OwnerAccountId == ownerAccountId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ApplicationSummaryDto
            {
                Id = x.Id,
                AppId = x.AppId,
                Name = x.Name,
                Description = x.Description,
                Status = x.Status
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyCollection<ApplicationSummaryDto>> GetJoinedApplicationsAsync(Guid memberAccountId)
    {
        return await _context.ApplicationMembers
            .AsNoTracking()
            .Where(x => x.MemberAccountId == memberAccountId && x.Status == ApplicationMemberStatus.Enabled && x.Application!.Status == ApplicationStatus.Enabled)
            .Select(x => new ApplicationSummaryDto
            {
                Id = x.ApplicationId,
                AppId = x.Application!.AppId,
                Name = x.Application.Name,
                Description = x.Application.Description,
                Status = x.Application.Status
            })
            .ToListAsync();
    }

    public async Task<ClientLoginConfigDto?> GetClientLoginConfigAsync(Guid ownerAccountId, Guid applicationId)
    {
        var configuration = await _context.ClientLoginConfigurations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ApplicationId == applicationId && x.Application!.OwnerAccountId == ownerAccountId);

        return configuration == null ? null : MapClientLoginConfig(configuration);
    }

    public async Task<ClientLoginConfigDto> UpsertClientLoginConfigAsync(Guid ownerAccountId, Guid applicationId, UpsertClientLoginConfigDto dto)
    {
        var application = await _context.Applications
            .Include(x => x.ClientLoginConfiguration)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId)
            ?? throw new InvalidOperationException("Application not found.");

        var configuration = application.ClientLoginConfiguration ?? new ClientLoginConfiguration { ApplicationId = applicationId };
        configuration.Update(dto.ClientCode, dto.ClientName, dto.ClientSecret, dto.AuthUrl, dto.ClientPageBaseUrl);

        if (application.ClientLoginConfiguration == null)
        {
            _context.ClientLoginConfigurations.Add(configuration);
            application.ClientLoginConfiguration = configuration;
        }

        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "applications-service",
                ActionType = AuditActionTypes.ClientLoginConfigUpdated,
                ResourceType = "ClientLoginConfig",
                ResourceId = applicationId.ToString(),
                AppId = application.AppId,
                Description = "更新客户登录配置",
                AccountId = ownerAccountId,
                OperatorName = application.OwnerAccount,
                Result = "Success",
            });
        }

        return MapClientLoginConfig(configuration);
    }

    public async Task<ClientLoginAuthResultDto> AuthenticateClientAsync(ClientLoginAuthRequestDto dto)
    {
        var application = await _context.Applications
            .Include(x => x.ClientLoginConfiguration)
            .FirstOrDefaultAsync(x => x.AppId == dto.AppId && x.Status == ApplicationStatus.Enabled)
            ?? throw new InvalidOperationException("Application not found or disabled.");

        var clientConfig = application.ClientLoginConfiguration
            ?? throw new InvalidOperationException("Client login configuration not found.");

        if (!string.Equals(dto.CredentialCode, clientConfig.ClientCode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Credential code is invalid.");
        }

        var expectedSignature = GenerateSignature(clientConfig.ClientSecret, $"{dto.AppId}:{dto.CredentialCode}");
        if (!string.Equals(expectedSignature, dto.Signature, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Signature is invalid.");
        }

        var httpClient = _httpClientFactory.CreateClient("ClientLoginAuth");
        var response = await httpClient.PostAsJsonAsync(clientConfig.AuthUrl, new
        {
            dto.AppId,
            CredentialCode = dto.CredentialCode,
            Signature = GenerateSignature(clientConfig.ClientSecret, dto.CredentialCode)
        });
        response.EnsureSuccessStatusCode();

        var userInfo = await response.Content.ReadFromJsonAsync<ClientAuthUserInfoDto>()
            ?? throw new InvalidOperationException("Client auth response is invalid.");

        var accessToken = _tokenService.GenerateAccessToken(application.Id, application.AppId, userInfo.CustomerId, userInfo.CustomerName);
        var refreshTokenValue = _tokenService.GenerateRefreshToken();

        _context.CustomerRefreshTokens.Add(new CustomerRefreshToken
        {
            ApplicationId = application.Id,
            CustomerId = userInfo.CustomerId,
            Token = refreshTokenValue,
            ExpiryDate = DateTime.UtcNow.AddDays(7)
        });

        _context.CustomerLoginRecords.Add(new CustomerLoginRecord
        {
            ApplicationId = application.Id,
            ClientCode = clientConfig.ClientCode,
            ClientName = clientConfig.ClientName,
            CustomerId = userInfo.CustomerId,
            CustomerName = userInfo.CustomerName,
            LoginTime = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return CreateClientLoginAuthResult(application, userInfo.CustomerId, userInfo.CustomerName, refreshTokenValue);
    }

    public async Task<ClientLoginAuthResultDto> RefreshClientTokenAsync(ClientRefreshTokenRequestDto dto)
    {
        var refreshToken = await _context.CustomerRefreshTokens
            .FirstOrDefaultAsync(x => x.Token == dto.RefreshToken)
            ?? throw new InvalidOperationException("Refresh token is invalid.");

        if (!refreshToken.IsActive)
        {
            throw new InvalidOperationException("Refresh token is invalid or expired.");
        }

        var application = await _context.Applications
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == refreshToken.ApplicationId && x.Status == ApplicationStatus.Enabled)
            ?? throw new InvalidOperationException("Application not found or disabled.");

        var customerName = await _context.CustomerLoginRecords
            .AsNoTracking()
            .Where(x => x.ApplicationId == refreshToken.ApplicationId && x.CustomerId == refreshToken.CustomerId)
            .OrderByDescending(x => x.LoginTime)
            .Select(x => x.CustomerName)
            .FirstOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new InvalidOperationException("Customer login record not found.");
        }

        refreshToken.Revoke();

        var nextRefreshTokenValue = _tokenService.GenerateRefreshToken();

        _context.CustomerRefreshTokens.Add(new CustomerRefreshToken
        {
            ApplicationId = refreshToken.ApplicationId,
            CustomerId = refreshToken.CustomerId,
            Token = nextRefreshTokenValue,
            ExpiryDate = DateTime.UtcNow.AddDays(7)
        });

        await _context.SaveChangesAsync();

        return CreateClientLoginAuthResult(application, refreshToken.CustomerId, customerName, nextRefreshTokenValue);
    }

    private ClientLoginAuthResultDto CreateClientLoginAuthResult(
        AiApplication application,
        string customerId,
        string customerName,
        string refreshTokenValue)
    {
        var accessToken = _tokenService.GenerateAccessToken(application.Id, application.AppId, customerId, customerName);

        return new ClientLoginAuthResultDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            CustomerId = customerId,
            CustomerName = customerName
        };
    }

    public async Task<ApplicationAccessDto?> GetApplicationAccessAsync(string appId, Guid? requesterAccountId)
    {
        var application = await _context.Applications
            .AsNoTracking()
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.AppId == appId);

        if (application == null)
        {
            return null;
        }

        var hasAccess = !requesterAccountId.HasValue
            || application.OwnerAccountId == requesterAccountId.Value
            || application.Members.Any(x => x.MemberAccountId == requesterAccountId.Value && x.Status == ApplicationMemberStatus.Enabled);

        return new ApplicationAccessDto
        {
            ApplicationId = application.Id,
            AppId = application.AppId,
            Name = application.Name,
            IsEnabled = application.Status == ApplicationStatus.Enabled,
            HasAccess = hasAccess,
            OwnerAccountId = application.OwnerAccountId,
            IsOwner = requesterAccountId.HasValue && application.OwnerAccountId == requesterAccountId.Value
        };
    }

    public async Task DisableMembersByAccountIdAsync(Guid memberAccountId)
    {
        var members = await _context.ApplicationMembers
            .Where(x => x.MemberAccountId == memberAccountId && !x.IsOwner && x.Status == ApplicationMemberStatus.Enabled)
            .ToListAsync();

        if (members.Count == 0)
        {
            return;
        }

        foreach (var member in members)
        {
            member.Disable();
        }

        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateTicketServiceStatusAsync(Guid applicationId, Guid memberId, bool enable, Guid requesterAccountId)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId);
        if (application == null) return false;

        var isOwner = application.OwnerAccountId == requesterAccountId;
        var isSelf = application.Members.Any(m => m.Id == memberId && m.MemberAccountId == requesterAccountId);
        if (!isOwner && !isSelf) return false;

        var member = application.Members.FirstOrDefault(x => x.Id == memberId);
        if (member == null) return false;

        if (enable) member.EnableTicketService();
        else member.DisableTicketService();

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateCustomerServiceStatusAsync(Guid applicationId, Guid memberId, bool enable, Guid requesterAccountId)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId);
        if (application == null) return false;

        var isOwner = application.OwnerAccountId == requesterAccountId;
        var isSelf = application.Members.Any(m => m.Id == memberId && m.MemberAccountId == requesterAccountId);
        if (!isOwner && !isSelf) return false;

        var member = application.Members.FirstOrDefault(x => x.Id == memberId);
        if (member == null) return false;

        if (enable) member.EnableCustomerService();
        else member.DisableCustomerService();

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<PagedResultDto<MemberTagDto>> GetMemberTagsAsync(Guid applicationId, Guid memberId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);

        var query = _context.MemberTags
            .AsNoTracking()
            .Where(x => x.ApplicationMember.ApplicationId == applicationId && x.ApplicationMemberId == memberId);

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Dimension)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new MemberTagDto
            {
                Id = x.Id,
                Dimension = x.Dimension,
                TagValue = x.TagValue
            })
            .ToListAsync();

        return new PagedResultDto<MemberTagDto> { TotalCount = totalCount, Items = items };
    }

    public async Task<MemberTagDto> AddOrUpdateMemberTagAsync(Guid applicationId, Guid memberId, UpdateMemberTagDto dto, Guid requesterAccountId)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId)
            ?? throw new InvalidOperationException("Application not found.");

        var isOwner = application.OwnerAccountId == requesterAccountId;
        var isSelf = application.Members.Any(m => m.Id == memberId && m.MemberAccountId == requesterAccountId);
        if (!isOwner && !isSelf)
            throw new InvalidOperationException("No permission.");

        var member = application.Members.FirstOrDefault(x => x.Id == memberId)
            ?? throw new InvalidOperationException("Member not found.");

        var existingTag = await _context.MemberTags
            .FirstOrDefaultAsync(x => x.ApplicationMemberId == memberId && x.Dimension == dto.Dimension.Trim());

        if (existingTag != null)
        {
            existingTag.UpdateTagValue(dto.TagValue);
        }
        else
        {
            existingTag = MemberTag.Create(member, application.AppId, dto.Dimension, dto.TagValue);
            _context.MemberTags.Add(existingTag);
        }

        await _context.SaveChangesAsync();

        return new MemberTagDto
        {
            Id = existingTag.Id,
            Dimension = existingTag.Dimension,
            TagValue = existingTag.TagValue
        };
    }

    public async Task<bool> RemoveMemberTagAsync(Guid applicationId, Guid memberId, Guid tagId, Guid requesterAccountId)
    {
        var application = await _context.Applications
            .Include(x => x.Members)
            .FirstOrDefaultAsync(x => x.Id == applicationId);
        if (application == null) return false;

        var isOwner = application.OwnerAccountId == requesterAccountId;
        var isSelf = application.Members.Any(m => m.Id == memberId && m.MemberAccountId == requesterAccountId);
        if (!isOwner && !isSelf) return false;

        var tag = await _context.MemberTags
            .FirstOrDefaultAsync(x => x.Id == tagId && x.ApplicationMemberId == memberId);
        if (tag == null) return false;

        _context.MemberTags.Remove(tag);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<ServiceEnabledMemberDto>> GetTicketServiceEnabledMembersAsync(string appId)
    {
        return await _context.ApplicationMembers
            .AsNoTracking()
            .Where(x => x.Application!.AppId == appId
                && x.Status == ApplicationMemberStatus.Enabled
                && x.TicketServiceStatus == ServiceStatus.Enabled)
            .Select(x => new ServiceEnabledMemberDto
            {
                MemberAccountId = x.MemberAccountId,
                MemberAccount = x.MemberAccount,
                MemberEmail = x.MemberEmail
            })
            .ToListAsync();
    }

    public async Task<List<ServiceEnabledMemberDto>> GetCustomerServiceEnabledMembersAsync(string appId)
    {
        return await _context.ApplicationMembers
            .AsNoTracking()
            .Where(x => x.Application!.AppId == appId
                && x.Status == ApplicationMemberStatus.Enabled
                && x.CustomerServiceStatus == ServiceStatus.Enabled)
            .Select(x => new ServiceEnabledMemberDto
            {
                MemberAccountId = x.MemberAccountId,
                MemberAccount = x.MemberAccount,
                MemberEmail = x.MemberEmail
            })
            .ToListAsync();
    }

    public async Task<List<MemberTagQueryDto>> GetMemberTagsByAccountAsync(string appId, string memberAccount)
    {
        return await _context.MemberTags
            .AsNoTracking()
            .Where(x => x.AppId == appId && x.MemberAccount == memberAccount)
            .Select(x => new MemberTagQueryDto
            {
                Dimension = x.Dimension,
                TagValue = x.TagValue
            })
            .ToListAsync();
    }

    public async Task<ClientLoginConfigDto> UpdateAllowedFramingDomainsAsync(Guid ownerAccountId, Guid applicationId, UpdateAllowedFramingDomainsDto dto)
    {
        var application = await _context.Applications
            .Include(x => x.ClientLoginConfiguration)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId)
            ?? throw new InvalidOperationException("Application not found.");

        var configuration = application.ClientLoginConfiguration
            ?? throw new InvalidOperationException("Client login configuration not found.");

        configuration.UpdateAllowedFramingDomains(dto.Domains);
        await _context.SaveChangesAsync();

        if (_broadcastEventBus != null)
        {
            await _broadcastEventBus.PublishAsync(new FramingDomainsChangedBroadcastEvent());
        }

        return MapClientLoginConfig(configuration);
    }

    public async Task<AllowedFramingDomainsDto> GetAggregatedFramingDomainsAsync()
    {
        var configs = await _context.ClientLoginConfigurations
            .AsNoTracking()
            .Include(x => x.Application)
            .Where(x => x.Application!.Status == ApplicationStatus.Enabled
                && x.AllowedFramingDomains.Count > 0)
            .ToListAsync();

        var domains = configs
            .SelectMany(x => x.AllowedFramingDomains)
            .Distinct()
            .ToList();

        return new AllowedFramingDomainsDto
        {
            Domains = domains,
            LastUpdatedAt = DateTime.UtcNow
        };
    }

    private async Task<AiApplication?> GetOwnedApplicationAsync(Guid ownerAccountId, Guid applicationId)
    {
        return await _context.Applications.FirstOrDefaultAsync(x => x.Id == applicationId && x.OwnerAccountId == ownerAccountId);
    }

    private static ApplicationDto MapApplication(AiApplication application)
    {
        return new ApplicationDto
        {
            Id = application.Id,
            OwnerAccountId = application.OwnerAccountId,
            OwnerAccount = application.OwnerAccount,
            Name = application.Name,
            AppId = application.AppId,
            Description = application.Description,
            CreatedAt = application.CreatedAt,
            Status = application.Status
        };
    }

    private static ApplicationConfigDto MapConfig(AiApplication application)
    {
        return new ApplicationConfigDto
        {
            ApplicationId = application.Id,
            AppId = application.AppId,
            SessionWindowHours = application.Configuration!.SessionWindowHours,
            MaxMemberCount = application.Configuration.MaxMemberCount,
            UpdatedAt = application.Configuration.UpdatedAt,
            ClientCode = application.ClientLoginConfiguration?.ClientCode,
            ClientSecret = application.ClientLoginConfiguration?.ClientSecret,
            AuthUrl = application.ClientLoginConfiguration?.AuthUrl,
            ClientPageBaseUrl = application.ClientLoginConfiguration?.ClientPageBaseUrl,
            AllowedFramingDomains = application.ClientLoginConfiguration?.AllowedFramingDomains?.ToList() ?? new()
        };
    }

    private static ApplicationMemberDto MapMember(ApplicationMember member)
    {
        return new ApplicationMemberDto
        {
            Id = member.Id,
            MemberAccountId = member.MemberAccountId,
            MemberAccount = member.MemberAccount,
            MemberEmail = member.MemberEmail,
            IsOwner = member.IsOwner,
            IsAdmin = member.IsAdmin,
            Status = member.Status,
            TicketServiceStatus = member.TicketServiceStatus,
            CustomerServiceStatus = member.CustomerServiceStatus,
            Tags = member.Tags?.Select(t => new MemberTagDto
            {
                Id = t.Id,
                Dimension = t.Dimension,
                TagValue = t.TagValue
            }).ToList() ?? new(),
            UpdatedAt = member.UpdatedAt
        };
    }

    private static ClientLoginConfigDto MapClientLoginConfig(ClientLoginConfiguration configuration)
    {
        return new ClientLoginConfigDto
        {
            ApplicationId = configuration.ApplicationId,
            ClientCode = configuration.ClientCode,
            ClientName = configuration.ClientName,
            ClientSecret = configuration.ClientSecret,
            AuthUrl = configuration.AuthUrl,
            ClientPageBaseUrl = configuration.ClientPageBaseUrl,
            AllowedFramingDomains = configuration.AllowedFramingDomains.ToList(),
            UpdatedAt = configuration.UpdatedAt
        };
    }

    private static string GenerateSignature(string secret, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}
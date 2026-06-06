using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Frameworks.EventBus.Abstractions;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.AuditLog.Abstractions.Constants;
using Identity.InternalClient;
using Teams.Host.Application.Dtos;
using Teams.Host.Domain.Entities;
using Teams.Host.Domain.Enums;
using Teams.Host.Infrastructure.Data;
using Teams.Host.Events;

namespace Teams.Host.Application;

public class TeamService : ITeamService
{
    private readonly TeamsDbContext _context;
    private readonly IIdentityInternalClient _identityClient;
    private readonly IEventBus? _eventBus;

    public TeamService(TeamsDbContext context, IIdentityInternalClient identityClient, IServiceProvider serviceProvider)
    {
        _context = context;
        _identityClient = identityClient;
        _eventBus = serviceProvider.GetService<IEventBus>();
    }

    public async Task<bool> InviteMemberAsync(Guid ownerAccountId, InviteMemberDto dto)
    {
        var team = await _context.Teams
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.OwnerAccountId == ownerAccountId);
        if (team == null) return false;

        var maxMembers = await _identityClient.GetIntConfigAsync(ownerAccountId, "teams.max-member-count", 20);
        var joinedCount = team.Members.Count(m => m.JoinStatus == JoinStatus.Joined);
        if (joinedCount >= maxMembers)
        {
            throw new InvalidOperationException($"团队成员数量已达到上限（{maxMembers}人），需要更大限制请联系管理员。");
        }

        // Query identity service to get the member account ID by email
        var user = await _identityClient.GetUserByEmailAsync(dto.MemberEmail);
        if(user == null) return false;

        var existingMember = await _context.TeamMembers
            .FirstOrDefaultAsync(tm => tm.TeamId == team.Id && tm.MemberAccountId == user.Id);

        if (existingMember != null) return true; // Ignore if already has record

        var newMember = new TeamMember
        {
            TeamId = team.Id,
            MemberAccountId = user.Id,
            MemberEmail = dto.MemberEmail,
            JoinStatus = JoinStatus.Invited
        };

        _context.TeamMembers.Add(newMember);
        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            var ownerUser = await _identityClient.GetUserByIdAsync(ownerAccountId);
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "teams-service",
                ActionType = AuditActionTypes.MemberInvited,
                ResourceType = "Team",
                ResourceId = team.Id.ToString(),
                Description = $"邀请成员 {dto.MemberEmail}",
                AccountId = ownerAccountId,
                TargetUserId = user.Id,
                OperatorName = ownerUser?.Account ?? ownerAccountId.ToString(),
                Result = "Success",
            });
        }

        return true;
    }

    public async Task<bool> ApplyToJoinAsync(Guid memberAccountId, string teamCode)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Code == teamCode);
        if (team == null) return false;

        var hasJoinedAnother = await HasJoinedAnotherTeamAsync(memberAccountId);

        if (hasJoinedAnother) return false;

        var existingMember = await _context.TeamMembers
            .FirstOrDefaultAsync(tm => tm.TeamId == team.Id && tm.MemberAccountId == memberAccountId);

        if (existingMember != null) return true; // Ignore if already has record

        var memberEmail = await ResolveMemberEmailAsync(memberAccountId);

        var newMember = new TeamMember
        {
            TeamId = team.Id,
            MemberAccountId = memberAccountId,
            MemberEmail = memberEmail,
            JoinStatus = JoinStatus.Applying
        };

        _context.TeamMembers.Add(newMember);
        await _context.SaveChangesAsync();
        
        return true;
    }

    public async Task<bool> ApproveApplicationAsync(Guid ownerAccountId, Guid memberId)
    {
        var member = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm => tm.Id == memberId && tm.Team!.OwnerAccountId == ownerAccountId);

        if (member == null) return false;

        if (member.JoinStatus == JoinStatus.Joined)
        {
            return true;
        }

        if (member.JoinStatus != JoinStatus.Applying)
        {
            return false;
        }

        var maxMembers = await _identityClient.GetIntConfigAsync(ownerAccountId, "teams.max-member-count", 20);
        var joinedCount = await _context.TeamMembers
            .CountAsync(tm => tm.Team!.OwnerAccountId == ownerAccountId && tm.JoinStatus == JoinStatus.Joined);
        if (joinedCount >= maxMembers)
        {
            throw new InvalidOperationException($"团队成员数量已达到上限（{maxMembers}人），需要更大限制请联系管理员。");
        }

        var hasJoinedAnother = await HasJoinedAnotherTeamAsync(member.MemberAccountId, member.Id);
            
        if (hasJoinedAnother)
        {
            var staleApplications = await _context.TeamMembers
                .Where(tm => tm.MemberAccountId == member.MemberAccountId && tm.JoinStatus != JoinStatus.Joined)
                .ToListAsync();

            _context.TeamMembers.RemoveRange(staleApplications);
            await _context.SaveChangesAsync();
            return true;
        }

        member.JoinStatus = JoinStatus.Joined;
        member.JoinTime = DateTime.UtcNow;

        // Optionally, decline other applications
        var openApplications = await _context.TeamMembers
            .Where(tm => tm.MemberAccountId == member.MemberAccountId && tm.JoinStatus != JoinStatus.Joined && tm.Id != member.Id)
            .ToListAsync();
            
        _context.TeamMembers.RemoveRange(openApplications);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AcceptInvitationAsync(Guid memberAccountId, Guid teamId)
    {
        var member = await _context.TeamMembers
            .FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.MemberAccountId == memberAccountId && tm.JoinStatus == JoinStatus.Invited);
            
        if (member == null) return false;

        var hasJoinedAnother = await HasJoinedAnotherTeamAsync(memberAccountId, member.Id);
            
        if (hasJoinedAnother) return false;

        member.JoinStatus = JoinStatus.Joined;
        member.JoinTime = DateTime.UtcNow;

        var openApplications = await _context.TeamMembers
            .Where(tm => tm.MemberAccountId == memberAccountId && tm.JoinStatus != JoinStatus.Joined && tm.Id != member.Id)
            .ToListAsync();
            
        _context.TeamMembers.RemoveRange(openApplications);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveMemberAsync(Guid ownerAccountId, Guid memberId)
    {
        var member = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm => tm.Id == memberId && tm.Team!.OwnerAccountId == ownerAccountId && tm.JoinStatus == JoinStatus.Joined);
            
        if (member == null || member.MemberAccountId == ownerAccountId) return false;

        var memberAccountId = member.MemberAccountId;
        _context.TeamMembers.Remove(member);
        await _context.SaveChangesAsync();

        if (_eventBus != null)
        {
            await _eventBus.PublishAsync(new TeamMemberRemovedIntegrationEvent
            {
                MemberAccountId = memberAccountId
            });

            var ownerUser = await _identityClient.GetUserByIdAsync(ownerAccountId);
            await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
            {
                ServiceName = "teams-service",
                ActionType = AuditActionTypes.MemberRemoved,
                ResourceType = "Team",
                ResourceId = member.TeamId.ToString(),
                Description = $"移除成员 {member.MemberEmail}",
                AccountId = ownerAccountId,
                TargetUserId = memberAccountId,
                OperatorName = ownerUser?.Account ?? ownerAccountId.ToString(),
                Result = "Success",
            });
        }

        return true;
    }

    public async Task<bool> RemoveInvitationAsync(Guid ownerAccountId, Guid memberId)
    {
        var member = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm => tm.Id == memberId && tm.Team!.OwnerAccountId == ownerAccountId && tm.JoinStatus == JoinStatus.Invited);
            
        if (member == null) return false;

        _context.TeamMembers.Remove(member);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<TeamContextDto> CreateOrUpdateTeamAsync(Guid ownerAccountId, CreateOrUpdateTeamDto dto)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.OwnerAccountId == ownerAccountId);
        if (team == null)
        {
            var joinedTeamMembership = await _context.TeamMembers
                .Include(tm => tm.Team)
                .FirstOrDefaultAsync(tm => tm.MemberAccountId == ownerAccountId && tm.JoinStatus == JoinStatus.Joined);

            if (joinedTeamMembership?.Team != null && joinedTeamMembership.Team.OwnerAccountId != ownerAccountId)
            {
                throw new UnauthorizedAccessException("Only team owner can update team info.");
            }

            // Verify if code is unique 
            var codeExists = await _context.Teams.AnyAsync(t => t.Code == dto.Code);
            if(codeExists) 
                throw new InvalidOperationException("Team code must be unique.");

            team = new Team
            {
                OwnerAccountId = ownerAccountId,
                Name = dto.Name,
                Code = dto.Code,
                Description = dto.Description
            };
            _context.Teams.Add(team);

            if (_eventBus != null)
            {
                var ownerUser = await _identityClient.GetUserByIdAsync(ownerAccountId);
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "teams-service",
                    ActionType = AuditActionTypes.TeamCreated,
                    ResourceType = "Team",
                    ResourceId = team.Id.ToString(),
                    Description = $"创建团队 '{dto.Name}'",
                    AccountId = ownerAccountId,
                    OperatorName = ownerUser?.Account ?? ownerAccountId.ToString(),
                    Result = "Success",
                });
            }
        }
        else
        {
            if (dto.Code != team.Code)
            {
                 var codeExists = await _context.Teams.AnyAsync(t => t.Code == dto.Code);
                 if(codeExists)
                     throw new InvalidOperationException("Team code must be unique.");
            }
            team.Name = dto.Name ?? team.Name;
            team.Code = dto.Code ?? team.Code;
            team.Description = dto.Description ?? team.Description;
        }

        await EnsureOwnerMemberAsync(team, ownerAccountId);

        await _context.SaveChangesAsync();

        return (await BuildTeamContextAsync(ownerAccountId))!;
    }

    public async Task<TeamContextDto?> GetCurrentTeamAsync(Guid ownerAccountId)
    {
        return await BuildTeamContextAsync(ownerAccountId);
    }

    private async Task<TeamContextDto?> BuildTeamContextAsync(Guid accountId)
    {
        var ownedTeam = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.OwnerAccountId == accountId);

        var joinedMembership = await _context.TeamMembers
            .AsNoTracking()
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm => tm.MemberAccountId == accountId && tm.JoinStatus == JoinStatus.Joined && tm.Team != null && tm.Team.OwnerAccountId != accountId);

        if (ownedTeam == null && joinedMembership?.Team == null)
        {
            return null;
        }

        return new TeamContextDto
        {
            OwnedTeam = ownedTeam == null ? null : MapTeam(ownedTeam, true),
            JoinedTeam = joinedMembership?.Team == null ? null : MapTeam(joinedMembership.Team, false)
        };
    }

    private static TeamDto MapTeam(Team team, bool isOwner)
    {
        return new TeamDto
        {
            Id = team.Id,
            Name = team.Name,
            Code = team.Code,
            Description = team.Description,
            OwnerAccountId = team.OwnerAccountId,
            IsOwner = isOwner
        };
    }

    public async Task<IEnumerable<TeamMemberDto>> GetMembersAsync(Guid ownerAccountId, int page, int pageSize)
    {
        return await GetMembersByStatus(ownerAccountId, JoinStatus.Joined, page, pageSize);
    }

    public async Task<PagedResultDto<TeamMemberDto>> LookupJoinedMembersAsync(Guid ownerAccountId, int page, int pageSize, string? keyword)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Max(pageSize, 1);
        var normalizedKeyword = keyword?.Trim();

        var query = _context.TeamMembers
            .AsNoTracking()
            .Include(tm => tm.Team)
            .Where(tm => tm.Team!.OwnerAccountId == ownerAccountId && tm.JoinStatus == JoinStatus.Joined);

        if (!string.IsNullOrWhiteSpace(normalizedKeyword))
        {
            query = query.Where(tm => tm.MemberEmail.Contains(normalizedKeyword));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(tm => tm.MemberEmail)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(tm => new TeamMemberDto
            {
                Id = tm.Id,
                TeamId = tm.TeamId,
                MemberAccountId = tm.MemberAccountId,
                MemberEmail = tm.MemberEmail,
                Status = tm.Status,
                JoinStatus = tm.JoinStatus,
                JoinTime = tm.JoinTime
            })
            .ToListAsync();

        return new PagedResultDto<TeamMemberDto>
        {
            TotalCount = totalCount,
            Items = await PopulateMissingEmailsAsync(items)
        };
    }

    public async Task<IEnumerable<TeamMemberDto>> GetInvitingMembersAsync(Guid ownerAccountId, int page, int pageSize)
    {
        return await GetMembersByStatus(ownerAccountId, JoinStatus.Invited, page, pageSize);
    }

    public async Task<IEnumerable<TeamMemberDto>> GetApplyingMembersAsync(Guid ownerAccountId, int page, int pageSize)
    {
        return await GetMembersByStatus(ownerAccountId, JoinStatus.Applying, page, pageSize);
    }

    private async Task<IEnumerable<TeamMemberDto>> GetMembersByStatus(Guid ownerAccountId, JoinStatus status, int page, int pageSize)
    {
         var skip = (page - 1) * pageSize;
         var members = await _context.TeamMembers
            .Include(tm => tm.Team)
            .Where(tm => tm.Team!.OwnerAccountId == ownerAccountId && tm.JoinStatus == status)
            .Skip(skip)
            .Take(pageSize)
            .Select(tm => new TeamMemberDto
            {
                Id = tm.Id,
                TeamId = tm.TeamId,
                MemberAccountId = tm.MemberAccountId,
                MemberEmail = tm.MemberEmail,
                Status = tm.Status,
                JoinStatus = tm.JoinStatus,
                JoinTime = tm.JoinTime
            })
            .ToListAsync();

         return await PopulateMissingEmailsAsync(members);
    }

    public async Task<IEnumerable<TeamMemberDto>> GetMyInvitationsAsync(Guid memberAccountId)
    {
        return await _context.TeamMembers
            .Where(tm => tm.MemberAccountId == memberAccountId && tm.JoinStatus == JoinStatus.Invited)
            .Select(tm => new TeamMemberDto
            {
                Id = tm.Id,
                TeamId = tm.TeamId,
                MemberAccountId = tm.MemberAccountId,
                MemberEmail = tm.MemberEmail,
                Status = tm.Status,
                JoinStatus = tm.JoinStatus,
                JoinTime = tm.JoinTime
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<TeamMemberDto>> GetMyApplicationsAsync(Guid memberAccountId)
    {
        var members = await _context.TeamMembers
            .Where(tm => tm.MemberAccountId == memberAccountId && tm.JoinStatus == JoinStatus.Applying)
            .Select(tm => new TeamMemberDto
            {
                Id = tm.Id,
                TeamId = tm.TeamId,
                MemberAccountId = tm.MemberAccountId,
                MemberEmail = tm.MemberEmail,
                Status = tm.Status,
                JoinStatus = tm.JoinStatus,
                JoinTime = tm.JoinTime
            })
            .ToListAsync();

        return await PopulateMissingEmailsAsync(members);
    }

    public async Task<bool> LeaveTeamAsync(Guid memberAccountId)
    {
        var memberships = await _context.TeamMembers
            .Include(tm => tm.Team)
            .Where(tm => tm.MemberAccountId == memberAccountId && tm.JoinStatus == JoinStatus.Joined && tm.Team!.OwnerAccountId != memberAccountId)
            .ToListAsync();
            
        if (!memberships.Any()) return false;
        
        _context.TeamMembers.RemoveRange(memberships);
        await _context.SaveChangesAsync();
        
        return true;
    }

    public async Task<IReadOnlyCollection<TeamMemberLookupDto>> GetJoinedMembersByEmailsAsync(Guid ownerAccountId, IEnumerable<string> emails)
    {
        var normalizedEmails = emails
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLower())
            .Distinct()
            .ToList();

        if (normalizedEmails.Count == 0)
        {
            return Array.Empty<TeamMemberLookupDto>();
        }

        return await _context.TeamMembers
            .Include(x => x.Team)
            .Where(x => x.Team!.OwnerAccountId == ownerAccountId && x.JoinStatus == JoinStatus.Joined && normalizedEmails.Contains(x.MemberEmail.ToLower()))
            .Select(x => new TeamMemberLookupDto
            {
                MemberAccountId = x.MemberAccountId,
                MemberEmail = x.MemberEmail
            })
            .ToListAsync();
    }

    private async Task EnsureOwnerMemberAsync(Team team, Guid ownerAccountId)
    {
        var ownerMember = await _context.TeamMembers.FirstOrDefaultAsync(x => x.TeamId == team.Id && x.MemberAccountId == ownerAccountId);
        if (ownerMember == null)
        {
            var ownerUser = await _identityClient.GetUserByIdAsync(ownerAccountId)
                ?? throw new InvalidOperationException("Owner account not found.");

            _context.TeamMembers.Add(new TeamMember
            {
                TeamId = team.Id,
                MemberAccountId = ownerAccountId,
                MemberEmail = ownerUser.Email,
                Status = MemberStatus.Enabled,
                JoinStatus = JoinStatus.Joined,
                JoinTime = DateTime.UtcNow
            });
        }
    }

    private async Task<List<TeamMemberDto>> PopulateMissingEmailsAsync(List<TeamMemberDto> members)
    {
        foreach (var member in members.Where(NeedsEmailResolution))
        {
            member.MemberEmail = await ResolveMemberEmailAsync(member.MemberAccountId, member.MemberEmail);
        }

        return members;
    }

    private async Task<string> ResolveMemberEmailAsync(Guid memberAccountId, string fallbackEmail = "")
    {
        var user = await _identityClient.GetUserByIdAsync(memberAccountId);
        return string.IsNullOrWhiteSpace(user?.Email) ? fallbackEmail : user.Email;
    }

    private Task<bool> HasJoinedAnotherTeamAsync(Guid memberAccountId, Guid? excludedMemberId = null)
    {
        return _context.TeamMembers
            .Include(tm => tm.Team)
            .AnyAsync(tm =>
                tm.MemberAccountId == memberAccountId &&
                tm.JoinStatus == JoinStatus.Joined &&
                tm.Team != null &&
                tm.Team.OwnerAccountId != memberAccountId &&
                (!excludedMemberId.HasValue || tm.Id != excludedMemberId.Value));
    }

    private static bool NeedsEmailResolution(TeamMemberDto member)
    {
        return string.IsNullOrWhiteSpace(member.MemberEmail) || !member.MemberEmail.Contains('@');
    }
}
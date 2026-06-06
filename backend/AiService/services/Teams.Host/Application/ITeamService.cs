using Teams.Host.Application.Dtos;

namespace Teams.Host.Application;

public interface ITeamService
{
    // 邀请入团
    Task<bool> InviteMemberAsync(Guid ownerAccountId, InviteMemberDto dto);
    
    // 申请入团
    Task<bool> ApplyToJoinAsync(Guid memberAccountId, string teamCode);
    
    // 通过申请
    Task<bool> ApproveApplicationAsync(Guid ownerAccountId, Guid memberId);
    
    // 接受邀请
    Task<bool> AcceptInvitationAsync(Guid memberAccountId, Guid teamId);
    
    // 移除成员
    Task<bool> RemoveMemberAsync(Guid ownerAccountId, Guid memberId);
    
    // 移除邀请记录
    Task<bool> RemoveInvitationAsync(Guid ownerAccountId, Guid memberId);
    
    // 创建或者更新团队基本信息
    Task<TeamContextDto> CreateOrUpdateTeamAsync(Guid ownerAccountId, CreateOrUpdateTeamDto dto);

    // 获取当前主账号所属团队信息
    Task<TeamContextDto?> GetCurrentTeamAsync(Guid ownerAccountId);

    // 获取成员列表（主账号端，支持分页）
    Task<IEnumerable<TeamMemberDto>> GetMembersAsync(Guid ownerAccountId, int page, int pageSize);

    // 供前端分页查询已加入团队的成员，用于应用成员选择弹窗
    Task<PagedResultDto<TeamMemberDto>> LookupJoinedMembersAsync(Guid ownerAccountId, int page, int pageSize, string? keyword);
    
    // 获取邀请中列表（主账号端，支持分页）
    Task<IEnumerable<TeamMemberDto>> GetInvitingMembersAsync(Guid ownerAccountId, int page, int pageSize);
    
    // 获取申请中列表（主账号端，支持分页）
    Task<IEnumerable<TeamMemberDto>> GetApplyingMembersAsync(Guid ownerAccountId, int page, int pageSize);
    
    // 获取被邀请记录（成员端）
    Task<IEnumerable<TeamMemberDto>> GetMyInvitationsAsync(Guid memberAccountId);
    
    // 获取申请中记录（成员端）
    Task<IEnumerable<TeamMemberDto>> GetMyApplicationsAsync(Guid memberAccountId);
    
    // 离开团队（成员端）
    Task<bool> LeaveTeamAsync(Guid memberAccountId);

    // 供应用服务按邮箱批量查询已加入团队的成员
    Task<IReadOnlyCollection<TeamMemberLookupDto>> GetJoinedMembersByEmailsAsync(Guid ownerAccountId, IEnumerable<string> emails);
}
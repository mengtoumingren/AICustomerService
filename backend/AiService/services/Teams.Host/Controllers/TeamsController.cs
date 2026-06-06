using Microsoft.AspNetCore.Mvc;
using Teams.Host.Application.Dtos;
using Teams.Host.Application;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Teams.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class TeamsController : ControllerBase
{
    private readonly ITeamService _teamService;
    private readonly ICurrentUser _currentUser;

    public TeamsController(ITeamService teamService, ICurrentUser currentUser)
    {
        _teamService = teamService;
        _currentUser = currentUser;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrUpdateTeam([FromBody] CreateOrUpdateTeamDto dto)
    {
        var result = await _teamService.CreateOrUpdateTeamAsync(_currentUser.Id, dto);
        return Ok(result);
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrentTeam()
    {
        var result = await _teamService.GetCurrentTeamAsync(_currentUser.Id);
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpPost("invite")]
    public async Task<IActionResult> InviteMember([FromBody] InviteMemberDto dto)
    {
        var success = await _teamService.InviteMemberAsync(_currentUser.Id, dto);
        if (!success) return BadRequest("Unable to invite member.");
        return Ok();
    }

    [HttpPost("apply/{teamCode}")]
    public async Task<IActionResult> ApplyToJoin(string teamCode)
    {
        var success = await _teamService.ApplyToJoinAsync(_currentUser.Id, teamCode);
        if (!success) return BadRequest("Unable to apply. Team code might be invalid.");
        return Ok();
    }

    [HttpPost("approve/{memberId}")]
    public async Task<IActionResult> ApproveApplication(Guid memberId)
    {
        var success = await _teamService.ApproveApplicationAsync(_currentUser.Id, memberId);
        if (!success) return BadRequest("Unable to approve application. User may have joined another team.");
        return Ok();
    }

    [HttpPost("accept/{teamId}")]
    public async Task<IActionResult> AcceptInvitation(Guid teamId)
    {
        var success = await _teamService.AcceptInvitationAsync(_currentUser.Id, teamId);
        if (!success) return BadRequest("Unable to accept invitation. User may have joined another team.");
        return Ok();
    }

    [HttpDelete("members/{memberId}")]
    public async Task<IActionResult> RemoveMember(Guid memberId)
    {
        var success = await _teamService.RemoveMemberAsync(_currentUser.Id, memberId);
        if (!success) return NotFound();
        return Ok();
    }

    [HttpDelete("invitations/{memberId}")]
    public async Task<IActionResult> RemoveInvitation(Guid memberId)
    {
        var success = await _teamService.RemoveInvitationAsync(_currentUser.Id, memberId);
        if (!success) return NotFound();
        return Ok();
    }

    [HttpGet("members")]
    public async Task<IActionResult> GetMembers([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _teamService.GetMembersAsync(_currentUser.Id, page, pageSize);
        return Ok(result);
    }

    [HttpGet("members/lookup")]
    public async Task<IActionResult> LookupJoinedMembers([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? keyword = null)
    {
        var result = await _teamService.LookupJoinedMembersAsync(_currentUser.Id, page, pageSize, keyword);
        return Ok(result);
    }

    [HttpGet("inviting")]
    public async Task<IActionResult> GetInvitingMembers([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _teamService.GetInvitingMembersAsync(_currentUser.Id, page, pageSize);
        return Ok(result);
    }

    [HttpGet("applying")]
    public async Task<IActionResult> GetApplyingMembers([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _teamService.GetApplyingMembersAsync(_currentUser.Id, page, pageSize);
        return Ok(result);
    }

    [HttpGet("my-invitations")]
    public async Task<IActionResult> GetMyInvitations()
    {
        var result = await _teamService.GetMyInvitationsAsync(_currentUser.Id);
        return Ok(result);
    }

    [HttpGet("my-applications")]
    public async Task<IActionResult> GetMyApplications()
    {
        var result = await _teamService.GetMyApplicationsAsync(_currentUser.Id);
        return Ok(result);
    }

    [HttpPost("leave")]
    public async Task<IActionResult> LeaveTeam()
    {
        var success = await _teamService.LeaveTeamAsync(_currentUser.Id);
        if (!success) return NotFound("You are not part of any team.");
        return Ok();
    }
}
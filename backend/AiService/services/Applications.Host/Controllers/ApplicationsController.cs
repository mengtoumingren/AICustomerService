using Applications.Host.Application;
using Applications.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Applications.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class ApplicationsController : ControllerBase
{
    private readonly IApplicationService _applicationService;
    private readonly ICurrentUser _currentUser;

    public ApplicationsController(IApplicationService applicationService, ICurrentUser currentUser)
    {
        _applicationService = applicationService;
        _currentUser = currentUser;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateApplicationDto dto)
    {
        var result = await _applicationService.CreateApplicationAsync(_currentUser.Id, _currentUser.Account, dto);
        return Ok(result);
    }

    [HttpPut("{applicationId:guid}")]
    public async Task<IActionResult> Update(Guid applicationId, [FromBody] UpdateApplicationDto dto)
    {
        var result = await _applicationService.UpdateApplicationAsync(_currentUser.Id, applicationId, dto);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("{applicationId:guid}")]
    public async Task<IActionResult> Get(Guid applicationId)
    {
        var result = await _applicationService.GetApplicationAsync(_currentUser.Id, applicationId);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("created")]
    public async Task<IActionResult> GetCreatedApplications()
    {
        var result = await _applicationService.GetCreatedApplicationsAsync(_currentUser.Id);
        return Ok(result);
    }

    [HttpGet("joined")]
    public async Task<IActionResult> GetJoinedApplications()
    {
        var result = await _applicationService.GetJoinedApplicationsAsync(_currentUser.Id);
        return Ok(result);
    }

    [HttpPost("{applicationId:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid applicationId, [FromQuery] bool enable)
    {
        var success = await _applicationService.ChangeApplicationStatusAsync(_currentUser.Id, applicationId, enable);
        return success ? Ok() : NotFound();
    }

    [HttpGet("{applicationId:guid}/config")]
    public async Task<IActionResult> GetConfig(Guid applicationId)
    {
        var result = await _applicationService.GetApplicationConfigAsync(_currentUser.Id, applicationId);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{applicationId:guid}/config")]
    public async Task<IActionResult> UpsertConfig(Guid applicationId, [FromBody] UpsertApplicationConfigDto dto)
    {
        var result = await _applicationService.UpsertApplicationConfigAsync(_currentUser.Id, applicationId, dto);
        return Ok(result);
    }

    [HttpGet("{applicationId:guid}/framing-domains")]
    public async Task<IActionResult> GetAllowedFramingDomains(Guid applicationId)
    {
        var config = await _applicationService.GetClientLoginConfigAsync(_currentUser.Id, applicationId);
        return config == null ? NotFound() : Ok(config.AllowedFramingDomains);
    }

    [HttpPut("{applicationId:guid}/framing-domains")]
    public async Task<IActionResult> UpdateAllowedFramingDomains(Guid applicationId, [FromBody] UpdateAllowedFramingDomainsDto dto)
    {
        var result = await _applicationService.UpdateAllowedFramingDomainsAsync(_currentUser.Id, applicationId, dto);
        return Ok(result);
    }

    [HttpGet("{applicationId:guid}/members")]
    public async Task<IActionResult> GetMembers(Guid applicationId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _applicationService.GetApplicationMembersAsync(_currentUser.Id, applicationId, page, pageSize);
        return Ok(result);
    }

    [HttpPost("{applicationId:guid}/members")]
    public async Task<IActionResult> AddMembers(Guid applicationId, [FromBody] AddApplicationMembersDto dto)
    {
        var result = await _applicationService.AddApplicationMembersAsync(_currentUser.Id, applicationId, dto);
        return Ok(result);
    }

    [HttpDelete("{applicationId:guid}/members")]
    public async Task<IActionResult> RemoveMembers(Guid applicationId, [FromBody] RemoveApplicationMembersDto dto)
    {
        var result = await _applicationService.RemoveApplicationMembersAsync(_currentUser.Id, applicationId, dto);
        return Ok(result);
    }

    [HttpPost("{applicationId:guid}/members/{memberId:guid}/status")]
    public async Task<IActionResult> ChangeMemberStatus(Guid applicationId, Guid memberId, [FromBody] ChangeApplicationMemberStatusDto dto)
    {
        var success = await _applicationService.ChangeApplicationMemberStatusAsync(_currentUser.Id, applicationId, memberId, dto.Enable);
        return success ? Ok() : NotFound();
    }

    [HttpPost("{applicationId:guid}/members/{memberId:guid}/ticket-service-status")]
    public async Task<IActionResult> UpdateTicketServiceStatus(Guid applicationId, Guid memberId, [FromBody] ChangeApplicationMemberStatusDto dto)
    {
        var success = await _applicationService.UpdateTicketServiceStatusAsync(applicationId, memberId, dto.Enable, _currentUser.Id);
        return success ? Ok() : NotFound();
    }

    [HttpPost("{applicationId:guid}/members/{memberId:guid}/customer-service-status")]
    public async Task<IActionResult> UpdateCustomerServiceStatus(Guid applicationId, Guid memberId, [FromBody] ChangeApplicationMemberStatusDto dto)
    {
        var success = await _applicationService.UpdateCustomerServiceStatusAsync(applicationId, memberId, dto.Enable, _currentUser.Id);
        return success ? Ok() : NotFound();
    }

    [HttpGet("{applicationId:guid}/members/{memberId:guid}/tags")]
    public async Task<IActionResult> GetMemberTags(Guid applicationId, Guid memberId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _applicationService.GetMemberTagsAsync(applicationId, memberId, page, pageSize);
        return Ok(result);
    }

    [HttpPost("{applicationId:guid}/members/{memberId:guid}/tags")]
    public async Task<IActionResult> AddOrUpdateMemberTag(Guid applicationId, Guid memberId, [FromBody] UpdateMemberTagDto dto)
    {
        var result = await _applicationService.AddOrUpdateMemberTagAsync(applicationId, memberId, dto, _currentUser.Id);
        return Ok(result);
    }

    [HttpPost("{applicationId:guid}/members/{memberId:guid}/admin-status")]
    public async Task<IActionResult> ChangeMemberAdminStatus(Guid applicationId, Guid memberId, [FromBody] ChangeMemberAdminStatusDto dto)
    {
        var success = await _applicationService.ChangeMemberAdminStatusAsync(_currentUser.Id, applicationId, memberId, dto.IsAdmin);
        return success ? Ok() : NotFound();
    }

    [HttpDelete("{applicationId:guid}/members/{memberId:guid}/tags/{tagId:guid}")]
    public async Task<IActionResult> RemoveMemberTag(Guid applicationId, Guid memberId, Guid tagId)
    {
        var success = await _applicationService.RemoveMemberTagAsync(applicationId, memberId, tagId, _currentUser.Id);
        return success ? Ok() : NotFound();
    }

    [HttpGet("{applicationId:guid}/client-login-config")]
    public async Task<IActionResult> GetClientLoginConfig(Guid applicationId)
    {
        var result = await _applicationService.GetClientLoginConfigAsync(_currentUser.Id, applicationId);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{applicationId:guid}/client-login-config")]
    public async Task<IActionResult> UpsertClientLoginConfig(Guid applicationId, [FromBody] UpsertClientLoginConfigDto dto)
    {
        var result = await _applicationService.UpsertClientLoginConfigAsync(_currentUser.Id, applicationId, dto);
        return Ok(result);
    }
}
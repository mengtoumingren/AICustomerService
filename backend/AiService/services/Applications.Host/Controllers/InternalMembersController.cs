using Applications.Host.Application;
using Applications.Host.Application.Dtos;
using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;

namespace Applications.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalMembersController : ControllerBase
{
    private readonly IApplicationService _applicationService;

    public InternalMembersController(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpGet("ticket-service-enabled")]
    public async Task<ActionResult<List<ServiceEnabledMemberDto>>> GetTicketServiceEnabledMembers([FromQuery] string appId)
    {
        var result = await _applicationService.GetTicketServiceEnabledMembersAsync(appId);
        return Ok(result);
    }

    [HttpGet("customer-service-enabled")]
    public async Task<ActionResult<List<ServiceEnabledMemberDto>>> GetCustomerServiceEnabledMembers([FromQuery] string appId)
    {
        var result = await _applicationService.GetCustomerServiceEnabledMembersAsync(appId);
        return Ok(result);
    }

    [HttpGet("admins")]
    public async Task<ActionResult<List<ServiceEnabledMemberDto>>> GetAdminMembers([FromQuery] string appId)
    {
        var result = await _applicationService.GetAdminMembersAsync(appId);
        return Ok(result);
    }

    [HttpGet("tags")]
    public async Task<ActionResult<List<MemberTagQueryDto>>> GetMemberTags([FromQuery] string appId, [FromQuery] string memberAccount)
    {
        var result = await _applicationService.GetMemberTagsByAccountAsync(appId, memberAccount);
        return Ok(result);
    }

    [HttpPost("batch-info")]
    public async Task<ActionResult<List<ServiceEnabledMemberDto>>> GetMembersBatch([FromBody] BatchMemberInfoRequest request)
    {
        var result = await _applicationService.GetMembersByAccountIdsAsync(request);
        return Ok(result);
    }
}

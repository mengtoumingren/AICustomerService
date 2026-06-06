using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;
using Teams.Host.Application;
using Teams.Host.Application.Dtos;

namespace Teams.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalTeamsController : ControllerBase
{
    private readonly ITeamService _teamService;

    public InternalTeamsController(ITeamService teamService)
    {
        _teamService = teamService;
    }

    [HttpPost("members/by-emails")]
    public async Task<IActionResult> GetJoinedMembersByEmails([FromBody] TeamMemberLookupRequestDto dto)
    {
        var result = await _teamService.GetJoinedMembersByEmailsAsync(dto.OwnerAccountId, dto.Emails);
        return Ok(result);
    }
}
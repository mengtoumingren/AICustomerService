using Applications.Host.Application;
using Applications.Host.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Applications.Host.Controllers;

[ApiController]
[Route("api/client-auth")]
[AllowAnonymous]
public class ClientAuthController : ControllerBase
{
    private readonly IApplicationService _applicationService;

    public ClientAuthController(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] ClientLoginAuthRequestDto dto)
    {
        var result = await _applicationService.AuthenticateClientAsync(dto);
        return Ok(result);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] ClientRefreshTokenRequestDto dto)
    {
        var result = await _applicationService.RefreshClientTokenAsync(dto);
        return Ok(result);
    }
}
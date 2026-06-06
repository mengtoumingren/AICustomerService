using Microsoft.AspNetCore.Mvc;
using Frameworks.ServiceCommunication;
using Identity.Host.Application.Dtos;
using Identity.Host.Application;

namespace Identity.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalUserController : ControllerBase
{
    private readonly IUserService _userService;

    public InternalUserController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("by-id")]
    public async Task<IActionResult> GetUserById([FromQuery] Guid id)
    {
        var user = await _userService.GetInternalUserByIdAsync(id);
        if (user == null) return NotFound();
        return Ok(user);
    }

    [HttpGet("by-email")]
    public async Task<IActionResult> GetUserByEmail([FromQuery] string email)
    {
        var user = await _userService.GetUserByEmailAsync(email);
        if (user == null) return NotFound();
        return Ok(user);
    }
}
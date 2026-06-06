using System.Security.Claims;
using Identity.Host.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Host.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UserConfigurationController : ControllerBase
    {
        private readonly IUserConfigurationService _userConfigurationService;

        public UserConfigurationController(IUserConfigurationService userConfigurationService)
        {
            _userConfigurationService = userConfigurationService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var result = await _userConfigurationService.GetUserConfigurationAsync(userId);
            return Ok(result);
        }
    }
}

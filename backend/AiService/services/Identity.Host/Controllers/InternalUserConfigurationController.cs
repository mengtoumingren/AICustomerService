using Identity.Host.Application;
using Identity.Host.Application.Dtos;
using Microsoft.AspNetCore.Mvc;
using Frameworks.ServiceCommunication;

namespace Identity.Host.Controllers
{
    [ApiController]
    [Route("api/internal/[controller]")]
    [ServiceAuthorize]
    public class InternalUserConfigurationController : ControllerBase
    {
        private readonly IUserConfigurationService _userConfigurationService;

        public InternalUserConfigurationController(IUserConfigurationService userConfigurationService)
        {
            _userConfigurationService = userConfigurationService;
        }

        [HttpGet("by-user")]
        public async Task<IActionResult> GetUserConfiguration([FromQuery] Guid userId)
        {
            var result = await _userConfigurationService.GetUserConfigurationAsync(userId);
            return Ok(result);
        }

        [HttpGet("by-user/{userId}/{key}")]
        public async Task<IActionResult> GetUserConfigurationValue(Guid userId, string key)
        {
            var value = await _userConfigurationService.GetUserConfigurationValueAsync(userId, key);
            if (value == null)
                return NotFound();
            return Ok(new { key, value });
        }

        [HttpPut("by-user")]
        public async Task<IActionResult> UpdateUserConfiguration([FromBody] UpdateUserConfigurationDto dto)
        {
            // Requires userId from authenticated internal service context
            // For now, the caller includes userId via query or we require alternative identification
            // Using a query parameter approach:
            if (!Request.Query.TryGetValue("userId", out var userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                return BadRequest("userId is required");

            await _userConfigurationService.UpdateUserConfigurationAsync(userId, dto);
            return NoContent();
        }
    }
}

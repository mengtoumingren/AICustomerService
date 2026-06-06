using Microsoft.AspNetCore.Mvc;
using Auditlog.Host.Application;
using Auditlog.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Auditlog.Host.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AiPolicies.PlatformOnly)]
public class AuditlogsController : ControllerBase
{
    private readonly IAuditlogService _auditlogService;

    public AuditlogsController(IAuditlogService auditlogService)
    {
        _auditlogService = auditlogService;
    }

    [HttpPost("query")]
    public async Task<IActionResult> Query([FromBody] AuditLogQueryDto query)
    {
        var result = await _auditlogService.QueryAsync(query);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _auditlogService.GetByIdAsync(id);
        if (result == null) return NotFound();
        return Ok(result);
    }
}

using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;
using Auditlog.Host.Application;
using Auditlog.Host.Application.Dtos;

namespace Auditlog.Host.Controllers;

[ApiController]
[Route("api/internal/[controller]")]
[ServiceAuthorize]
public class InternalAuditlogController : ControllerBase
{
    private readonly IAuditlogService _auditlogService;

    public InternalAuditlogController(IAuditlogService auditlogService)
    {
        _auditlogService = auditlogService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAuditLogDto dto)
    {
        var result = await _auditlogService.CreateAsync(dto);
        return Ok(result);
    }
}

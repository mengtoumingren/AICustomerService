using Agents.Host.Application.Dtos;
using Agents.Host.Application.Options;
using Agents.Host.Infrastructure.Data;
using Frameworks.ServiceCommunication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Agents.Host.Controllers;

[ApiController]
[ServiceAuthorize]
[Route("api/internal/Agents/custom-tools")]
public class InternalCustomToolsController : ControllerBase
{
    private readonly AgentsDbContext _dbContext;
    private readonly string _storagePath;

    public InternalCustomToolsController(AgentsDbContext dbContext, IOptions<ToolPackageOptions> options)
    {
        _dbContext = dbContext;
        _storagePath = options.Value.StoragePath;
    }

    [HttpGet]
    public async Task<IActionResult> GetAvailableToolsAsync(CancellationToken cancellationToken)
    {
        var tools = await _dbContext.CustomTools
            .Where(x => x.IsEnabled)
            .Select(x => new
            {
                x.Id,
                x.AppId,
                x.Version,
                x.PackageFileName,
                x.EntryDllName
            })
            .ToListAsync(cancellationToken);

        return Ok(tools);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> DownloadPackageAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.CustomTools.FindAsync([id], cancellationToken);
        if (entity == null)
            return NotFound();

        var filePath = Path.Combine(_storagePath, id.ToString(), entity.PackageFileName);
        if (!System.IO.File.Exists(filePath))
            return NotFound("Package file not found on disk.");

        var memory = new MemoryStream();
        await using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
            await stream.CopyToAsync(memory, cancellationToken);
        }
        memory.Position = 0;

        var contentType = "application/octet-stream";
        return File(memory, contentType, entity.PackageFileName);
    }
}

using Frameworks.ServiceCommunication;
using KnowledgeBase.Host.Application;
using KnowledgeBase.Host.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBase.Host.Controllers;

[ApiController]
[ServiceAuthorize]
[Route("api/internal/[controller]")]
public class InternalKnowledgeBaseController : ControllerBase
{
    private readonly IKnowledgeBaseService _knowledgeBaseService;
    private readonly IVectorIndexService _vectorIndexService;

    public InternalKnowledgeBaseController(
        IKnowledgeBaseService knowledgeBaseService,
        IVectorIndexService vectorIndexService)
    {
        _knowledgeBaseService = knowledgeBaseService;
        _vectorIndexService = vectorIndexService;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatusAsync(CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.GetInitializationStatusAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("search")]
    public async Task<IActionResult> SearchAsync([FromBody] KnowledgeSearchRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.SearchKnowledgeInternalAsync(dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("vector-index/sync")]
    public async Task<IActionResult> SyncVectorIndexAsync([FromBody] VectorIndexSyncRequestDto dto, CancellationToken cancellationToken)
    {
        await _vectorIndexService.SyncAsync(dto.AppId, dto.CollectionSuffix, dto.EmbeddingText, dto.Payload, cancellationToken);
        return Ok();
    }

    [HttpPost("vector-index/search")]
    public async Task<IActionResult> SearchVectorIndexAsync([FromBody] VectorIndexSearchRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _vectorIndexService.SearchAsync(dto.AppId, dto.CollectionSuffix, dto.Query, dto.Top, cancellationToken);
        return Ok(result);
    }
}
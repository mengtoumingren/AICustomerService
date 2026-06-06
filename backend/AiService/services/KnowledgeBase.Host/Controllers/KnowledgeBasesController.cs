using KnowledgeBase.Host.Application;
using KnowledgeBase.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBase.Host.Controllers;

[ApiController]
[Authorize(Policy = AiPolicies.PlatformOnly)]
[Route("api/[controller]")]
public class KnowledgeBasesController : ControllerBase
{
    private readonly IKnowledgeBaseService _knowledgeBaseService;
    private readonly ISegmentBuilderResolver _segmentBuilderResolver;
    private readonly ICurrentUser _currentUser;

    public KnowledgeBasesController(IKnowledgeBaseService knowledgeBaseService, ISegmentBuilderResolver segmentBuilderResolver, ICurrentUser currentUser)
    {
        _knowledgeBaseService = knowledgeBaseService;
        _segmentBuilderResolver = segmentBuilderResolver;
        _currentUser = currentUser;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatusAsync(CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.GetInitializationStatusAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetEntries([FromQuery] string appId, [FromQuery] string? categoryCode, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _knowledgeBaseService.GetKnowledgeEntriesAsync(_currentUser.Id, appId, categoryCode, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{entryId:guid}")]
    public async Task<IActionResult> GetEntry(Guid entryId, [FromQuery] string appId, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.GetKnowledgeEntryAsync(_currentUser.Id, appId, entryId, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost("batch")]
    public async Task<IActionResult> AddEntries([FromBody] BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.AddKnowledgeEntriesAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("import")]
    public async Task<IActionResult> ImportEntries([FromBody] BatchCreateKnowledgeEntriesDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.ImportKnowledgeEntriesAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{entryId:guid}")]
    public async Task<IActionResult> UpdateEntry(Guid entryId, [FromBody] UpdateKnowledgeEntryDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.UpdateKnowledgeEntryAsync(_currentUser.Id, entryId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteEntries([FromBody] DeleteKnowledgeEntriesDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.DeleteKnowledgeEntriesAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("move-category")]
    public async Task<IActionResult> MoveCategory([FromBody] ChangeKnowledgeEntryCategoryDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.ChangeKnowledgeEntryCategoryAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpPost("rebuild-index")]
    public async Task<IActionResult> RebuildIndex([FromBody] RebuildKnowledgeIndexDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.RebuildKnowledgeIndexAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpGet("tags")]
    public async Task<IActionResult> GetTags([FromQuery] string appId, [FromQuery] string? categoryCode, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.GetKnowledgeTagsAsync(_currentUser.Id, appId, categoryCode, cancellationToken);
        return Ok(result);
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] KnowledgeSearchRequestDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.SearchKnowledgeAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpGet("segment-builders")]
    public IActionResult GetSegmentBuilders()
    {
        var builders = _segmentBuilderResolver.GetAllBuilders();
        return Ok(builders);
    }
}
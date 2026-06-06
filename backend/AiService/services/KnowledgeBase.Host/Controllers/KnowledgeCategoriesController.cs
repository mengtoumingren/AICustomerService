using Frameworks.Authentication;
using KnowledgeBase.Host.Application;
using KnowledgeBase.Host.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBase.Host.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class KnowledgeCategoriesController : ControllerBase
{
    private readonly IKnowledgeBaseService _knowledgeBaseService;
    private readonly ICurrentUser _currentUser;

    public KnowledgeCategoriesController(IKnowledgeBaseService knowledgeBaseService, ICurrentUser currentUser)
    {
        _knowledgeBaseService = knowledgeBaseService;
        _currentUser = currentUser;
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetTree([FromQuery] string appId, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.GetCategoryTreeAsync(_currentUser.Id, appId, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateKnowledgeCategoryDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.CreateCategoryAsync(_currentUser.Id, dto, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{categoryId:guid}")]
    public async Task<IActionResult> Update(Guid categoryId, [FromBody] UpdateKnowledgeCategoryDto dto, CancellationToken cancellationToken)
    {
        var result = await _knowledgeBaseService.UpdateCategoryAsync(_currentUser.Id, categoryId, dto, cancellationToken);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpDelete("{categoryId:guid}")]
    public async Task<IActionResult> Delete(Guid categoryId, [FromQuery] string appId, CancellationToken cancellationToken)
    {
        var success = await _knowledgeBaseService.DeleteCategoryAsync(_currentUser.Id, appId, categoryId, cancellationToken);
        return success ? Ok() : NotFound();
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Authorization;
using TaskTracker.Application.Tags;

namespace TaskTracker.Api.Controllers;

[ApiController]
[Route("api/tags")]
// Every action needs a token (global fallback policy) → document the 401 once, on the class.
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class TagsController : ControllerBase
{
    private readonly ITagService _tagService;

    public TagsController(ITagService tagService)
    {
        _tagService = tagService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TagResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagResponse>>> GetAll(
        CancellationToken cancellationToken
    )
    {
        IReadOnlyList<TagResponse> tags = await _tagService.GetAllAsync(cancellationToken);
        return Ok(tags);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TagResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TagResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        TagResponse tag = await _tagService.GetByIdAsync(id, cancellationToken);
        return Ok(tag);
    }

    [HttpPost]
    [ProducesResponseType<TagResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TagResponse>> Create(
        CreateTagRequest request,
        CancellationToken cancellationToken
    )
    {
        TagResponse tag = await _tagService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = tag.Id }, tag);
    }

    // Tags are shared by everyone: deleting one unlinks it from ALL users' tasks,
    // so it's restricted. Authenticated non-admins get 403 (we know who they are; they
    // just aren't allowed), unlike other users' projects which are 404.
    [Authorize(Policy = Policies.AdminOnly)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _tagService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

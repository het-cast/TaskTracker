using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Projects;

namespace TaskTracker.Api.Controllers;

// [ApiController]: automatic 400 on invalid model, [FromBody] inferred for complex types,
// attribute routing required. Always use it on API controllers.
[ApiController]
// Explicit lowercase route instead of "api/[controller]": URLs stay lowercase
// and don't change if someone renames the class.
[Route("api/projects")]
// Every action needs a token (global fallback policy). Another user's project → 404, not 403.
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class ProjectsController : ControllerBase // ControllerBase, not Controller (no view support)
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    // CancellationToken is bound automatically: cancelled if the client disconnects,
    // so the DB query stops instead of wasting resources.
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProjectResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(
        CancellationToken cancellationToken
    )
    {
        IReadOnlyList<ProjectResponse> projects = await _projectService.GetAllAsync(
            cancellationToken
        );
        return Ok(projects);
    }

    // {id:guid} = route constraint: /api/projects/abc gives 404, not a binding error.
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        ProjectResponse project = await _projectService.GetByIdAsync(id, cancellationToken);
        return Ok(project);
    }

    [HttpPost]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectResponse>> Create(
        CreateProjectRequest request,
        CancellationToken cancellationToken
    )
    {
        ProjectResponse project = await _projectService.CreateAsync(request, cancellationToken);

        // 201 Created + a Location header pointing to GET /api/projects/{id}. That's the REST standard.
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken
    )
    {
        await _projectService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _projectService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

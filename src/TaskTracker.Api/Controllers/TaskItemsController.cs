using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Common.Models;
using TaskTracker.Application.TaskItems;

namespace TaskTracker.Api.Controllers;

// Shallow nesting: the class route is just "api" and each action spells out its path.
// Nested under the project only where the parent is needed (list + create);
// everything else is addressed by the task's own id: /api/tasks/{id}.
[ApiController]
[Route("api")]
// Every action needs a token (global fallback policy). Tasks in another user's project → 404.
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class TaskItemsController : ControllerBase
{
    private readonly ITaskItemService _taskItemService;

    public TaskItemsController(ITaskItemService taskItemService)
    {
        _taskItemService = taskItemService;
    }

    // [FromQuery] binds ?status=&search=&page=&pageSize= into the record;
    // its DataAnnotations are validated → automatic 400 via [ApiController].
    [HttpGet("projects/{projectId:guid}/tasks")]
    [ProducesResponseType<PagedResponse<TaskItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<TaskItemResponse>>> GetByProject(
        Guid projectId,
        [FromQuery] GetTaskItemsQuery query,
        CancellationToken cancellationToken
    )
    {
        PagedResponse<TaskItemResponse> tasks = await _taskItemService.GetByProjectAsync(
            projectId,
            query,
            cancellationToken
        );
        return Ok(tasks);
    }

    [HttpPost("projects/{projectId:guid}/tasks")]
    [ProducesResponseType<TaskItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemResponse>> Create(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken
    )
    {
        TaskItemResponse task = await _taskItemService.CreateAsync(
            projectId,
            request,
            cancellationToken
        );

        // Location points at the top-level /api/tasks/{id}, not the nested path.
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [HttpGet("tasks/{id:guid}")]
    [ProducesResponseType<TaskItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        TaskItemResponse task = await _taskItemService.GetByIdAsync(id, cancellationToken);
        return Ok(task);
    }

    [HttpPut("tasks/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken
    )
    {
        await _taskItemService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    // PUT (not POST/PATCH): the body is the complete new set of tags → idempotent replacement.
    [HttpPut("tasks/{id:guid}/tags")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignTags(
        Guid id,
        AssignTagsRequest request,
        CancellationToken cancellationToken
    )
    {
        await _taskItemService.AssignTagsAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("tasks/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _taskItemService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

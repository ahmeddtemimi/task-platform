using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlatformApi.Data;
using TaskPlatformApi.Dtos;
using TaskPlatformApi.Models;
using TaskPlatformApi.Services;

namespace TaskPlatformApi.Controllers;

[Authorize]
[ApiController]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ProjectAccessService _access;

    public TasksController(AppDbContext db, ProjectAccessService access)
    {
        _db = db;
        _access = access;
    }

    private Guid UserId => ProjectAccessService.CurrentUserId(User);

    /// <summary>
    /// Loads a task only if the caller is a member of its project.
    /// Returns null for both "does not exist" and "no access" so the API
    /// never leaks which projects/tasks exist to non-members.
    /// </summary>
    private async Task<TaskItem?> LoadAccessibleTaskAsync(Guid taskId, bool track = false)
    {
        var projectId = await _access.ProjectIdForTaskAsync(taskId);
        if (projectId is null ||
            await _access.GetMembershipAsync(projectId.Value, UserId) is null)
        {
            return null;
        }

        var query = _db.Tasks
            .Include(t => t.Assignee)
            .Include(t => t.Comments);
        return track
            ? await query.FirstOrDefaultAsync(t => t.Id == taskId)
            : await query.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId);
    }

    [HttpPost("api/columns/{columnId:guid}/tasks")]
    public async Task<ActionResult<TaskResponse>> Create(Guid columnId, CreateTaskRequest request)
    {
        var column = await _db.BoardColumns
            .AsNoTracking()
            .Include(c => c.Board)
            .FirstOrDefaultAsync(c => c.Id == columnId);
        if (column is null ||
            await _access.GetMembershipAsync(column.Board!.ProjectId, UserId) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Column not found."));
        }

        var nextPosition = await _db.Tasks
            .Where(t => t.ColumnId == columnId)
            .Select(t => (int?)t.Position)
            .MaxAsync() is { } max ? max + 1 : 0;

        var task = new TaskItem
        {
            ColumnId = columnId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Priority = request.Priority,
            AssigneeId = request.AssigneeId,
            DueDate = request.DueDate,
            CreatedById = UserId,
            Position = nextPosition
        };
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();

        if (task.AssigneeId is not null)
        {
            task.Assignee = await _db.Users.FindAsync(task.AssigneeId);
        }

        return CreatedAtAction(nameof(Get), new { id = task.Id }, task.ToResponse());
    }

    [HttpGet("api/tasks/{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Get(Guid id)
    {
        var task = await LoadAccessibleTaskAsync(id);
        return task is null
            ? NotFound(new ErrorResponse("not_found", "Task not found."))
            : Ok(task.ToResponse());
    }

    [HttpPut("api/tasks/{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Update(Guid id, UpdateTaskRequest request)
    {
        var task = await LoadAccessibleTaskAsync(id, track: true);
        if (task is null)
        {
            return NotFound(new ErrorResponse("not_found", "Task not found."));
        }

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim() ?? string.Empty;
        task.Priority = request.Priority;
        task.AssigneeId = request.AssigneeId;
        task.DueDate = request.DueDate;
        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        task.Assignee = task.AssigneeId is null
            ? null
            : await _db.Users.FindAsync(task.AssigneeId);
        return Ok(task.ToResponse());
    }

    /// <summary>
    /// Moves a task to a column (possibly the same one) at a position,
    /// then re-numbers both columns so positions stay 0..n-1 with no gaps.
    /// </summary>
    [HttpPost("api/tasks/{id:guid}/move")]
    public async Task<ActionResult<TaskResponse>> Move(Guid id, MoveTaskRequest request)
    {
        var task = await LoadAccessibleTaskAsync(id, track: true);
        if (task is null)
        {
            return NotFound(new ErrorResponse("not_found", "Task not found."));
        }

        var targetColumn = await _db.BoardColumns
            .AsNoTracking()
            .Include(c => c.Board)
            .FirstOrDefaultAsync(c => c.Id == request.ColumnId);
        var sourceProjectId = await _access.ProjectIdForTaskAsync(id);
        if (targetColumn is null || targetColumn.Board!.ProjectId != sourceProjectId)
        {
            return BadRequest(new ErrorResponse("invalid_column",
                "Target column does not belong to this task's project."));
        }

        var sourceColumnId = task.ColumnId;

        // Pull the task out, insert it at the requested index, re-number.
        var targetTasks = await _db.Tasks
            .Where(t => t.ColumnId == request.ColumnId && t.Id != id)
            .OrderBy(t => t.Position)
            .ToListAsync();
        var insertAt = Math.Clamp(request.Position, 0, targetTasks.Count);
        targetTasks.Insert(insertAt, task);
        for (var i = 0; i < targetTasks.Count; i++)
        {
            targetTasks[i].Position = i;
        }
        task.ColumnId = request.ColumnId;
        task.UpdatedAt = DateTime.UtcNow;

        if (sourceColumnId != request.ColumnId)
        {
            var sourceTasks = await _db.Tasks
                .Where(t => t.ColumnId == sourceColumnId && t.Id != id)
                .OrderBy(t => t.Position)
                .ToListAsync();
            for (var i = 0; i < sourceTasks.Count; i++)
            {
                sourceTasks[i].Position = i;
            }
        }

        await _db.SaveChangesAsync();
        return Ok(task.ToResponse());
    }

    [HttpDelete("api/tasks/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var task = await LoadAccessibleTaskAsync(id, track: true);
        if (task is null)
        {
            return NotFound(new ErrorResponse("not_found", "Task not found."));
        }

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ---- Comments ----

    [HttpGet("api/tasks/{id:guid}/comments")]
    public async Task<ActionResult<List<CommentResponse>>> Comments(Guid id)
    {
        if (await LoadAccessibleTaskAsync(id) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Task not found."));
        }

        var comments = await _db.TaskComments
            .AsNoTracking()
            .Where(c => c.TaskId == id)
            .Include(c => c.Author)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        return Ok(comments.Select(c => c.ToResponse()).ToList());
    }

    [HttpPost("api/tasks/{id:guid}/comments")]
    public async Task<ActionResult<CommentResponse>> AddComment(
        Guid id, CreateCommentRequest request)
    {
        if (await LoadAccessibleTaskAsync(id) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Task not found."));
        }

        var comment = new TaskComment
        {
            TaskId = id,
            AuthorId = UserId,
            Body = request.Body.Trim()
        };
        _db.TaskComments.Add(comment);
        await _db.SaveChangesAsync();

        comment.Author = await _db.Users.FindAsync(UserId);
        return CreatedAtAction(nameof(Comments), new { id }, comment.ToResponse());
    }
}

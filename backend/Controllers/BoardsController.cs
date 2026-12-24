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
public class BoardsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ProjectAccessService _access;

    public BoardsController(AppDbContext db, ProjectAccessService access)
    {
        _db = db;
        _access = access;
    }

    private Guid UserId => ProjectAccessService.CurrentUserId(User);

    [HttpGet("api/projects/{projectId:guid}/boards")]
    public async Task<ActionResult<List<BoardSummaryResponse>>> ListForProject(Guid projectId)
    {
        if (await _access.GetMembershipAsync(projectId, UserId) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Project not found."));
        }

        var boards = await _db.Boards
            .AsNoTracking()
            .Where(b => b.ProjectId == projectId)
            .OrderBy(b => b.CreatedAt)
            .ToListAsync();

        return Ok(boards
            .Select(b => new BoardSummaryResponse(b.Id, b.ProjectId, b.Name, b.CreatedAt))
            .ToList());
    }

    [HttpPost("api/projects/{projectId:guid}/boards")]
    public async Task<ActionResult<BoardSummaryResponse>> Create(
        Guid projectId, CreateBoardRequest request)
    {
        if (await _access.GetMembershipAsync(projectId, UserId) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Project not found."));
        }

        var board = new Board { ProjectId = projectId, Name = request.Name.Trim() };
        board.Columns.AddRange(SeedData.DefaultColumns.Select((name, index) =>
            new BoardColumn { BoardId = board.Id, Name = name, Position = index }));

        _db.Boards.Add(board);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = board.Id },
            new BoardSummaryResponse(board.Id, board.ProjectId, board.Name, board.CreatedAt));
    }

    /// <summary>Full board: columns in order, each with its tasks in order.</summary>
    [HttpGet("api/boards/{id:guid}")]
    public async Task<ActionResult<BoardResponse>> Get(Guid id)
    {
        var projectId = await _access.ProjectIdForBoardAsync(id);
        if (projectId is null ||
            await _access.GetMembershipAsync(projectId.Value, UserId) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Board not found."));
        }

        var board = await _db.Boards
            .AsNoTracking()
            .Include(b => b.Columns.OrderBy(c => c.Position))
            .ThenInclude(c => c.Tasks.OrderBy(t => t.Position))
            .ThenInclude(t => t.Assignee)
            .Include(b => b.Columns)
            .ThenInclude(c => c.Tasks)
            .ThenInclude(t => t.Comments)
            .FirstAsync(b => b.Id == id);

        return Ok(new BoardResponse(
            board.Id,
            board.ProjectId,
            board.Name,
            board.Columns
                .OrderBy(c => c.Position)
                .Select(c => new ColumnResponse(
                    c.Id, c.Name, c.Position,
                    c.Tasks.OrderBy(t => t.Position).Select(t => t.ToResponse()).ToList()))
                .ToList()));
    }
}

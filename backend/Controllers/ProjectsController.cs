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
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ProjectAccessService _access;

    public ProjectsController(AppDbContext db, ProjectAccessService access)
    {
        _db = db;
        _access = access;
    }

    private Guid UserId => ProjectAccessService.CurrentUserId(User);

    [HttpGet]
    public async Task<ActionResult<List<ProjectResponse>>> List()
    {
        var projects = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Members.Any(m => m.UserId == UserId))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                Project = p,
                MyRole = p.Members.First(m => m.UserId == UserId).Role,
                MemberCount = p.Members.Count,
                BoardCount = p.Boards.Count
            })
            .ToListAsync();

        return Ok(projects.Select(x => new ProjectResponse(
            x.Project.Id, x.Project.Name, x.Project.Description, x.Project.OwnerId,
            x.MyRole.ToString(), x.MemberCount, x.BoardCount, x.Project.CreatedAt)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(CreateProjectRequest request)
    {
        var project = new Project
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            OwnerId = UserId
        };
        project.Members.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = UserId,
            Role = ProjectRole.Owner
        });

        // Every project starts with a board and the four default columns.
        var board = new Board { ProjectId = project.Id, Name = "Board" };
        board.Columns.AddRange(SeedData.DefaultColumns.Select((name, index) =>
            new BoardColumn { BoardId = board.Id, Name = name, Position = index }));
        project.Boards.Add(board);

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = project.Id },
            new ProjectResponse(project.Id, project.Name, project.Description,
                project.OwnerId, ProjectRole.Owner.ToString(), 1, 1, project.CreatedAt));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> Get(Guid id)
    {
        var membership = await _access.GetMembershipAsync(id, UserId);
        if (membership is null)
        {
            return NotFound(new ErrorResponse("not_found", "Project not found."));
        }

        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Members)
            .Include(p => p.Boards)
            .FirstAsync(p => p.Id == id);

        return Ok(new ProjectResponse(project.Id, project.Name, project.Description,
            project.OwnerId, membership.Role.ToString(),
            project.Members.Count, project.Boards.Count, project.CreatedAt));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> Update(Guid id, UpdateProjectRequest request)
    {
        if (!await _access.IsOwnerAsync(id, UserId))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ErrorResponse("forbidden", "Only the project owner can edit this project."));
        }

        var project = await _db.Projects
            .Include(p => p.Members)
            .Include(p => p.Boards)
            .FirstAsync(p => p.Id == id);
        project.Name = request.Name.Trim();
        project.Description = request.Description?.Trim() ?? string.Empty;
        await _db.SaveChangesAsync();

        return Ok(new ProjectResponse(project.Id, project.Name, project.Description,
            project.OwnerId, ProjectRole.Owner.ToString(),
            project.Members.Count, project.Boards.Count, project.CreatedAt));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _access.IsOwnerAsync(id, UserId))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ErrorResponse("forbidden", "Only the project owner can delete this project."));
        }

        var project = await _db.Projects.FindAsync(id);
        if (project is null)
        {
            return NotFound(new ErrorResponse("not_found", "Project not found."));
        }

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ---- Members ----

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<List<MemberResponse>>> Members(Guid id)
    {
        if (await _access.GetMembershipAsync(id, UserId) is null)
        {
            return NotFound(new ErrorResponse("not_found", "Project not found."));
        }

        var members = await _db.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectId == id)
            .Include(m => m.User)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync();

        return Ok(members.Select(m => new MemberResponse(
            m.UserId, m.User!.Name, m.User.Email, m.Role.ToString(), m.JoinedAt)).ToList());
    }

    [HttpPost("{id:guid}/members")]
    public async Task<ActionResult<MemberResponse>> AddMember(Guid id, AddMemberRequest request)
    {
        if (!await _access.IsOwnerAsync(id, UserId))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ErrorResponse("forbidden", "Only the project owner can add members."));
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var invitee = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (invitee is null)
        {
            return NotFound(new ErrorResponse("user_not_found",
                "No account exists with that email. Ask them to register first."));
        }

        if (await _db.ProjectMembers.AnyAsync(m => m.ProjectId == id && m.UserId == invitee.Id))
        {
            return Conflict(new ErrorResponse("already_member", "That user is already a member."));
        }

        var member = new ProjectMember
        {
            ProjectId = id,
            UserId = invitee.Id,
            Role = request.Role
        };
        _db.ProjectMembers.Add(member);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Members), new { id },
            new MemberResponse(invitee.Id, invitee.Name, invitee.Email,
                member.Role.ToString(), member.JoinedAt));
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId)
    {
        if (!await _access.IsOwnerAsync(id, UserId))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ErrorResponse("forbidden", "Only the project owner can remove members."));
        }

        var project = await _db.Projects.FindAsync(id);
        if (project is not null && project.OwnerId == userId)
        {
            return BadRequest(new ErrorResponse("cannot_remove_owner",
                "The project owner cannot be removed."));
        }

        var member = await _db.ProjectMembers
            .FirstOrDefaultAsync(m => m.ProjectId == id && m.UserId == userId);
        if (member is null)
        {
            return NotFound(new ErrorResponse("not_found", "Member not found."));
        }

        _db.ProjectMembers.Remove(member);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskPlatformApi.Data;
using TaskPlatformApi.Models;

namespace TaskPlatformApi.Services;

/// <summary>
/// Centralises the "is this user allowed to touch this project?" checks so
/// every controller enforces membership and roles the same way.
/// </summary>
public class ProjectAccessService
{
    private readonly AppDbContext _db;

    public ProjectAccessService(AppDbContext db) => _db = db;

    public static Guid CurrentUserId(ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? user.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }

    /// <summary>Returns the caller's membership, or null if they are not a member.</summary>
    public Task<ProjectMember?> GetMembershipAsync(Guid projectId, Guid userId) =>
        _db.ProjectMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId);

    public async Task<bool> IsOwnerAsync(Guid projectId, Guid userId)
    {
        var membership = await GetMembershipAsync(projectId, userId);
        return membership?.Role == ProjectRole.Owner;
    }

    /// <summary>Resolves the project that owns a board, or null if the board is unknown.</summary>
    public async Task<Guid?> ProjectIdForBoardAsync(Guid boardId) =>
        await _db.Boards
            .AsNoTracking()
            .Where(b => b.Id == boardId)
            .Select(b => (Guid?)b.ProjectId)
            .FirstOrDefaultAsync();

    /// <summary>Resolves the project that owns a task (via its column and board).</summary>
    public async Task<Guid?> ProjectIdForTaskAsync(Guid taskId) =>
        await _db.Tasks
            .AsNoTracking()
            .Where(t => t.Id == taskId)
            .Select(t => (Guid?)t.Column!.Board!.ProjectId)
            .FirstOrDefaultAsync();
}

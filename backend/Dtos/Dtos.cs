using System.ComponentModel.DataAnnotations;
using TaskPlatformApi.Models;

namespace TaskPlatformApi.Dtos;

/// <summary>Consistent error shape returned by every endpoint.</summary>
public record ErrorResponse(string Code, string Message);

// ---- Auth ----

public record RegisterRequest(
    [Required, MinLength(2), MaxLength(100)] string Name,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UserResponse(Guid Id, string Name, string Email);

public record AuthResponse(string Token, UserResponse User);

// ---- Projects & members ----

public record CreateProjectRequest(
    [Required, MinLength(2), MaxLength(120)] string Name,
    [MaxLength(1000)] string? Description);

public record UpdateProjectRequest(
    [Required, MinLength(2), MaxLength(120)] string Name,
    [MaxLength(1000)] string? Description);

public record ProjectResponse(
    Guid Id,
    string Name,
    string Description,
    Guid OwnerId,
    string MyRole,
    int MemberCount,
    int BoardCount,
    DateTime CreatedAt);

public record MemberResponse(Guid UserId, string Name, string Email, string Role, DateTime JoinedAt);

public record AddMemberRequest(
    [Required, EmailAddress] string Email,
    ProjectRole Role = ProjectRole.Member);

// ---- Boards & columns ----

public record CreateBoardRequest(
    [Required, MinLength(2), MaxLength(120)] string Name);

public record BoardSummaryResponse(Guid Id, Guid ProjectId, string Name, DateTime CreatedAt);

public record ColumnResponse(Guid Id, string Name, int Position, List<TaskResponse> Tasks);

public record BoardResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    List<ColumnResponse> Columns);

// ---- Tasks & comments ----

public record CreateTaskRequest(
    [Required, MinLength(2), MaxLength(200)] string Title,
    [MaxLength(4000)] string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    Guid? AssigneeId = null,
    DateTime? DueDate = null);

public record UpdateTaskRequest(
    [Required, MinLength(2), MaxLength(200)] string Title,
    [MaxLength(4000)] string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    Guid? AssigneeId = null,
    DateTime? DueDate = null);

public record MoveTaskRequest(
    [Required] Guid ColumnId,
    int Position = 0);

public record TaskResponse(
    Guid Id,
    Guid ColumnId,
    string Title,
    string Description,
    string Priority,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? DueDate,
    int Position,
    int CommentCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateCommentRequest(
    [Required, MinLength(1), MaxLength(2000)] string Body);

public record CommentResponse(
    Guid Id,
    Guid TaskId,
    Guid AuthorId,
    string AuthorName,
    string Body,
    DateTime CreatedAt);

/// <summary>Entity → DTO mapping, kept in one place.</summary>
public static class Mappers
{
    public static UserResponse ToResponse(this User user) =>
        new(user.Id, user.Name, user.Email);

    public static TaskResponse ToResponse(this TaskItem task) => new(
        task.Id,
        task.ColumnId,
        task.Title,
        task.Description,
        task.Priority.ToString(),
        task.AssigneeId,
        task.Assignee?.Name,
        task.DueDate,
        task.Position,
        task.Comments.Count,
        task.CreatedAt,
        task.UpdatedAt);

    public static CommentResponse ToResponse(this TaskComment comment) => new(
        comment.Id,
        comment.TaskId,
        comment.AuthorId,
        comment.Author?.Name ?? "Unknown",
        comment.Body,
        comment.CreatedAt);
}

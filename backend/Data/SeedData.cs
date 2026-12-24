using Microsoft.EntityFrameworkCore;
using TaskPlatformApi.Models;

namespace TaskPlatformApi.Data;

/// <summary>
/// Seeds a demo workspace on first run: one owner, one member, one project,
/// one board with the four default columns and a handful of tasks/comments.
/// Demo login: demo@demo.local / Demo123456!
/// </summary>
public static class SeedData
{
    public static readonly string[] DefaultColumns = { "To Do", "In Progress", "Review", "Done" };

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var owner = new User
        {
            Name = "Demo Owner",
            Email = "demo@demo.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo123456!")
        };
        var member = new User
        {
            Name = "Sara Member",
            Email = "sara@demo.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo123456!")
        };

        var project = new Project
        {
            Name = "Product Launch",
            Description = "Demo workspace for the task platform portfolio project.",
            OwnerId = owner.Id
        };
        project.Members.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = owner.Id,
            Role = ProjectRole.Owner
        });
        project.Members.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = member.Id,
            Role = ProjectRole.Member
        });

        var board = new Board { ProjectId = project.Id, Name = "Sprint Board" };
        var columns = DefaultColumns
            .Select((name, index) => new BoardColumn
            {
                BoardId = board.Id,
                Name = name,
                Position = index
            })
            .ToList();
        board.Columns.AddRange(columns);
        project.Boards.Add(board);

        var tasks = new List<TaskItem>
        {
            new()
            {
                ColumnId = columns[0].Id,
                Title = "Write release notes",
                Description = "Draft the v1.0 release notes for the launch announcement.",
                Priority = TaskPriority.Medium,
                AssigneeId = member.Id,
                CreatedById = owner.Id,
                DueDate = DateTime.UtcNow.AddDays(5),
                Position = 0
            },
            new()
            {
                ColumnId = columns[0].Id,
                Title = "Prepare demo data",
                Description = "Seed realistic projects and tasks for the stakeholder demo.",
                Priority = TaskPriority.Low,
                CreatedById = owner.Id,
                Position = 1
            },
            new()
            {
                ColumnId = columns[1].Id,
                Title = "Implement JWT authentication",
                Description = "Register/login endpoints with BCrypt password hashing.",
                Priority = TaskPriority.High,
                AssigneeId = owner.Id,
                CreatedById = owner.Id,
                DueDate = DateTime.UtcNow.AddDays(2),
                Position = 0
            },
            new()
            {
                ColumnId = columns[2].Id,
                Title = "Kanban board UI",
                Description = "Angular board with columns, task cards and move actions.",
                Priority = TaskPriority.High,
                AssigneeId = member.Id,
                CreatedById = member.Id,
                Position = 0
            },
            new()
            {
                ColumnId = columns[3].Id,
                Title = "Set up CI pipeline",
                Description = "GitHub Actions: dotnet build + Angular build on every push.",
                Priority = TaskPriority.Medium,
                AssigneeId = owner.Id,
                CreatedById = owner.Id,
                Position = 0
            }
        };

        tasks[2].Comments.Add(new TaskComment
        {
            TaskId = tasks[2].Id,
            AuthorId = member.Id,
            Body = "Token expiry is set to 24h — should we add refresh tokens later?"
        });
        tasks[2].Comments.Add(new TaskComment
        {
            TaskId = tasks[2].Id,
            AuthorId = owner.Id,
            Body = "Good point; tracked as a follow-up after launch."
        });

        db.Users.AddRange(owner, member);
        db.Projects.Add(project);
        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync();
    }
}

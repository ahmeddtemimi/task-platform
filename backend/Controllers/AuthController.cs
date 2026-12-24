using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlatformApi.Data;
using TaskPlatformApi.Dtos;
using TaskPlatformApi.Models;
using TaskPlatformApi.Services;

namespace TaskPlatformApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            return Conflict(new ErrorResponse("email_taken", "An account with this email already exists."));
        }

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Me), null,
            new AuthResponse(_tokens.CreateToken(user), user.ToResponse()));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Generic error: never reveal whether the email or the password was wrong.
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new ErrorResponse("invalid_credentials", "Invalid email or password."));
        }

        return Ok(new AuthResponse(_tokens.CreateToken(user), user.ToResponse()));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var userId = ProjectAccessService.CurrentUserId(User);
        var user = await _db.Users.FindAsync(userId);
        return user is null
            ? NotFound(new ErrorResponse("not_found", "User not found."))
            : Ok(user.ToResponse());
    }
}

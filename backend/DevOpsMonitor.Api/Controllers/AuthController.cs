using DevOpsMonitor.Api.Data;
using DevOpsMonitor.Api.Data.Models;
using DevOpsMonitor.Api.Dtos;
using DevOpsMonitor.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuthService _auth;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IAuthService auth, IConfiguration config)
    {
        _db = db;
        _auth = auth;
        _config = config;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var userCount = await _db.Users.CountAsync();

        // First user always allowed, becomes admin. After that, gate by config.
        var role = userCount == 0 ? "admin" : "developer";
        if (userCount > 0)
        {
            var allowOpen = _config.GetValue("Monitor:AllowOpenRegistration", true);
            if (!allowOpen) return StatusCode(403, new { error = "registration is closed" });
        }

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { error = "email already registered" });

        var user = new User
        {
            Email = email,
            FullName = req.FullName?.Trim() ?? string.Empty,
            PasswordHash = _auth.HashPassword(req.Password),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var (token, exp) = _auth.IssueToken(user);
        return Ok(new AuthResponse(token, exp, ToDto(user)));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !user.IsActive || !_auth.VerifyPassword(user.PasswordHash, req.Password))
            return Unauthorized(new { error = "invalid credentials" });

        var (token, exp) = _auth.IssueToken(user);
        return Ok(new AuthResponse(token, exp, ToDto(user)));
    }

    [HttpGet("/api/me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = HttpContext.GetUserId();
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return NotFound();
        return Ok(ToDto(user));
    }

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAt, u.LastSeenAt);
}

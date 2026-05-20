using DevOpsMonitor.Api.Data;
using DevOpsMonitor.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var users = await _db.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .ToListAsync();
        return Ok(users.Select(u => new UserDto(
            u.Id, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAt, u.LastSeenAt)));
    }

    [HttpPatch("{id:guid}/role")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> SetRole(Guid id, [FromBody] SetRoleRequest req)
    {
        var u = await _db.Users.FindAsync(id);
        if (u is null) return NotFound();
        if (req.Role != "admin" && req.Role != "developer")
            return BadRequest(new { error = "role must be 'admin' or 'developer'" });
        u.Role = req.Role;
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var u = await _db.Users.FindAsync(id);
        if (u is null) return NotFound();
        if (u.Id == HttpContext.GetUserId())
            return BadRequest(new { error = "cannot deactivate yourself" });
        u.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record SetRoleRequest(string Role);

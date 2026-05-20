using DevOpsMonitor.Api.Data;
using DevOpsMonitor.Api.Data.Models;
using DevOpsMonitor.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProjectsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var query = _db.Projects.Include(p => p.Members).ThenInclude(m => m.User).AsQueryable();

        if (!HttpContext.IsAdmin())
        {
            var uid = HttpContext.GetUserId();
            query = query.Where(p => p.Members.Any(m => m.UserId == uid));
        }

        var projects = await query.OrderByDescending(p => p.UpdatedAt).ToListAsync();
        return Ok(projects.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var p = await _db.Projects.Include(p => p.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (p is null) return NotFound();
        if (!HttpContext.IsAdmin() && p.Members.All(m => m.UserId != HttpContext.GetUserId()))
            return Forbid();
        return Ok(ToDto(p));
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create([FromBody] ProjectRequest req)
    {
        var project = new Project
        {
            Name = req.Name.Trim(),
            Description = req.Description ?? string.Empty,
            RepositoryUrl = req.RepositoryUrl,
            StartDate = req.StartDate.ToUniversalTime(),
            PlannedEndDate = req.PlannedEndDate?.ToUniversalTime(),
            Status = req.Status,
            CreatedByUserId = HttpContext.GetUserId(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Projects.Add(project);

        if (req.MemberIds is { Count: > 0 })
        {
            foreach (var uid in req.MemberIds.Distinct())
            {
                _db.ProjectMembers.Add(new ProjectMember
                {
                    ProjectId = project.Id,
                    UserId = uid,
                    Role = "member",
                    AssignedAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync();
        var saved = await _db.Projects.Include(p => p.Members).ThenInclude(m => m.User)
            .FirstAsync(p => p.Id == project.Id);
        return CreatedAtAction(nameof(Get), new { id = saved.Id }, ToDto(saved));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProjectRequest req)
    {
        var p = await _db.Projects.Include(p => p.Members).FirstOrDefaultAsync(p => p.Id == id);
        if (p is null) return NotFound();

        p.Name = req.Name.Trim();
        p.Description = req.Description ?? string.Empty;
        p.RepositoryUrl = req.RepositoryUrl;
        p.StartDate = req.StartDate.ToUniversalTime();
        p.PlannedEndDate = req.PlannedEndDate?.ToUniversalTime();
        p.Status = req.Status;
        if (req.Status == "completed" && p.ActualEndDate is null) p.ActualEndDate = DateTime.UtcNow;
        if (req.Status != "completed") p.ActualEndDate = null;
        p.UpdatedAt = DateTime.UtcNow;

        if (req.MemberIds is not null)
        {
            var desired = req.MemberIds.Distinct().ToHashSet();
            _db.ProjectMembers.RemoveRange(p.Members.Where(m => !desired.Contains(m.UserId)));
            foreach (var uid in desired.Where(uid => p.Members.All(m => m.UserId != uid)))
            {
                _db.ProjectMembers.Add(new ProjectMember
                {
                    ProjectId = p.Id, UserId = uid, Role = "member", AssignedAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync();
        var saved = await _db.Projects.Include(p => p.Members).ThenInclude(m => m.User)
            .FirstAsync(p => p.Id == id);
        return Ok(ToDto(saved));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var p = await _db.Projects.FindAsync(id);
        if (p is null) return NotFound();
        _db.Projects.Remove(p);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/members")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AssignMemberRequest req)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == id)) return NotFound();
        if (await _db.ProjectMembers.AnyAsync(m => m.ProjectId == id && m.UserId == req.UserId))
            return Conflict(new { error = "already a member" });
        _db.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = id, UserId = req.UserId, Role = req.Role, AssignedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId)
    {
        var m = await _db.ProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == id && m.UserId == userId);
        if (m is null) return NotFound();
        _db.ProjectMembers.Remove(m);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static ProjectDto ToDto(Project p) => new(
        p.Id, p.Name, p.Description, p.RepositoryUrl,
        p.StartDate, p.PlannedEndDate, p.ActualEndDate,
        p.Status, p.CreatedAt, p.UpdatedAt,
        p.Members.Select(m => new UserDto(
            m.User.Id, m.User.Email, m.User.FullName, m.User.Role,
            m.User.IsActive, m.User.CreatedAt, m.User.LastSeenAt)).ToList()
    );
}

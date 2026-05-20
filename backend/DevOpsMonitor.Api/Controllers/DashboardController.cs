using DevOpsMonitor.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevOpsMonitor.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _svc;

    public DashboardController(IDashboardService svc) => _svc = svc;

    [HttpGet("live")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Live() => Ok(await _svc.GetLiveAsync());

    [HttpGet("today")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Today() => Ok(await _svc.GetTodayOverviewAsync());

    [HttpGet("developer/{id:guid}")]
    public async Task<IActionResult> Developer(Guid id)
    {
        // Developers can see only themselves; admins see anyone.
        if (!HttpContext.IsAdmin() && HttpContext.GetUserId() != id) return Forbid();
        var d = await _svc.GetDeveloperDetailAsync(id);
        return d is null ? NotFound() : Ok(d);
    }

    [HttpGet("project/{id:guid}")]
    public async Task<IActionResult> Project(Guid id)
    {
        var p = await _svc.GetProjectProgressAsync(id);
        return p is null ? NotFound() : Ok(p);
    }
}

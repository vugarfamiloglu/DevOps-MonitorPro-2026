using DevOpsMonitor.Api.Dtos;
using DevOpsMonitor.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevOpsMonitor.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/telemetry")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _svc;

    public TelemetryController(ITelemetryService svc) => _svc = svc;

    [HttpPost("heartbeat")]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequest req)
    {
        await _svc.ProcessHeartbeatAsync(HttpContext.GetUserId(), req);
        return Ok(new { received_at = DateTime.UtcNow });
    }

    [HttpPost("event")]
    public async Task<IActionResult> Event([FromBody] TelemetryEventRequest req)
    {
        var activity = await _svc.ProcessEventAsync(HttpContext.GetUserId(), req);
        return Ok(new { id = activity.Id, occurred_at = activity.OccurredAt });
    }

    [HttpPost("session/start")]
    public async Task<IActionResult> Start([FromBody] SessionStartRequest req)
    {
        var s = await _svc.StartSessionAsync(HttpContext.GetUserId(), req);
        return Ok(new { id = s.Id, started_at = s.StartedAt });
    }

    [HttpPost("session/end")]
    public async Task<IActionResult> End([FromBody] SessionEndRequest req)
    {
        var s = await _svc.EndSessionAsync(HttpContext.GetUserId(), req);
        return s is null ? NotFound(new { error = "no open session" }) : Ok(new { ended_at = s.EndedAt });
    }

    [HttpPost("build")]
    public async Task<IActionResult> Build([FromBody] BuildEventRequest req)
    {
        await _svc.ProcessBuildAsync(HttpContext.GetUserId(), req);
        return Ok(new { received_at = DateTime.UtcNow });
    }
}

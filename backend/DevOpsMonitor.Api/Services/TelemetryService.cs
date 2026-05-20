using System.Text.Json;
using DevOpsMonitor.Api.Data;
using DevOpsMonitor.Api.Data.Models;
using DevOpsMonitor.Api.Dtos;
using DevOpsMonitor.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.Services;

public interface ITelemetryService
{
    Task ProcessHeartbeatAsync(Guid userId, HeartbeatRequest req);
    Task<Activity> ProcessEventAsync(Guid userId, TelemetryEventRequest req);
    Task<WorkSession> StartSessionAsync(Guid userId, SessionStartRequest req);
    Task<WorkSession?> EndSessionAsync(Guid userId, SessionEndRequest req);
    Task ProcessBuildAsync(Guid userId, BuildEventRequest req);
}

public class TelemetryService : ITelemetryService
{
    private readonly AppDbContext _db;
    private readonly IHubContext<ActivityHub> _hub;
    private readonly ILogger<TelemetryService> _log;

    public TelemetryService(AppDbContext db, IHubContext<ActivityHub> hub, ILogger<TelemetryService> log)
    {
        _db = db;
        _hub = hub;
        _log = log;
    }

    public async Task ProcessHeartbeatAsync(Guid userId, HeartbeatRequest req)
    {
        var user = await _db.Users.FindAsync(userId)
                   ?? throw new InvalidOperationException("user not found");
        user.LastSeenAt = DateTime.UtcNow;

        var project = await ResolveProjectAsync(req.ProjectName);
        await EnsureProjectSessionAsync(userId, project, req.SolutionName);

        await _db.SaveChangesAsync();

        // Broadcast to dashboard. The hub knows which connections are admins.
        await _hub.Clients.Group(ActivityHub.AdminsGroup).SendAsync("heartbeat", new
        {
            user_id = userId,
            full_name = user.FullName,
            solution = req.SolutionName,
            project = req.ProjectName,
            is_idle = req.IsIdle,
            at = DateTime.UtcNow
        });
    }

    public async Task<Activity> ProcessEventAsync(Guid userId, TelemetryEventRequest req)
    {
        var user = await _db.Users.FindAsync(userId)
                   ?? throw new InvalidOperationException("user not found");
        user.LastSeenAt = DateTime.UtcNow;

        var project = await ResolveProjectAsync(req.ProjectName);
        var occurredAt = req.OccurredAt?.ToUniversalTime() ?? DateTime.UtcNow;

        var activity = new Activity
        {
            UserId = userId,
            ProjectId = project?.Id,
            Kind = req.Kind,
            SolutionName = req.SolutionName ?? string.Empty,
            Target = req.Target,
            DetailsJson = req.Details is null ? null : JsonSerializer.Serialize(req.Details),
            OccurredAt = occurredAt
        };
        _db.Activities.Add(activity);

        // Solution-change activities also rotate the active ProjectSession.
        if (req.Kind == "solution_opened")
        {
            await CloseOpenProjectSessionsAsync(userId, occurredAt);
            _db.ProjectSessions.Add(new ProjectSession
            {
                UserId = userId,
                ProjectId = project?.Id,
                SolutionName = req.SolutionName ?? string.Empty,
                StartedAt = occurredAt
            });
        }
        else if (req.Kind == "solution_closed")
        {
            await CloseOpenProjectSessionsAsync(userId, occurredAt);
        }

        await _db.SaveChangesAsync();

        await _hub.Clients.Group(ActivityHub.AdminsGroup).SendAsync("activity", new
        {
            id = activity.Id,
            user_id = userId,
            full_name = user.FullName,
            kind = activity.Kind,
            solution = activity.SolutionName,
            project = req.ProjectName,
            target = activity.Target,
            at = activity.OccurredAt
        });

        return activity;
    }

    public async Task<WorkSession> StartSessionAsync(Guid userId, SessionStartRequest req)
    {
        var user = await _db.Users.FindAsync(userId)
                   ?? throw new InvalidOperationException("user not found");
        user.LastSeenAt = DateTime.UtcNow;

        var today = DateTime.UtcNow.Date;
        var existing = await _db.WorkSessions
            .FirstOrDefaultAsync(s => s.UserId == userId && s.WorkDate == today && s.EndedAt == null);
        if (existing is not null) return existing;

        var session = new WorkSession
        {
            UserId = userId,
            WorkDate = today,
            StartedAt = DateTime.UtcNow,
            MachineName = req.MachineName,
            VsVersion = req.VsVersion
        };
        _db.WorkSessions.Add(session);
        await _db.SaveChangesAsync();

        await _hub.Clients.Group(ActivityHub.AdminsGroup).SendAsync("developer_online", new
        {
            user_id = userId,
            full_name = user.FullName,
            at = session.StartedAt
        });

        return session;
    }

    public async Task<WorkSession?> EndSessionAsync(Guid userId, SessionEndRequest req)
    {
        var today = DateTime.UtcNow.Date;
        var session = await _db.WorkSessions
            .Where(s => s.UserId == userId && s.WorkDate == today && s.EndedAt == null)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync();
        if (session is null) return null;

        session.EndedAt = DateTime.UtcNow;
        if (req.ActiveMinutes.HasValue) session.ActiveMinutes = req.ActiveMinutes.Value;
        if (req.IdleMinutes.HasValue) session.IdleMinutes = req.IdleMinutes.Value;

        await CloseOpenProjectSessionsAsync(userId, DateTime.UtcNow);
        await _db.SaveChangesAsync();

        await _hub.Clients.Group(ActivityHub.AdminsGroup).SendAsync("developer_offline", new
        {
            user_id = userId,
            at = session.EndedAt
        });

        return session;
    }

    public async Task ProcessBuildAsync(Guid userId, BuildEventRequest req)
    {
        var user = await _db.Users.FindAsync(userId)
                   ?? throw new InvalidOperationException("user not found");
        user.LastSeenAt = DateTime.UtcNow;

        var project = await ResolveProjectAsync(req.ProjectName);
        var buildEvent = new BuildEvent
        {
            UserId = userId,
            ProjectId = project?.Id,
            SolutionName = req.SolutionName,
            Configuration = req.Configuration,
            Succeeded = req.Succeeded,
            DurationMs = req.DurationMs,
            ErrorCount = req.ErrorCount,
            WarningCount = req.WarningCount,
            OccurredAt = DateTime.UtcNow
        };
        _db.BuildEvents.Add(buildEvent);

        // Also record a generic activity so timelines stay complete.
        _db.Activities.Add(new Activity
        {
            UserId = userId,
            ProjectId = project?.Id,
            Kind = req.Succeeded ? "build_succeeded" : "build_failed",
            SolutionName = req.SolutionName,
            Target = req.ProjectName,
            DetailsJson = JsonSerializer.Serialize(new
            {
                duration_ms = req.DurationMs,
                errors = req.ErrorCount,
                warnings = req.WarningCount,
                configuration = req.Configuration
            }),
            OccurredAt = buildEvent.OccurredAt
        });

        await _db.SaveChangesAsync();

        await _hub.Clients.Group(ActivityHub.AdminsGroup).SendAsync("build_completed", new
        {
            user_id = userId,
            full_name = user.FullName,
            solution = buildEvent.SolutionName,
            project = req.ProjectName,
            succeeded = buildEvent.Succeeded,
            duration_ms = buildEvent.DurationMs,
            errors = buildEvent.ErrorCount,
            at = buildEvent.OccurredAt
        });
    }

    // ---- helpers ----

    private async Task<Project?> ResolveProjectAsync(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        return await _db.Projects.FirstOrDefaultAsync(p => p.Name == name);
    }

    private async Task EnsureProjectSessionAsync(Guid userId, Project? project, string? solutionName)
    {
        if (string.IsNullOrWhiteSpace(solutionName)) return;

        var open = await _db.ProjectSessions
            .Where(s => s.UserId == userId && s.EndedAt == null)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync();

        if (open is not null && open.SolutionName == solutionName)
        {
            // 60 seconds attributed to whichever session is currently open.
            open.ActiveSeconds += 60;
            return;
        }

        if (open is not null) open.EndedAt = DateTime.UtcNow;

        _db.ProjectSessions.Add(new ProjectSession
        {
            UserId = userId,
            ProjectId = project?.Id,
            SolutionName = solutionName,
            StartedAt = DateTime.UtcNow,
            ActiveSeconds = 60
        });
    }

    private async Task CloseOpenProjectSessionsAsync(Guid userId, DateTime at)
    {
        var open = await _db.ProjectSessions
            .Where(s => s.UserId == userId && s.EndedAt == null)
            .ToListAsync();
        foreach (var s in open) s.EndedAt = at;
    }
}

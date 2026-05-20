using DevOpsMonitor.Api.Data;
using DevOpsMonitor.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.Services;

public interface IDashboardService
{
    Task<List<LiveDeveloperDto>> GetLiveAsync();
    Task<TodayOverviewDto> GetTodayOverviewAsync();
    Task<DeveloperDetailDto?> GetDeveloperDetailAsync(Guid userId);
    Task<ProjectProgressDto?> GetProjectProgressAsync(Guid projectId);
}

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _db;
    private readonly int _idleThresholdMin;
    private readonly int _offlineThresholdMin;

    public DashboardService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _idleThresholdMin = config.GetValue("Monitor:IdleThresholdMinutes", 5);
        _offlineThresholdMin = config.GetValue("Monitor:OfflineThresholdMinutes", 10);
    }

    public async Task<List<LiveDeveloperDto>> GetLiveAsync()
    {
        var today = DateTime.UtcNow.Date;
        var users = await _db.Users.Where(u => u.IsActive && u.Role == "developer").ToListAsync();

        var todaysSessions = await _db.WorkSessions
            .Where(s => s.WorkDate == today)
            .ToListAsync();

        var openProjectSessions = await _db.ProjectSessions
            .Include(s => s.Project)
            .Where(s => s.EndedAt == null)
            .ToListAsync();

        var todaysBuilds = await _db.BuildEvents
            .Where(b => b.OccurredAt >= today)
            .GroupBy(b => b.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var todaysCommits = await _db.Activities
            .Where(a => a.Kind == "git_commit" && a.OccurredAt >= today)
            .GroupBy(a => a.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var now = DateTime.UtcNow;

        return users.Select(u =>
        {
            var session = todaysSessions.FirstOrDefault(s => s.UserId == u.Id);
            var currentProj = openProjectSessions.FirstOrDefault(s => s.UserId == u.Id);
            var status = ComputeStatus(u.LastSeenAt, now);

            return new LiveDeveloperDto(
                u.Id,
                u.FullName,
                u.Email,
                status,
                currentProj?.Project?.Name ?? (string.IsNullOrEmpty(currentProj?.SolutionName) ? null : currentProj.SolutionName),
                currentProj?.SolutionName,
                session?.StartedAt,
                u.LastSeenAt,
                session is null ? 0 : ComputeActiveMinutes(session.StartedAt, session.EndedAt ?? now, u.LastSeenAt),
                todaysBuilds.FirstOrDefault(b => b.UserId == u.Id)?.Count ?? 0,
                todaysCommits.FirstOrDefault(c => c.UserId == u.Id)?.Count ?? 0
            );
        }).OrderByDescending(d => d.Status == "online")
          .ThenByDescending(d => d.LastSeenAt)
          .ToList();
    }

    public async Task<TodayOverviewDto> GetTodayOverviewAsync()
    {
        var today = DateTime.UtcNow.Date;
        var now = DateTime.UtcNow;

        var totalDevs = await _db.Users.CountAsync(u => u.IsActive && u.Role == "developer");
        var devs = await _db.Users.Where(u => u.IsActive && u.Role == "developer").ToListAsync();
        var online = devs.Count(d => ComputeStatus(d.LastSeenAt, now) == "online");
        var idle = devs.Count(d => ComputeStatus(d.LastSeenAt, now) == "idle");
        var offline = totalDevs - online - idle;

        var openProjects = await _db.Projects.CountAsync(p => p.Status == "in_progress");

        var builds = await _db.BuildEvents.Where(b => b.OccurredAt >= today).ToListAsync();
        var commits = await _db.Activities.CountAsync(a => a.Kind == "git_commit" && a.OccurredAt >= today);

        var sessions = await _db.WorkSessions.Where(s => s.WorkDate == today).ToListAsync();
        var avgActive = sessions.Count == 0 ? 0 : sessions.Average(s =>
            ComputeActiveMinutes(s.StartedAt, s.EndedAt ?? now, null));

        return new TodayOverviewDto(
            totalDevs, online, idle, offline,
            openProjects,
            builds.Count,
            builds.Count(b => b.Succeeded),
            commits,
            Math.Round(avgActive, 1)
        );
    }

    public async Task<DeveloperDetailDto?> GetDeveloperDetailAsync(Guid userId)
    {
        var u = await _db.Users.FindAsync(userId);
        if (u is null) return null;

        var today = DateTime.UtcNow.Date;
        var now = DateTime.UtcNow;
        var sessionToday = await _db.WorkSessions
            .FirstOrDefaultAsync(s => s.UserId == userId && s.WorkDate == today);

        var buildsToday = await _db.BuildEvents
            .Where(b => b.UserId == userId && b.OccurredAt >= today)
            .ToListAsync();
        var commitsToday = await _db.Activities
            .CountAsync(a => a.UserId == userId && a.Kind == "git_commit" && a.OccurredAt >= today);

        // Time per project today
        var projSessionsToday = await _db.ProjectSessions
            .Include(s => s.Project)
            .Where(s => s.UserId == userId && (s.EndedAt ?? now) >= today)
            .ToListAsync();

        var buckets = projSessionsToday
            .GroupBy(s => new { s.ProjectId, Name = s.Project?.Name ?? s.SolutionName })
            .Select(g => new ProjectTimeBucket(
                g.Key.ProjectId,
                string.IsNullOrEmpty(g.Key.Name) ? "(unknown)" : g.Key.Name,
                g.Sum(s => s.ActiveSeconds)))
            .OrderByDescending(b => b.ActiveSeconds)
            .ToList();

        // Last seven days
        var sevenDaysAgo = today.AddDays(-6);
        var weekSessions = await _db.WorkSessions
            .Where(s => s.UserId == userId && s.WorkDate >= sevenDaysAgo)
            .ToListAsync();
        var weekBuilds = await _db.BuildEvents
            .Where(b => b.UserId == userId && b.OccurredAt >= sevenDaysAgo)
            .ToListAsync();
        var weekCommits = await _db.Activities
            .Where(a => a.UserId == userId && a.Kind == "git_commit" && a.OccurredAt >= sevenDaysAgo)
            .ToListAsync();

        var days = Enumerable.Range(0, 7).Select(i =>
        {
            var d = sevenDaysAgo.AddDays(i);
            var dayEnd = d.AddDays(1);
            var sess = weekSessions.FirstOrDefault(s => s.WorkDate == d);
            return new DayBucket(
                d.ToString("yyyy-MM-dd"),
                sess is null ? 0 : ComputeActiveMinutes(sess.StartedAt, sess.EndedAt ?? now, null),
                weekBuilds.Count(b => b.OccurredAt >= d && b.OccurredAt < dayEnd),
                weekCommits.Count(c => c.OccurredAt >= d && c.OccurredAt < dayEnd)
            );
        }).ToList();

        var recent = await _db.Activities
            .Include(a => a.Project)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.OccurredAt)
            .Take(40)
            .ToListAsync();

        return new DeveloperDetailDto(
            u.Id, u.FullName, u.Email,
            ComputeStatus(u.LastSeenAt, now),
            sessionToday?.StartedAt,
            sessionToday?.EndedAt,
            sessionToday is null ? 0 : ComputeActiveMinutes(sessionToday.StartedAt, sessionToday.EndedAt ?? now, u.LastSeenAt),
            sessionToday?.IdleMinutes ?? 0,
            buildsToday.Count,
            buildsToday.Count(b => !b.Succeeded),
            commitsToday,
            buckets,
            days,
            recent.Select(a => new RecentActivityDto(
                a.Kind, a.SolutionName, a.Project?.Name, a.Target, a.OccurredAt)).ToList()
        );
    }

    public async Task<ProjectProgressDto?> GetProjectProgressAsync(Guid projectId)
    {
        var p = await _db.Projects.Include(p => p.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Id == projectId);
        if (p is null) return null;

        var sessions = await _db.ProjectSessions
            .Where(s => s.ProjectId == projectId)
            .ToListAsync();
        var totalSec = sessions.Sum(s => s.ActiveSeconds);

        var allBuilds = await _db.BuildEvents.Where(b => b.ProjectId == projectId).ToListAsync();
        var allCommits = await _db.Activities.CountAsync(a => a.ProjectId == projectId && a.Kind == "git_commit");

        var now = DateTime.UtcNow;
        var daysElapsed = (int)Math.Max(0, (now.Date - p.StartDate.Date).TotalDays);
        int? daysRemaining = p.PlannedEndDate.HasValue
            ? (int)Math.Max(0, (p.PlannedEndDate.Value.Date - now.Date).TotalDays)
            : null;
        double? progress = null;
        if (p.PlannedEndDate.HasValue)
        {
            var total = (p.PlannedEndDate.Value.Date - p.StartDate.Date).TotalDays;
            if (total > 0) progress = Math.Min(100, Math.Round(daysElapsed * 100.0 / total, 1));
        }
        if (p.Status == "completed") progress = 100;

        var memberContribs = new List<MemberContribDto>();
        foreach (var m in p.Members)
        {
            var ms = sessions.Where(s => s.UserId == m.UserId).Sum(s => s.ActiveSeconds);
            var mb = allBuilds.Count(b => b.UserId == m.UserId);
            var mc = await _db.Activities.CountAsync(a => a.UserId == m.UserId
                && a.ProjectId == projectId && a.Kind == "git_commit");
            var lastWork = sessions.Where(s => s.UserId == m.UserId)
                .Select(s => s.EndedAt ?? s.StartedAt)
                .DefaultIfEmpty()
                .Max();
            memberContribs.Add(new MemberContribDto(
                m.UserId, m.User.FullName, ms / 60, mc, mb,
                lastWork == default ? null : lastWork));
        }

        var successRate = allBuilds.Count == 0 ? 0 :
            (int)Math.Round(allBuilds.Count(b => b.Succeeded) * 100.0 / allBuilds.Count);

        return new ProjectProgressDto(
            p.Id, p.Name, p.Status, p.StartDate, p.PlannedEndDate, p.ActualEndDate,
            daysElapsed, daysRemaining, progress,
            totalSec / 3600, allCommits, allBuilds.Count, successRate,
            memberContribs.OrderByDescending(m => m.ActiveMinutes).ToList()
        );
    }

    private string ComputeStatus(DateTime? lastSeen, DateTime now)
    {
        if (lastSeen is null) return "offline";
        var minutes = (now - lastSeen.Value).TotalMinutes;
        if (minutes >= _offlineThresholdMin) return "offline";
        if (minutes >= _idleThresholdMin) return "idle";
        return "online";
    }

    // Active minutes ≈ time between first and last activity, minus the
    // gaps where the developer was offline for longer than the idle threshold.
    // For now we use the simpler approximation: clamp at last-seen if it's
    // earlier than the window end.
    private static int ComputeActiveMinutes(DateTime start, DateTime end, DateTime? lastSeen)
    {
        var effectiveEnd = lastSeen.HasValue && lastSeen.Value < end ? lastSeen.Value : end;
        if (effectiveEnd <= start) return 0;
        return (int)(effectiveEnd - start).TotalMinutes;
    }
}

using DevOpsMonitor.Api.Data;
using DevOpsMonitor.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.BackgroundServices;

// Every 30 seconds, scans for developers who have crossed the
// idle / offline thresholds (based on LastSeenAt) and broadcasts
// presence changes to admins, plus auto-ends stale work sessions.
public class PresenceWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<PresenceWorker> _log;
    private readonly int _idleMin;
    private readonly int _offlineMin;
    private readonly Dictionary<Guid, string> _lastBroadcastStatus = new();

    public PresenceWorker(IServiceProvider services, IConfiguration config, ILogger<PresenceWorker> log)
    {
        _services = services;
        _log = log;
        _idleMin = config.GetValue("Monitor:IdleThresholdMinutes", 5);
        _offlineMin = config.GetValue("Monitor:OfflineThresholdMinutes", 10);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _log.LogInformation("PresenceWorker started (idle={Idle}m, offline={Offline}m)", _idleMin, _offlineMin);

        var ticker = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            while (await ticker.WaitForNextTickAsync(stoppingToken))
            {
                await TickAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) { /* shutdown */ }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<ActivityHub>>();

        var users = await db.Users.Where(u => u.IsActive && u.Role == "developer").ToListAsync(ct);
        var now = DateTime.UtcNow;
        var today = now.Date;

        foreach (var u in users)
        {
            string status = "offline";
            if (u.LastSeenAt is { } seen)
            {
                var minutes = (now - seen).TotalMinutes;
                if      (minutes < _idleMin)    status = "online";
                else if (minutes < _offlineMin) status = "idle";
                else                            status = "offline";
            }

            if (_lastBroadcastStatus.TryGetValue(u.Id, out var prev) && prev == status) continue;
            _lastBroadcastStatus[u.Id] = status;

            await hub.Clients.Group(ActivityHub.AdminsGroup).SendAsync("presence", new
            {
                user_id = u.Id,
                full_name = u.FullName,
                status,
                last_seen_at = u.LastSeenAt,
                at = now
            }, ct);

            // Auto-end a work session that's been offline for ~30 minutes.
            if (status == "offline" && u.LastSeenAt is { } last && (now - last).TotalMinutes > 30)
            {
                var openSession = await db.WorkSessions
                    .FirstOrDefaultAsync(s => s.UserId == u.Id && s.WorkDate == today && s.EndedAt == null, ct);
                if (openSession is not null)
                {
                    openSession.EndedAt = last;
                    await db.SaveChangesAsync(ct);
                }
            }
        }
    }
}

namespace DevOpsMonitor.Api.Data.Models;

// One per developer per work day (UTC date). Tracks the first activity
// of the day and the last — basically "when did Alice show up and when
// did she go home?".
public class WorkSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // The calendar day this session belongs to (00:00 UTC of that day).
    public DateTime WorkDate { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    // Computed at end-of-day or on request.
    public int ActiveMinutes { get; set; }
    public int IdleMinutes { get; set; }

    // Machine that opened the session — useful to spot multi-machine setups.
    public string? MachineName { get; set; }
    public string? VsVersion { get; set; }
}

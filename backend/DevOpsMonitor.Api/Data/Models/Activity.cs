namespace DevOpsMonitor.Api.Data.Models;

// A single point-in-time event from the VS extension. We keep these
// granular so the dashboard can render a timeline, but aggregates
// (per-project time, daily summary) are computed elsewhere.
public class Activity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid? ProjectId { get; set; }
    public Project? Project { get; set; }

    // Examples: "solution_opened", "file_edited", "build_started",
    // "build_succeeded", "build_failed", "debug_started", "debug_stopped",
    // "git_commit", "git_branch_switched", "idle_started", "idle_ended",
    // "session_started", "session_ended", "heartbeat".
    public string Kind { get; set; } = string.Empty;

    public string SolutionName { get; set; } = string.Empty;

    // File name or branch name or whatever is most relevant. NEVER code content.
    public string? Target { get; set; }

    // JSON blob of additional metadata (build duration, error count, etc.).
    public string? DetailsJson { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

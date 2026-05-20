namespace DevOpsMonitor.Api.Data.Models;

// Specialised projection of build activities — we query these often enough
// (success rate, average duration) that a typed table is worth it.
public class BuildEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid? ProjectId { get; set; }
    public Project? Project { get; set; }

    public string SolutionName { get; set; } = string.Empty;
    public string Configuration { get; set; } = "Debug"; // Debug / Release / etc.

    public bool Succeeded { get; set; }
    public int DurationMs { get; set; }
    public int ErrorCount { get; set; }
    public int WarningCount { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

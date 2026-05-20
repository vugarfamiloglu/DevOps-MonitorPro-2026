namespace DevOpsMonitor.Api.Data.Models;

// A continuous span of time the developer spent on a single project.
// Opened when the active solution changes, closed when it changes again
// (or when the day ends).
public class ProjectSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // Nullable: we recognise solutions that aren't yet linked to a project
    // and still track time against the solution name.
    public Guid? ProjectId { get; set; }
    public Project? Project { get; set; }

    public string SolutionName { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    // Sum of activity-bucketed seconds inside this session.
    public int ActiveSeconds { get; set; }
}

namespace DevOpsMonitor.Api.Data.Models;

public class ProjectMember
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // "lead" | "member" — informational only, doesn't affect API auth
    public string Role { get; set; } = "member";

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}

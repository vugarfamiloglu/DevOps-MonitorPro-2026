using System.ComponentModel.DataAnnotations;

namespace DevOpsMonitor.Api.Data.Models;

public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? RepositoryUrl { get; set; }

    public DateTime StartDate { get; set; } = DateTime.UtcNow;

    public DateTime? PlannedEndDate { get; set; }

    public DateTime? ActualEndDate { get; set; }

    // "planning" | "in_progress" | "on_hold" | "completed" | "cancelled"
    [Required, MaxLength(20)]
    public string Status { get; set; } = "in_progress";

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
    public ICollection<ProjectSession> Sessions { get; set; } = new List<ProjectSession>();
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}

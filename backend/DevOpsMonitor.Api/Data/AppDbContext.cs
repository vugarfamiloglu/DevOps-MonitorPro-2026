using DevOpsMonitor.Api.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace DevOpsMonitor.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<WorkSession> WorkSessions => Set<WorkSession>();
    public DbSet<ProjectSession> ProjectSessions => Set<ProjectSession>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<BuildEvent> BuildEvents => Set<BuildEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Role).HasMaxLength(20);
        });

        b.Entity<Project>(e =>
        {
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.CreatedByUserId);
        });

        b.Entity<ProjectMember>(e =>
        {
            e.HasIndex(x => new { x.ProjectId, x.UserId }).IsUnique();
            e.HasOne(x => x.Project).WithMany(p => p.Members).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany(u => u.ProjectMemberships).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WorkSession>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.WorkDate });
            e.HasOne(x => x.User).WithMany(u => u.WorkSessions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ProjectSession>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.StartedAt });
            e.HasIndex(x => x.ProjectId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Project).WithMany(p => p.Sessions).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Activity>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.OccurredAt });
            e.HasIndex(x => x.Kind);
            e.HasOne(x => x.User).WithMany(u => u.Activities).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Project).WithMany(p => p.Activities).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<BuildEvent>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.OccurredAt });
            e.HasIndex(x => x.ProjectId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}

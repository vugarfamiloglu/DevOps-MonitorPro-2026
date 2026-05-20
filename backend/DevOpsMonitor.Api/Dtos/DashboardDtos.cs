namespace DevOpsMonitor.Api.Dtos;

public record LiveDeveloperDto(
    Guid UserId,
    string FullName,
    string Email,
    string Status,            // "online" | "idle" | "offline"
    string? CurrentProject,
    string? CurrentSolution,
    DateTime? StartedAt,      // today's session start
    DateTime? LastSeenAt,
    int ActiveMinutesToday,
    int BuildsToday,
    int CommitsToday
);

public record TodayOverviewDto(
    int TotalDevelopers,
    int OnlineNow,
    int IdleNow,
    int OfflineNow,
    int OpenProjects,
    int BuildsToday,
    int SuccessfulBuildsToday,
    int CommitsToday,
    double AvgActiveMinutes
);

public record DeveloperDetailDto(
    Guid UserId,
    string FullName,
    string Email,
    string Status,
    DateTime? TodayStart,
    DateTime? TodayEnd,
    int ActiveMinutesToday,
    int IdleMinutesToday,
    int BuildsToday,
    int FailedBuildsToday,
    int CommitsToday,
    List<ProjectTimeBucket> Today,
    List<DayBucket> LastSevenDays,
    List<RecentActivityDto> RecentActivities
);

public record ProjectTimeBucket(
    Guid? ProjectId,
    string ProjectName,
    int ActiveSeconds
);

public record DayBucket(
    string Date,              // yyyy-MM-dd
    int ActiveMinutes,
    int Builds,
    int Commits
);

public record RecentActivityDto(
    string Kind,
    string? SolutionName,
    string? ProjectName,
    string? Target,
    DateTime OccurredAt
);

public record ProjectProgressDto(
    Guid Id,
    string Name,
    string Status,
    DateTime StartDate,
    DateTime? PlannedEndDate,
    DateTime? ActualEndDate,
    int DaysElapsed,
    int? DaysRemaining,
    double? ProgressPct,      // best-effort based on calendar
    int TotalActiveHours,
    int CommitsAllTime,
    int BuildsAllTime,
    int SuccessRatePct,
    List<MemberContribDto> Members
);

public record MemberContribDto(
    Guid UserId,
    string FullName,
    int ActiveMinutes,
    int Commits,
    int Builds,
    DateTime? LastWorkedAt
);

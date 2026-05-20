using System.ComponentModel.DataAnnotations;

namespace DevOpsMonitor.Api.Dtos;

public record HeartbeatRequest(
    string? SolutionName,
    string? ProjectName,
    bool IsIdle,
    string? MachineName,
    string? VsVersion
);

public record TelemetryEventRequest(
    [Required] string Kind,
    string? SolutionName,
    string? ProjectName,
    string? Target,
    Dictionary<string, object>? Details,
    DateTime? OccurredAt
);

public record SessionStartRequest(
    string? MachineName,
    string? VsVersion
);

public record SessionEndRequest(
    int? ActiveMinutes,
    int? IdleMinutes
);

public record BuildEventRequest(
    [Required] string SolutionName,
    string? ProjectName,
    [Required] bool Succeeded,
    int DurationMs,
    int ErrorCount,
    int WarningCount,
    string Configuration = "Debug"
);

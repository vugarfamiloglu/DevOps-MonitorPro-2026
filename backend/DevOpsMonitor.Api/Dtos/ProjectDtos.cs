using System.ComponentModel.DataAnnotations;

namespace DevOpsMonitor.Api.Dtos;

public record ProjectRequest(
    [Required, MaxLength(150)] string Name,
    string Description,
    string? RepositoryUrl,
    DateTime StartDate,
    DateTime? PlannedEndDate,
    [Required] string Status,
    List<Guid>? MemberIds
);

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    string? RepositoryUrl,
    DateTime StartDate,
    DateTime? PlannedEndDate,
    DateTime? ActualEndDate,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<UserDto> Members
);

public record AssignMemberRequest(
    [Required] Guid UserId,
    string Role = "member"
);

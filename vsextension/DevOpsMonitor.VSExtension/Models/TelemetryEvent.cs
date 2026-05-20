using System;
using System.Collections.Generic;

namespace DevOpsMonitor.VSExtension.Models
{
    // Mirrors the backend's TelemetryEventRequest DTO.
    public class TelemetryEvent
    {
        public string Kind { get; set; }
        public string SolutionName { get; set; }
        public string ProjectName { get; set; }
        public string Target { get; set; }
        public Dictionary<string, object> Details { get; set; }
        public DateTime? OccurredAt { get; set; }
    }

    public class HeartbeatPayload
    {
        public string SolutionName { get; set; }
        public string ProjectName { get; set; }
        public bool IsIdle { get; set; }
        public string MachineName { get; set; }
        public string VsVersion { get; set; }
    }

    public class BuildEventPayload
    {
        public string SolutionName { get; set; }
        public string ProjectName { get; set; }
        public bool Succeeded { get; set; }
        public int DurationMs { get; set; }
        public int ErrorCount { get; set; }
        public int WarningCount { get; set; }
        public string Configuration { get; set; } = "Debug";
    }

    public class LoginRequest
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class LoginResponse
    {
        public string Token { get; set; }
        public DateTime ExpiresAt { get; set; }
        public UserPayload User { get; set; }
    }

    public class UserPayload
    {
        public Guid Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
    }
}

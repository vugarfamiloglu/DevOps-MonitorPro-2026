# DevOps Monitor Pro — Backend

ASP.NET Core 8 + EF Core 8 + SignalR + SQLite.

## Run locally

```bash
cd DevOps\ Monitor\ Pro/backend
dotnet restore
dotnet run --project DevOpsMonitor.Api
```

Backend listens on `http://localhost:5050`. SQLite file is created on first run at `DevOpsMonitor.Api/devopsmonitor.db`.

## Architecture

```
Program.cs
  ├── EF Core (SQLite)              # Data/
  ├── JWT bearer auth               # Services/AuthService.cs
  ├── Telemetry pipeline            # Services/TelemetryService.cs
  ├── Dashboard aggregations        # Services/DashboardService.cs
  ├── SignalR hub                   # Hubs/ActivityHub.cs
  └── PresenceWorker (background)   # BackgroundServices/
```

## Key endpoints

### Auth
- `POST /api/auth/register` — first user becomes admin
- `POST /api/auth/login`
- `GET  /api/me` (auth)

### Telemetry (called by the VS extension)
- `POST /api/telemetry/heartbeat`     — periodic "I'm alive" + active solution
- `POST /api/telemetry/event`         — generic activity (file_edited, debug_started, ...)
- `POST /api/telemetry/build`         — build outcome
- `POST /api/telemetry/session/start` — start-of-day
- `POST /api/telemetry/session/end`   — end-of-day

### Dashboard (called by the frontend)
- `GET /api/dashboard/live`            — currently online developers (admin)
- `GET /api/dashboard/today`           — today's overview (admin)
- `GET /api/dashboard/developer/{id}`  — per-developer detail (admin or self)
- `GET /api/dashboard/project/{id}`    — project progress + members

### Projects
- `GET/POST/PUT/DELETE /api/projects`
- `POST /api/projects/{id}/members`
- `DELETE /api/projects/{id}/members/{userId}`

### Users
- `GET /api/users`
- `PATCH /api/users/{id}/role` (admin)
- `DELETE /api/users/{id}` (admin — deactivates)

### Real-time
- SignalR hub: `/hubs/activity`
- Server emits: `heartbeat`, `activity`, `build_completed`, `developer_online`,
  `developer_offline`, `presence`
- Auth: JWT via `access_token` query parameter

### Health
- `GET /healthz`

## How presence is computed

Every developer has a `LastSeenAt` updated by every telemetry call. The `PresenceWorker`
runs every 30 seconds and assigns:

- `online`  — last seen within `Monitor:IdleThresholdMinutes` (default 5)
- `idle`    — last seen within `Monitor:OfflineThresholdMinutes` (default 10)
- `offline` — otherwise

Status changes are broadcast to admins via the `presence` SignalR event.

If a developer has been offline for 30+ minutes, the worker auto-closes their open
`WorkSession` so the dashboard doesn't show them as "still working" when they
clearly aren't.

## Configuration

`appsettings.json` highlights:

```json
{
  "ConnectionStrings": { "Default": "Data Source=devopsmonitor.db" },
  "Jwt": {
    "Secret": "...at least 32 chars...",
    "Issuer": "DevOpsMonitor",
    "Audience": "DevOpsMonitor",
    "ExpirationDays": 14
  },
  "Cors": { "AllowedOrigins": [ "http://localhost:3000" ] },
  "Monitor": {
    "IdleThresholdMinutes": 5,
    "OfflineThresholdMinutes": 10,
    "AllowOpenRegistration": true
  }
}
```

Override anything via environment variables (e.g. `Jwt__Secret`, `ConnectionStrings__Default`)
when running in Docker.

## Swap to PostgreSQL

1. Add the `Npgsql.EntityFrameworkCore.PostgreSQL` NuGet package.
2. In `Program.cs`, change `UseSqlite(connStr)` to `UseNpgsql(connStr)`.
3. Update the `ConnectionStrings:Default` value.

EF Core does the rest.

## Test

```bash
cd backend
dotnet test
```

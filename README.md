# DevOps Monitor Pro

> Real-time team productivity tracking for Visual Studio developers — without spyware vibes.

DevOps Monitor Pro keeps a team lead in the loop about what their developers are working on, without forcing anyone to fill timesheets. Developers install a Visual Studio extension that streams meaningful work signals (active project, builds, commits, idle time) to a central server. The team lead opens a live dashboard and sees who's online, what they're building, and how projects are tracking against their deadlines.

---

## What it tracks (and what it doesn't)

✅ **Tracked:**
- Active solution / project
- Time spent per project (active vs idle)
- Build attempts and outcomes (success / failure / duration)
- Debug sessions
- Git activity (commits, branch switches)
- Day start / day end (first and last activity of the day)
- File-edit frequency (filename + count, NOT contents)

❌ **Not tracked:**
- Source code content
- Keystrokes or typed text
- Personal files outside the open solution
- Anything when the extension is paused

The developer always sees what's being sent — it's not a black box.

---

## Two halves of the product

### For developers
A **Visual Studio 2022 extension** (`.vsix`). Sign in once with team credentials, then it quietly streams telemetry while you work. A status-bar widget shows "Connected · ProjectName". One click to pause tracking.

### For team leads
A **Next.js web dashboard**. Live grid of who's online and on which project. Drill-down per developer or per project. Daily / weekly productivity reports. Project burn-down with ETA.

---

## Stack

| Layer | Technology | Why |
|---|---|---|
| **VS Extension** | C# 12 (.NET Framework 4.8) + VS SDK + WPF | The only realistic choice for Visual Studio extensibility |
| **Backend** | ASP.NET Core 8 + EF Core 8 + SignalR + JWT | Same language as the extension (shared DTOs), best-in-class real-time |
| **Database** | SQLite (default) — swap to PostgreSQL via one connection-string change | Zero-config local dev, scales when needed |
| **Frontend** | Next.js 14 + TypeScript + Tailwind CSS + Recharts + `@microsoft/signalr` | Modern dashboard with live SignalR updates |
| **Auth** | JWT bearer (HS256) + BCrypt password hashing | Standard, secure, simple |

---

## Project layout

```
DevOps Monitor Pro/
├── backend/                          # ASP.NET Core 8 API
│   ├── DevOpsMonitor.Api/
│   │   ├── Controllers/              # Auth, Users, Projects, Telemetry, Dashboard
│   │   ├── Data/                     # AppDbContext, EF Core models
│   │   ├── Hubs/                     # ActivityHub (SignalR)
│   │   ├── Services/                 # AuthService, TelemetryService, DashboardService
│   │   ├── BackgroundServices/       # IdleDetectionWorker, DailySummaryWorker
│   │   └── Program.cs
│   └── DevOpsMonitor.sln
│
├── frontend/                         # Next.js dashboard
│   ├── app/
│   │   ├── (auth)/                   # login, register
│   │   ├── dashboard/                # live grid
│   │   ├── developers/[id]/          # per-developer detail
│   │   ├── projects/                 # project CRUD + tracking
│   │   ├── activities/               # live feed
│   │   ├── reports/                  # daily/weekly analytics
│   │   └── settings/
│   ├── components/                   # LiveStatusGrid, ActivityTimeline, etc.
│   └── lib/                          # api, auth, signalr, types
│
├── vsextension/                      # Visual Studio 2022 extension (.vsix)
│   ├── DevOpsMonitor.VSExtension.sln
│   └── DevOpsMonitor.VSExtension/
│       ├── DevOpsMonitorPackage.cs   # Extension entry
│       ├── Services/                 # ApiClient, ActivityTracker, IdleDetector
│       ├── ToolWindows/              # WPF connection panel
│       └── source.extension.vsixmanifest
│
├── docker-compose.yml                # one-command stack
└── README.md
```

---

## Quick start

### 1. Backend

```bash
cd backend
dotnet restore
dotnet run --project DevOpsMonitor.Api
```

Backend starts on `http://localhost:5050`. SQLite database created at `./devopsmonitor.db`.

### 2. Frontend

```bash
cd frontend
cp .env.local.example .env.local
npm install
npm run dev
```

Dashboard opens at `http://localhost:3000`. Register the first user — they automatically become the team lead (admin).

### 3. Visual Studio extension

1. Open `vsextension/DevOpsMonitor.VSExtension.sln` in Visual Studio 2022.
2. Set the configuration to **Release** and build (`Ctrl+Shift+B`).
3. Find the produced `.vsix` in `bin/Release/`, double-click to install.
4. Restart Visual Studio.
5. **View → Other Windows → DevOps Monitor** to sign in with your developer account.

---

## API endpoints (highlights)

### Auth
- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET  /api/me`

### Telemetry (called by the VS extension)
- `POST /api/telemetry/heartbeat`        — periodic "I'm alive" + active solution
- `POST /api/telemetry/event`            — build/debug/git/file events
- `POST /api/telemetry/session/start`    — work-day start
- `POST /api/telemetry/session/end`      — work-day end

### Dashboard (called by the frontend)
- `GET /api/dashboard/live`              — currently online developers
- `GET /api/dashboard/today`             — today's overview stats
- `GET /api/dashboard/developer/{id}`    — per-developer timeline
- `GET /api/dashboard/project/{id}`      — project progress + assignees

### Projects
- `GET/POST/PUT/DELETE /api/projects`
- `POST /api/projects/{id}/members`      — assign developers

### Real-time (SignalR)
- Hub URL: `/hubs/activity`
- Events: `developer_online`, `developer_offline`, `activity`, `build_completed`, `project_updated`

---

## Roles

- **Admin / Team Lead** — full access to dashboard, project CRUD, all developer data.
- **Developer** — only sees their own data + projects they're assigned to.

---

## Sample telemetry payload (what the VS extension sends)

```json
{
  "kind": "build_completed",
  "project_name": "PaymentGateway",
  "solution_name": "PaymentGateway.sln",
  "occurred_at": "2026-05-20T14:32:11Z",
  "details": {
    "success": true,
    "duration_ms": 4830,
    "errors": 0,
    "warnings": 3
  }
}
```

---

## Privacy posture

This is monitoring software for a workplace — be honest about that. We chose defaults that make the relationship sustainable:

- Developer is **always** authenticated as themselves (no shared accounts).
- Pause button in the VS status bar — no telemetry sent while paused, with a visible indicator.
- The extension shows the developer the same dashboard the team lead sees of them.
- We log **metadata only**: filenames, project names, event timestamps. No code content. No keystroke timing. No screenshots.
- Idle time is defined as "no IDE activity for 5 minutes" — not as "left your desk."

---

## License

MIT — fork it, run it, change it.

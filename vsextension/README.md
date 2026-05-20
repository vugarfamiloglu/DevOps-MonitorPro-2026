# DevOps Monitor Pro — Visual Studio Extension

The VSIX that streams Visual Studio activity to the DevOps Monitor Pro backend.

## Build

1. Open `DevOpsMonitor.VSExtension.sln` in **Visual Studio 2022** (you need the **Visual Studio extension development** workload installed — install it via Visual Studio Installer if missing).
2. Set the build configuration to **Release**.
3. Build (`Ctrl+Shift+B`).
4. The output `.vsix` will be at `DevOpsMonitor.VSExtension\bin\Release\DevOpsMonitor.VSExtension.vsix`.

## Install

Double-click the `.vsix` to install it into your Visual Studio. Then restart Visual Studio.

## Use

1. **View → Other Windows → DevOps Monitor** to open the tool window.
2. Enter the backend URL (default: `http://localhost:5050`), your email, and your password.
3. Click **Sign in**.

From then on, the extension will:
- Start a work session when Visual Studio opens (one per UTC day).
- Send a heartbeat every 60 seconds with the active solution name and idle state.
- Send events for: solution opened/closed, build started/finished, debug started/stopped, file saved.
- End the session when Visual Studio closes.

## What it sends

- Solution / project name (filenames only, no paths beyond the filename).
- Build duration, error count, success/failure, configuration.
- Debug start / stop transitions.
- A periodic heartbeat with `is_idle` (true if there's been no mouse/keyboard input system-wide for 5 minutes).

## What it never sends

- The contents of any source file.
- Keystrokes or typing speed.
- Screenshots.
- Anything when you click **Pause tracking** in the tool window.

## Files of interest

- `DevOpsMonitorPackage.cs` — extension entry point.
- `Services/ActivityTracker.cs` — hooks into DTE events.
- `Services/ApiClient.cs` — HTTP wrapper around the backend.
- `Services/IdleDetector.cs` — `user32.dll` GetLastInputInfo, for idle detection.
- `Services/SettingsStore.cs` — persists server URL + auth token in `%LOCALAPPDATA%\DevOpsMonitor\settings.json`.
- `ToolWindows/DashboardControl.xaml` — login / status WPF UI.

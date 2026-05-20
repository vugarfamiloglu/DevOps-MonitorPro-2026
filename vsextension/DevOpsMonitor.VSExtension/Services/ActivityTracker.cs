using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMonitor.VSExtension.Models;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;

namespace DevOpsMonitor.VSExtension.Services
{
    // The heart of the extension.
    //
    // - Subscribes to DTE events: solution opened/closed, build, debug, documents.
    // - Posts every interesting event to the backend via ApiClient.
    // - Runs a heartbeat timer (every 60s) so the server's presence detector
    //   can decide who is online/idle/offline.
    // - Maintains a per-day stopwatch of active vs idle minutes for the
    //   end-of-day session summary.
    public class ActivityTracker : IDisposable
    {
        private readonly SettingsStore _settings;
        private readonly ApiClient _api;

        private DTE2 _dte;
        private SolutionEvents _solutionEvents;
        private BuildEvents _buildEvents;
        private DebuggerEvents _debuggerEvents;
        private DocumentEvents _documentEvents;

        private Timer _heartbeatTimer;
        private Stopwatch _buildSw;
        private DateTime _dayStartedAt = DateTime.MinValue;
        private int _idleMinutesAccumulated;
        private int _activeMinutesAccumulated;
        private bool _wasIdleLastTick;

        private string _currentSolution;
        private string _currentProject;
        private string _buildConfiguration = "Debug";

        public ActivityTracker(SettingsStore settings, ApiClient api)
        {
            _settings = settings;
            _api = api;
        }

        public async Task InitializeAsync(AsyncPackage package)
        {
            await package.JoinableTaskFactory.SwitchToMainThreadAsync();
            _dte = (DTE2)await package.GetServiceAsync(typeof(DTE));
            if (_dte == null) return;

            _solutionEvents = _dte.Events.SolutionEvents;
            _solutionEvents.Opened    += OnSolutionOpened;
            _solutionEvents.AfterClosing += OnSolutionClosed;

            _buildEvents = _dte.Events.BuildEvents;
            _buildEvents.OnBuildBegin += OnBuildBegin;
            _buildEvents.OnBuildDone  += OnBuildDone;

            _debuggerEvents = _dte.Events.DebuggerEvents;
            _debuggerEvents.OnEnterRunMode    += OnDebugStarted;
            _debuggerEvents.OnEnterDesignMode += OnDebugStopped;

            _documentEvents = _dte.Events.DocumentEvents;
            _documentEvents.DocumentSaved += OnDocumentSaved;

            // If the user already had a solution open when we initialized, fire a synthetic "opened".
            if (_dte.Solution != null && !string.IsNullOrEmpty(_dte.Solution.FullName))
            {
                OnSolutionOpened();
            }

            // Tell the backend a new work session has started for today.
            _ = _api.StartSessionAsync();
            _dayStartedAt = DateTime.UtcNow;

            // Heartbeat every 60 seconds.
            _heartbeatTimer = new Timer(_ => HeartbeatTick(), null,
                TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(60));
        }

        public async Task ShutdownAsync()
        {
            try
            {
                _heartbeatTimer?.Dispose();
                _heartbeatTimer = null;
                await _api.EndSessionAsync(_activeMinutesAccumulated, _idleMinutesAccumulated);
            }
            catch { /* best-effort on shutdown */ }
        }

        // ---- DTE event handlers ----

        private void OnSolutionOpened()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            try
            {
                _currentSolution = Path.GetFileName(_dte.Solution?.FullName ?? "");
                _currentProject = GuessProjectName();
                _ = _api.SendEventAsync(new TelemetryEvent
                {
                    Kind = "solution_opened",
                    SolutionName = _currentSolution,
                    ProjectName = _currentProject,
                    OccurredAt = DateTime.UtcNow
                });
            }
            catch (Exception ex) { Debug.WriteLine("[DevOpsMonitor] OnSolutionOpened: " + ex.Message); }
        }

        private void OnSolutionClosed()
        {
            _ = _api.SendEventAsync(new TelemetryEvent
            {
                Kind = "solution_closed",
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                OccurredAt = DateTime.UtcNow
            });
            _currentSolution = null;
            _currentProject = null;
        }

        private void OnBuildBegin(vsBuildScope scope, vsBuildAction action)
        {
            _buildSw = Stopwatch.StartNew();
            _ = _api.SendEventAsync(new TelemetryEvent
            {
                Kind = "build_started",
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                Target = action.ToString(),
                OccurredAt = DateTime.UtcNow
            });
        }

        private void OnBuildDone(vsBuildScope scope, vsBuildAction action)
        {
            _buildSw?.Stop();
            var durationMs = (int)(_buildSw?.ElapsedMilliseconds ?? 0);
            ThreadHelper.ThrowIfNotOnUIThread();

            int errors = 0, warnings = 0;
            bool succeeded = true;
            try
            {
                var solBuild = _dte.Solution?.SolutionBuild;
                if (solBuild != null)
                {
                    errors = solBuild.LastBuildInfo;          // number of failed projects (closest we get)
                    succeeded = errors == 0;
                    _buildConfiguration = solBuild.ActiveConfiguration?.Name ?? "Debug";
                }
            }
            catch { /* not always available, fall back to defaults */ }

            _ = _api.SendBuildAsync(new BuildEventPayload
            {
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                Succeeded = succeeded,
                DurationMs = durationMs,
                ErrorCount = errors,
                WarningCount = warnings,
                Configuration = _buildConfiguration
            });
        }

        // Note: OnEnterRunMode delegate signature is single-parameter (dbgEventReason),
        // not (reason, ref action) — the latter belongs to OnExecutionStateChanged in
        // older interop assemblies.
        private void OnDebugStarted(dbgEventReason reason) =>
            _ = _api.SendEventAsync(new TelemetryEvent
            {
                Kind = "debug_started",
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                OccurredAt = DateTime.UtcNow
            });

        private void OnDebugStopped(dbgEventReason reason) =>
            _ = _api.SendEventAsync(new TelemetryEvent
            {
                Kind = "debug_stopped",
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                Target = reason.ToString(),
                OccurredAt = DateTime.UtcNow
            });

        private void OnDocumentSaved(Document document)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            // Only the filename — never the document contents.
            var name = SafeName(document?.Name);
            _ = _api.SendEventAsync(new TelemetryEvent
            {
                Kind = "file_edited",
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                Target = name,
                OccurredAt = DateTime.UtcNow
            });
        }

        // ---- heartbeat ----

        private void HeartbeatTick()
        {
            if (_settings.TrackingPaused) return;

            var isIdle = IdleDetector.IsIdle(5);
            if (isIdle) _idleMinutesAccumulated++;
            else        _activeMinutesAccumulated++;

            // Transition events so the dashboard timeline shows when devs went idle.
            if (isIdle && !_wasIdleLastTick)
            {
                _ = _api.SendEventAsync(new TelemetryEvent { Kind = "idle_started", OccurredAt = DateTime.UtcNow });
            }
            else if (!isIdle && _wasIdleLastTick)
            {
                _ = _api.SendEventAsync(new TelemetryEvent { Kind = "idle_ended", OccurredAt = DateTime.UtcNow });
            }
            _wasIdleLastTick = isIdle;

            _ = _api.SendHeartbeatAsync(new HeartbeatPayload
            {
                SolutionName = _currentSolution,
                ProjectName = _currentProject,
                IsIdle = isIdle,
                MachineName = Environment.MachineName,
                VsVersion = _dte?.Version ?? "unknown"
            });
        }

        // ---- helpers ----

        // Must be called on the UI thread because it touches DTE.Solution / Projects.
        private string GuessProjectName()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            try
            {
                var sol = _dte?.Solution;
                if (sol == null || sol.Projects == null || sol.Projects.Count == 0) return null;
                foreach (Project p in sol.Projects)
                {
                    if (!string.IsNullOrEmpty(p?.Name)) return p.Name;
                }
            }
            catch { /* ignore */ }
            return Path.GetFileNameWithoutExtension(_currentSolution);
        }

        private static string SafeName(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return null;
            try { return Path.GetFileName(fullPath); } catch { return null; }
        }

        public void Dispose()
        {
            _heartbeatTimer?.Dispose();
            _heartbeatTimer = null;
        }
    }
}

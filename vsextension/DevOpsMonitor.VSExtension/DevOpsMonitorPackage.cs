using System;
using System.Runtime.InteropServices;
using System.Threading;
using DevOpsMonitor.VSExtension.Services;
using DevOpsMonitor.VSExtension.ToolWindows;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace DevOpsMonitor.VSExtension
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(PackageGuidString)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideToolWindow(typeof(DashboardToolWindow))]
    [ProvideAutoLoad(Microsoft.VisualStudio.VSConstants.UICONTEXT.NoSolution_string, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideAutoLoad(Microsoft.VisualStudio.VSConstants.UICONTEXT.SolutionExists_string, PackageAutoLoadFlags.BackgroundLoad)]
    public sealed class DevOpsMonitorPackage : AsyncPackage
    {
        public const string PackageGuidString = "B7C3A1F2-9D8E-4F6A-A8B1-2C3D4E5F6789";

        public SettingsStore Settings { get; private set; }
        public ApiClient Api { get; private set; }
        public ActivityTracker Tracker { get; private set; }

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await this.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            Settings = SettingsStore.Load();
            Api = new ApiClient(Settings);
            Tracker = new ActivityTracker(Settings, Api);

            await ShowDashboardCommand.InitializeAsync(this);

            if (Settings.IsAuthenticated)
            {
                await Tracker.InitializeAsync(this);
            }
        }

        protected override int QueryClose(out bool canClose)
        {
            // Best-effort end-of-session beacon. We use JoinableTaskFactory.Run to
            // avoid the synchronous-await deadlock pattern flagged by VSTHRD002.
            try
            {
                if (Tracker != null)
                {
                    JoinableTaskFactory.Run(async () => await Tracker.ShutdownAsync());
                }
            }
            catch { /* ignore */ }
            return base.QueryClose(out canClose);
        }
    }
}

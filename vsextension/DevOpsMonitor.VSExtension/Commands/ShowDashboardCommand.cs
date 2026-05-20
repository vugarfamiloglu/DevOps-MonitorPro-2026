using System;
using System.ComponentModel.Design;
using System.Threading.Tasks;
using DevOpsMonitor.VSExtension.ToolWindows;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace DevOpsMonitor.VSExtension
{
    internal sealed class ShowDashboardCommand
    {
        public const int CommandId = 0x0100;
        public static readonly Guid CommandSet = new Guid("C8D4B2A3-AE9F-5071-B9C2-3D4E5F678901");

        private readonly AsyncPackage _package;

        private ShowDashboardCommand(AsyncPackage package, OleMenuCommandService cmd)
        {
            _package = package;
            var id = new CommandID(CommandSet, CommandId);
            var item = new MenuCommand(Execute, id);
            cmd.AddCommand(item);
        }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);
            var cmd = (OleMenuCommandService)await package.GetServiceAsync(typeof(IMenuCommandService));
            _ = new ShowDashboardCommand(package, cmd);
        }

        private void Execute(object sender, EventArgs e)
        {
            _package.JoinableTaskFactory.RunAsync(async () =>
            {
                var window = await _package.ShowToolWindowAsync(typeof(DashboardToolWindow), 0, true, _package.DisposalToken);
                if (window?.Frame == null) throw new NotSupportedException("Could not create tool window");
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                var frame = (IVsWindowFrame)window.Frame;
                ErrorHandler.ThrowOnFailure(frame.Show());
            });
        }
    }
}

using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace DevOpsMonitor.VSExtension.ToolWindows
{
    [Guid("D9E5C3B4-1F8A-4B70-9C2D-4E5F67890123")]
    public class DashboardToolWindow : ToolWindowPane
    {
        public DashboardToolWindow() : base(null)
        {
            Caption = "DevOps Monitor";
            Content = new DashboardControl();
        }
    }
}

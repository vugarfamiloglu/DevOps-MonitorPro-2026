using System;
using System.Runtime.InteropServices;

namespace DevOpsMonitor.VSExtension.Services
{
    // Idle = the user hasn't touched the mouse/keyboard for N minutes
    // (system-wide, not just Visual Studio). Uses GetLastInputInfo from user32.dll —
    // this is the same API explorer/screensavers use to determine idleness.
    public static class IdleDetector
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public static TimeSpan TimeSinceLastInput()
        {
            var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
            var idleMs = (uint)Environment.TickCount - info.dwTime;
            return TimeSpan.FromMilliseconds(idleMs);
        }

        public static bool IsIdle(int thresholdMinutes = 5) =>
            TimeSinceLastInput().TotalMinutes >= thresholdMinutes;
    }
}

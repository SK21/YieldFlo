using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace YieldFlo.Classes
{
    /// <summary>
    /// Allows one copy of the app at a time. Two copies would record the same job
    /// into the same database.
    /// </summary>
    internal static class clsSingleInstance
    {
        private const string LockName = "YieldFlo_SingleInstance";
        private const int RestartWaitMs = 10000;

        // Held until the process ends. Static so it isn't garbage collected.
        private static Mutex _lock;

        /// <summary>
        /// Returns false if another copy is running. After a restart the old copy may
        /// still be closing, so wait for it, then start whether or not it finished.
        /// </summary>
        public static bool Claim(bool isRestarted)
        {
            _lock = new Mutex(false, LockName);
            try
            {
                return _lock.WaitOne(isRestarted ? RestartWaitMs : 0) || isRestarted;
            }
            catch (AbandonedMutexException)
            {
                return true;    // the last copy crashed; the lock is now ours
            }
        }

        /// <summary>Brings the copy that is already running to the front.</summary>
        public static void ShowRunningCopy()
        {
            try
            {
                using (Process me = Process.GetCurrentProcess())
                {
                    foreach (Process p in Process.GetProcessesByName(me.ProcessName))
                    {
                        using (p)
                        {
                            if (p.Id == me.Id || p.MainWindowHandle == IntPtr.Zero) continue;
                            if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, SW_RESTORE);
                            SetForegroundWindow(p.MainWindowHandle);
                            return;
                        }
                    }
                }
            }
            catch { }
        }

        private const int SW_RESTORE = 9;
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}

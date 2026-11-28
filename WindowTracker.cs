using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace MyDock
{
    public class RunningWindowInfo
    {
        public IntPtr Hwnd { get; set; }
        public string Title { get; set; }
        public string ExecutablePath { get; set; }
        public string AppName { get; set; }
        public uint ProcessId { get; set; }
    }

    public static class WindowTracker
    {
        private static readonly HashSet<string> IgnoredClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "Windows.UI.Core.CoreWindow",
            "ApplicationFrameWindow"
        };

        public static List<RunningWindowInfo> GetOpenWindows(IntPtr ownHwnd)
        {
            List<RunningWindowInfo> results = new List<RunningWindowInfo>();
            uint ownPid = (uint)Process.GetCurrentProcess().Id;

            Win32Interop.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (hWnd == ownHwnd) return true;
                if (!Win32Interop.IsWindowVisible(hWnd)) return true;
                if (Win32Interop.IsWindowCloaked(hWnd)) return true;

                int exStyle = Win32Interop.GetWindowLong(hWnd, Win32Interop.GWL_EXSTYLE);
                if ((exStyle & Win32Interop.WS_EX_TOOLWINDOW) != 0) return true;

                // Ignore owned windows unless explicitly marked WS_EX_APPWINDOW
                IntPtr owner = Win32Interop.GetWindow(hWnd, 4 /* GW_OWNER */);
                if (owner != IntPtr.Zero && (exStyle & Win32Interop.WS_EX_APPWINDOW) == 0)
                    return true;

                int len = Win32Interop.GetWindowTextLength(hWnd);
                if (len == 0) return true;

                StringBuilder titleSb = new StringBuilder(len + 1);
                Win32Interop.GetWindowText(hWnd, titleSb, titleSb.Capacity);
                string title = titleSb.ToString().Trim();
                if (string.IsNullOrEmpty(title)) return true;

                StringBuilder classSb = new StringBuilder(256);
                Win32Interop.GetClassName(hWnd, classSb, classSb.Capacity);
                string cls = classSb.ToString();
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                    return true;

                uint pid;
                Win32Interop.GetWindowThreadProcessId(hWnd, out pid);
                if (pid == ownPid) return true;

                string exePath = Win32Interop.GetProcessPath(pid);
                if (string.IsNullOrEmpty(exePath)) return true;

                // Filter Windows internal host windows
                string fileName = Path.GetFileName(exePath);
                if (string.Equals(fileName, "TextInputHost.exe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(fileName, "SystemSettings.exe", StringComparison.OrdinalIgnoreCase) && cls == "Windows.UI.Core.CoreWindow" ||
                    string.Equals(fileName, "SearchHost.exe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(fileName, "StartMenuExperienceHost.exe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(fileName, "ShellExperienceHost.exe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(fileName, "LockApp.exe", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                string appName = Path.GetFileNameWithoutExtension(exePath);
                if (string.Equals(appName, "ApplicationFrameHost", StringComparison.OrdinalIgnoreCase))
                {
                    appName = title;
                }

                results.Add(new RunningWindowInfo
                {
                    Hwnd = hWnd,
                    Title = title,
                    ExecutablePath = exePath,
                    AppName = appName,
                    ProcessId = pid
                });

                return true;
            }, IntPtr.Zero);

            return results;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MyDock
{
    public static class Win32Interop
    {
        public const int GWL_EXSTYLE = -20;
        public const int GWL_STYLE = -16;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_APPWINDOW = 0x00040000;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int SW_HIDE = 0;
        public const int SW_SHOWNORMAL = 1;
        public const int SW_SHOWMINIMIZED = 2;
        public const int SW_SHOW = 5;
        public const int SW_MINIMIZE = 6;
        public const int SW_RESTORE = 9;
        public const uint WM_CLOSE = 0x0010;
        public const uint WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const int VK_SPACE = 0x20;
        public const uint WM_GETICON = 0x007F;
        public const int ICON_SMALL = 0;
        public const int ICON_BIG = 1;
        public const int ICON_SMALL2 = 2;
        public const int GCL_HICON = -14;
        public const int GCL_HICONSM = -34;
        public const int DWMWA_CLOAKED = 14;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")]
        private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetClassLong")]
        private static extern uint GetClassLong32(IntPtr hWnd, int nIndex);

        public static IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
                return GetClassLongPtr64(hWnd, nIndex);
            return new IntPtr(GetClassLong32(hWnd, nIndex));
        }

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string windowTitle);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [StructLayout(LayoutKind.Sequential)]
        public struct PSIZE
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DWM_THUMBNAIL_PROPERTIES
        {
            public uint dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fVisible;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fSourceClientAreaOnly;
        }

        public const uint DWM_TNP_RECTDESTINATION = 0x00000001;
        public const uint DWM_TNP_OPACITY = 0x00000004;
        public const uint DWM_TNP_VISIBLE = 0x00000008;
        public const uint DWM_TNP_SOURCECLIENTAREAONLY = 0x00000010;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        public static extern int DwmRegisterThumbnail(IntPtr hwndDestination, IntPtr hwndSource, out IntPtr phThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUnregisterThumbnail(IntPtr hThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmQueryThumbnailSourceSize(IntPtr hThumbnailId, out PSIZE pSize);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUpdateThumbnailProperties(IntPtr hThumbnailId, ref DWM_THUMBNAIL_PROPERTIES ptnProperties);

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        public static void SetAcrylicBlur(IntPtr hWnd, bool enable, uint abgrTintColor)
        {
            if (hWnd == IntPtr.Zero) return;
            try
            {
                AccentPolicy accent = new AccentPolicy();
                accent.AccentState = enable ? 4 /* ACCENT_ENABLE_ACRYLICBLURBEHIND */ : 0 /* ACCENT_DISABLED */;
                accent.AccentFlags = enable ? 2 : 0;
                accent.GradientColor = abgrTintColor;

                int size = Marshal.SizeOf(accent);
                IntPtr ptr = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(accent, ptr, false);
                    WindowCompositionAttributeData data = new WindowCompositionAttributeData
                    {
                        Attribute = 19 /* WCA_ACCENT_POLICY */,
                        Data = ptr,
                        SizeOfData = size
                    };
                    SetWindowCompositionAttribute(hWnd, ref data);
                }
                finally
                {
                    Marshal.FreeHGlobal(ptr);
                }
            }
            catch { }
        }

        public static void SetRoundedCorners(IntPtr hWnd)
        {
            try
            {
                int pref = DWMWCP_ROUND;
                DwmSetWindowAttribute(hWnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
            }
            catch { }
        }

        public static void MakeNoActivateToolWindow(IntPtr hWnd)
        {
            int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            exStyle &= ~WS_EX_APPWINDOW;
            SetWindowLong(hWnd, GWL_EXSTYLE, exStyle);
        }

        public static string GetWindowTitle(IntPtr hWnd)
        {
            int len = GetWindowTextLength(hWnd);
            if (len <= 0) return "";
            StringBuilder sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString().Trim();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const byte VK_LWIN = 0x5B;
        public const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        public const byte VK_MEDIA_PREV_TRACK = 0xB1;
        public const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        public const byte VK_VOLUME_MUTE = 0xAD;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        public static void SendMediaKey(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        // AppBar API so maximized windows start cleanly below the TopBar
        public const int ABM_NEW = 0x00000000;
        public const int ABM_REMOVE = 0x00000001;
        public const int ABM_QUERYPOS = 0x00000002;
        public const int ABM_SETPOS = 0x00000003;
        public const int ABM_GETSTATE = 0x00000004;
        public const int ABM_SETSTATE = 0x0000000A;
        public const int ABS_AUTOHIDE = 0x0000001;
        public const int ABE_TOP = 1;

        private static bool _hasSavedTaskbarState = false;
        private static int _savedTaskbarState = 0;

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public int lParam;
        }

        [DllImport("shell32.dll", CallingConvention = CallingConvention.StdCall)]
        public static extern uint SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public static void SendWinKey()
        {
            keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
            keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static void SendDummyKeyTap()
        {
            // Unassigned VK 0xE8 suppresses Windows Start Menu when intercepting solo Win tap
            const byte VK_UNASSIGNED = 0xE8;
            keybd_event(VK_UNASSIGNED, 0, 0, UIntPtr.Zero);
            keybd_event(VK_UNASSIGNED, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static void SendWinCombo(byte vk)
        {
            keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static string GetForegroundAppName(IntPtr ignoreHwnd1, IntPtr ignoreHwnd2)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == ignoreHwnd1 || fg == ignoreHwnd2)
                return null;

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            string path = GetProcessPath(pid);
            if (!string.IsNullOrEmpty(path))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (string.Equals(name, "ShellHost", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "ShellExperienceHost", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "StartMenuExperienceHost", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "SearchHost", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "MyDock", StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }
                if (!string.Equals(name, "ApplicationFrameHost", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(name, "explorer", StringComparison.OrdinalIgnoreCase))
                {
                    return char.ToUpper(name[0]) + name.Substring(1);
                }
            }

            int len = GetWindowTextLength(fg);
            if (len > 0)
            {
                StringBuilder sb = new StringBuilder(len + 1);
                GetWindowText(fg, sb, sb.Capacity);
                string title = sb.ToString().Trim();
                if (title.Length > 28) title = title.Substring(0, 28) + "...";
                return title;
            }
            return "Área de Trabalho";
        }

        public static void EnsureTaskbarHidden()
        {
            IntPtr primary = FindWindow("Shell_TrayWnd", null);
            if (primary != IntPtr.Zero)
            {
                SetTaskbarAutoHide(primary, true);
                if (IsWindowVisible(primary))
                {
                    ShowWindow(primary, SW_HIDE);
                }
            }

            IntPtr secondary = IntPtr.Zero;
            while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            {
                if (IsWindowVisible(secondary))
                {
                    ShowWindow(secondary, SW_HIDE);
                }
            }
        }

        private static void SetTaskbarAutoHide(IntPtr taskbarHwnd, bool autoHide)
        {
            if (taskbarHwnd == IntPtr.Zero) return;
            try
            {
                APPBARDATA abd = new APPBARDATA();
                abd.cbSize = Marshal.SizeOf(abd);
                abd.hWnd = taskbarHwnd;

                int currentState = (int)SHAppBarMessage(ABM_GETSTATE, ref abd);
                if (autoHide)
                {
                    if (!_hasSavedTaskbarState)
                    {
                        _savedTaskbarState = currentState;
                        _hasSavedTaskbarState = true;
                    }
                    int targetState = currentState | ABS_AUTOHIDE;
                    if (targetState != currentState)
                    {
                        abd.lParam = targetState;
                        SHAppBarMessage(ABM_SETSTATE, ref abd);
                    }
                }
                else if (_hasSavedTaskbarState)
                {
                    if (currentState != _savedTaskbarState)
                    {
                        abd.lParam = _savedTaskbarState;
                        SHAppBarMessage(ABM_SETSTATE, ref abd);
                    }
                    _hasSavedTaskbarState = false;
                }
            }
            catch { }
        }

        public static System.Windows.Forms.Screen GetTargetScreen(string deviceName)
        {
            if (!string.IsNullOrEmpty(deviceName))
            {
                foreach (System.Windows.Forms.Screen s in System.Windows.Forms.Screen.AllScreens)
                {
                    if (string.Equals(s.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                        return s;
                }
            }
            return System.Windows.Forms.Screen.PrimaryScreen;
        }

        public static bool IsForegroundFullscreen(IntPtr ignoreHwnd1, IntPtr ignoreHwnd2, System.Windows.Forms.Screen screen)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == ignoreHwnd1 || fg == ignoreHwnd2)
                return false;

            StringBuilder cls = new StringBuilder(128);
            GetClassName(fg, cls, cls.Capacity);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd")
                return false;

            RECT r;
            if (!GetWindowRect(fg, out r))
                return false;

            System.Drawing.Rectangle bounds = (screen != null ? screen : System.Windows.Forms.Screen.PrimaryScreen).Bounds;
            return r.Left <= bounds.Left + 2 &&
                   r.Top <= bounds.Top + 2 &&
                   r.Right >= bounds.Right - 2 &&
                   r.Bottom >= bounds.Bottom - 2;
        }

        public static bool IsAnyWindowOverlappingRect(IntPtr ignoreHwnd1, IntPtr ignoreHwnd2, System.Drawing.Rectangle dockRectPhys)
        {
            if (dockRectPhys.Width <= 0 || dockRectPhys.Height <= 0) return false;
            uint ownPid = (uint)Process.GetCurrentProcess().Id;
            bool overlaps = false;

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (hWnd == ignoreHwnd1 || hWnd == ignoreHwnd2) return true;
                if (!IsWindowVisible(hWnd)) return true;
                if (IsIconic(hWnd)) return true;
                if (IsWindowCloaked(hWnd)) return true;

                int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
                if ((exStyle & WS_EX_TOOLWINDOW) != 0) return true;

                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid == ownPid) return true;

                int len = GetWindowTextLength(hWnd);
                if (len == 0) return true;

                StringBuilder cls = new StringBuilder(128);
                GetClassName(hWnd, cls, cls.Capacity);
                string c = cls.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd")
                    return true;

                RECT r;
                if (!GetWindowRect(hWnd, out r)) return true;
                if (r.Right <= r.Left || r.Bottom <= r.Top) return true;

                bool intersects =
                    r.Left < dockRectPhys.Right &&
                    r.Right > dockRectPhys.Left &&
                    r.Top < dockRectPhys.Bottom &&
                    r.Bottom > dockRectPhys.Top;

                if (intersects)
                {
                    overlaps = true;
                    return false; // stop enumerating
                }
                return true;
            }, IntPtr.Zero);

            return overlaps;
        }

        public static string GetProcessPath(uint processId)
        {
            IntPtr hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
            if (hProcess == IntPtr.Zero)
                return null;

            try
            {
                StringBuilder sb = new StringBuilder(1024);
                int size = sb.Capacity;
                if (QueryFullProcessImageName(hProcess, 0, sb, ref size))
                {
                    return sb.ToString();
                }
            }
            finally
            {
                CloseHandle(hProcess);
            }
            return null;
        }

        public static bool IsWindowCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            int hr = DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int));
            return hr == 0 && cloaked != 0;
        }

        public static void HideFromAltTab(IntPtr hWnd)
        {
            int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW;
            exStyle &= ~WS_EX_APPWINDOW;
            SetWindowLong(hWnd, GWL_EXSTYLE, exStyle);
        }

        public static void SetTaskbarVisibility(bool visible)
        {
            int cmd = visible ? SW_SHOW : SW_HIDE;
            IntPtr primary = FindWindow("Shell_TrayWnd", null);
            if (primary != IntPtr.Zero)
            {
                // Release the bottom WorkArea strip when hiding the taskbar,
                // and restore the user's original state when showing it again.
                SetTaskbarAutoHide(primary, !visible);
                ShowWindow(primary, cmd);
            }

            IntPtr secondary = IntPtr.Zero;
            while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            {
                ShowWindow(secondary, cmd);
            }
        }

        public static void ForceForegroundWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;

            IntPtr fg = GetForegroundWindow();
            uint curThread = GetCurrentThreadId();
            uint fgPid;
            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out fgPid) : 0;
            uint targetPid;
            uint targetThread = GetWindowThreadProcessId(hWnd, out targetPid);

            bool attachedFg = false;
            bool attachedTarget = false;
            try
            {
                if (fgThread != 0 && fgThread != curThread)
                    attachedFg = AttachThreadInput(curThread, fgThread, true);
                if (targetThread != 0 && targetThread != curThread && targetThread != fgThread)
                    attachedTarget = AttachThreadInput(curThread, targetThread, true);

                if (!IsWindowVisible(hWnd))
                {
                    ShowWindow(hWnd, SW_SHOW);
                }
                if (IsIconic(hWnd))
                {
                    ShowWindow(hWnd, SW_RESTORE);
                }

                BringWindowToTop(hWnd);
                SetForegroundWindow(hWnd);
                SwitchToThisWindow(hWnd, true);
            }
            catch { }
            finally
            {
                if (attachedTarget) AttachThreadInput(curThread, targetThread, false);
                if (attachedFg) AttachThreadInput(curThread, fgThread, false);
            }
        }

        private const int WS_CAPTION = 0x00C00000;
        private const int WS_SYSMENU = 0x00080000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;

        public static bool IsRealAppWindow(IntPtr hWnd, bool allowHidden)
        {
            if (hWnd == IntPtr.Zero) return false;
            bool visible = IsWindowVisible(hWnd);
            if (!visible && !allowHidden) return false;
            if (visible && IsWindowCloaked(hWnd)) return false;

            int style = GetWindowLong(hWnd, GWL_STYLE);
            int ex = GetWindowLong(hWnd, GWL_EXSTYLE);

            if ((ex & WS_EX_TOOLWINDOW) != 0) return false;
            if ((ex & WS_EX_NOACTIVATE) != 0 && (ex & WS_EX_APPWINDOW) == 0) return false;
            if (GetWindow(hWnd, 4 /* GW_OWNER */) != IntPtr.Zero && (ex & WS_EX_APPWINDOW) == 0)
                return false;

            string title = GetWindowTitle(hWnd);
            if (string.IsNullOrEmpty(title) ||
                title == "Hidden Window" ||
                title == "ActiveMovie Window" ||
                title == "Default IME" ||
                title == "MSCTFIME UI" ||
                title == "UxdService" ||
                title == "NvSvc" ||
                title == "CallBackWindowThread" ||
                title.StartsWith("{"))
            {
                return false;
            }

            StringBuilder csb = new StringBuilder(256);
            GetClassName(hWnd, csb, csb.Capacity);
            string cls = csb.ToString();
            if (cls == "Winit Thread Event Target" ||
                cls == "FilterGraphWindow" ||
                cls == "Nucleus Auth Window" ||
                cls == "OperationStatusWindow" ||
                cls == "MS_WebcheckMonitor" ||
                cls == "MSCTFIME UI" ||
                cls == "IME" ||
                cls == "UxdService" ||
                cls == "NVSVC64.DLL" ||
                cls == "CallBackWindowThread" ||
                cls == "ACERHARDWARESERVICE" ||
                cls == "CrossDeviceResumeWindowClass" ||
                cls == "Windows.UI.Core.CoreWindow" ||
                cls == "ApplicationFrameWindow" ||
                cls == "Progman" ||
                cls == "WorkerW" ||
                cls == "Shell_TrayWnd" ||
                cls == "Shell_SecondaryTrayWnd" ||
                cls.StartsWith("{"))
            {
                return false;
            }

            bool hasAppEx = (ex & WS_EX_APPWINDOW) != 0;
            bool hasInteractiveFrame = (style & WS_CAPTION) == WS_CAPTION &&
                                       (style & WS_SYSMENU) != 0 &&
                                       (style & (WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_THICKFRAME)) != 0;
            bool isKnownUiFramework = cls == "Chrome_WidgetWin_1" ||
                                      cls == "SDL_app" ||
                                      cls == "Window Class" ||
                                      cls.StartsWith("Qt5QWindow") ||
                                      cls.StartsWith("Qt6QWindow");

            if (!hasAppEx && !hasInteractiveFrame && !isKnownUiFramework)
                return false;

            if (!IsIconic(hWnd))
            {
                RECT r;
                if (GetWindowRect(hWnd, out r))
                {
                    int w = r.Right - r.Left;
                    int h = r.Bottom - r.Top;
                    if (w < 160 || h < 100) return false;
                }
            }

            return true;
        }

        public static IntPtr FindBestAppWindowForPid(uint targetPid, bool includeHidden)
        {
            if (targetPid == 0) return IntPtr.Zero;
            IntPtr visibleMatch = IntPtr.Zero;
            IntPtr hiddenMatch = IntPtr.Zero;

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid != targetPid) return true;

                if (IsWindowVisible(hWnd))
                {
                    if (visibleMatch == IntPtr.Zero && IsRealAppWindow(hWnd, false))
                    {
                        visibleMatch = hWnd;
                        return false; // found best visible window
                    }
                }
                else if (includeHidden && hiddenMatch == IntPtr.Zero && IsRealAppWindow(hWnd, true))
                {
                    hiddenMatch = hWnd;
                }
                return true;
            }, IntPtr.Zero);

            return visibleMatch != IntPtr.Zero ? visibleMatch : hiddenMatch;
        }

        public static IntPtr FindHiddenTrayWindowByPath(string executablePath, string arguments)
        {
            if (string.IsNullOrEmpty(executablePath)) return IntPtr.Zero;

            string fileName = System.IO.Path.GetFileName(executablePath);
            if (string.IsNullOrEmpty(fileName)) return IntPtr.Zero;

            // Multi-window apps like Explorer or browsers should open a new window normally when none are visible
            if (string.Equals(fileName, "explorer.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "MyDock.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "chrome.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "msedge.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "brave.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "firefox.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "opera.exe", StringComparison.OrdinalIgnoreCase))
            {
                return IntPtr.Zero;
            }

            string targetExeName = fileName;
            if (!string.IsNullOrEmpty(arguments))
            {
                int idx = arguments.IndexOf("--processStart", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string rest = arguments.Substring(idx + 14).TrimStart(' ', '=', '\t', '"');
                    int end = rest.IndexOfAny(new char[] { ' ', '"' });
                    string extracted = end > 0 ? rest.Substring(0, end) : rest;
                    if (!string.IsNullOrEmpty(extracted))
                        targetExeName = System.IO.Path.GetFileName(extracted);
                }
            }

            string targetDir = "";
            try { targetDir = System.IO.Path.GetDirectoryName(executablePath) ?? ""; } catch { }
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            bool allowSameFolderHelper = !string.IsNullOrEmpty(targetDir) &&
                                         !targetDir.StartsWith(winDir, StringComparison.OrdinalIgnoreCase);

            uint ownPid = (uint)Process.GetCurrentProcess().Id;
            IntPtr exactMatch = IntPtr.Zero;
            IntPtr folderMatch = IntPtr.Zero;

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsRealAppWindow(hWnd, true)) return true;

                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid == 0 || pid == ownPid) return true;

                string procPath = GetProcessPath(pid);
                if (string.IsNullOrEmpty(procPath)) return true;

                string procFile = System.IO.Path.GetFileName(procPath);
                if (string.Equals(procPath, executablePath, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(procFile, targetExeName, StringComparison.OrdinalIgnoreCase))
                {
                    exactMatch = hWnd;
                    return false;
                }

                if (allowSameFolderHelper && folderMatch == IntPtr.Zero &&
                    procPath.StartsWith(targetDir + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    folderMatch = hWnd;
                }
                return true;
            }, IntPtr.Zero);

            return exactMatch != IntPtr.Zero ? exactMatch : folderMatch;
        }

        public static void FocusOrToggleWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;

            IntPtr fg = GetForegroundWindow();
            if (fg == hWnd && !IsIconic(hWnd))
            {
                ShowWindow(hWnd, SW_MINIMIZE);
            }
            else
            {
                ForceForegroundWindow(hWnd);
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        public static long GetRecycleBinItemCount()
        {
            try
            {
                SHQUERYRBINFO info = new SHQUERYRBINFO();
                info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
                int hr = SHQueryRecycleBin(null, ref info);
                if (hr == 0)
                {
                    return info.i64NumItems;
                }
            }
            catch { }
            return 0;
        }
    }
}

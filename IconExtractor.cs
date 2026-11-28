using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MyDock
{
    public static class IconExtractor
    {
        private static readonly Dictionary<string, ImageSource> _cache =
            new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_LARGEICON = 0x000000000;
        private const uint SHGFI_SYSICONINDEX = 0x000004000;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
        private const int SHIL_EXTRALARGE = 0x2;
        private const int SHIL_JUMBO = 0x4;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(
            string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll", EntryPoint = "#727")]
        private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [ComImport]
        [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IImageList
        {
            int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            int SetOverlayImage(int iImage, int iOverlay);
            int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
            int Draw(IntPtr pimldp);
            int Remove(int i);
            int GetIcon(int i, int flags, out IntPtr picon);
        }

        public static ImageSource GetIconForPath(string path, IntPtr fallbackHwnd)
        {
            if (string.IsNullOrEmpty(path))
            {
                return GetWindowIcon(fallbackHwnd);
            }

            ImageSource cached;
            if (_cache.TryGetValue(path, out cached))
            {
                return cached;
            }

            ImageSource result = null;

            // Try high-res Shell ExtraLarge (48x48) or Jumbo (256x256) icon first
            result = TryGetShellIcon(path, SHIL_EXTRALARGE);

            if (result == null && File.Exists(path))
            {
                try
                {
                    using (Icon ico = Icon.ExtractAssociatedIcon(path))
                    {
                        if (ico != null)
                        {
                            result = ToImageSource(ico.Handle);
                        }
                    }
                }
                catch
                {
                }
            }

            if (result == null && fallbackHwnd != IntPtr.Zero)
            {
                result = GetWindowIcon(fallbackHwnd);
            }

            if (result != null)
            {
                _cache[path] = result;
            }

            return result;
        }

        private static ImageSource TryGetShellIcon(string path, int shilSize)
        {
            try
            {
                SHFILEINFO shfi = new SHFILEINFO();
                uint flags = SHGFI_SYSICONINDEX;
                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    flags |= SHGFI_USEFILEATTRIBUTES;
                }

                IntPtr res = SHGetFileInfo(path, 0, ref shfi, (uint)Marshal.SizeOf(shfi), flags);
                if (res == IntPtr.Zero)
                    return null;

                Guid iidImageList = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
                IImageList iml;
                int hr = SHGetImageList(shilSize, ref iidImageList, out iml);
                if (hr != 0 || iml == null)
                    return null;

                IntPtr hIcon;
                hr = iml.GetIcon(shfi.iIcon, 1 /* ILD_TRANSPARENT */, out hIcon);
                if (hr == 0 && hIcon != IntPtr.Zero)
                {
                    try
                    {
                        return ToImageSource(hIcon);
                    }
                    finally
                    {
                        Win32Interop.DestroyIcon(hIcon);
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        public static ImageSource GetWindowIcon(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return null;

            try
            {
                IntPtr hIcon = IntPtr.Zero;
                Win32Interop.SendMessageTimeout(hWnd, Win32Interop.WM_GETICON, new IntPtr(Win32Interop.ICON_BIG), IntPtr.Zero, 2, 100, out hIcon);
                if (hIcon == IntPtr.Zero)
                {
                    Win32Interop.SendMessageTimeout(hWnd, Win32Interop.WM_GETICON, new IntPtr(Win32Interop.ICON_SMALL2), IntPtr.Zero, 2, 100, out hIcon);
                }
                if (hIcon == IntPtr.Zero)
                {
                    hIcon = Win32Interop.GetClassLongPtr(hWnd, Win32Interop.GCL_HICON);
                }
                if (hIcon == IntPtr.Zero)
                {
                    hIcon = Win32Interop.GetClassLongPtr(hWnd, Win32Interop.GCL_HICONSM);
                }
                if (hIcon != IntPtr.Zero)
                {
                    return ToImageSource(hIcon);
                }
            }
            catch
            {
            }
            return null;
        }

        private static ImageSource ToImageSource(IntPtr hIcon)
        {
            try
            {
                BitmapSource src = Imaging.CreateBitmapSourceFromHIcon(
                    hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                if (src != null && src.CanFreeze)
                {
                    src.Freeze();
                }
                return src;
            }
            catch
            {
                return null;
            }
        }

        public static void ResolveShortcut(string lnkPath, out string targetPath, out string arguments, out string name)
        {
            targetPath = lnkPath;
            arguments = "";
            name = Path.GetFileNameWithoutExtension(lnkPath);

            if (!lnkPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null, shell, new object[] { lnkPath });

                if (shortcut != null)
                {
                    Type scType = shortcut.GetType();
                    string t = scType.InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, shortcut, null) as string;
                    string a = scType.InvokeMember("Arguments", System.Reflection.BindingFlags.GetProperty, null, shortcut, null) as string;
                    if (!string.IsNullOrEmpty(t))
                    {
                        targetPath = t;
                        arguments = a ?? "";
                    }
                }
            }
            catch
            {
            }
        }
    }
}

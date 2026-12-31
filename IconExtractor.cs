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
        private static readonly object _cacheLock = new object();
        private static ImageSource _recycleBinEmptyIcon = null;
        private static ImageSource _recycleBinFullIcon = null;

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

        private const int SIID_RECYCLER = 31;
        private const int SIID_RECYCLERFULL = 32;
        private const uint SHGSI_ICON = 0x000000100;
        private const uint SHGSI_LARGEICON = 0x000000000;
        private const uint SHGSI_SYSICONINDEX = 0x000004000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHSTOCKICONINFO
        {
            public uint cbSize;
            public IntPtr hIcon;
            public int iSysImageIndex;
            public int iIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szPath;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHGetStockIconInfo(
            int siid, uint uFlags, ref SHSTOCKICONINFO psii);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(
            string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll", EntryPoint = "#727")]
        private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            string pszPath, IntPtr pbc, ref Guid riid, out IShellItemImageFactory ppv);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE
        {
            public int cx;
            public int cy;
            public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; }
        }

        private const int SIIGBF_RESIZETOFIT = 0x00;
        private const int SIIGBF_BIGGERSIZEOK = 0x01;
        private const int SIIGBF_ICONONLY = 0x04;

        [ComImport]
        [Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(SIZE size, int flags, out IntPtr phbm);
        }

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

        public static ImageSource GetRecycleBinIcon(bool isFull)
        {
            if (isFull && _recycleBinFullIcon != null) return _recycleBinFullIcon;
            if (!isFull && _recycleBinEmptyIcon != null) return _recycleBinEmptyIcon;

            int siid = isFull ? SIID_RECYCLERFULL : SIID_RECYCLER;
            ImageSource result = TryGetStockIconJumbo(siid, SHIL_JUMBO);
            if (result != null && IsIconSmallInJumboCanvas(result))
            {
                result = null;
            }
            if (result == null)
            {
                result = TryGetStockIconJumbo(siid, SHIL_EXTRALARGE);
            }
            if (result == null)
            {
                try
                {
                    SHSTOCKICONINFO sii = new SHSTOCKICONINFO();
                    sii.cbSize = (uint)Marshal.SizeOf(typeof(SHSTOCKICONINFO));
                    int hr = SHGetStockIconInfo(siid, SHGSI_ICON | SHGSI_LARGEICON, ref sii);
                    if (hr == 0 && sii.hIcon != IntPtr.Zero)
                    {
                        try { result = ToImageSource(sii.hIcon); }
                        finally { Win32Interop.DestroyIcon(sii.hIcon); }
                    }
                }
                catch { }
            }

            if (result != null)
            {
                if (isFull) _recycleBinFullIcon = result;
                else _recycleBinEmptyIcon = result;
            }
            return result;
        }

        private static ImageSource TryGetStockIconJumbo(int siid, int shilSize)
        {
            try
            {
                SHSTOCKICONINFO sii = new SHSTOCKICONINFO();
                sii.cbSize = (uint)Marshal.SizeOf(typeof(SHSTOCKICONINFO));
                int hr = SHGetStockIconInfo(siid, SHGSI_SYSICONINDEX, ref sii);
                if (hr != 0) return null;

                Guid iidImageList = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
                IImageList iml;
                hr = SHGetImageList(shilSize, ref iidImageList, out iml);
                if (hr != 0 || iml == null) return null;

                IntPtr hIcon;
                hr = iml.GetIcon(sii.iSysImageIndex, 1 /* ILD_TRANSPARENT */, out hIcon);
                if (hr == 0 && hIcon != IntPtr.Zero)
                {
                    try { return ToImageSource(hIcon); }
                    finally { Win32Interop.DestroyIcon(hIcon); }
                }
            }
            catch { }
            return null;
        }

        public static ImageSource TryGetCachedIcon(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            ImageSource cached;
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(path, out cached))
                    return cached;
            }
            return null;
        }

        public static ImageSource GetIconForPath(string path, IntPtr fallbackHwnd)
        {
            if (string.IsNullOrEmpty(path))
            {
                return GetWindowIcon(fallbackHwnd);
            }

            ImageSource cached;
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(path, out cached))
                {
                    return cached;
                }
            }

            ImageSource result = null;

            // For shell:AppsFolder\... (UWP / Microsoft Store apps) and virtual Shell items,
            // use IShellItemImageFactory which returns crisp native app icons directly.
            if (path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            {
                result = TryGetShellItemImage(path, 128, SIIGBF_BIGGERSIZEOK);
                if (result == null)
                {
                    result = TryGetShellItemImage(path, 64, SIIGBF_RESIZETOFIT);
                }
                if (result != null)
                {
                    lock (_cacheLock)
                    {
                        _cache[path] = result;
                    }
                }
                return result;
            }

            // Try Jumbo (256x256) first; fall back to ExtraLarge (48x48) if missing or
            // if Windows returned a small icon padded inside a 256x256 canvas.
            result = TryGetShellIcon(path, SHIL_JUMBO);
            if (result != null && IsIconSmallInJumboCanvas(result))
            {
                result = null;
            }

            if (result == null)
            {
                result = TryGetShellIcon(path, SHIL_EXTRALARGE);
            }

            // Fallback via IShellItemImageFactory for shortcuts/apps with custom or packaged icons
            if (result == null)
            {
                result = TryGetShellItemImage(path, 128, SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK);
            }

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
                lock (_cacheLock)
                {
                    _cache[path] = result;
                }
            }

            return result;
        }

        private static ImageSource TryGetShellItemImage(string parsingName, int size, int flags)
        {
            IntPtr hBitmap = IntPtr.Zero;
            try
            {
                Guid iid = new Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B");
                IShellItemImageFactory factory;
                int hr = SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out factory);
                if (hr != 0 || factory == null)
                    return null;

                hr = factory.GetImage(new SIZE(size, size), flags, out hBitmap);
                if (hr != 0 || hBitmap == IntPtr.Zero)
                    return null;

                BitmapSource src = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                if (src != null)
                {
                    if (src.CanFreeze) src.Freeze();
                    return src;
                }
            }
            catch
            {
            }
            finally
            {
                if (hBitmap != IntPtr.Zero)
                {
                    DeleteObject(hBitmap);
                }
            }
            return null;
        }

        private static bool IsIconSmallInJumboCanvas(ImageSource src)
        {
            BitmapSource bmp = src as BitmapSource;
            if (bmp == null) return false;
            if (bmp.PixelWidth < 128 || bmp.PixelHeight < 128) return false;

            try
            {
                // Convert to BGRA32 so alpha is always at byte offset +3
                BitmapSource bgra = bmp;
                if (bgra.Format != PixelFormats.Bgra32 && bgra.Format != PixelFormats.Pbgra32)
                {
                    FormatConvertedBitmap conv = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
                    bgra = conv;
                }

                int w = bgra.PixelWidth;
                int h = bgra.PixelHeight;
                int stride = w * 4;
                byte[] pixels = new byte[stride * h];
                bgra.CopyPixels(pixels, stride, 0);

                // Legacy 32x32 / 48x48 icons sit strictly inside the top-left ~64x64 corner
                // of the 256x256 Jumbo image list canvas. If nothing opaque exists past x>=72
                // or y>=72, treat it as a padded small icon and fall back to ExtraLarge.
                int scanFromX = 72;
                int scanFromY = 72;
                for (int y = 0; y < h; y += 2)
                {
                    int rowOff = y * stride;
                    int startX = y < scanFromY ? scanFromX : 0;
                    for (int x = startX; x < w; x += 2)
                    {
                        if (pixels[rowOff + (x * 4) + 3] > 20)
                        {
                            return false;
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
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

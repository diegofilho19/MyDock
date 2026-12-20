using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace MyDock
{
    public class AltTabManager : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int LLKHF_INJECTED = 0x10;
        private const int LLKHF_ALTDOWN = 0x20;

        private const int VK_TAB = 0x09;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_LEFT = 0x25;
        private const int VK_RIGHT = 0x27;
        private const int VK_DELETE = 0x2E;
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;
        private const int VK_LMENU = 0xA4;
        private const int VK_RMENU = 0xA5;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private readonly DockConfig _config;
        private readonly DockWindow _dock;
        private readonly Dispatcher _dispatcher;
        private readonly LowLevelKeyboardProc _hookProc;
        private IntPtr _hookId = IntPtr.Zero;
        private AltTabWindow _window = null;
        private volatile bool _isOpen = false;
        private bool _altTabEnabled = false;
        private bool _winKeyEnabled = false;
        private bool _winKeyDown = false;
        private bool _winComboUsed = false;

        public AltTabManager(DockConfig config, DockWindow dock)
        {
            _config = config;
            _dock = dock;
            _dispatcher = dock.Dispatcher;
            _hookProc = HookCallback;
            UpdateSettings(config.CustomAltTab, config.LauncherOnWinKey);
        }

        public void SetEnabled(bool enable)
        {
            UpdateSettings(enable, _winKeyEnabled);
        }

        public void UpdateSettings(bool altTabEnabled, bool winKeyEnabled)
        {
            _altTabEnabled = altTabEnabled;
            _winKeyEnabled = winKeyEnabled;

            if (!_altTabEnabled && _window != null)
            {
                _window.CancelAndHide();
                _isOpen = false;
            }
            if (!_winKeyEnabled)
            {
                _winKeyDown = false;
                _winComboUsed = false;
            }

            if (_altTabEnabled || _winKeyEnabled)
            {
                InstallHook();
            }
            else
            {
                UninstallHook();
            }
        }

        private void InstallHook()
        {
            if (_hookId != IntPtr.Zero) return;
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(curModule.ModuleName), 0);
                }
            }
            catch { }
        }

        private void UninstallHook()
        {
            if (_hookId != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_hookId); } catch { }
                _hookId = IntPtr.Zero;
            }
        }

        private static bool IsKeyDown(int vk)
        {
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (_altTabEnabled || _winKeyEnabled))
            {
                int msg = wParam.ToInt32();
                KBDLLHOOKSTRUCT kb = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int vk = (int)kb.vkCode;
                bool injected = (kb.flags & LLKHF_INJECTED) != 0;
                bool altDown = (kb.flags & LLKHF_ALTDOWN) != 0;

                // Solo Windows key tap -> toggle centered Launchpad (preserving all Win+* combos & injected SendWinKey)
                if (_winKeyEnabled && !injected)
                {
                    bool isWinKey = (vk == VK_LWIN || vk == VK_RWIN);
                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    {
                        if (isWinKey)
                        {
                            if (!_winKeyDown)
                            {
                                _winKeyDown = true;
                                _winComboUsed = false;
                            }
                        }
                        else if (_winKeyDown)
                        {
                            _winComboUsed = true;
                        }
                    }
                    else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                    {
                        if (isWinKey && _winKeyDown)
                        {
                            bool wasSoloTap = !_winComboUsed;
                            _winKeyDown = false;
                            _winComboUsed = false;
                            if (wasSoloTap)
                            {
                                Win32Interop.SendDummyKeyTap();
                                _dispatcher.BeginInvoke(new Action(delegate { _dock.ToggleLauncher(); }));
                            }
                        }
                    }
                }

                if (_altTabEnabled)
                {
                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    {
                        if (vk == VK_TAB && altDown && !IsKeyDown(VK_CONTROL))
                        {
                            bool shift = IsKeyDown(VK_SHIFT);
                            _dispatcher.BeginInvoke(new Action(delegate
                            {
                                HandleAltTabStep(shift ? -1 : 1);
                            }));
                            return new IntPtr(1);
                        }

                        if (_isOpen)
                        {
                            if (vk == VK_ESCAPE)
                            {
                                _dispatcher.BeginInvoke(new Action(delegate { HandleCancel(); }));
                                return new IntPtr(1);
                            }
                            if (vk == VK_LEFT)
                            {
                                _dispatcher.BeginInvoke(new Action(delegate { HandleAltTabStep(-1); }));
                                return new IntPtr(1);
                            }
                            if (vk == VK_RIGHT)
                            {
                                _dispatcher.BeginInvoke(new Action(delegate { HandleAltTabStep(1); }));
                                return new IntPtr(1);
                            }
                            if (vk == VK_DELETE)
                            {
                                _dispatcher.BeginInvoke(new Action(delegate { HandleCloseSelected(); }));
                                return new IntPtr(1);
                            }
                        }
                    }
                    else if ((msg == WM_KEYUP || msg == WM_SYSKEYUP) && _isOpen)
                    {
                        if (vk == VK_LMENU || vk == VK_RMENU || vk == VK_MENU)
                        {
                            _dispatcher.BeginInvoke(new Action(delegate { HandleCommit(); }));
                        }
                    }
                }
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private void HandleAltTabStep(int delta)
        {
            if (_window == null)
            {
                _window = new AltTabWindow(_config);
                _window.SwitcherClosed += delegate { _isOpen = false; };
            }

            if (!_isOpen)
            {
                IntPtr dockHwnd = new WindowInteropHelper(_dock).Handle;
                List<RunningWindowInfo> wins = WindowTracker.GetOpenWindows(dockHwnd);
                if (wins.Count == 0) return;

                _isOpen = true;
                int startIndex = wins.Count > 1 ? (delta > 0 ? 1 : wins.Count - 1) : 0;
                _window.ShowSwitcher(wins, startIndex);
            }
            else
            {
                _window.MoveSelection(delta);
            }
        }

        private void HandleCommit()
        {
            if (!_isOpen || _window == null) return;
            _isOpen = false;
            _window.CommitAndHide();
        }

        private void HandleCancel()
        {
            if (!_isOpen || _window == null) return;
            _isOpen = false;
            _window.CancelAndHide();
        }

        private void HandleCloseSelected()
        {
            if (!_isOpen || _window == null) return;
            _window.CloseSelectedWindow();
        }

        public void Dispose()
        {
            UninstallHook();
            if (_window != null)
            {
                try { _window.Close(); } catch { }
                _window = null;
            }
        }
    }

    public class AltTabLivePreviewWindow : Window
    {
        private readonly DockConfig _config;
        private readonly Border _shellBorder;
        private readonly Border _thumbBox;
        private IntPtr _hwnd = IntPtr.Zero;
        private IntPtr _thumbId = IntPtr.Zero;

        public AltTabLivePreviewWindow(DockConfig config)
        {
            _config = config;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = false; // Required for native DWM live thumbnail
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 344;
            Height = 208;

            _thumbBox = new Border
            {
                Width = 320,
                Height = 184,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(45, 0, 0, 0)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _shellBorder = new Border
            {
                BorderThickness = new Thickness(1),
                Padding = new Thickness(11),
                Child = _thumbBox
            };

            Content = _shellBorder;

            SourceInitialized += delegate
            {
                _hwnd = new WindowInteropHelper(this).Handle;
                Win32Interop.MakeNoActivateToolWindow(_hwnd);
                Win32Interop.SetRoundedCorners(_hwnd);
            };

            Closed += delegate { UnregisterThumb(); };
        }

        public void ShowPreviewFor(IntPtr targetHwnd, double centerX, double pillTopY, double minTopY)
        {
            if (targetHwnd == IntPtr.Zero)
            {
                HidePreview();
                return;
            }

            bool isLight = ThemePalette.IsLightTheme(_config.Theme);
            bool isMid = string.Equals(_config.Theme, "Midnight", StringComparison.OrdinalIgnoreCase);
            bool isLiquid = ThemePalette.IsLiquidTheme(_config.Theme);

            Brush bg = isLight
                ? new SolidColorBrush(Color.FromRgb(236, 242, 252))
                : (isMid || isLiquid ? new SolidColorBrush(Color.FromRgb(18, 23, 36)) : new SolidColorBrush(Color.FromRgb(24, 26, 32)));
            Brush bd = ThemePalette.Get(_config.Theme).PopupBorder;

            Background = bg;
            _shellBorder.Background = bg;
            _shellBorder.BorderBrush = bd;

            Left = centerX - (Width / 2.0);
            Top = Math.Max(minTopY, pillTopY - Height - 8.0);

            if (!IsVisible)
            {
                Show();
            }

            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
            {
                BindThumbnail(targetHwnd);
            }));
        }

        private void BindThumbnail(IntPtr targetHwnd)
        {
            if (_hwnd == IntPtr.Zero || !IsVisible) return;
            UnregisterThumb();

            try
            {
                if (Win32Interop.DwmRegisterThumbnail(_hwnd, targetHwnd, out _thumbId) != 0 || _thumbId == IntPtr.Zero)
                    return;

                double dpiX = 1.0, dpiY = 1.0;
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null)
                {
                    dpiX = src.CompositionTarget.TransformToDevice.M11;
                    dpiY = src.CompositionTarget.TransformToDevice.M22;
                }

                Point topLeft = _thumbBox.TranslatePoint(new Point(0, 0), this);
                double boxW = _thumbBox.ActualWidth * dpiX;
                double boxH = _thumbBox.ActualHeight * dpiY;
                double boxL = topLeft.X * dpiX;
                double boxT = topLeft.Y * dpiY;

                int destL = (int)Math.Round(boxL);
                int destT = (int)Math.Round(boxT);
                int destR = (int)Math.Round(boxL + boxW);
                int destB = (int)Math.Round(boxT + boxH);

                Win32Interop.PSIZE srcSize;
                if (Win32Interop.DwmQueryThumbnailSourceSize(_thumbId, out srcSize) == 0 && srcSize.x > 0 && srcSize.y > 0)
                {
                    double scale = Math.Min(boxW / srcSize.x, boxH / srcSize.y);
                    double drawW = srcSize.x * scale;
                    double drawH = srcSize.y * scale;
                    destL = (int)Math.Round(boxL + (boxW - drawW) / 2.0);
                    destT = (int)Math.Round(boxT + (boxH - drawH) / 2.0);
                    destR = (int)Math.Round(destL + drawW);
                    destB = (int)Math.Round(destT + drawH);
                }

                Win32Interop.DWM_THUMBNAIL_PROPERTIES props = new Win32Interop.DWM_THUMBNAIL_PROPERTIES
                {
                    dwFlags = Win32Interop.DWM_TNP_RECTDESTINATION | Win32Interop.DWM_TNP_VISIBLE | Win32Interop.DWM_TNP_OPACITY | Win32Interop.DWM_TNP_SOURCECLIENTAREAONLY,
                    fVisible = true,
                    opacity = 255,
                    fSourceClientAreaOnly = false,
                    rcDestination = new Win32Interop.RECT
                    {
                        Left = destL,
                        Top = destT,
                        Right = destR,
                        Bottom = destB
                    }
                };
                Win32Interop.DwmUpdateThumbnailProperties(_thumbId, ref props);
            }
            catch { }
        }

        public void HidePreview()
        {
            UnregisterThumb();
            if (IsVisible) Hide();
        }

        private void UnregisterThumb()
        {
            if (_thumbId != IntPtr.Zero)
            {
                try { Win32Interop.DwmUnregisterThumbnail(_thumbId); } catch { }
                _thumbId = IntPtr.Zero;
            }
        }
    }

    public class AltTabWindow : Window
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private readonly DockConfig _config;
        private readonly Grid _shellWrap;
        private readonly Border _shadowBg;
        private readonly Grid _liquidGlassLayer;
        private readonly Border _contentBorder;
        private readonly WrapPanel _iconsPanel;
        private readonly TextBlock _appNameText;
        private readonly DispatcherTimer _altGuardTimer;

        private List<RunningWindowInfo> _windows = new List<RunningWindowInfo>();
        private readonly List<Border> _tiles = new List<Border>();
        private int _selectedIndex = 0;
        private AltTabLivePreviewWindow _livePreview = null;
        private double _screenMinTop = 12.0;

        private Brush _tileSelectedBg;
        private Brush _tileSelectedBorder;
        private Brush _fgBrush;
        private Brush _subBrush;

        public event Action SwitcherClosed;

        public AltTabWindow(DockConfig config)
        {
            _config = config;

            Title = "MyDock AltTab";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            _iconsPanel = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            _appNameText = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 10, 0, 2)
            };

            StackPanel inner = new StackPanel();
            inner.Children.Add(_iconsPanel);
            inner.Children.Add(_appNameText);

            _shellWrap = new Grid { Margin = new Thickness(18) };
            _shadowBg = new Border
            {
                CornerRadius = new CornerRadius(22),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 30, ShadowDepth = 8, Opacity = 0.58 }
            };
            _liquidGlassLayer = new Grid { IsHitTestVisible = false };
            _contentBorder = new Border
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(22),
                Padding = new Thickness(20, 18, 20, 14),
                Child = inner
            };

            _shellWrap.Children.Add(_shadowBg);
            _shellWrap.Children.Add(_liquidGlassLayer);
            _shellWrap.Children.Add(_contentBorder);
            Content = _shellWrap;

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                Win32Interop.MakeNoActivateToolWindow(hwnd);
            };

            // Failsafe guard: if Alt is no longer held, auto-commit so switcher can never get stuck
            _altGuardTimer = new DispatcherTimer();
            _altGuardTimer.Interval = TimeSpan.FromMilliseconds(80);
            _altGuardTimer.Tick += delegate
            {
                if (!IsVisible) { _altGuardTimer.Stop(); return; }
                bool altStillDown = (GetAsyncKeyState(0x12 /* VK_MENU */) & 0x8000) != 0;
                if (!altStillDown)
                {
                    CommitAndHide();
                }
            };

            Closed += delegate
            {
                if (_livePreview != null)
                {
                    try { _livePreview.Close(); } catch { }
                    _livePreview = null;
                }
            };
        }

        private void ApplyThemeBrushes()
        {
            ThemePalette pal = ThemePalette.Get(_config.Theme);
            _shadowBg.Background = pal.PopupBg;
            _contentBorder.BorderBrush = pal.PopupBorder;
            _contentBorder.BorderThickness = pal.IsLiquid ? new Thickness(1.5) : new Thickness(1.2);

            _tileSelectedBg = pal.IsLight
                ? new SolidColorBrush(Color.FromArgb(55, 56, 130, 246))
                : new SolidColorBrush(Color.FromArgb(68, 255, 255, 255));

            _tileSelectedBorder = pal.Accent;
            _fgBrush = pal.Fg;
            _subBrush = pal.SubFg;

            _appNameText.Foreground = _fgBrush;
        }

        public void ShowSwitcher(List<RunningWindowInfo> windows, int initialIndex)
        {
            _windows = windows;
            _selectedIndex = Math.Max(0, Math.Min(windows.Count - 1, initialIndex));

            ApplyThemeBrushes();
            BuildTiles();

            System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(_config.DockMonitor);
            _iconsPanel.MaxWidth = Math.Max(320, scr.Bounds.Width * 0.78);

            // Show first so PresentationSource / DPI transform is guaranteed to exist
            if (!IsVisible)
            {
                Show();
            }

            UpdateSelectionVisual();
            CenterOnScreen(scr, true);

            // Re-center once WPF finishes final layout pass (fixes off-center when window count changes)
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
            {
                if (IsVisible)
                {
                    CenterOnScreen(scr, false);
                }
            }));

            // Smooth macOS fade-in
            _shellWrap.BeginAnimation(UIElement.OpacityProperty, null);
            _shellWrap.Opacity = 0.0;
            DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, new Duration(TimeSpan.FromMilliseconds(120)))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _shellWrap.BeginAnimation(UIElement.OpacityProperty, fade);

            _altGuardTimer.Start();
        }

        private void CenterOnScreen(System.Windows.Forms.Screen scr, bool refreshLiquidBackdrop)
        {
            double dpiX = 1.0, dpiY = 1.0;
            try
            {
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null)
                {
                    dpiX = src.CompositionTarget.TransformToDevice.M11;
                    dpiY = src.CompositionTarget.TransformToDevice.M22;
                }
            }
            catch { }

            double screenW = scr.Bounds.Width / dpiX;
            double screenH = scr.Bounds.Height / dpiY;
            double screenLeft = scr.Bounds.Left / dpiX;
            double screenTop = scr.Bounds.Top / dpiY;
            double screenBottom = scr.Bounds.Bottom / dpiY;

            _screenMinTop = screenTop + 12.0;
            _iconsPanel.MaxWidth = Math.Max(320, screenW * 0.78);

            // Force accurate measurement for the current number of tiles
            _shellWrap.Measure(new Size(screenW, screenH));
            UpdateLayout();

            double pillW = ActualWidth > 0 ? ActualWidth : _shellWrap.DesiredSize.Width;
            double pillH = ActualHeight > 0 ? ActualHeight : _shellWrap.DesiredSize.Height;

            Left = screenLeft + ((screenW - pillW) / 2.0);
            // Position pill slightly below center so the live preview fits cleanly above it
            Top = screenTop + ((screenH - pillH) / 2.0) + 95.0;
            if (Top + pillH > screenBottom - 24.0)
            {
                Top = screenBottom - pillH - 24.0;
            }

            if (refreshLiquidBackdrop)
            {
                _liquidGlassLayer.Children.Clear();
                if (ThemePalette.IsLiquidTheme(_config.Theme))
                {
                    bool isLight = ThemePalette.IsLightTheme(_config.Theme);
                    int pxL = (int)Math.Round((Left + 18) * dpiX);
                    int pxT = (int)Math.Round((Top + 18) * dpiY);
                    int pxW = Math.Max(32, (int)Math.Round((pillW - 36) * dpiX));
                    int pxH = Math.Max(32, (int)Math.Round((pillH - 36) * dpiY));
                    ImageSource refracted = LiquidGlassEngine.CaptureRefractedBackdrop(pxL, pxT, pxW, pxH, isLight);
                    _shadowBg.Background = new SolidColorBrush(Color.FromArgb(45, 0, 0, 0));
                    _liquidGlassLayer.Children.Add(LiquidGlassEngine.CreateLiquidGlassSurface(refracted, isLight, 22.0, isLight ? 0.52 : 0.58));
                }
            }

            UpdateLivePreview();
        }

        private void BuildTiles()
        {
            _iconsPanel.Children.Clear();
            _tiles.Clear();

            for (int i = 0; i < _windows.Count; i++)
            {
                int idx = i;
                RunningWindowInfo w = _windows[i];

                Border tile = new Border
                {
                    Width = 86,
                    Height = 86,
                    CornerRadius = new CornerRadius(16),
                    BorderThickness = new Thickness(1.6),
                    BorderBrush = Brushes.Transparent,
                    Background = Brushes.Transparent,
                    Margin = new Thickness(6),
                    Cursor = Cursors.Hand,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new ScaleTransform(1.0, 1.0)
                };

                Image img = new Image
                {
                    Width = 56,
                    Height = 56,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Source = IconExtractor.GetIconForPath(w.ExecutablePath, w.Hwnd)
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                tile.Child = img;

                tile.MouseEnter += delegate
                {
                    _selectedIndex = idx;
                    UpdateSelectionVisual();
                };
                tile.MouseLeftButtonUp += delegate
                {
                    _selectedIndex = idx;
                    CommitAndHide();
                };

                _tiles.Add(tile);
                _iconsPanel.Children.Add(tile);
            }
        }

        public void MoveSelection(int delta)
        {
            if (_windows.Count == 0) return;
            _selectedIndex = (_selectedIndex + delta) % _windows.Count;
            if (_selectedIndex < 0) _selectedIndex += _windows.Count;
            UpdateSelectionVisual();
        }

        private void UpdateSelectionVisual()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                bool sel = (i == _selectedIndex);
                _tiles[i].Background = sel ? _tileSelectedBg : Brushes.Transparent;
                _tiles[i].BorderBrush = sel ? _tileSelectedBorder : Brushes.Transparent;
                _tiles[i].Opacity = sel ? 1.0 : 0.42;

                ScaleTransform st = _tiles[i].RenderTransform as ScaleTransform;
                if (st != null)
                {
                    st.ScaleX = sel ? 1.10 : 0.94;
                    st.ScaleY = sel ? 1.10 : 0.94;
                }
            }

            if (_selectedIndex >= 0 && _selectedIndex < _windows.Count)
            {
                RunningWindowInfo cur = _windows[_selectedIndex];
                string appName = !string.IsNullOrEmpty(cur.AppName) ? cur.AppName : "Aplicativo";
                _appNameText.Text = char.ToUpper(appName[0]) + appName.Substring(1);

                if (IsVisible)
                {
                    UpdateLivePreview();
                }
            }
        }

        private void UpdateLivePreview()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _windows.Count) return;
            RunningWindowInfo cur = _windows[_selectedIndex];
            if (_livePreview == null)
            {
                _livePreview = new AltTabLivePreviewWindow(_config);
            }
            double centerX = Left + (ActualWidth / 2.0);
            double pillTopY = Top + 14.0; // account for outer shadow margin
            _livePreview.ShowPreviewFor(cur.Hwnd, centerX, pillTopY, _screenMinTop);
        }

        public void CloseSelectedWindow()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _windows.Count) return;
            RunningWindowInfo target = _windows[_selectedIndex];
            Win32Interop.PostMessage(target.Hwnd, Win32Interop.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            _windows.RemoveAt(_selectedIndex);
            if (_windows.Count == 0)
            {
                CancelAndHide();
                return;
            }
            if (_selectedIndex >= _windows.Count) _selectedIndex = _windows.Count - 1;
            BuildTiles();
            UpdateSelectionVisual();
        }

        public void CommitAndHide()
        {
            _altGuardTimer.Stop();
            RunningWindowInfo target = (_selectedIndex >= 0 && _selectedIndex < _windows.Count)
                ? _windows[_selectedIndex]
                : null;

            if (_livePreview != null) _livePreview.HidePreview();
            if (IsVisible) Hide();
            if (SwitcherClosed != null) SwitcherClosed();

            if (target != null && target.Hwnd != IntPtr.Zero)
            {
                Win32Interop.ForceForegroundWindow(target.Hwnd);
            }
        }

        public void CancelAndHide()
        {
            _altGuardTimer.Stop();
            if (_livePreview != null) _livePreview.HidePreview();
            if (IsVisible) Hide();
            if (SwitcherClosed != null) SwitcherClosed();
        }
    }
}

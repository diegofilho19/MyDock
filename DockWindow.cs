using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MyDock
{
    public class DockEntry
    {
        public string Name { get; set; }
        public string ExecutablePath { get; set; }
        public string Arguments { get; set; }
        public bool IsPinned { get; set; }
        public bool IsRecycleBin { get; set; }
        public long RecycleBinItemCount { get; set; }
        public int PinnedIndex { get; set; }
        public List<IntPtr> Windows { get; set; }
        public ImageSource Icon { get; set; }

        // UI & animation state
        public Grid Container { get; set; }
        public Image IconImage { get; set; }
        public Ellipse RunningDot { get; set; }
        public double CurrentScale { get; set; }
        public double TargetScale { get; set; }
        public double BounceOffset { get; set; }

        public DockEntry()
        {
            Windows = new List<IntPtr>();
            CurrentScale = 1.0;
            TargetScale = 1.0;
            PinnedIndex = -1;
        }
    }

    public class DockWindow : Window
    {
        private const int LauncherHotkeyId = 0x4D31;
        private bool _launcherHotkeyRegistered = false;
        private HwndSource _messageSource = null;

        private readonly DockConfig _config;
        private readonly List<DockEntry> _entries = new List<DockEntry>();
        private readonly DispatcherTimer _refreshTimer;
        private readonly StackPanel _itemsPanel;
        private readonly Border _dockBorder;
        private readonly Grid _dockGlassHost;
        private readonly Border _dockSpecularOverlay;
        private readonly RadialGradientBrush _specularBrush;
        private readonly Border _tooltipBorder;
        private readonly TextBlock _tooltipText;
        private readonly Canvas _overlayCanvas;
        private readonly Grid _rootGrid;
        private readonly TranslateTransform _hideTransform;

        private IntPtr _hwnd = IntPtr.Zero;
        private string _lastSignature = "";
        private bool _isMouseOverDock = false;
        private double _hideProgress = 0.0; // 0 = visible, 1 = hidden
        private double _targetHideProgress = 0.0;
        private bool _hiddenForFullscreen = false;
        private bool _windowOverlapsDock = false;
        private DateTime _dockUnhoverAt = DateTime.MinValue;
        private double _lastScreenLeft = 0;
        private double _lastScreenW = 0;
        private double _lastScreenBottom = 0;
        private double _effectiveIconSize = 48.0;
        private SettingsWindow _settingsWindow = null;
        private TopBarWindow _topBar = null;
        private AltTabManager _altTab = null;
        private WindowPreviewPopup _previewPopup = null;
        private AppLauncherPopupWindow _launcherPopup = null;
        private DockEntry _pendingPreviewEntry = null;
        private DockEntry _activePreviewEntry = null;
        private DateTime _hoverChangedAt = DateTime.MinValue;
        private DateTime _leftDockAt = DateTime.MinValue;
        private int _recycleCheckTick = 0;
        private long _lastRecycleBinCount = 0;

        public DockConfig Config { get { return _config; } }

        public void AttachTopBar(TopBarWindow topBar)
        {
            _topBar = topBar;
            if (_topBar != null)
            {
                _topBar.ApplyTheme();
                _topBar.SetEnabled(_config.ShowTopBar);
            }
        }

        public void AttachAltTab(AltTabManager altTab)
        {
            _altTab = altTab;
            if (_altTab != null)
            {
                _altTab.UpdateSettings(_config.CustomAltTab, _config.LauncherOnWinKey);
            }
        }

        public DockWindow(DockConfig config)
        {
            _config = config;

            Title = "MyDock";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            AllowDrop = true;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            // Generous transparent canvas above the dock so magnified icons & tooltips never clip
            Width = SystemParameters.PrimaryScreenWidth;
            Height = 200;
            Left = 0;

            _hideTransform = new TranslateTransform(0, 0);

            _rootGrid = new Grid();
            _rootGrid.Background = Brushes.Transparent;
            _rootGrid.RenderTransform = _hideTransform;

            // Floating tooltip above hovered icon
            _overlayCanvas = new Canvas();
            _overlayCanvas.IsHitTestVisible = false;

            _tooltipText = new TextBlock();
            _tooltipText.Foreground = Brushes.White;
            _tooltipText.FontFamily = new FontFamily("Segoe UI Semibold");
            _tooltipText.FontSize = 12;

            _tooltipBorder = new Border();
            _tooltipBorder.Background = new SolidColorBrush(Color.FromArgb(225, 28, 28, 32));
            _tooltipBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(75, 255, 255, 255));
            _tooltipBorder.BorderThickness = new Thickness(1);
            _tooltipBorder.CornerRadius = new CornerRadius(7);
            _tooltipBorder.Padding = new Thickness(10, 4, 10, 4);
            _tooltipBorder.Child = _tooltipText;
            _tooltipBorder.Visibility = Visibility.Collapsed;
            _tooltipBorder.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 10,
                ShadowDepth = 2,
                Opacity = 0.45
            };
            _overlayCanvas.Children.Add(_tooltipBorder);

            // Main frosted-glass / Liquid Glass dock pill
            _itemsPanel = new StackPanel();
            _itemsPanel.Orientation = Orientation.Horizontal;
            _itemsPanel.VerticalAlignment = VerticalAlignment.Bottom;
            _itemsPanel.HorizontalAlignment = HorizontalAlignment.Center;
            _itemsPanel.Margin = new Thickness(12, 8, 12, 6);

            _dockGlassHost = new Grid { IsHitTestVisible = false };

            // Dynamic macOS Tahoe specular light that follows the mouse cursor across the glass pill
            _specularBrush = new RadialGradientBrush
            {
                RadiusX = 0.28,
                RadiusY = 0.95,
                GradientOrigin = new Point(0.5, 0.0),
                Center = new Point(0.5, 0.0)
            };
            _specularBrush.GradientStops.Add(new GradientStop(Color.FromArgb(85, 255, 255, 255), 0.0));
            _specularBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0));

            _dockSpecularOverlay = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = _specularBrush,
                IsHitTestVisible = false,
                Opacity = 0.0
            };

            Grid dockInnerGrid = new Grid();
            dockInnerGrid.Children.Add(_dockGlassHost);
            dockInnerGrid.Children.Add(_dockSpecularOverlay);
            dockInnerGrid.Children.Add(_itemsPanel);

            _dockBorder = new Border();
            _dockBorder.HorizontalAlignment = HorizontalAlignment.Center;
            _dockBorder.VerticalAlignment = VerticalAlignment.Bottom;
            _dockBorder.CornerRadius = new CornerRadius(20);
            _dockBorder.BorderThickness = new Thickness(1.2);
            _dockBorder.Padding = new Thickness(0);
            _dockBorder.Child = dockInnerGrid;
            _dockBorder.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 24,
                ShadowDepth = 6,
                Opacity = 0.55
            };

            _dockBorder.MouseEnter += delegate { _isMouseOverDock = true; };
            _dockBorder.MouseLeave += delegate
            {
                _isMouseOverDock = false;
                _tooltipBorder.Visibility = Visibility.Collapsed;
            };

            // Right-click on empty dock area
            _dockBorder.ContextMenu = BuildDockContextMenu();

            _rootGrid.Children.Add(_dockBorder);
            _rootGrid.Children.Add(_overlayCanvas);
            Content = _rootGrid;

            // Drag & drop support to pin apps
            DragOver += OnDockDragOver;
            Drop += OnDockDrop;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnWindowClosed;

            // Refresh open windows every 500ms, enforce taskbar hiding, and auto-hide on fullscreen
            _refreshTimer = new DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromMilliseconds(500);
            _refreshTimer.Tick += delegate
            {
                if (_config.ShowRecycleBin)
                {
                    _recycleCheckTick++;
                    if (_recycleCheckTick >= 2)
                    {
                        _recycleCheckTick = 0;
                        long rbCount = Win32Interop.GetRecycleBinItemCount();
                        if (rbCount != _lastRecycleBinCount)
                        {
                            _lastRecycleBinCount = rbCount;
                            RefreshDockItems(true);
                        }
                    }
                }

                if (_config.HideWindowsTaskbar)
                {
                    Win32Interop.EnsureTaskbarHidden();
                }

                IntPtr topHwnd = _topBar != null ? _topBar.Hwnd : IntPtr.Zero;
                System.Windows.Forms.Screen dockScreen = Win32Interop.GetTargetScreen(_config.DockMonitor);
                System.Windows.Forms.Screen topScreen = Win32Interop.GetTargetScreen(_config.TopBarMonitor);

                bool isDockFs = _config.AutoHideOnFullscreen && Win32Interop.IsForegroundFullscreen(_hwnd, topHwnd, dockScreen);
                bool isTopFs = _config.AutoHideOnFullscreen && Win32Interop.IsForegroundFullscreen(_hwnd, topHwnd, topScreen);

                if (_topBar != null) _topBar.SetFullscreenHidden(isTopFs);

                if (isDockFs != _hiddenForFullscreen)
                {
                    _hiddenForFullscreen = isDockFs;
                    if (isDockFs)
                    {
                        if (IsVisible) Hide();
                    }
                    else if (_config.ShowDock)
                    {
                        if (!IsVisible) Show();
                    }
                }

                if (!isDockFs && _config.ShowDock)
                {
                    double dpiX, dpiY;
                    GetDpiScale(out dpiX, out dpiY);
                    double curLeft = dockScreen.Bounds.Left / dpiX;
                    double curW = dockScreen.Bounds.Width / dpiX;
                    double curBottom = (_config.HideWindowsTaskbar ? dockScreen.Bounds.Bottom : dockScreen.WorkingArea.Bottom) / dpiY;

                    if (Math.Abs(curLeft - _lastScreenLeft) > 1.0 || Math.Abs(curW - _lastScreenW) > 1.0 || Math.Abs(curBottom - _lastScreenBottom) > 1.0)
                    {
                        PositionWindow();
                        RefreshDockItems(true);
                    }
                    else
                    {
                        RefreshDockItems(false);
                    }

                    if (_config.IntelliHide && !_config.AutoHide)
                    {
                        System.Drawing.Rectangle dockZone = GetDockRestingBoundsPhys(dockScreen, dpiX, dpiY);
                        _windowOverlapsDock = Win32Interop.IsAnyWindowOverlappingRect(_hwnd, topHwnd, dockZone);
                    }
                    else
                    {
                        _windowOverlapsDock = false;
                    }
                }
            };

            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            ApplyConfig();
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (!IsLoaded) return;
                PositionWindow();
                RefreshDockItems(true);
            }));
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.HideFromAltTab(_hwnd);

            _messageSource = HwndSource.FromHwnd(_hwnd);
            if (_messageSource != null)
                _messageSource.AddHook(LauncherHotkeyHook);

            UpdateLauncherHotkey();
        }

        private IntPtr LauncherHotkeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32Interop.WM_HOTKEY && wParam.ToInt32() == LauncherHotkeyId)
            {
                handled = true;
                Dispatcher.BeginInvoke(new Action(OpenLauncher));
            }
            return IntPtr.Zero;
        }

        private void UpdateLauncherHotkey()
        {
            if (_hwnd == IntPtr.Zero) return;

            if (_config.LauncherHotkeyEnabled && !_launcherHotkeyRegistered)
            {
                _launcherHotkeyRegistered = Win32Interop.RegisterHotKey(
                    _hwnd, LauncherHotkeyId,
                    Win32Interop.MOD_CONTROL | Win32Interop.MOD_ALT,
                    Win32Interop.VK_SPACE);
                if (!_launcherHotkeyRegistered)
                {
                    // Ctrl+Alt+Espaço pode estar ocupado; tenta Ctrl+Shift+Espaço.
                    _launcherHotkeyRegistered = Win32Interop.RegisterHotKey(
                        _hwnd, LauncherHotkeyId,
                        Win32Interop.MOD_CONTROL | Win32Interop.MOD_SHIFT,
                        Win32Interop.VK_SPACE);
                }
            }
            else if (!_config.LauncherHotkeyEnabled && _launcherHotkeyRegistered)
            {
                Win32Interop.UnregisterHotKey(_hwnd, LauncherHotkeyId);
                _launcherHotkeyRegistered = false;
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            PositionWindow();
            RefreshDockItems(true);
            _refreshTimer.Start();
            CompositionTarget.Rendering += OnRenderFrame;
            InstalledAppsService.WarmUpAsync();
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            CompositionTarget.Rendering -= OnRenderFrame;
            _refreshTimer.Stop();
            if (_launcherHotkeyRegistered && _hwnd != IntPtr.Zero)
            {
                Win32Interop.UnregisterHotKey(_hwnd, LauncherHotkeyId);
                _launcherHotkeyRegistered = false;
            }
            if (_messageSource != null)
            {
                _messageSource.RemoveHook(LauncherHotkeyHook);
                _messageSource = null;
            }
            if (_launcherPopup != null)
            {
                try { _launcherPopup.ForceClose(); } catch { }
                _launcherPopup = null;
            }
            if (_previewPopup != null)
            {
                try { _previewPopup.Close(); } catch { }
                _previewPopup = null;
            }
            if (_config.HideWindowsTaskbar)
            {
                Win32Interop.SetTaskbarVisibility(true);
            }
        }

        private void GetDpiScale(out double dpiX, out double dpiY)
        {
            dpiX = 1.0;
            dpiY = 1.0;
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
        }

        public void PositionWindow()
        {
            System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(_config.DockMonitor);
            double dpiX, dpiY;
            GetDpiScale(out dpiX, out dpiY);

            double curLeft = scr.Bounds.Left / dpiX;
            double curW = scr.Bounds.Width / dpiX;
            double curH = scr.Bounds.Height / dpiY;
            double screenBottom = (_config.HideWindowsTaskbar ? scr.Bounds.Bottom : scr.WorkingArea.Bottom) / dpiY;

            _lastScreenLeft = curLeft;
            _lastScreenW = curW;
            _lastScreenBottom = screenBottom;

            Width = curW;
            Height = Math.Min(200, Math.Max(130, curH * 0.28));
            Top = screenBottom - Height;
            Left = curLeft;
            _dockBorder.Margin = new Thickness(0, 0, 0, _config.BottomMargin);
            _dockBorder.MaxWidth = Math.Max(200, curW - 24);
            if (ThemePalette.IsLiquidTheme(_config.Theme) && _config.BackgroundOpacity > 0.01)
            {
                RefreshDockLiquidBackdrop(ThemePalette.IsLightTheme(_config.Theme));
            }
        }

        private void RefreshDockLiquidBackdrop(bool isLight)
        {
            try
            {
                // Use pure translucent Liquid Glass layers on the Dock so live Wallpaper Engine
                // and windows underneath show through cleanly without stale static wallpaper or stretching.
                _dockGlassHost.Children.Clear();
                _dockGlassHost.Children.Add(LiquidGlassEngine.CreateLiquidGlassSurface(null, isLight, 20.0, _config.BackgroundOpacity));
            }
            catch { }
        }

        private double ComputeEffectiveIconSize(int itemCount)
        {
            double baseSize = _config.IconSize;
            if (itemCount <= 0) return baseSize;

            double screenW = _lastScreenW > 100 ? _lastScreenW : SystemParameters.PrimaryScreenWidth;
            double maxDockWidth = Math.Max(240, screenW * 0.90);
            double paddingAndMargins = 44.0 + (itemCount * 10.0);
            double availableForIcons = maxDockWidth - paddingAndMargins;
            if (availableForIcons <= 0) return 24.0;

            double maxPerIcon = availableForIcons / itemCount;
            return Math.Max(24.0, Math.Min(baseSize, Math.Floor(maxPerIcon)));
        }

        public void ApplyConfig()
        {
            byte alpha = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(_config.BackgroundOpacity * 255.0)));
            ThemePalette pal = ThemePalette.Get(_config.Theme);

            _dockGlassHost.Children.Clear();
            if (pal.IsLiquid && alpha > 0)
            {
                _dockBorder.Background = Brushes.Transparent;
                _dockBorder.BorderBrush = ThemePalette.CreateDockBorder(_config.Theme, alpha);
                _dockBorder.BorderThickness = new Thickness(1.5);
                RefreshDockLiquidBackdrop(pal.IsLight);
            }
            else
            {
                _dockBorder.Background = ThemePalette.CreateDockBackground(_config.Theme, alpha);
                _dockBorder.BorderBrush = ThemePalette.CreateDockBorder(_config.Theme, alpha);
                _dockBorder.BorderThickness = new Thickness(1.2);
                _dockSpecularOverlay.Opacity = 0.0;
            }
            _tooltipBorder.Background = pal.PopupBg;
            _tooltipBorder.BorderBrush = pal.PopupBorder;
            _tooltipText.Foreground = pal.Fg;

            Win32Interop.SetTaskbarVisibility(!_config.HideWindowsTaskbar);
            if (_topBar != null)
            {
                _topBar.ApplyTheme();
                _topBar.SetEnabled(_config.ShowTopBar);
                _topBar.RepositionForCurrentScreen();
            }
            if (_altTab != null)
            {
                _altTab.UpdateSettings(_config.CustomAltTab, _config.LauncherOnWinKey);
            }
            if (_config.ShowDock)
            {
                if (!IsVisible && !_hiddenForFullscreen) Show();
            }
            else
            {
                if (IsVisible) Hide();
            }
            DockConfig.ApplyStartupSetting(_config.StartWithWindows);
            UpdateLauncherHotkey();
            PositionWindow();
            RefreshDockItems(true);
        }

        public void OpenSettings()
        {
            if (_settingsWindow != null && _settingsWindow.IsLoaded)
            {
                _settingsWindow.Activate();
                return;
            }
            _settingsWindow = new SettingsWindow(_config, this);
            _settingsWindow.Show();
            _settingsWindow.Activate();
        }

        public void ToggleLauncher()
        {
            if (_launcherPopup != null && _launcherPopup.IsVisible)
            {
                _launcherPopup.SafeClose();
                return;
            }
            OpenLauncher();
        }

        public void OpenLauncher()
        {
            string targetMonitor = _config.ShowTopBar ? _config.TopBarMonitor : _config.DockMonitor;
            System.Windows.Forms.Screen screen = Win32Interop.GetTargetScreen(targetMonitor);
            double dpiX, dpiY;
            GetDpiScale(out dpiX, out dpiY);

            double areaLeft = screen.WorkingArea.Left / dpiX;
            double areaTop = screen.WorkingArea.Top / dpiY;

            double left = areaLeft;
            double top = areaTop;
            if (_config.ShowTopBar && _topBar != null && _topBar.IsVisible)
            {
                double topBarBottom = _topBar.Top + _topBar.Height;
                if (topBarBottom >= 0 && topBarBottom < areaTop + 80.0)
                    top = topBarBottom;
            }

            if (_launcherPopup != null && !string.Equals(_launcherPopup.ThemeKey, _config.Theme, StringComparison.OrdinalIgnoreCase))
            {
                _launcherPopup.ForceClose();
                _launcherPopup = null;
            }

            if (_launcherPopup != null)
            {
                _launcherPopup.ShowAt(left, top);
                return;
            }

            _launcherPopup = new AppLauncherPopupWindow(_config, this, left, top);
            _launcherPopup.Closed += delegate { _launcherPopup = null; };
            _launcherPopup.Show();
        }

        private static List<string> FindMatchingRunningKeys(
            PinnedApp pin,
            Dictionary<string, List<RunningWindowInfo>> runningByPath,
            HashSet<string> alreadyMatched)
        {
            List<string> matches = new List<string>();
            if (pin == null) return matches;

            // 1. Exact executable path match
            if (!string.IsNullOrEmpty(pin.ExecutablePath) && runningByPath.ContainsKey(pin.ExecutablePath))
            {
                if (!alreadyMatched.Contains(pin.ExecutablePath))
                {
                    matches.Add(pin.ExecutablePath);
                    return matches;
                }
            }

            // 2. Squirrel/Electron launcher match (e.g., Discord/Slack/Notion Update.exe --processStart Discord.exe)
            string processStartExe = ExtractProcessStartExe(pin.Arguments);
            string pinDir = !string.IsNullOrEmpty(pin.ExecutablePath)
                ? System.IO.Path.GetDirectoryName(pin.ExecutablePath)
                : null;
            string pinExeName = !string.IsNullOrEmpty(pin.ExecutablePath)
                ? System.IO.Path.GetFileName(pin.ExecutablePath)
                : "";
            bool isUpdater = string.Equals(pinExeName, "Update.exe", StringComparison.OrdinalIgnoreCase);

            foreach (KeyValuePair<string, List<RunningWindowInfo>> kvp in runningByPath)
            {
                if (alreadyMatched.Contains(kvp.Key)) continue;

                string runPath = kvp.Key;
                string runFileName = System.IO.Path.GetFileName(runPath);
                string runBaseName = System.IO.Path.GetFileNameWithoutExtension(runPath);

                // Match --processStart <ExeName>
                if (!string.IsNullOrEmpty(processStartExe) &&
                    string.Equals(runFileName, processStartExe, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(kvp.Key);
                    continue;
                }

                // Match versioned subfolder under Update.exe directory (e.g. %LocalAppData%\Discord\app-1.0.x\Discord.exe)
                if (isUpdater && !string.IsNullOrEmpty(pinDir) &&
                    runPath.StartsWith(pinDir, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(kvp.Key);
                    continue;
                }

                // Match by pinned name == running exe name (e.g. pinned "Discord" vs Discord.exe)
                if (!string.IsNullOrEmpty(pin.Name) &&
                    string.Equals(runBaseName, pin.Name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(kvp.Key);
                    continue;
                }
            }

            return matches;
        }

        private static string ExtractProcessStartExe(string args)
        {
            if (string.IsNullOrEmpty(args)) return null;
            const string token = "--processStart";
            int idx = args.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return null;

            string rest = args.Substring(idx + token.Length).TrimStart(' ', '=', '\t');
            if (string.IsNullOrEmpty(rest)) return null;

            string value;
            if (rest.StartsWith("\""))
            {
                int end = rest.IndexOf('"', 1);
                value = end > 1 ? rest.Substring(1, end - 1) : rest.Substring(1);
            }
            else
            {
                int end = rest.IndexOf(' ');
                value = end > 0 ? rest.Substring(0, end) : rest;
            }
            return System.IO.Path.GetFileName(value.Trim());
        }

        public void RefreshDockItems(bool forceRebuild)
        {
            List<RunningWindowInfo> openWindows = _config.ShowRunningApps
                ? WindowTracker.GetOpenWindows(_hwnd)
                : new List<RunningWindowInfo>();

            // Map running windows by executable path
            Dictionary<string, List<RunningWindowInfo>> runningByPath =
                new Dictionary<string, List<RunningWindowInfo>>(StringComparer.OrdinalIgnoreCase);

            foreach (RunningWindowInfo w in openWindows)
            {
                string key = w.ExecutablePath ?? w.Title;
                List<RunningWindowInfo> list;
                if (!runningByPath.TryGetValue(key, out list))
                {
                    list = new List<RunningWindowInfo>();
                    runningByPath[key] = list;
                }
                list.Add(w);
            }

            // Build merged list: pinned first, then unpinned running apps
            List<DockEntry> nextEntries = new List<DockEntry>();
            HashSet<string> matchedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < _config.PinnedApps.Count; i++)
            {
                PinnedApp pin = _config.PinnedApps[i];
                DockEntry entry = new DockEntry
                {
                    Name = pin.Name,
                    ExecutablePath = pin.ExecutablePath,
                    Arguments = pin.Arguments,
                    IsPinned = true,
                    PinnedIndex = i
                };

                List<string> matchedKeys = FindMatchingRunningKeys(pin, runningByPath, matchedPaths);
                foreach (string mk in matchedKeys)
                {
                    foreach (RunningWindowInfo rw in runningByPath[mk])
                    {
                        entry.Windows.Add(rw.Hwnd);
                    }
                    matchedPaths.Add(mk);
                }

                nextEntries.Add(entry);
            }

            bool hasUnpinnedRunning = false;
            if (_config.ShowRunningApps)
            {
                foreach (KeyValuePair<string, List<RunningWindowInfo>> kvp in runningByPath)
                {
                    if (matchedPaths.Contains(kvp.Key))
                        continue;

                    RunningWindowInfo first = kvp.Value[0];
                    DockEntry entry = new DockEntry
                    {
                        Name = first.AppName,
                        ExecutablePath = first.ExecutablePath,
                        Arguments = "",
                        IsPinned = false,
                        PinnedIndex = -1
                    };
                    foreach (RunningWindowInfo rw in kvp.Value)
                    {
                        entry.Windows.Add(rw.Hwnd);
                    }
                    nextEntries.Add(entry);
                    hasUnpinnedRunning = true;
                }
            }

            if (_config.ShowRecycleBin)
            {
                long rbCount = Win32Interop.GetRecycleBinItemCount();
                _lastRecycleBinCount = rbCount;
                string rbLabel = rbCount == 0
                    ? "Lixeira (vazia)"
                    : (rbCount == 1 ? "Lixeira (1 item)" : "Lixeira (" + rbCount + " itens)");
                nextEntries.Add(new DockEntry
                {
                    Name = rbLabel,
                    ExecutablePath = "shell:RecycleBinFolder",
                    Arguments = "",
                    IsPinned = false,
                    IsRecycleBin = true,
                    RecycleBinItemCount = rbCount,
                    PinnedIndex = -1
                });
            }

            // Build quick signature to avoid unnecessary UI rebuilds
            System.Text.StringBuilder sig = new System.Text.StringBuilder();
            foreach (DockEntry e in nextEntries)
            {
                if (e.IsRecycleBin)
                {
                    sig.Append("RB|").Append(e.RecycleBinItemCount > 0 ? 'F' : 'E').Append('|').Append(e.RecycleBinItemCount).Append(';');
                }
                else
                {
                    sig.Append(e.ExecutablePath).Append('|')
                       .Append(e.IsPinned ? 'P' : 'R').Append('|')
                       .Append(e.Windows.Count > 0 ? '1' : '0').Append(';');
                }
            }
            string newSig = sig.ToString();

            if (!forceRebuild && newSig == _lastSignature)
            {
                // Still update window handles in place so clicking focuses latest window
                for (int i = 0; i < _entries.Count && i < nextEntries.Count; i++)
                {
                    _entries[i].Windows = nextEntries[i].Windows;
                }
                return;
            }

            _lastSignature = newSig;
            _entries.Clear();
            _itemsPanel.Children.Clear();
            _effectiveIconSize = ComputeEffectiveIconSize(nextEntries.Count);

            bool separatorAdded = false;
            bool recycleSeparatorAdded = false;
            bool isLight = ThemePalette.IsLightTheme(_config.Theme);

            foreach (DockEntry entry in nextEntries)
            {
                if (entry.IsRecycleBin && !recycleSeparatorAdded && _itemsPanel.Children.Count > 0)
                {
                    Border sepRb = new Border();
                    sepRb.Width = 1.5;
                    sepRb.Height = _effectiveIconSize * 0.72;
                    sepRb.Margin = new Thickness(8, 0, 8, 8);
                    sepRb.CornerRadius = new CornerRadius(1);
                    sepRb.VerticalAlignment = VerticalAlignment.Bottom;
                    sepRb.Background = new SolidColorBrush(isLight
                        ? Color.FromArgb(65, 0, 0, 0)
                        : Color.FromArgb(75, 255, 255, 255));
                    _itemsPanel.Children.Add(sepRb);
                    recycleSeparatorAdded = true;
                }
                else if (!entry.IsPinned && !entry.IsRecycleBin && !separatorAdded && _config.PinnedApps.Count > 0 && hasUnpinnedRunning)
                {
                    Border sep = new Border();
                    sep.Width = 1.5;
                    sep.Height = _effectiveIconSize * 0.72;
                    sep.Margin = new Thickness(8, 0, 8, 8);
                    sep.CornerRadius = new CornerRadius(1);
                    sep.VerticalAlignment = VerticalAlignment.Bottom;
                    sep.Background = new SolidColorBrush(isLight
                        ? Color.FromArgb(65, 0, 0, 0)
                        : Color.FromArgb(75, 255, 255, 255));
                    _itemsPanel.Children.Add(sep);
                    separatorAdded = true;
                }

                if (entry.IsRecycleBin)
                {
                    entry.Icon = IconExtractor.GetRecycleBinIcon(entry.RecycleBinItemCount > 0);
                }
                else
                {
                    IntPtr fallbackHwnd = entry.Windows.Count > 0 ? entry.Windows[0] : IntPtr.Zero;
                    entry.Icon = IconExtractor.GetIconForPath(entry.ExecutablePath, fallbackHwnd);
                }

                BuildEntryVisual(entry, isLight);
                _entries.Add(entry);
                _itemsPanel.Children.Add(entry.Container);
            }
        }

        private void BuildEntryVisual(DockEntry entry, bool isLight)
        {
            Grid container = new Grid();
            container.Margin = new Thickness(5, 0, 5, 0);
            container.VerticalAlignment = VerticalAlignment.Bottom;
            container.Cursor = Cursors.Hand;
            container.Background = Brushes.Transparent;

            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Vertical;
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Bottom;

            Image img = new Image();
            img.Source = entry.Icon;
            img.Width = _effectiveIconSize;
            img.Height = _effectiveIconSize;
            img.Stretch = Stretch.Uniform;
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

            Ellipse dot = new Ellipse();
            dot.Width = 5;
            dot.Height = 5;
            dot.Margin = new Thickness(0, 4, 0, 0);
            dot.HorizontalAlignment = HorizontalAlignment.Center;
            dot.Fill = new SolidColorBrush(isLight
                ? Color.FromRgb(40, 40, 46)
                : Color.FromRgb(235, 240, 255));
            dot.Opacity = entry.Windows.Count > 0 ? 0.95 : 0.0;

            sp.Children.Add(img);
            sp.Children.Add(dot);
            container.Children.Add(sp);

            entry.Container = container;
            entry.IconImage = img;
            entry.RunningDot = dot;

            container.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                ActivateOrLaunch(entry, false);
            };

            container.MouseDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton == MouseButton.Middle)
                {
                    e.Handled = true;
                    ActivateOrLaunch(entry, true);
                }
            };

            container.ContextMenu = BuildItemContextMenu(entry);
        }

        private void ActivateOrLaunch(DockEntry entry, bool forceNewInstance)
        {
            if (_previewPopup != null && _previewPopup.IsVisible)
            {
                _previewPopup.HidePreview();
                _activePreviewEntry = null;
            }
            entry.BounceOffset = -10.0;

            if (entry.IsRecycleBin)
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = "shell:RecycleBinFolder",
                        UseShellExecute = true
                    });
                }
                catch { }
                return;
            }

            if (!forceNewInstance && entry.Windows.Count > 0)
            {
                Win32Interop.FocusOrToggleWindow(entry.Windows[0]);
                return;
            }

            if (string.IsNullOrEmpty(entry.ExecutablePath))
                return;

            // Single-instance tray apps (e.g. Rustify, Discord, NitroSense): if already running hidden in the tray,
            // wake and focus their hidden main window instead of spawning a second instance that exits silently.
            if (!forceNewInstance)
            {
                IntPtr hiddenTrayHwnd = Win32Interop.FindHiddenTrayWindowByPath(entry.ExecutablePath, entry.Arguments);
                if (hiddenTrayHwnd != IntPtr.Zero)
                {
                    Win32Interop.ForceForegroundWindow(hiddenTrayHwnd);
                    Dispatcher.BeginInvoke(new Action(delegate { RefreshDockItems(true); }), DispatcherPriority.Background);
                    return;
                }
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = entry.ExecutablePath;
                if (!string.IsNullOrEmpty(entry.Arguments))
                    psi.Arguments = entry.Arguments;
                if (File.Exists(entry.ExecutablePath))
                {
                    string workDir = System.IO.Path.GetDirectoryName(entry.ExecutablePath);
                    if (!string.IsNullOrEmpty(workDir) && Directory.Exists(workDir))
                        psi.WorkingDirectory = workDir;
                }
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível abrir " + entry.Name + ":\n" + ex.Message,
                    "MyDock", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private ContextMenu BuildItemContextMenu(DockEntry entry)
        {
            ContextMenu menu = new ContextMenu();

            if (entry.IsRecycleBin)
            {
                MenuItem openRb = new MenuItem { Header = "Abrir Lixeira" };
                openRb.Click += delegate { ActivateOrLaunch(entry, false); };
                menu.Items.Add(openRb);

                MenuItem emptyRb = new MenuItem
                {
                    Header = "Esvaziar Lixeira",
                    IsEnabled = entry.RecycleBinItemCount > 0
                };
                emptyRb.Click += delegate
                {
                    try
                    {
                        Win32Interop.SHEmptyRecycleBin(_hwnd, null, 0);
                    }
                    catch { }
                    _lastRecycleBinCount = Win32Interop.GetRecycleBinItemCount();
                    RefreshDockItems(true);
                };
                menu.Items.Add(emptyRb);

                menu.Items.Add(new Separator());

                MenuItem hideRb = new MenuItem { Header = "Ocultar Lixeira da Dock" };
                hideRb.Click += delegate
                {
                    _config.ShowRecycleBin = false;
                    _config.Save();
                    RefreshDockItems(true);
                };
                menu.Items.Add(hideRb);

                menu.Items.Add(new Separator());

                MenuItem settingsRb = new MenuItem { Header = "Configurações..." };
                settingsRb.Click += delegate { OpenSettings(); };
                menu.Items.Add(settingsRb);

                MenuItem quitRb = new MenuItem { Header = "Sair do MyDock" };
                quitRb.Click += delegate { Application.Current.Shutdown(); };
                menu.Items.Add(quitRb);

                return menu;
            }

            MenuItem openItem = new MenuItem();
            openItem.Header = entry.Windows.Count > 0 ? "Nova janela" : "Abrir";
            openItem.Click += delegate { ActivateOrLaunch(entry, true); };
            menu.Items.Add(openItem);

            if (entry.Windows.Count > 0)
            {
                MenuItem closeItem = new MenuItem();
                closeItem.Header = "Fechar aplicativo";
                closeItem.Click += delegate
                {
                    foreach (IntPtr h in entry.Windows)
                    {
                        Win32Interop.PostMessage(h, Win32Interop.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }
                };
                menu.Items.Add(closeItem);
            }

            menu.Items.Add(new Separator());

            MenuItem launcher = new MenuItem { Header = "Launchpad (todos os aplicativos)" };
            launcher.Click += delegate { OpenLauncher(); };
            menu.Items.Add(launcher);

            menu.Items.Add(new Separator());

            if (entry.IsPinned)
            {
                if (entry.PinnedIndex > 0)
                {
                    MenuItem moveLeft = new MenuItem { Header = "Mover para a esquerda" };
                    moveLeft.Click += delegate { MovePinned(entry.PinnedIndex, -1); };
                    menu.Items.Add(moveLeft);
                }
                if (entry.PinnedIndex < _config.PinnedApps.Count - 1)
                {
                    MenuItem moveRight = new MenuItem { Header = "Mover para a direita" };
                    moveRight.Click += delegate { MovePinned(entry.PinnedIndex, 1); };
                    menu.Items.Add(moveRight);
                }

                MenuItem unpin = new MenuItem { Header = "Desafixar da Dock" };
                unpin.Click += delegate
                {
                    if (entry.PinnedIndex >= 0 && entry.PinnedIndex < _config.PinnedApps.Count)
                    {
                        _config.PinnedApps.RemoveAt(entry.PinnedIndex);
                        _config.Save();
                        RefreshDockItems(true);
                    }
                };
                menu.Items.Add(unpin);
            }
            else
            {
                MenuItem pin = new MenuItem { Header = "Fixar na Dock" };
                pin.Click += delegate
                {
                    if (PinnedAppsService.TryAdd(_config, entry.Name, entry.ExecutablePath, entry.Arguments) != null)
                    {
                        _config.Save();
                        RefreshDockItems(true);
                    }
                };
                menu.Items.Add(pin);
            }

            menu.Items.Add(new Separator());

            MenuItem settings = new MenuItem { Header = "Configurações..." };
            settings.Click += delegate { OpenSettings(); };
            menu.Items.Add(settings);

            MenuItem quit = new MenuItem { Header = "Sair do MyDock" };
            quit.Click += delegate { Application.Current.Shutdown(); };
            menu.Items.Add(quit);

            return menu;
        }

        private ContextMenu BuildDockContextMenu()
        {
            ContextMenu menu = new ContextMenu();

            MenuItem launcher = new MenuItem { Header = "Launchpad (todos os aplicativos)" };
            launcher.Click += delegate { OpenLauncher(); };
            menu.Items.Add(launcher);

            menu.Items.Add(new Separator());

            MenuItem settings = new MenuItem { Header = "Configurações..." };
            settings.Click += delegate { OpenSettings(); };
            menu.Items.Add(settings);

            MenuItem quit = new MenuItem { Header = "Sair do MyDock" };
            quit.Click += delegate { Application.Current.Shutdown(); };
            menu.Items.Add(quit);

            return menu;
        }

        private void MovePinned(int index, int delta)
        {
            int target = index + delta;
            if (index < 0 || index >= _config.PinnedApps.Count || target < 0 || target >= _config.PinnedApps.Count)
                return;

            PinnedApp temp = _config.PinnedApps[index];
            _config.PinnedApps[index] = _config.PinnedApps[target];
            _config.PinnedApps[target] = temp;
            _config.Save();
            RefreshDockItems(true);
        }

        private void OnDockDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Link;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void OnDockDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null) return;

            bool changed = false;
            foreach (string file in files)
            {
                if (PinnedAppsService.TryAdd(_config, null, file, null) != null)
                    changed = true;
            }

            if (changed)
            {
                _config.Save();
                RefreshDockItems(true);
            }
        }

        private System.Drawing.Rectangle GetDockRestingBoundsPhys(System.Windows.Forms.Screen dockScreen, double dpiX, double dpiY)
        {
            double pillW = _dockBorder.ActualWidth > 40 ? _dockBorder.ActualWidth : 360.0;
            double pillH = _dockBorder.ActualHeight > 20 ? _dockBorder.ActualHeight : (_effectiveIconSize + 24.0);
            double pad = 6.0;

            double centerDipX = Left + (Width / 2.0);
            double dockLeftDip = centerDipX - (pillW / 2.0) - pad;
            double dockBottomDip = Top + Height - _config.BottomMargin;
            double dockTopDip = dockBottomDip - pillH - pad;

            int pxL = (int)Math.Round(dockLeftDip * dpiX);
            int pxT = (int)Math.Round(dockTopDip * dpiY);
            int pxW = (int)Math.Round((pillW + pad * 2.0) * dpiX);
            int pxH = (int)Math.Round((pillH + pad * 2.0) * dpiY);

            return new System.Drawing.Rectangle(pxL, pxT, pxW, pxH);
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            // 1. Auto-hide & IntelliHide logic using global cursor position
            Win32Interop.POINT cursor;
            Win32Interop.GetCursorPos(out cursor);

            bool previewHovered = (_previewPopup != null && _previewPopup.IsVisible && _previewPopup.IsPointerInside);
            bool wantHide = false;

            if (_config.AutoHide)
            {
                System.Drawing.Rectangle b = Win32Interop.GetTargetScreen(_config.DockMonitor).Bounds;
                bool nearBottom = cursor.X >= b.Left && cursor.X <= b.Right && cursor.Y >= b.Bottom - 6 && cursor.Y <= b.Bottom;
                wantHide = !(_isMouseOverDock || nearBottom || previewHovered);
            }
            else if (_config.IntelliHide)
            {
                System.Drawing.Rectangle b = Win32Interop.GetTargetScreen(_config.DockMonitor).Bounds;
                bool nearBottom = cursor.X >= b.Left && cursor.X <= b.Right && cursor.Y >= b.Bottom - 6 && cursor.Y <= b.Bottom;
                wantHide = (_windowOverlapsDock && !_isMouseOverDock && !nearBottom && !previewHovered);
            }

            if (wantHide)
            {
                double delay = Math.Max(0.0, Math.Min(5.0, _config.AutoHideDelaySeconds));
                if (delay <= 0.01)
                {
                    _targetHideProgress = 1.0;
                }
                else
                {
                    if (_dockUnhoverAt == DateTime.MinValue)
                    {
                        _dockUnhoverAt = DateTime.UtcNow;
                    }
                    else if ((DateTime.UtcNow - _dockUnhoverAt).TotalSeconds >= delay)
                    {
                        _targetHideProgress = 1.0;
                    }
                }
            }
            else
            {
                _dockUnhoverAt = DateTime.MinValue;
                _targetHideProgress = 0.0;
            }

            _hideProgress += (_targetHideProgress - _hideProgress) * 0.18;
            if (Math.Abs(_hideProgress - _targetHideProgress) < 0.002)
                _hideProgress = _targetHideProgress;

            double hideDistance = _effectiveIconSize + _config.BottomMargin + 36;
            _hideTransform.Y = _hideProgress * hideDistance;

            // 2. macOS Gaussian magnification + smooth lerp + Liquid Glass mouse specular tracking
            Point mouseInWindow = new Point(-9999, -9999);
            if (_isMouseOverDock && _hideProgress < 0.25)
            {
                mouseInWindow = Mouse.GetPosition(_rootGrid);
                if (ThemePalette.IsLiquidTheme(_config.Theme) && _config.BackgroundOpacity > 0.01 && _dockBorder.ActualWidth > 10)
                {
                    Point mDock = Mouse.GetPosition(_dockBorder);
                    double rx = Math.Max(0.05, Math.Min(0.95, mDock.X / _dockBorder.ActualWidth));
                    _specularBrush.GradientOrigin = new Point(rx, 0.0);
                    _specularBrush.Center = new Point(rx, 0.15);
                    _dockSpecularOverlay.Opacity += (0.85 - _dockSpecularOverlay.Opacity) * 0.20;
                }
            }
            else if (_dockSpecularOverlay.Opacity > 0.01)
            {
                _dockSpecularOverlay.Opacity *= 0.84;
                if (_dockSpecularOverlay.Opacity < 0.01) _dockSpecularOverlay.Opacity = 0.0;
            }

            double iconBase = _effectiveIconSize;
            double maxScale = Math.Max(1.0, _config.MagnificationScale);
            if (iconBase < _config.IconSize)
            {
                // Cap magnification slightly on compact resolutions so dock stays within bounds
                maxScale = Math.Min(maxScale, 1.28);
            }
            double influenceRadius = iconBase * 2.4;
            DockEntry hoveredEntry = null;
            double closestDist = double.MaxValue;

            foreach (DockEntry entry in _entries)
            {
                if (entry.Container == null || entry.IconImage == null)
                    continue;

                double targetScale = 1.0;
                if (_isMouseOverDock && _hideProgress < 0.25)
                {
                    try
                    {
                        Point center = entry.Container.TranslatePoint(
                            new Point(entry.Container.ActualWidth / 2.0, entry.Container.ActualHeight / 2.0),
                            _rootGrid);
                        double dist = Math.Abs(mouseInWindow.X - center.X);

                        if (dist < closestDist && dist < (iconBase * entry.CurrentScale * 0.6))
                        {
                            closestDist = dist;
                            hoveredEntry = entry;
                        }

                        if (dist < influenceRadius && maxScale > 1.0)
                        {
                            double factor = Math.Cos((dist / influenceRadius) * (Math.PI / 2.0));
                            targetScale = 1.0 + (maxScale - 1.0) * factor * factor;
                        }
                    }
                    catch
                    {
                    }
                }

                entry.TargetScale = targetScale;
                entry.CurrentScale += (entry.TargetScale - entry.CurrentScale) * 0.22;
                if (Math.Abs(entry.CurrentScale - entry.TargetScale) < 0.002)
                    entry.CurrentScale = entry.TargetScale;

                // Click bounce decay
                entry.BounceOffset *= 0.80;
                if (Math.Abs(entry.BounceOffset) < 0.2)
                    entry.BounceOffset = 0.0;

                double scaledSize = iconBase * entry.CurrentScale;
                entry.IconImage.Width = scaledSize;
                entry.IconImage.Height = scaledSize;
                entry.IconImage.Margin = new Thickness(0, 0, 0, -entry.BounceOffset);
            }

            // 3. Position floating tooltip OR live DWM window preview above hovered icon
            bool previewActive = (_previewPopup != null && _previewPopup.IsVisible);

            if (hoveredEntry != null && hoveredEntry.Container != null)
            {
                _leftDockAt = DateTime.MinValue;

                if (hoveredEntry.Windows != null && hoveredEntry.Windows.Count > 0)
                {
                    // Running app: show live DWM preview after short hover delay
                    if (_pendingPreviewEntry != hoveredEntry)
                    {
                        _pendingPreviewEntry = hoveredEntry;
                        _hoverChangedAt = DateTime.UtcNow;
                    }

                    bool delayElapsed = (DateTime.UtcNow - _hoverChangedAt).TotalMilliseconds >= (previewActive ? 60 : 180);
                    if (delayElapsed && _activePreviewEntry != hoveredEntry)
                    {
                        if (_previewPopup == null)
                        {
                            _previewPopup = new WindowPreviewPopup(_config);
                            _previewPopup.PreviewDismissRequested += delegate
                            {
                                _activePreviewEntry = null;
                                _pendingPreviewEntry = null;
                            };
                        }

                        try
                        {
                            Point iconCenter = hoveredEntry.IconImage.TranslatePoint(
                                new Point(hoveredEntry.IconImage.ActualWidth / 2.0, 0),
                                this);
                            Point dockTop = _dockBorder.TranslatePoint(new Point(0, 0), this);
                            double anchorX = Left + iconCenter.X;
                            double anchorY = Top + Math.Min(iconCenter.Y, dockTop.Y);
                            _previewPopup.ShowForEntry(hoveredEntry, anchorX, anchorY);
                            _activePreviewEntry = hoveredEntry;
                        }
                        catch { }
                    }

                    // Hide text tooltip when live preview is shown
                    _tooltipBorder.Visibility = (_previewPopup != null && _previewPopup.IsVisible)
                        ? Visibility.Collapsed
                        : Visibility.Visible;
                }
                else
                {
                    // Non-running pinned app: hide live preview and show clean text tooltip
                    _pendingPreviewEntry = null;
                    if (_previewPopup != null && _previewPopup.IsVisible && !_previewPopup.IsPointerInside)
                    {
                        _previewPopup.HidePreview();
                        _activePreviewEntry = null;
                    }
                    _tooltipBorder.Visibility = Visibility.Visible;
                }

                if (_tooltipBorder.Visibility == Visibility.Visible)
                {
                    _tooltipText.Text = hoveredEntry.Name;
                    _tooltipBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

                    try
                    {
                        Point topCenter = hoveredEntry.IconImage.TranslatePoint(
                            new Point(hoveredEntry.IconImage.ActualWidth / 2.0, 0),
                            _overlayCanvas);
                        double left = topCenter.X - (_tooltipBorder.DesiredSize.Width / 2.0);
                        double top = topCenter.Y - _tooltipBorder.DesiredSize.Height - 10;
                        Canvas.SetLeft(_tooltipBorder, left);
                        Canvas.SetTop(_tooltipBorder, Math.Max(4, top));
                    }
                    catch { }
                }
            }
            else
            {
                _tooltipBorder.Visibility = Visibility.Collapsed;
                _pendingPreviewEntry = null;

                if (_previewPopup != null && _previewPopup.IsVisible)
                {
                    if (_previewPopup.IsPointerInside)
                    {
                        _leftDockAt = DateTime.MinValue;
                    }
                    else
                    {
                        if (_leftDockAt == DateTime.MinValue)
                            _leftDockAt = DateTime.UtcNow;
                        else if ((DateTime.UtcNow - _leftDockAt).TotalMilliseconds >= 260)
                        {
                            _previewPopup.HidePreview();
                            _activePreviewEntry = null;
                            _leftDockAt = DateTime.MinValue;
                        }
                    }
                }
            }
        }
    }
}

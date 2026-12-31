using System;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace MyDock
{
    public class TopBarWindow : Window
    {
        public const int BarHeight = 32;

        private readonly DockConfig _config;
        private readonly DockWindow _dock;
        private readonly Border _barBorder;
        private readonly Button _logoBtn;
        private readonly Button _searchBtn;
        private readonly TextBlock _activeAppText;
        private readonly Button _trayBtn;
        private readonly Button _clockBtn;
        private readonly TextBlock _clockText;
        private readonly Button _hwBtn;
        private readonly TextBlock _hwText;
        private readonly Button _controlCenterBtn;
        private readonly StackPanel _btBatteryGroup;
        private readonly ContentControl _btBatteryIconHost;
        private readonly TextBlock _btBatteryPctText;
        private readonly ContentControl _wifiIconHost;
        private readonly ContentControl _volumeIconHost;
        private readonly ContentControl _batteryIconHost;
        private readonly TextBlock _batteryPctText;
        private readonly StackPanel _batteryGroup;
        private readonly DispatcherTimer _timer;
        private int _btPollTick = 0;

        private IntPtr _hwnd = IntPtr.Zero;
        private bool _appBarRegistered = false;
        private uint _appBarCallbackId = 0;
        private Brush _currentFg = Brushes.White;
        private int _latestCpuPercent = 0;
        private bool _hiddenForFullscreen = false;
        private CalendarPopupWindow _calendarPopup = null;
        private ControlCenterPopupWindow _controlPopup = null;
        private SystemMonitorPopupWindow _monitorPopup = null;
        private TrayOverflowPopupWindow _trayPopup = null;
        private SystemMenuPopupWindow _sysMenuPopup = null;

        public IntPtr Hwnd { get { return _hwnd; } }

        public TopBarWindow(DockConfig config, DockWindow dock)
        {
            _config = config;
            _dock = dock;

            Title = "MyDock TopBar";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            Height = BarHeight;
            Width = SystemParameters.PrimaryScreenWidth;
            Left = 0;
            Top = 0;

            // 3-column layout: Left (menu + app), Center (centered clock), Right (status icons)
            Grid layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT
            StackPanel leftPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(10, 0, 0, 0)
            };

            _logoBtn = CreateTopButton("Menu MyDock");
            _logoBtn.Click += delegate { ToggleSystemMenuPopup(); };
            leftPanel.Children.Add(_logoBtn);

            _searchBtn = CreateTopButton("Pesquisar (Win+S)");
            _searchBtn.Click += delegate { Win32Interop.SendWinCombo(0x53 /* S */); };
            leftPanel.Children.Add(_searchBtn);

            _activeAppText = new TextBlock
            {
                Text = "Área de Trabalho",
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = Math.Max(90, SystemParameters.PrimaryScreenWidth * 0.22),
                Margin = new Thickness(10, 0, 0, 0)
            };
            leftPanel.Children.Add(_activeAppText);

            // System tray overflow chevron right after active app name (5-column compact icon grid)
            _trayBtn = CreateTopButton("Mostrar ícones ocultos (apps em segundo plano)");
            _trayBtn.Margin = new Thickness(8, 0, 0, 0);
            _trayBtn.Padding = new Thickness(7, 4, 7, 4);
            _trayBtn.Click += delegate { ToggleTrayPopup(); };
            leftPanel.Children.Add(_trayBtn);

            Grid.SetColumn(leftPanel, 0);
            layout.Children.Add(leftPanel);

            // CENTER: Centered Clock & Date (opens Calendar flyout directly beneath)
            _clockText = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            _clockBtn = CreateTopButton("Calendário");
            _clockBtn.Content = _clockText;
            _clockBtn.Padding = new Thickness(12, 3, 12, 3);
            _clockBtn.HorizontalAlignment = HorizontalAlignment.Center;
            _clockBtn.Click += delegate { ToggleCalendarPopup(); };

            Grid.SetColumn(_clockBtn, 1);
            layout.Children.Add(_clockBtn);

            // RIGHT: CPU/RAM Pill + Crisp vector status group (Wi-Fi, Volume, Battery)
            StackPanel rightContainer = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 10, 0)
            };

            _hwText = new TextBlock
            {
                Text = "CPU 0%  RAM 0%",
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            _hwBtn = CreateTopButton("Monitor do Sistema (CPU, RAM, GPU, SSD e Temperaturas)");
            _hwBtn.Content = _hwText;
            _hwBtn.Padding = new Thickness(8, 3, 8, 3);
            _hwBtn.Margin = new Thickness(0, 0, 6, 0);
            _hwBtn.Click += delegate { ToggleMonitorPopup(); };
            rightContainer.Children.Add(_hwBtn);

            StackPanel rightIcons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _btBatteryGroup = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Visibility = Visibility.Collapsed
            };
            _btBatteryIconHost = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 3, 0) };
            _btBatteryPctText = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            _btBatteryGroup.Children.Add(_btBatteryIconHost);
            _btBatteryGroup.Children.Add(_btBatteryPctText);

            _wifiIconHost = new ContentControl { Margin = new Thickness(4, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            _volumeIconHost = new ContentControl { Margin = new Thickness(2, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };

            _batteryGroup = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 2, 0) };
            _batteryIconHost = new ContentControl { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            _batteryPctText = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            _batteryGroup.Children.Add(_batteryIconHost);
            _batteryGroup.Children.Add(_batteryPctText);

            rightIcons.Children.Add(_btBatteryGroup);
            rightIcons.Children.Add(_wifiIconHost);
            rightIcons.Children.Add(_volumeIconHost);
            rightIcons.Children.Add(_batteryGroup);

            _controlCenterBtn = CreateTopButton("Centro de Controle (Wi-Fi, Som, Mídia, Bateria — use o scroll para ajustar o volume)");
            _controlCenterBtn.Content = rightIcons;
            _controlCenterBtn.Padding = new Thickness(8, 3, 8, 3);
            _controlCenterBtn.Click += delegate { ToggleControlCenterPopup(); };
            _controlCenterBtn.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                e.Handled = true;
                float step = e.Delta > 0 ? 0.04f : -0.04f;
                float next = Math.Max(0f, Math.Min(1f, AudioDeviceService.GetVolume() + step));
                AudioDeviceService.SetMute(false);
                AudioDeviceService.SetVolume(next);
                _volumeIconHost.Content = VectorIcons.CreateVolumeLevelIcon(_currentFg, next * 100.0, next <= 0.001f);
                _controlCenterBtn.ToolTip = "Volume: " + Math.Round(next * 100) + "% (scroll para ajustar)";
            };
            rightContainer.Children.Add(_controlCenterBtn);

            Grid.SetColumn(rightContainer, 2);
            layout.Children.Add(rightContainer);

            _barBorder = new Border
            {
                BorderThickness = new Thickness(0),
                BorderBrush = Brushes.Transparent,
                Child = layout
            };
            _barBorder.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                Point pt = e.GetPosition(this);
                ToggleSystemMenuPopupAt(Left + pt.X);
            };
            Content = _barBorder;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnWindowClosed;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(1000);
            _timer.Tick += delegate
            {
                System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(_config.TopBarMonitor);
                double dpiX = 1.0;
                try
                {
                    PresentationSource src = PresentationSource.FromVisual(this);
                    if (src != null && src.CompositionTarget != null)
                        dpiX = src.CompositionTarget.TransformToDevice.M11;
                }
                catch { }

                if (Math.Abs(Width - (scr.Bounds.Width / dpiX)) > 1.0 || Math.Abs(Left - (scr.Bounds.Left / dpiX)) > 1.0)
                {
                    RepositionForCurrentScreen();
                }
                UpdateStatus();
            };

            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            ApplyTheme();
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (!IsLoaded) return;
                CloseOtherPopups();
                RepositionForCurrentScreen();
            }));
        }

        public void RepositionForCurrentScreen()
        {
            System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(_config.TopBarMonitor);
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

            double curLeft = scr.Bounds.Left / dpiX;
            double curTop = scr.Bounds.Top / dpiY;
            double curW = scr.Bounds.Width / dpiX;
            int barH = Math.Max(26, Math.Min(42, (int)Math.Round(_config.TopBarHeight)));
            Left = curLeft;
            Top = curTop;
            Width = curW;
            Height = barH;
            _activeAppText.MaxWidth = Math.Max(90, curW * 0.22);

            if (_appBarRegistered)
            {
                UnregisterAppBar();
                RegisterAppBar();
            }
        }

        private Button CreateTopButton(string tooltip)
        {
            Button btn = new Button
            {
                ToolTip = tooltip,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(1, 0, 1, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);
            tpl.VisualTree = border;

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(42, 255, 255, 255)), "bd"));
            tpl.Triggers.Add(hover);

            btn.Template = tpl;
            return btn;
        }

        private void ToggleCalendarPopup()
        {
            if (_calendarPopup != null && _calendarPopup.IsVisible)
            {
                _calendarPopup.SafeClose();
                _calendarPopup = null;
                return;
            }
            CloseOtherPopups();

            double centerX = Left + (Width / 2.0);
            _calendarPopup = new CalendarPopupWindow(_config, centerX, Top + Height);
            _calendarPopup.Closed += delegate { _calendarPopup = null; };
            _calendarPopup.Show();
        }

        private void ToggleControlCenterPopup()
        {
            if (_controlPopup != null && _controlPopup.IsVisible)
            {
                _controlPopup.SafeClose();
                _controlPopup = null;
                return;
            }
            CloseOtherPopups();

            double rightX = Left + Width - 8;
            _controlPopup = new ControlCenterPopupWindow(_config, _dock, rightX, Top + Height);
            _controlPopup.Closed += delegate { _controlPopup = null; UpdateStatus(); };
            _controlPopup.Show();
        }

        private void ToggleMonitorPopup()
        {
            if (_monitorPopup != null && _monitorPopup.IsVisible)
            {
                _monitorPopup.SafeClose();
                _monitorPopup = null;
                return;
            }
            CloseOtherPopups();

            double anchorRight = Left + Width - 110;
            try
            {
                Point pt = _hwBtn.TranslatePoint(new Point(_hwBtn.ActualWidth, 0), this);
                anchorRight = Math.Max(Left + 360, Left + pt.X + 60);
            }
            catch { }

            _monitorPopup = new SystemMonitorPopupWindow(_config, delegate { return _latestCpuPercent; }, anchorRight, Top + Height);
            _monitorPopup.Closed += delegate { _monitorPopup = null; };
            _monitorPopup.Show();
        }

        private void ToggleTrayPopup()
        {
            if (_trayPopup != null && _trayPopup.IsVisible)
            {
                _trayPopup.SafeClose();
                _trayPopup = null;
                return;
            }
            CloseOtherPopups();

            double leftX = Left + 120;
            try
            {
                Point pt = _trayBtn.TranslatePoint(new Point(0, 0), this);
                leftX = Math.Max(Left + 8, Left + pt.X);
            }
            catch { }

            _trayPopup = new TrayOverflowPopupWindow(_config, _dock, leftX, Top + Height);
            _trayPopup.Closed += delegate { _trayPopup = null; };
            _trayPopup.Show();
        }

        public void OpenControlCenter() { ToggleControlCenterPopup(); }
        public void OpenSystemMonitor() { ToggleMonitorPopup(); }
        public void OpenCalendar() { ToggleCalendarPopup(); }
        public void OpenTrayOverflow() { ToggleTrayPopup(); }

        private void ToggleSystemMenuPopup()
        {
            ToggleSystemMenuPopupAt(Left + 6);
        }

        private void ToggleSystemMenuPopupAt(double screenX)
        {
            if (_sysMenuPopup != null && _sysMenuPopup.IsVisible)
            {
                _sysMenuPopup.SafeClose();
                _sysMenuPopup = null;
                return;
            }
            CloseOtherPopups();

            _sysMenuPopup = new SystemMenuPopupWindow(_config, _dock, this, screenX, Top + Height);
            _sysMenuPopup.Closed += delegate { _sysMenuPopup = null; };
            _sysMenuPopup.Show();
        }

        private void CloseOtherPopups()
        {
            if (_calendarPopup != null) { _calendarPopup.SafeClose(); _calendarPopup = null; }
            if (_controlPopup != null) { _controlPopup.SafeClose(); _controlPopup = null; }
            if (_monitorPopup != null) { _monitorPopup.SafeClose(); _monitorPopup = null; }
            if (_trayPopup != null) { _trayPopup.SafeClose(); _trayPopup = null; }
            if (_sysMenuPopup != null) { _sysMenuPopup.SafeClose(); _sysMenuPopup = null; }
        }

        private ContextMenu BuildSystemMenu()
        {
            ContextMenu menu = new ContextMenu();

            MenuItem startMenu = new MenuItem { Header = "Abrir Menu Iniciar" };
            startMenu.Click += delegate { Win32Interop.SendWinKey(); };
            menu.Items.Add(startMenu);

            MenuItem launcher = new MenuItem { Header = "Launchpad (todos os aplicativos)" };
            launcher.Click += delegate { CloseOtherPopups(); _dock.OpenLauncher(); };
            menu.Items.Add(launcher);

            menu.Items.Add(new Separator());

            MenuItem settings = new MenuItem { Header = "Configurações do MyDock..." };
            settings.Click += delegate { _dock.OpenSettings(); };
            menu.Items.Add(settings);

            MenuItem winSettings = new MenuItem { Header = "Configurações do Windows" };
            winSettings.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true }); } catch { }
            };
            menu.Items.Add(winSettings);

            MenuItem taskMgr = new MenuItem { Header = "Gerenciador de Tarefas" };
            taskMgr.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); } catch { }
            };
            menu.Items.Add(taskMgr);

            menu.Items.Add(new Separator());

            MenuItem restoreTb = new MenuItem { Header = "Restaurar Barra de Tarefas do Windows" };
            restoreTb.Click += delegate
            {
                _config.HideWindowsTaskbar = false;
                _config.Save();
                _dock.ApplyConfig();
            };
            menu.Items.Add(restoreTb);

            MenuItem quit = new MenuItem { Header = "Sair do MyDock" };
            quit.Click += delegate { Application.Current.Shutdown(); };
            menu.Items.Add(quit);

            return menu;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.HideFromAltTab(_hwnd);
            ApplyTheme();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            RegisterAppBar();
            UpdateStatus();
            _timer.Start();
            HardwareMonitorService.WarmUpAsync();
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _timer.Stop();
            UnregisterAppBar();
        }

        public void SetEnabled(bool enabled)
        {
            if (enabled)
            {
                if (!IsVisible) Show();
                RegisterAppBar();
                if (!_timer.IsEnabled) _timer.Start();
                UpdateStatus();
            }
            else
            {
                _timer.Stop();
                UnregisterAppBar();
                if (IsVisible) Hide();
            }
        }

        public void ApplyTheme()
        {
            double op = _config.TopBarOpacity >= 0 ? _config.TopBarOpacity : _config.BackgroundOpacity;
            byte rawAlpha = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(op * 255.0)));
            // Keep alpha >= 1 so right-click hit-testing works across the full TopBar even at 0% opacity
            byte alpha = rawAlpha == 0 ? (byte)1 : rawAlpha;
            bool isLiquid = ThemePalette.IsLiquidTheme(_config.Theme);
            bool isLight = ThemePalette.IsLightTheme(_config.Theme);

            if (isLiquid && rawAlpha > 0)
            {
                // Enable real Windows 11 Acrylic BlurBehind + subtle Liquid Glass specular tint
                byte blurAlpha = (byte)Math.Max(30, Math.Min(230, (int)Math.Round(rawAlpha * (isLight ? 0.65 : 0.80))));
                uint abgr = isLight
                    ? (((uint)blurAlpha << 24) | 0x00F8F2ECu)
                    : (((uint)blurAlpha << 24) | 0x000A0806u);
                Win32Interop.SetAcrylicBlur(_hwnd, true, abgr);

                LinearGradientBrush sheen = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                if (isLight)
                {
                    sheen.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(rawAlpha * 0.42), 255, 255, 255), 0.0));
                    sheen.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(rawAlpha * 0.16), 220, 232, 250), 1.0));
                    _currentFg = new SolidColorBrush(Color.FromRgb(18, 22, 32));
                }
                else
                {
                    sheen.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(rawAlpha * 0.18), 10, 12, 16), 0.0));
                    sheen.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(rawAlpha * 0.30), 4, 5, 8), 1.0));
                    _currentFg = Brushes.White;
                }
                _barBorder.Background = sheen;
                _barBorder.BorderBrush = Brushes.Transparent;
            }
            else
            {
                Win32Interop.SetAcrylicBlur(_hwnd, false, 0);

                if (isLight)
                {
                    _barBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, 244, 246, 250));
                    _barBorder.BorderBrush = Brushes.Transparent;
                    _currentFg = new SolidColorBrush(Color.FromRgb(25, 25, 30));
                }
                else if (string.Equals(_config.Theme, "Midnight", StringComparison.OrdinalIgnoreCase))
                {
                    _barBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, 10, 14, 26));
                    _barBorder.BorderBrush = Brushes.Transparent;
                    _currentFg = Brushes.White;
                }
                else
                {
                    _barBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, 18, 19, 23));
                    _barBorder.BorderBrush = Brushes.Transparent;
                    _currentFg = Brushes.White;
                }
            }

            Foreground = _currentFg;
            _activeAppText.Foreground = _currentFg;
            _clockText.Foreground = _currentFg;
            _hwText.Foreground = _currentFg;
            _btBatteryPctText.Foreground = _currentFg;
            _batteryPctText.Foreground = _currentFg;

            _logoBtn.Content = VectorIcons.CreateLogoIcon(_currentFg);
            _searchBtn.Content = VectorIcons.CreateSearchIcon(_currentFg);
            _trayBtn.Content = VectorIcons.CreateChevronDownIcon(_currentFg);
            _btBatteryIconHost.Content = VectorIcons.CreatePathIcon("M7,7 L17,17 L12,21 V3 L17,7 L7,17", 13, _currentFg, true);

            // Apply TopBar visibility & height settings live
            _searchBtn.Visibility = _config.TopBarShowSearch ? Visibility.Visible : Visibility.Collapsed;
            _trayBtn.Visibility = _config.TopBarShowTrayChevron ? Visibility.Visible : Visibility.Collapsed;
            _hwBtn.Visibility = _config.TopBarShowHardware ? Visibility.Visible : Visibility.Collapsed;

            int desiredH = Math.Max(26, Math.Min(42, (int)Math.Round(_config.TopBarHeight)));
            if ((int)Math.Round(Height) != desiredH)
            {
                Height = desiredH;
                if (_appBarRegistered)
                {
                    UnregisterAppBar();
                    RegisterAppBar();
                }
            }

            UpdateStatus();
        }

        public void SetFullscreenHidden(bool hide)
        {
            if (!_config.ShowTopBar) return;
            if (hide == _hiddenForFullscreen) return;

            _hiddenForFullscreen = hide;
            if (hide)
            {
                CloseOtherPopups();
                if (IsVisible) Hide();
            }
            else
            {
                if (!IsVisible) Show();
            }
        }

        private void UpdateStatus()
        {
            // Centered clock in Portuguese
            DateTime now = DateTime.Now;
            CultureInfo pt = new CultureInfo("pt-BR");
            _clockText.Text = now.ToString(_config.TopBarShowSeconds ? "ddd, dd MMM  HH:mm:ss" : "ddd, dd MMM  HH:mm", pt);

            // Active app name
            string app = Win32Interop.GetForegroundAppName(_hwnd, new WindowInteropHelper(_dock).Handle);
            if (!string.IsNullOrEmpty(app))
            {
                _activeAppText.Text = app;
            }

            // CPU & RAM live pill
            _latestCpuPercent = HardwareMonitorService.GetCpuUsagePercent();
            int ramPct;
            double ramUsed, ramTotal;
            HardwareMonitorService.GetRamUsage(out ramPct, out ramUsed, out ramTotal);
            _hwText.Text = string.Format("CPU {0}%  ·  RAM {1}%", _latestCpuPercent, ramPct);

            // Crisp vector Wi-Fi icon
            bool online = NetworkInterface.GetIsNetworkAvailable();
            _wifiIconHost.Content = VectorIcons.CreateWifiIcon(_currentFg, online);

            // Crisp vector Volume icon reflecting live volume level
            bool muted = AudioDeviceService.GetMute();
            float curVol = AudioDeviceService.GetVolume();
            _volumeIconHost.Content = VectorIcons.CreateVolumeLevelIcon(_currentFg, curVol * 100.0, muted);

            // Connected Bluetooth device battery indicator (poll every 5s in background)
            if (_btPollTick % 5 == 0)
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    System.Collections.Generic.List<BluetoothDeviceInfo> btBats = BluetoothService.GetConnectedDevicesWithBattery();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (btBats.Count == 0)
                        {
                            _btBatteryGroup.Visibility = Visibility.Collapsed;
                        }
                        else
                        {
                            _btBatteryGroup.Visibility = Visibility.Visible;
                            if (btBats.Count == 1)
                            {
                                _btBatteryPctText.Text = btBats[0].BatteryPercent + "%";
                            }
                            else
                            {
                                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                                for (int i = 0; i < btBats.Count && i < 2; i++)
                                {
                                    if (i > 0) sb.Append(" · ");
                                    sb.Append(btBats[i].BatteryPercent).Append("%");
                                }
                                _btBatteryPctText.Text = sb.ToString();
                            }

                            System.Text.StringBuilder tip = new System.Text.StringBuilder("Bateria Bluetooth:");
                            foreach (BluetoothDeviceInfo d in btBats)
                            {
                                tip.Append("\n• ").Append(d.Name).Append(": ").Append(d.BatteryPercent).Append("%");
                            }
                            _btBatteryGroup.ToolTip = tip.ToString();
                        }
                    }));
                });
            }
            _btPollTick++;

            // Crisp vector Battery icon + percentage
            System.Windows.Forms.PowerStatus power = System.Windows.Forms.SystemInformation.PowerStatus;
            if ((power.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) != 0)
            {
                _batteryGroup.Visibility = Visibility.Collapsed;
            }
            else
            {
                _batteryGroup.Visibility = Visibility.Visible;
                int pct = (int)Math.Round(power.BatteryLifePercent * 100);
                bool charging = power.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
                bool eco = BatterySaverService.IsEnabledFast();
                _batteryIconHost.Content = VectorIcons.CreateBatteryIcon(_currentFg, pct, charging, eco);
                _batteryPctText.Text = pct + "%";
            }
        }

        public void RegisterAppBar()
        {
            if (_appBarRegistered || _hwnd == IntPtr.Zero) return;

            try
            {
                PresentationSource src = PresentationSource.FromVisual(this);
                double dpiX = 1.0;
                double dpiY = 1.0;
                if (src != null && src.CompositionTarget != null)
                {
                    dpiX = src.CompositionTarget.TransformToDevice.M11;
                    dpiY = src.CompositionTarget.TransformToDevice.M22;
                }

                Win32Interop.APPBARDATA abd = new Win32Interop.APPBARDATA();
                abd.cbSize = Marshal.SizeOf(abd);
                abd.hWnd = _hwnd;
                _appBarCallbackId = Win32Interop.RegisterWindowMessage("MyDock_TopBar_AppBar");
                abd.uCallbackMessage = _appBarCallbackId;

                Win32Interop.SHAppBarMessage(Win32Interop.ABM_NEW, ref abd);

                System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(_config.TopBarMonitor);
                int barH = Math.Max(26, Math.Min(42, (int)Math.Round(_config.TopBarHeight)));
                abd.uEdge = Win32Interop.ABE_TOP;
                abd.rc.Left = scr.Bounds.Left;
                abd.rc.Top = scr.Bounds.Top;
                abd.rc.Right = scr.Bounds.Right;
                abd.rc.Bottom = scr.Bounds.Top + (int)Math.Round(barH * dpiY);

                Win32Interop.SHAppBarMessage(Win32Interop.ABM_QUERYPOS, ref abd);
                abd.rc.Bottom = abd.rc.Top + (int)Math.Round(barH * dpiY);
                Win32Interop.SHAppBarMessage(Win32Interop.ABM_SETPOS, ref abd);

                Left = abd.rc.Left / dpiX;
                Top = abd.rc.Top / dpiY;
                Width = (abd.rc.Right - abd.rc.Left) / dpiX;
                Height = (abd.rc.Bottom - abd.rc.Top) / dpiY;

                _appBarRegistered = true;
            }
            catch
            {
            }
        }

        public void UnregisterAppBar()
        {
            if (!_appBarRegistered || _hwnd == IntPtr.Zero) return;

            try
            {
                Win32Interop.APPBARDATA abd = new Win32Interop.APPBARDATA();
                abd.cbSize = Marshal.SizeOf(abd);
                abd.hWnd = _hwnd;
                Win32Interop.SHAppBarMessage(Win32Interop.ABM_REMOVE, ref abd);
            }
            catch
            {
            }
            _appBarRegistered = false;
        }
    }
}

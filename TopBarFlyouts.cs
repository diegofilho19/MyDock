using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace MyDock
{
    public static class VectorIcons
    {
        public static UIElement CreatePathIcon(string data, double size, Brush strokeOrFill, bool isStroke)
        {
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(data),
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            if (isStroke)
            {
                p.Stroke = strokeOrFill;
                p.StrokeThickness = 1.6;
                p.StrokeStartLineCap = PenLineCap.Round;
                p.StrokeEndLineCap = PenLineCap.Round;
                p.StrokeLineJoin = PenLineJoin.Round;
            }
            else
            {
                p.Fill = strokeOrFill;
            }
            return p;
        }

        public static UIElement CreateLogoIcon(Brush brush)
        {
            return CreatePathIcon("M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z", 13, brush, false);
        }

        public static UIElement CreateSearchIcon(Brush brush)
        {
            return CreatePathIcon("M11,3 A8,8 0 1,0 11,19 A8,8 0 1,0 11,3 M17,17 L22,22", 13, brush, true);
        }

        public static UIElement CreateAppGridIcon(Brush brush)
        {
            return CreatePathIcon(
                "M3,3 H7 V7 H3 Z M10,3 H14 V7 H10 Z M17,3 H21 V7 H17 Z " +
                "M3,10 H7 V14 H3 Z M10,10 H14 V14 H10 Z M17,10 H21 V14 H17 Z " +
                "M3,17 H7 V21 H3 Z M10,17 H14 V21 H10 Z M17,17 H21 V21 H17 Z",
                13, brush, false);
        }

        public static UIElement CreateChevronDownIcon(Brush brush)
        {
            return CreatePathIcon("M5,9 L12,16 L19,9", 12, brush, true);
        }

        public static UIElement CreateSunIcon(Brush brush)
        {
            return CreateSunLevelIcon(brush, 100.0);
        }

        public static UIElement CreateSunLevelIcon(Brush brush, double percent)
        {
            double t = Math.Max(0.0, Math.Min(1.0, percent / 100.0));

            // Shared 24x24 coordinate space so core & rays stay perfectly concentric and never stretch independently
            Canvas canvas = new Canvas { Width = 24, Height = 24 };

            System.Windows.Shapes.Path rays = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M12,1.8 V4.8 M12,19.2 V22.2 M1.8,12 H4.8 M19.2,12 H22.2 M4.8,4.8 L6.9,6.9 M17.1,17.1 L19.2,19.2 M19.2,4.8 L17.1,6.9 M6.9,17.1 L4.8,19.2"),
                Stretch = Stretch.None,
                Stroke = brush,
                StrokeThickness = 1.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = 0.18 + (0.82 * t)
            };
            TransformGroup raysTg = new TransformGroup();
            raysTg.Children.Add(new ScaleTransform(0.45 + (0.55 * t), 0.45 + (0.55 * t), 12.0, 12.0));
            raysTg.Children.Add(new RotateTransform(t * 45.0, 12.0, 12.0));
            rays.RenderTransform = raysTg;

            double coreR = 3.8 + (1.2 * t);
            System.Windows.Shapes.Ellipse core = new System.Windows.Shapes.Ellipse
            {
                Width = coreR * 2.0,
                Height = coreR * 2.0,
                Stroke = brush,
                StrokeThickness = 1.9,
                Fill = new SolidColorBrush(Color.FromArgb((byte)(10 + (110 * t)), 255, 255, 255))
            };
            if (brush is SolidColorBrush)
            {
                Color c = ((SolidColorBrush)brush).Color;
                core.Fill = new SolidColorBrush(Color.FromArgb((byte)(15 + (140 * t)), c.R, c.G, c.B));
            }
            Canvas.SetLeft(core, 12.0 - coreR);
            Canvas.SetTop(core, 12.0 - coreR);

            canvas.Children.Add(rays);
            canvas.Children.Add(core);

            Viewbox vb = new Viewbox
            {
                Width = 17,
                Height = 17,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = canvas
            };
            return vb;
        }

        public static int GetVolumeTier(double percent, bool muted)
        {
            if (muted || percent <= 0.5) return 0;
            if (percent <= 33.0) return 1;
            if (percent <= 66.0) return 2;
            return 3;
        }

        public static UIElement CreateVolumeLevelIcon(Brush brush, double percent, bool muted)
        {
            int tier = GetVolumeTier(percent, muted);
            if (tier == 0)
            {
                return CreatePathIcon("M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 L21,15 M21,9 L16,15", 15, brush, true);
            }
            if (tier == 1)
            {
                return CreatePathIcon("M3,9 H7 L12,5 V19 L7,15 H3 Z", 15, brush, true);
            }
            if (tier == 2)
            {
                return CreatePathIcon("M3,9 H7 L12,5 V19 L7,15 H3 Z M16,8.5 C17.8,10.3 17.8,13.7 16,15.5", 15, brush, true);
            }
            return CreatePathIcon("M3,9 H7 L12,5 V19 L7,15 H3 Z M16,8.5 C17.8,10.3 17.8,13.7 16,15.5 M18.8,6 C21.8,9.2 21.8,14.8 18.8,18", 15, brush, true);
        }

        public static void PulseIconScale(FrameworkElement el)
        {
            if (el == null) return;
            ScaleTransform st = el.RenderTransform as ScaleTransform;
            if (st == null)
            {
                st = new ScaleTransform(1.0, 1.0);
                el.RenderTransformOrigin = new Point(0.5, 0.5);
                el.RenderTransform = st;
            }
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation anim = new DoubleAnimation(1.20, 1.0, new Duration(TimeSpan.FromMilliseconds(160))) { EasingFunction = ease };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        public static UIElement CreatePowerIcon(Brush brush)
        {
            return CreatePathIcon("M12,3 V12 M17.6,6.4 A8,8 0 1,1 6.4,6.4", 15, brush, true);
        }

        public static UIElement CreateBellIcon(Brush brush)
        {
            return CreatePathIcon("M18,8 A6,6 0 0,0 6,8 C6,15 3,17 3,17 H21 C21,17 18,15 18,8 M13.7,21 A2,2 0 0,1 10.3,21", 14, brush, true);
        }

        public static double ClampPopupLeft(DockConfig config, Window w, double desiredLeft)
        {
            System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(config.TopBarMonitor);
            double dpiX = 1.0;
            try
            {
                PresentationSource src = PresentationSource.FromVisual(w);
                if (src != null && src.CompositionTarget != null)
                    dpiX = src.CompositionTarget.TransformToDevice.M11;
            }
            catch { }
            double minL = (scr.Bounds.Left / dpiX) + 8.0;
            double maxL = ((scr.Bounds.Right / dpiX) - w.ActualWidth) - 8.0;
            if (maxL < minL) return minL;
            return Math.Max(minL, Math.Min(maxL, desiredLeft));
        }

        public static void AttachLiquidBackdrop(Grid wrap, Window owner, DockConfig config, double cornerRadius, double targetLeftDip, double targetTopDip, double widthDip, double heightDip)
        {
            if (wrap == null || !ThemePalette.IsLiquidTheme(config.Theme)) return;
            try
            {
                double dpiX = 1.0, dpiY = 1.0;
                PresentationSource src = PresentationSource.FromVisual(owner);
                if (src != null && src.CompositionTarget != null)
                {
                    dpiX = src.CompositionTarget.TransformToDevice.M11;
                    dpiY = src.CompositionTarget.TransformToDevice.M22;
                }

                int pxL = (int)Math.Round(targetLeftDip * dpiX);
                int pxT = (int)Math.Round(targetTopDip * dpiY);
                int pxW = Math.Max(16, (int)Math.Round(widthDip * dpiX));
                int pxH = Math.Max(16, (int)Math.Round(heightDip * dpiY));

                bool isLight = ThemePalette.IsLightTheme(config.Theme);
                ImageSource refracted = LiquidGlassEngine.CaptureRefractedBackdrop(pxL, pxT, pxW, pxH, isLight);
                Grid glass = LiquidGlassEngine.CreateLiquidGlassSurface(refracted, isLight, cornerRadius, isLight ? 0.56 : 0.62);

                // Insert right above the shadow layer (index 1) and below the crisp content layer
                int insertIdx = Math.Min(1, wrap.Children.Count);
                wrap.Children.Insert(insertIdx, glass);
            }
            catch { }
        }

        public static void AnimatePopupEntrance(FrameworkElement shell)
        {
            if (shell == null) return;
            TranslateTransform tt = new TranslateTransform(0, -10);
            shell.RenderTransform = tt;
            shell.Opacity = 0.0;

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            Duration dur = new Duration(TimeSpan.FromMilliseconds(190));

            DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, dur) { EasingFunction = ease };
            DoubleAnimation slide = new DoubleAnimation(-10.0, 0.0, dur) { EasingFunction = ease };
            slide.Completed += delegate
            {
                shell.RenderTransform = null;
            };

            shell.BeginAnimation(UIElement.OpacityProperty, fade);
            tt.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        public static void AnimateDrawerOpen(Border drawer)
        {
            if (drawer == null) return;
            drawer.Tag = "open";

            ScaleTransform st = drawer.LayoutTransform as ScaleTransform;
            if (st == null)
            {
                st = new ScaleTransform(1.0, 0.0);
                drawer.LayoutTransform = st;
            }
            TranslateTransform tt = drawer.RenderTransform as TranslateTransform;
            if (tt == null)
            {
                tt = new TranslateTransform(0, -6);
                drawer.RenderTransform = tt;
            }

            st.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            drawer.BeginAnimation(UIElement.OpacityProperty, null);
            tt.BeginAnimation(TranslateTransform.YProperty, null);

            drawer.Visibility = Visibility.Visible;
            drawer.Opacity = 0.0;
            st.ScaleY = 0.0;
            tt.Y = -6.0;

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            Duration dur = new Duration(TimeSpan.FromMilliseconds(220));

            st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.0, 1.0, dur) { EasingFunction = ease });
            drawer.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, dur) { EasingFunction = ease });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-6.0, 0.0, dur) { EasingFunction = ease });
        }

        public static void AnimateDrawerClose(Border drawer)
        {
            if (drawer == null || drawer.Visibility != Visibility.Visible) return;
            drawer.Tag = "closed";

            ScaleTransform st = drawer.LayoutTransform as ScaleTransform;
            if (st == null)
            {
                st = new ScaleTransform(1.0, 1.0);
                drawer.LayoutTransform = st;
            }

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
            Duration dur = new Duration(TimeSpan.FromMilliseconds(160));

            DoubleAnimation scaleAnim = new DoubleAnimation(st.ScaleY, 0.0, dur) { EasingFunction = ease };
            DoubleAnimation fadeAnim = new DoubleAnimation(drawer.Opacity, 0.0, dur) { EasingFunction = ease };
            scaleAnim.Completed += delegate
            {
                if ((drawer.Tag as string) == "closed")
                {
                    drawer.Visibility = Visibility.Collapsed;
                }
            };

            st.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            drawer.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
        }

        public static void ApplyModernScrollBar(FrameworkElement target, bool isLight)
        {
            try
            {
                string thumbNormal = isLight ? "#55000000" : "#55FFFFFF";
                string thumbHover = isLight ? "#88000000" : "#99FFFFFF";

                string xaml =
                    "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                    "       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " +
                    "       TargetType='{x:Type ScrollBar}'>" +
                    "  <Setter Property='Width' Value='6'/>" +
                    "  <Setter Property='MinWidth' Value='6'/>" +
                    "  <Setter Property='Background' Value='Transparent'/>" +
                    "  <Setter Property='Margin' Value='4,2,0,2'/>" +
                    "  <Setter Property='Template'>" +
                    "    <Setter.Value>" +
                    "      <ControlTemplate TargetType='{x:Type ScrollBar}'>" +
                    "        <Grid Background='Transparent'>" +
                    "          <Track x:Name='PART_Track' IsDirectionReversed='True'>" +
                    "            <Track.DecreaseRepeatButton>" +
                    "              <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/>" +
                    "            </Track.DecreaseRepeatButton>" +
                    "            <Track.IncreaseRepeatButton>" +
                    "              <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/>" +
                    "            </Track.IncreaseRepeatButton>" +
                    "            <Track.Thumb>" +
                    "              <Thumb>" +
                    "                <Thumb.Template>" +
                    "                  <ControlTemplate TargetType='{x:Type Thumb}'>" +
                    "                    <Border x:Name='thumbBd' Background='" + thumbNormal + "' CornerRadius='3'/>" +
                    "                    <ControlTemplate.Triggers>" +
                    "                      <Trigger Property='IsMouseOver' Value='True'>" +
                    "                        <Setter TargetName='thumbBd' Property='Background' Value='" + thumbHover + "'/>" +
                    "                      </Trigger>" +
                    "                    </ControlTemplate.Triggers>" +
                    "                  </ControlTemplate>" +
                    "                </Thumb.Template>" +
                    "              </Thumb>" +
                    "            </Track.Thumb>" +
                    "          </Track>" +
                    "        </Grid>" +
                    "      </ControlTemplate>" +
                    "    </Setter.Value>" +
                    "  </Setter>" +
                    "</Style>";

                Style style = (Style)System.Windows.Markup.XamlReader.Parse(xaml);
                target.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = style;
            }
            catch { }
        }

        public static UIElement CreateWifiIcon(Brush brush, bool online)
        {
            if (online)
            {
                return CreatePathIcon("M2,8.5 C6.5,4 13.5,4 18,8.5 M5,11.8 C7.8,9 12.2,9 15,11.8 M8,15 C9.1,13.9 10.9,13.9 12,15 M10,18 A0.8,0.8 0 1,1 10.01,18", 15, brush, true);
            }
            return CreatePathIcon("M2,8.5 C6.5,4 13.5,4 18,8.5 M3,3 L17,17", 15, brush, true);
        }

        public static UIElement CreateVolumeIcon(Brush brush, bool muted)
        {
            if (muted)
            {
                return CreatePathIcon("M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 L21,15 M21,9 L16,15", 15, brush, true);
            }
            return CreatePathIcon("M3,9 H7 L12,5 V19 L7,15 H3 Z M16,8.5 C17.8,10.3 17.8,13.7 16,15.5 M18.8,6 C21.8,9.2 21.8,14.8 18.8,18", 15, brush, true);
        }

        public static UIElement CreateLeafIcon(Brush brush)
        {
            return CreatePathIcon("M6,18 C5,11 10,5 20,4 C19,14 13,19 6,18 Z M4,20 C7,17 11,13 15,9", 14, brush, true);
        }

        public static UIElement CreateBatteryIcon(Brush brush, int percent, bool charging)
        {
            return CreateBatteryIcon(brush, percent, charging, false);
        }

        public static UIElement CreateBatteryIcon(Brush brush, int percent, bool charging, bool batterySaver)
        {
            Grid g = new Grid { Width = 22, Height = 12, VerticalAlignment = VerticalAlignment.Center };

            Brush frameBrush = batterySaver
                ? new SolidColorBrush(Color.FromRgb(251, 191, 36))
                : brush;

            Border body = new Border
            {
                Width = 19,
                Height = 11,
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(2.5),
                BorderBrush = frameBrush,
                BorderThickness = new Thickness(1.3),
                Padding = new Thickness(1.2)
            };

            double fillRatio = Math.Max(0.08, Math.Min(1.0, percent / 100.0));
            Brush fillBrush = batterySaver
                ? new SolidColorBrush(Color.FromRgb(251, 191, 36))
                : (charging
                    ? new SolidColorBrush(Color.FromRgb(74, 222, 128))
                    : (percent <= 20 ? new SolidColorBrush(Color.FromRgb(248, 113, 113)) : brush));

            Border fill = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = Math.Max(2, 14.0 * fillRatio),
                CornerRadius = new CornerRadius(1),
                Background = fillBrush
            };
            body.Child = fill;

            Border cap = new Border
            {
                Width = 2,
                Height = 5,
                HorizontalAlignment = HorizontalAlignment.Right,
                CornerRadius = new CornerRadius(0, 1, 1, 0),
                Background = frameBrush
            };

            g.Children.Add(body);
            g.Children.Add(cap);
            return g;
        }
    }

    public class TodoItem
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public bool Done { get; set; }
        public DateTime CreatedAt { get; set; }

        public TodoItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Text = "";
            Done = false;
            CreatedAt = DateTime.Now;
        }
    }

    public static class TodoStore
    {
        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MyDock");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "todos.xml");
            }
        }

        public static List<TodoItem> Load()
        {
            try
            {
                string p = FilePath;
                if (File.Exists(p))
                {
                    System.Xml.Serialization.XmlSerializer ser =
                        new System.Xml.Serialization.XmlSerializer(typeof(List<TodoItem>));
                    using (FileStream fs = File.OpenRead(p))
                    {
                        List<TodoItem> items = ser.Deserialize(fs) as List<TodoItem>;
                        if (items != null) return items;
                    }
                }
            }
            catch { }
            return new List<TodoItem>();
        }

        public static void Save(List<TodoItem> items)
        {
            try
            {
                System.Xml.Serialization.XmlSerializer ser =
                    new System.Xml.Serialization.XmlSerializer(typeof(List<TodoItem>));
                using (FileStream fs = File.Create(FilePath))
                {
                    ser.Serialize(fs, items ?? new List<TodoItem>());
                }
            }
            catch { }
        }
    }

    public class CalendarPopupWindow : Window
    {
        private bool _isClosing = false;
        private readonly List<TodoItem> _todos;
        private readonly ThemePalette _pal;
        private readonly StackPanel _todoListPanel;
        private readonly TextBlock _counterText;
        private readonly Border _counterBadge;
        private readonly TextBlock _clearDoneBtn;

        public void SafeClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try { Close(); } catch { }
            }));
        }

        public CalendarPopupWindow(DockConfig config, double centerX, double topY)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 576;
            SizeToContent = SizeToContent.Height;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            _pal = ThemePalette.Get(config.Theme);
            _todos = TodoStore.Load();
            VectorIcons.ApplyModernScrollBar(this, _pal.IsLight);

            Brush bgBrush = _pal.PopupBg;
            Brush borderBrush = _pal.PopupBorder;
            Brush fgBrush = _pal.Fg;
            Brush subBrush = _pal.SubFg;

            // Keep DropShadowEffect on a sibling layer so WPF never blurs text inside
            Grid wrap = new Grid { Margin = new Thickness(8) };
            Border shadow = new Border
            {
                Background = bgBrush,
                CornerRadius = new CornerRadius(14),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 20, ShadowDepth = 5, Opacity = 0.45 }
            };
            Border card = new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16)
            };
            wrap.Children.Add(shadow);
            wrap.Children.Add(card);

            // Side-by-side layout: Calendar (left) | Divider | ToDo (right)
            Grid mainGrid = new Grid();
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(252) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT: Clock + Date + Month Grid
            StackPanel leftPanel = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            DateTime now = DateTime.Now;
            CultureInfo pt = new CultureInfo("pt-BR");

            TextBlock timeLbl = new TextBlock
            {
                Text = now.ToString("HH:mm", pt),
                FontFamily = new FontFamily("Segoe UI Light"),
                FontSize = 36,
                Foreground = fgBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            string fullDate = now.ToString("dddd, dd 'de' MMMM 'de' yyyy", pt);
            TextBlock dateLbl = new TextBlock
            {
                Text = char.ToUpper(fullDate[0]) + fullDate.Substring(1),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Foreground = subBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };

            leftPanel.Children.Add(timeLbl);
            leftPanel.Children.Add(dateLbl);
            leftPanel.Children.Add(BuildMonthGrid(now, fgBrush, subBrush));
            Grid.SetColumn(leftPanel, 0);
            mainGrid.Children.Add(leftPanel);

            // DIVIDER
            Border vDivider = new Border
            {
                Background = _pal.Divider,
                Margin = new Thickness(0, 2, 0, 2)
            };
            Grid.SetColumn(vDivider, 1);
            mainGrid.Children.Add(vDivider);

            // RIGHT: ToDo / Lembretes
            DockPanel rightPanel = new DockPanel { Margin = new Thickness(14, 0, 0, 0) };

            // Header with title, 0/N counter badge, and Clear Done action
            DockPanel todoHeader = new DockPanel { Margin = new Thickness(0, 2, 0, 10) };

            _clearDoneBtn = new TextBlock
            {
                Text = "Limpar feitos",
                FontSize = 11,
                Foreground = subBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            _clearDoneBtn.MouseEnter += delegate { _clearDoneBtn.Foreground = fgBrush; };
            _clearDoneBtn.MouseLeave += delegate { _clearDoneBtn.Foreground = subBrush; };
            _clearDoneBtn.MouseLeftButtonUp += delegate
            {
                _todos.RemoveAll(delegate(TodoItem t) { return t.Done; });
                TodoStore.Save(_todos);
                RebuildTodoList();
            };
            DockPanel.SetDock(_clearDoneBtn, Dock.Right);
            todoHeader.Children.Add(_clearDoneBtn);

            StackPanel titleWrap = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            titleWrap.Children.Add(new TextBlock
            {
                Text = "Lembretes",
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 13.5,
                Foreground = fgBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });

            _counterText = new TextBlock
            {
                Text = "0/0",
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 11,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _counterBadge = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(7, 2, 7, 2),
                Background = _pal.Accent,
                VerticalAlignment = VerticalAlignment.Center,
                Child = _counterText
            };
            titleWrap.Children.Add(_counterBadge);
            todoHeader.Children.Add(titleWrap);

            DockPanel.SetDock(todoHeader, Dock.Top);
            rightPanel.Children.Add(todoHeader);

            // Input row (TextBox + placeholder + Add button)
            Grid inputRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });

            Border inputBorder = new Border
            {
                Background = _pal.CardBg,
                BorderBrush = _pal.Divider,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Height = 30,
                Padding = new Thickness(8, 0, 8, 0)
            };
            Grid inputInner = new Grid();
            TextBlock placeholder = new TextBlock
            {
                Text = "Novo lembrete...",
                FontSize = 12,
                Foreground = subBrush,
                Opacity = 0.72,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            TextBox todoInput = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = fgBrush,
                CaretBrush = fgBrush,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0)
            };
            todoInput.TextChanged += delegate
            {
                placeholder.Visibility = string.IsNullOrEmpty(todoInput.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            };
            inputInner.Children.Add(placeholder);
            inputInner.Children.Add(todoInput);
            inputBorder.Child = inputInner;
            Grid.SetColumn(inputBorder, 0);
            inputRow.Children.Add(inputBorder);

            Border addBtn = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(8),
                Background = _pal.Accent,
                Cursor = Cursors.Hand,
                ToolTip = "Adicionar lembrete",
                Child = new TextBlock
                {
                    Text = "+",
                    FontSize = 17,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, -2, 0, 0)
                }
            };
            Action submitTodo = delegate
            {
                string txt = (todoInput.Text ?? "").Trim();
                if (string.IsNullOrEmpty(txt)) return;
                _todos.Add(new TodoItem { Text = txt, Done = false, CreatedAt = DateTime.Now });
                TodoStore.Save(_todos);
                todoInput.Text = "";
                RebuildTodoList();
                todoInput.Focus();
            };
            addBtn.MouseLeftButtonUp += delegate { submitTodo(); };
            addBtn.MouseEnter += delegate { addBtn.Opacity = 0.88; };
            addBtn.MouseLeave += delegate { addBtn.Opacity = 1.0; };
            todoInput.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    submitTodo();
                }
            };
            Grid.SetColumn(addBtn, 2);
            inputRow.Children.Add(addBtn);

            DockPanel.SetDock(inputRow, Dock.Top);
            rightPanel.Children.Add(inputRow);

            // Scrollable list of todos
            _todoListPanel = new StackPanel();
            ScrollViewer todoScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = 204,
                Content = _todoListPanel
            };
            rightPanel.Children.Add(todoScroll);

            RebuildTodoList();

            Grid.SetColumn(rightPanel, 2);
            mainGrid.Children.Add(rightPanel);

            card.Child = mainGrid;
            Content = wrap;

            Loaded += delegate
            {
                Left = VectorIcons.ClampPopupLeft(config, this, centerX - ActualWidth / 2.0);
                Top = topY + 4;
                Activate();
                VectorIcons.AnimatePopupEntrance(wrap);
            };

            Closing += delegate { _isClosing = true; };
            Deactivated += delegate { SafeClose(); };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) SafeClose();
            };
        }

        private void RebuildTodoList()
        {
            if (_todoListPanel == null) return;
            _todoListPanel.Children.Clear();

            int total = _todos.Count;
            int done = 0;
            foreach (TodoItem t in _todos)
            {
                if (t.Done) done++;
            }

            _counterText.Text = done + "/" + total;
            bool allDone = total > 0 && done == total;
            _counterBadge.Background = allDone
                ? new SolidColorBrush(Color.FromRgb(34, 197, 94))
                : (total == 0
                    ? new SolidColorBrush(_pal.IsLight ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(45, 255, 255, 255))
                    : _pal.Accent);
            _counterText.Foreground = (total == 0) ? _pal.SubFg : Brushes.White;
            _clearDoneBtn.Visibility = done > 0 ? Visibility.Visible : Visibility.Collapsed;

            if (total == 0)
            {
                _todoListPanel.Children.Add(new TextBlock
                {
                    Text = "Nenhum lembrete por aqui.\nDigite acima e aperte Enter.",
                    FontSize = 11.5,
                    Foreground = _pal.SubFg,
                    Opacity = 0.72,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(8, 28, 8, 8)
                });
                return;
            }

            foreach (TodoItem item in _todos)
            {
                TodoItem current = item;

                Border row = new Border
                {
                    Background = _pal.CardBg,
                    BorderBrush = _pal.Divider,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 6, 6, 6),
                    Margin = new Thickness(0, 0, 0, 5)
                };

                Grid g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });

                // Circular checkbox
                Border check = new Border
                {
                    Width = 16,
                    Height = 16,
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1.4),
                    BorderBrush = current.Done
                        ? new SolidColorBrush(Color.FromRgb(34, 197, 94))
                        : _pal.SubFg,
                    Background = current.Done
                        ? new SolidColorBrush(Color.FromRgb(34, 197, 94))
                        : Brushes.Transparent,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Cursor = Cursors.Hand
                };
                if (current.Done)
                {
                    check.Child = new TextBlock
                    {
                        Text = "✓",
                        FontSize = 10,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, -1, 0, 0)
                    };
                }
                check.MouseLeftButtonUp += delegate
                {
                    current.Done = !current.Done;
                    TodoStore.Save(_todos);
                    RebuildTodoList();
                };
                Grid.SetColumn(check, 0);
                g.Children.Add(check);

                // Text (click also toggles done)
                TextBlock txt = new TextBlock
                {
                    Text = current.Text,
                    FontSize = 12,
                    Foreground = current.Done ? _pal.SubFg : _pal.Fg,
                    Opacity = current.Done ? 0.65 : 1.0,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand
                };
                if (current.Done)
                {
                    txt.TextDecorations = TextDecorations.Strikethrough;
                }
                txt.MouseLeftButtonUp += delegate
                {
                    current.Done = !current.Done;
                    TodoStore.Save(_todos);
                    RebuildTodoList();
                };
                Grid.SetColumn(txt, 1);
                g.Children.Add(txt);

                // Delete button
                Border delBtn = new Border
                {
                    Width = 20,
                    Height = 20,
                    CornerRadius = new CornerRadius(5),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Opacity = 0.55,
                    ToolTip = "Remover",
                    Child = new TextBlock
                    {
                        Text = "×",
                        FontSize = 14,
                        Foreground = _pal.SubFg,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, -2, 0, 0)
                    }
                };
                delBtn.MouseEnter += delegate
                {
                    delBtn.Opacity = 1.0;
                    delBtn.Background = new SolidColorBrush(Color.FromArgb(60, 239, 68, 68));
                    ((TextBlock)delBtn.Child).Foreground = Brushes.White;
                };
                delBtn.MouseLeave += delegate
                {
                    delBtn.Opacity = 0.55;
                    delBtn.Background = Brushes.Transparent;
                    ((TextBlock)delBtn.Child).Foreground = _pal.SubFg;
                };
                delBtn.MouseLeftButtonUp += delegate
                {
                    _todos.Remove(current);
                    TodoStore.Save(_todos);
                    RebuildTodoList();
                };
                Grid.SetColumn(delBtn, 2);
                g.Children.Add(delBtn);

                row.Child = g;
                _todoListPanel.Children.Add(row);
            }
        }

        private UIElement BuildMonthGrid(DateTime now, Brush fg, Brush sub)
        {
            Grid grid = new Grid();
            for (int c = 0; c < 7; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            string[] days = new string[] { "D", "S", "T", "Q", "Q", "S", "S" };
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(24) });
            for (int c = 0; c < 7; c++)
            {
                TextBlock h = new TextBlock
                {
                    Text = days[c],
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = sub,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetRow(h, 0);
                Grid.SetColumn(h, c);
                grid.Children.Add(h);
            }

            DateTime first = new DateTime(now.Year, now.Month, 1);
            int startCol = (int)first.DayOfWeek;
            int daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
            int row = 1;
            int col = startCol;
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });

            for (int d = 1; d <= daysInMonth; d++)
            {
                bool isToday = (d == now.Day);
                Border cell = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(13),
                    Background = isToday ? new SolidColorBrush(Color.FromRgb(56, 130, 246)) : Brushes.Transparent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                TextBlock num = new TextBlock
                {
                    Text = d.ToString(),
                    FontSize = 12,
                    FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = isToday ? Brushes.White : fg,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                cell.Child = num;

                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, col);
                grid.Children.Add(cell);

                col++;
                if (col == 7 && d < daysInMonth)
                {
                    col = 0;
                    row++;
                    grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
                }
            }

            return grid;
        }
    }

    public class ControlCenterPopupWindow : Window
    {
        private bool _isClosing = false;

        public void SafeClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try { Close(); } catch { }
            }));
        }

        private readonly DockConfig _config;
        private readonly DockWindow _dock;
        private readonly Brush _cardBrush;
        private readonly Brush _hoverBrush;
        private readonly Brush _fgBrush;
        private readonly Brush _subBrush;
        private readonly Brush _accentBrush;

        private readonly Border _wifiTile;
        private readonly ContentControl _wifiIconWrap;
        private readonly TextBlock _wifiTitle;
        private readonly TextBlock _wifiSubtitle;
        private readonly Border _wifiDrawer;
        private readonly StackPanel _wifiListPanel;
        private bool _wifiOn = true;

        private readonly Border _btTile;
        private readonly ContentControl _btIconWrap;
        private readonly TextBlock _btTitle;
        private readonly TextBlock _btSubtitle;
        private readonly Border _btDrawer;
        private readonly StackPanel _btListPanel;
        private bool _btOn = true;

        private readonly Border _audioDrawer;
        private readonly StackPanel _audioListPanel;
        private readonly Border _mixerDrawer;
        private readonly StackPanel _mixerListPanel;
        private readonly Border _powerDrawer;
        private readonly TextBlock _audioDeviceLabel;
        private readonly Slider _volSlider;
        private readonly TextBlock _volPctText;
        private readonly Button _muteBtn;

        private readonly Image _mediaThumb;
        private readonly Border _mediaThumbPlaceholder;
        private readonly TextBlock _mediaTitle;
        private readonly TextBlock _mediaArtist;
        private readonly Button _playPauseBtn;
        private bool _mediaIsPlaying = false;

        private readonly StackPanel _notifListPanel;
        private readonly TextBlock _notifCountBadge;
        private readonly Button _notifClearBtn;
        private List<NotificationItemInfo> _currentNotifications = new List<NotificationItemInfo>();

        public ControlCenterPopupWindow(DockConfig config, DockWindow dock, double rightX, double topY)
        {
            _config = config;
            _dock = dock;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 356;
            MaxHeight = SystemParameters.PrimaryScreenHeight - 80;
            SizeToContent = SizeToContent.Height;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            ThemePalette pal = ThemePalette.Get(config.Theme);
            VectorIcons.ApplyModernScrollBar(this, pal.IsLight);
            Brush bgBrush = pal.PopupBg;
            _cardBrush = pal.CardBg;
            _hoverBrush = pal.HoverBg;
            Brush borderBrush = pal.PopupBorder;
            _fgBrush = pal.Fg;
            _subBrush = pal.SubFg;
            _accentBrush = pal.Accent;

            // Keep DropShadowEffect on a sibling layer so WPF never rasterizes/blurs child text
            Grid shellWrap = new Grid { Margin = new Thickness(8) };
            Border shellShadow = new Border
            {
                Background = bgBrush,
                CornerRadius = new CornerRadius(16),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 6, Opacity = 0.5 }
            };
            Border shell = new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(14)
            };
            shellWrap.Children.Add(shellShadow);
            shellWrap.Children.Add(shell);

            ScrollViewer scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel root = new StackPanel();

            // 1. ROW: Split Wi-Fi & Bluetooth tiles (left = toggle ON/OFF, right chevron = expand full list)
            Grid topTiles = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            topTiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topTiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            topTiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _wifiTile = CreateSplitRadioTile(
                "Wi-Fi", "Verificando...",
                out _wifiIconWrap, out _wifiTitle, out _wifiSubtitle,
                delegate { ToggleWifiRadio(); },
                delegate { ToggleDrawer(_wifiDrawer, delegate { LoadWifiAsync(true); }); });
            Grid.SetColumn(_wifiTile, 0);
            topTiles.Children.Add(_wifiTile);

            _btTile = CreateSplitRadioTile(
                "Bluetooth", "Verificando...",
                out _btIconWrap, out _btTitle, out _btSubtitle,
                delegate { ToggleBluetoothRadio(); },
                delegate { ToggleDrawer(_btDrawer, delegate { LoadBluetoothAsync(false); }); });
            Grid.SetColumn(_btTile, 2);
            topTiles.Children.Add(_btTile);

            root.Children.Add(topTiles);

            // Expandable Wi-Fi drawer
            _wifiListPanel = new StackPanel();
            _wifiDrawer = CreateDrawerContainer("Redes Wi-Fi disponíveis", _wifiListPanel, "Buscar redes", delegate { LoadWifiAsync(true); }, "Configurações de Wi-Fi", "ms-settings:network-wifi");
            root.Children.Add(_wifiDrawer);

            // Expandable Bluetooth drawer
            _btListPanel = new StackPanel();
            _btDrawer = CreateDrawerContainer("Dispositivos Bluetooth", _btListPanel, "Buscar próximos", delegate { LoadBluetoothAsync(true); }, "+ Parear novo dispositivo", "ms-settings:bluetooth");
            root.Children.Add(_btDrawer);

            // 1.5 ROW: Screen Brightness Card (slider + mouse wheel)
            int curBrightness = BrightnessService.GetBrightness();
            if (curBrightness >= 0)
            {
                Border brightCard = new Border
                {
                    Background = _cardBrush,
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                StackPanel brightStack = new StackPanel();
                DockPanel brightHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
                TextBlock brightTitle = new TextBlock
                {
                    Text = "Brilho",
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = _fgBrush
                };
                TextBlock brightPctText = new TextBlock
                {
                    Text = curBrightness + "%",
                    FontSize = 12,
                    Foreground = _subBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                DockPanel.SetDock(brightPctText, Dock.Right);
                brightHeader.Children.Add(brightPctText);
                brightHeader.Children.Add(brightTitle);
                brightStack.Children.Add(brightHeader);

                DockPanel brightRow = new DockPanel();
                Border sunIconWrap = new Border
                {
                    Padding = new Thickness(3),
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = VectorIcons.CreateSunLevelIcon(_fgBrush, curBrightness)
                };
                Slider brightSlider = new Slider
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = curBrightness,
                    VerticalAlignment = VerticalAlignment.Center
                };
                brightSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    int val = (int)Math.Round(e.NewValue);
                    brightPctText.Text = val + "%";
                    sunIconWrap.Child = VectorIcons.CreateSunLevelIcon(_fgBrush, e.NewValue);
                    ThreadPool.QueueUserWorkItem(delegate { BrightnessService.SetBrightness(val); });
                };

                DockPanel.SetDock(sunIconWrap, Dock.Left);
                brightRow.Children.Add(sunIconWrap);
                brightRow.Children.Add(brightSlider);
                brightStack.Children.Add(brightRow);

                brightCard.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
                {
                    e.Handled = true;
                    double delta = e.Delta > 0 ? 5.0 : -5.0;
                    brightSlider.Value = Math.Max(0.0, Math.Min(100.0, brightSlider.Value + delta));
                };

                brightCard.Child = brightStack;
                root.Children.Add(brightCard);
            }

            // 2. ROW: Sound Card (Volume slider + Output Device switcher)
            Border volCard = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel volStack = new StackPanel();
            DockPanel volHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            float curVol = AudioDeviceService.GetVolume();
            bool curMute = AudioDeviceService.GetMute();

            StackPanel volTitleCol = new StackPanel { Cursor = Cursors.Hand };
            volTitleCol.Children.Add(new TextBlock
            {
                Text = "Som",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush
            });
            _audioDeviceLabel = new TextBlock
            {
                Text = "Carregando saída de áudio... ▾",
                FontSize = 11,
                Foreground = _subBrush,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 225
            };
            volTitleCol.Children.Add(_audioDeviceLabel);
            volTitleCol.MouseLeftButtonUp += delegate { ToggleDrawer(_audioDrawer, LoadAudioDevices); };

            StackPanel volRightHdr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button mixerBtn = new Button
            {
                Content = "Mixer ▾",
                FontSize = 11,
                Foreground = _accentBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Controlar volume de cada aplicativo"
            };
            mixerBtn.Click += delegate { ToggleDrawer(_mixerDrawer, LoadAppMixer); };

            _volPctText = new TextBlock
            {
                Text = curMute ? "Mudo" : (Math.Round(curVol * 100) + "%"),
                FontSize = 12,
                Foreground = _subBrush,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            volRightHdr.Children.Add(mixerBtn);
            volRightHdr.Children.Add(_volPctText);
            DockPanel.SetDock(volRightHdr, Dock.Right);
            volHeader.Children.Add(volRightHdr);
            volHeader.Children.Add(volTitleCol);
            volStack.Children.Add(volHeader);

            DockPanel volRow = new DockPanel();
            int lastVolTier = VectorIcons.GetVolumeTier(Math.Round(curVol * 100), curMute);
            _muteBtn = new Button
            {
                Content = VectorIcons.CreateVolumeLevelIcon(_fgBrush, Math.Round(curVol * 100), curMute),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = "Silenciar / Ativar som"
            };
            _volSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = Math.Round(curVol * 100),
                VerticalAlignment = VerticalAlignment.Center
            };

            _muteBtn.Click += delegate
            {
                bool nextMute = !AudioDeviceService.GetMute();
                AudioDeviceService.SetMute(nextMute);
                _muteBtn.Content = VectorIcons.CreateVolumeLevelIcon(_fgBrush, _volSlider.Value, nextMute);
                lastVolTier = VectorIcons.GetVolumeTier(_volSlider.Value, nextMute);
                VectorIcons.PulseIconScale(_muteBtn);
                _volPctText.Text = nextMute ? "Mudo" : (Math.Round(_volSlider.Value) + "%");
            };

            _volSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                AudioDeviceService.SetMute(false);
                AudioDeviceService.SetVolume((float)(e.NewValue / 100.0));
                int newTier = VectorIcons.GetVolumeTier(e.NewValue, false);
                _muteBtn.Content = VectorIcons.CreateVolumeLevelIcon(_fgBrush, e.NewValue, false);
                if (newTier != lastVolTier)
                {
                    lastVolTier = newTier;
                    VectorIcons.PulseIconScale(_muteBtn);
                }
                _volPctText.Text = Math.Round(e.NewValue) + "%";
            };

            DockPanel.SetDock(_muteBtn, Dock.Left);
            volRow.Children.Add(_muteBtn);
            volRow.Children.Add(_volSlider);
            volStack.Children.Add(volRow);

            // Expandable audio output list inside the Sound card
            _audioListPanel = new StackPanel();
            _audioDrawer = new Border
            {
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 10, 0, 0),
                Padding = new Thickness(0, 8, 0, 0),
                BorderThickness = new Thickness(0, 1, 0, 0),
                BorderBrush = new SolidColorBrush(Color.FromArgb(35, 180, 190, 210)),
                Child = _audioListPanel
            };
            volStack.Children.Add(_audioDrawer);

            // Expandable per-app volume mixer inside the Sound card
            _mixerListPanel = new StackPanel();
            ScrollViewer mixerScroll = new ScrollViewer
            {
                MaxHeight = 190,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _mixerListPanel
            };
            _mixerDrawer = new Border
            {
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 10, 0, 0),
                Padding = new Thickness(0, 8, 0, 0),
                BorderThickness = new Thickness(0, 1, 0, 0),
                BorderBrush = new SolidColorBrush(Color.FromArgb(35, 180, 190, 210)),
                Child = mixerScroll
            };
            volStack.Children.Add(_mixerDrawer);

            volCard.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                if (_mixerDrawer != null && _mixerDrawer.Visibility == Visibility.Visible && _mixerDrawer.IsMouseOver)
                    return;
                e.Handled = true;
                double delta = e.Delta > 0 ? 4.0 : -4.0;
                double nextVal = Math.Max(0.0, Math.Min(100.0, _volSlider.Value + delta));
                _volSlider.Value = nextVal;
            };

            volCard.Child = volStack;
            root.Children.Add(volCard);

            // 3. ROW: Rich Media Preview Card
            Border mediaCard = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            DockPanel mediaLayout = new DockPanel();

            // Thumbnail preview (left)
            _mediaThumb = new Image { Width = 44, Height = 44, Stretch = Stretch.UniformToFill };
            _mediaThumbPlaceholder = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Background = new SolidColorBrush(Color.FromArgb(45, 120, 140, 180)),
                Margin = new Thickness(0, 0, 10, 0),
                Child = VectorIcons.CreatePathIcon("M9,18 V5 L21,3 V16 M9,18 A3,3 0 1,1 3,18 A3,3 0 1,1 9,18 M21,16 A3,3 0 1,1 15,16 A3,3 0 1,1 21,16", 18, _subBrush, true)
            };
            DockPanel.SetDock(_mediaThumbPlaceholder, Dock.Left);

            // Controls (right)
            StackPanel mediaBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            mediaBtns.Children.Add(CreateSmallIconBtn("M19,5 L9,12 L19,19 Z M5,5 H7 V19 H5 Z", _fgBrush, "Anterior", delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaService.PreviousTrack(); Thread.Sleep(250); LoadMediaAsync(); });
            }));
            _playPauseBtn = CreateSmallIconBtn("M6,4 L18,12 L6,20 Z", _fgBrush, "Reproduzir / Pausar", delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaService.TogglePlayPause(); Thread.Sleep(200); LoadMediaAsync(); });
            });
            mediaBtns.Children.Add(_playPauseBtn);
            mediaBtns.Children.Add(CreateSmallIconBtn("M5,5 L15,12 L5,19 Z M17,5 H19 V19 H17 Z", _fgBrush, "Próxima", delegate
            {
                ThreadPool.QueueUserWorkItem(delegate { MediaService.NextTrack(); Thread.Sleep(250); LoadMediaAsync(); });
            }));
            DockPanel.SetDock(mediaBtns, Dock.Right);

            // Title & artist (center)
            StackPanel mediaText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            _mediaTitle = new TextBlock
            {
                Text = "Nenhuma mídia ativa",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _mediaArtist = new TextBlock
            {
                Text = "Reproduza áudio ou vídeo",
                FontSize = 11,
                Foreground = _subBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            mediaText.Children.Add(_mediaTitle);
            mediaText.Children.Add(_mediaArtist);

            mediaLayout.Children.Add(_mediaThumbPlaceholder);
            mediaLayout.Children.Add(mediaBtns);
            mediaLayout.Children.Add(mediaText);
            mediaCard.Child = mediaLayout;
            root.Children.Add(mediaCard);

            // 4. ROW: Battery + Battery Saver (Economia de Bateria / Energia)
            System.Windows.Forms.PowerStatus power = System.Windows.Forms.SystemInformation.PowerStatus;
            bool hasBattery = (power.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) == 0;
            bool ecoState = BatterySaverService.IsEnabled();

            Border batCard = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            DockPanel batRow = new DockPanel();

            // Right side: interactive Battery Saver ("Economia") toggle pill
            ContentControl ecoLeafHost = new ContentControl
            {
                Width = 15,
                Height = 15,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock ecoBtnText = new TextBlock
            {
                Text = "Economia",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel ecoBtnInner = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            ecoBtnInner.Children.Add(ecoLeafHost);
            ecoBtnInner.Children.Add(ecoBtnText);

            Border ecoBtn = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(8, 0, 0, 0),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Ativar ou desativar o modo Economia de Bateria",
                Child = ecoBtnInner
            };
            DockPanel.SetDock(ecoBtn, Dock.Right);
            batRow.Children.Add(ecoBtn);

            // Left side: Battery icon + percentage + status (click opens Windows Power & Battery settings)
            Border batLeftHit = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "Abrir configurações de Energia e Bateria do Windows"
            };
            DockPanel batInfo = new DockPanel();
            ContentControl batIconHost = new ContentControl
            {
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(batIconHost, Dock.Left);
            batInfo.Children.Add(batIconHost);

            int batPct = hasBattery ? (int)Math.Round(power.BatteryLifePercent * 100) : 100;
            bool batCharging = hasBattery && (power.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online);
            string baseBatStatus;
            if (hasBattery)
            {
                baseBatStatus = batCharging ? "Conectado (carregando)" : "Na bateria";
                if (!batCharging && power.BatteryLifeRemaining > 0)
                {
                    TimeSpan ts = TimeSpan.FromSeconds(power.BatteryLifeRemaining);
                    baseBatStatus = string.Format("{0}h {1}min restantes", (int)ts.TotalHours, ts.Minutes);
                }
            }
            else
            {
                baseBatStatus = "Modo de eficiência energética do sistema";
            }

            StackPanel batTexts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            TextBlock batTitleTxt = new TextBlock
            {
                Text = hasBattery ? ("Bateria — " + batPct + "%") : "Economia de Energia",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            TextBlock batSubTxt = new TextBlock
            {
                FontSize = 11,
                Foreground = _subBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            batTexts.Children.Add(batTitleTxt);
            batTexts.Children.Add(batSubTxt);
            batInfo.Children.Add(batTexts);
            batLeftHit.Child = batInfo;
            batLeftHit.MouseLeftButtonUp += delegate { SafeClose(); OpenUri("ms-settings:powersleep"); };
            batRow.Children.Add(batLeftHit);

            Brush ecoActiveBg = new SolidColorBrush(Color.FromRgb(217, 119, 6));
            Brush ecoActiveHoverBg = new SolidColorBrush(Color.FromRgb(245, 158, 11));
            Brush ecoActiveBorder = new SolidColorBrush(Color.FromArgb(190, 251, 191, 36));
            Brush ecoOffBg = new SolidColorBrush(pal.IsLight ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(28, 255, 255, 255));
            Brush ecoOffHoverBg = _hoverBrush;
            Brush ecoOffBorder = new SolidColorBrush(pal.IsLight ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(45, 255, 255, 255));
            Brush ecoAmberText = new SolidColorBrush(pal.IsLight ? Color.FromRgb(180, 83, 9) : Color.FromRgb(251, 191, 36));

            Action refreshEcoVisual = delegate
            {
                Brush leafBrush = ecoState ? Brushes.White : _fgBrush;
                ecoLeafHost.Content = VectorIcons.CreateLeafIcon(leafBrush);
                ecoBtnText.Foreground = ecoState ? Brushes.White : _fgBrush;
                ecoBtn.Background = ecoState
                    ? (ecoBtn.IsMouseOver ? ecoActiveHoverBg : ecoActiveBg)
                    : (ecoBtn.IsMouseOver ? ecoOffHoverBg : ecoOffBg);
                ecoBtn.BorderBrush = ecoState ? ecoActiveBorder : ecoOffBorder;

                batIconHost.Content = hasBattery
                    ? VectorIcons.CreateBatteryIcon(_fgBrush, batPct, batCharging, ecoState)
                    : VectorIcons.CreateLeafIcon(ecoState ? ecoAmberText : _fgBrush);

                if (hasBattery)
                {
                    batSubTxt.Text = ecoState ? ("Economia ativa · " + baseBatStatus) : baseBatStatus;
                }
                else
                {
                    batSubTxt.Text = ecoState ? "Ativada · Reduzindo uso em segundo plano" : baseBatStatus;
                }
                batSubTxt.Foreground = ecoState ? ecoAmberText : _subBrush;
            };

            refreshEcoVisual();

            ecoBtn.MouseEnter += delegate
            {
                ecoBtn.Background = ecoState ? ecoActiveHoverBg : ecoOffHoverBg;
            };
            ecoBtn.MouseLeave += delegate
            {
                ecoBtn.Background = ecoState ? ecoActiveBg : ecoOffBg;
            };

            bool ecoToggling = false;
            ecoBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (ecoToggling) return;
                ecoToggling = true;
                bool targetState = !ecoState;
                ecoState = targetState;
                refreshEcoVisual();
                VectorIcons.PulseIconScale(ecoBtn);

                ThreadPool.QueueUserWorkItem(delegate
                {
                    bool ok = BatterySaverService.SetEnabled(targetState);
                    bool actual = ok ? targetState : BatterySaverService.IsEnabled();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ecoToggling = false;
                        if (!IsLoaded) return;
                        ecoState = actual;
                        refreshEcoVisual();
                    }));
                });
            };

            batCard.Child = batRow;
            root.Children.Add(batCard);

            // 5. Expandable Power Options Drawer
            _powerDrawer = BuildPowerDrawer();
            root.Children.Add(_powerDrawer);

            // 6. Footer buttons (MyDock Settings, Windows Settings, Power)
            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

            Button myDockBtn = CreateFooterBtn("Config. MyDock", _cardBrush, _fgBrush, delegate { SafeClose(); _dock.OpenSettings(); });
            Button winCfgBtn = CreateFooterBtn("Config. Windows", _cardBrush, _fgBrush, delegate { SafeClose(); OpenUri("ms-settings:"); });

            Brush powerDangerFg = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            Border powerBtn = new Border
            {
                Height = 32,
                Background = _cardBrush,
                CornerRadius = new CornerRadius(10),
                Cursor = Cursors.Hand,
                ToolTip = "Energia (Desligar, Reiniciar, Suspender, Bloquear)",
                Child = VectorIcons.CreatePowerIcon(powerDangerFg)
            };
            powerBtn.MouseEnter += delegate { powerBtn.Background = new SolidColorBrush(Color.FromArgb(65, 239, 68, 68)); };
            powerBtn.MouseLeave += delegate { powerBtn.Background = _cardBrush; };
            powerBtn.MouseLeftButtonUp += delegate { ToggleDrawer(_powerDrawer, delegate { }); };

            Grid.SetColumn(myDockBtn, 0);
            Grid.SetColumn(winCfgBtn, 2);
            Grid.SetColumn(powerBtn, 4);
            footer.Children.Add(myDockBtn);
            footer.Children.Add(winCfgBtn);
            footer.Children.Add(powerBtn);
            root.Children.Add(footer);

            scroller.Content = root;
            shell.Child = scroller;

            // SECOND CARD BELOW CONTROL CENTER: Notifications Card
            StackPanel notifRoot = new StackPanel();
            DockPanel notifHeader = new DockPanel { Margin = new Thickness(2, 0, 2, 8) };

            StackPanel notifRightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _notifClearBtn = new Button
            {
                Content = "Limpar",
                FontSize = 11,
                Foreground = _accentBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            _notifClearBtn.Click += delegate
            {
                List<NotificationItemInfo> snapshot = new List<NotificationItemInfo>(_currentNotifications);
                _currentNotifications.Clear();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    NotificationService.ClearAll(snapshot);
                    Thread.Sleep(150);
                    Dispatcher.BeginInvoke(new Action(delegate { LoadNotificationsAsync(); }));
                });
            };

            Button openWinNotifBtn = new Button
            {
                Content = "Win+N",
                FontSize = 11,
                Foreground = _subBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                ToolTip = "Abrir Central de Notificações do Windows"
            };
            openWinNotifBtn.Click += delegate
            {
                SafeClose();
                Win32Interop.SendWinCombo(0x4E /* N */);
            };

            notifRightBtns.Children.Add(_notifClearBtn);
            notifRightBtns.Children.Add(openWinNotifBtn);
            DockPanel.SetDock(notifRightBtns, Dock.Right);
            notifHeader.Children.Add(notifRightBtns);

            StackPanel notifLeftHdr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border bellWrap = new Border { Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center, Child = VectorIcons.CreateBellIcon(_fgBrush) };
            TextBlock notifTitle = new TextBlock
            {
                Text = "Notificações",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            _notifCountBadge = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = _subBrush,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            notifLeftHdr.Children.Add(bellWrap);
            notifLeftHdr.Children.Add(notifTitle);
            notifLeftHdr.Children.Add(_notifCountBadge);
            notifHeader.Children.Add(notifLeftHdr);
            notifRoot.Children.Add(notifHeader);

            _notifListPanel = new StackPanel();
            ScrollViewer notifScroll = new ScrollViewer
            {
                MaxHeight = 195,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _notifListPanel
            };
            notifRoot.Children.Add(notifScroll);

            // Keep DropShadowEffect on a sibling layer so notifications text stays 100% sharp
            Grid notifWrap = new Grid { Margin = new Thickness(8, 0, 8, 8) };
            Border notifShadow = new Border
            {
                Background = bgBrush,
                CornerRadius = new CornerRadius(16),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 6, Opacity = 0.5 }
            };
            Border notifShell = new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(14, 12, 14, 12),
                Child = notifRoot
            };
            notifWrap.Children.Add(notifShadow);
            notifWrap.Children.Add(notifShell);

            StackPanel outerStack = new StackPanel();
            outerStack.Children.Add(shellWrap);
            outerStack.Children.Add(notifWrap);
            Content = outerStack;

            Loaded += delegate
            {
                Left = VectorIcons.ClampPopupLeft(_config, this, rightX - ActualWidth);
                Top = topY + 4;
                if (ThemePalette.IsLiquidTheme(_config.Theme))
                {
                    double cardW = Math.Max(200, ActualWidth - 16);
                    double topCardH = Math.Max(120, shellWrap.ActualHeight);
                    double botCardH = Math.Max(80, notifWrap.ActualHeight);
                    shellShadow.Background = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0));
                    notifShadow.Background = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0));
                    VectorIcons.AttachLiquidBackdrop(shellWrap, this, _config, 16, Left + 8, Top + 8, cardW, topCardH);
                    VectorIcons.AttachLiquidBackdrop(notifWrap, this, _config, 16, Left + 8, Top + 8 + topCardH + 8, cardW, botCardH);
                }
                Activate();
                VectorIcons.AnimatePopupEntrance(outerStack);
                LoadInitialHeaderInfo();
                LoadMediaAsync();
                LoadNotificationsAsync();
            };

            Closing += delegate { _isClosing = true; };
            Deactivated += delegate { SafeClose(); };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) SafeClose();
            };
        }

        private void ToggleDrawer(Border drawer, Action loadAction)
        {
            bool willOpen = drawer.Visibility != Visibility.Visible || (drawer.Tag as string) == "closed";

            if (_wifiDrawer != drawer) VectorIcons.AnimateDrawerClose(_wifiDrawer);
            if (_btDrawer != drawer) VectorIcons.AnimateDrawerClose(_btDrawer);
            if (_audioDrawer != drawer) VectorIcons.AnimateDrawerClose(_audioDrawer);
            if (_mixerDrawer != drawer) VectorIcons.AnimateDrawerClose(_mixerDrawer);
            if (_powerDrawer != drawer) VectorIcons.AnimateDrawerClose(_powerDrawer);

            if (willOpen)
            {
                VectorIcons.AnimateDrawerOpen(drawer);
                loadAction();
            }
            else
            {
                VectorIcons.AnimateDrawerClose(drawer);
            }
        }

        private Border BuildPowerDrawer()
        {
            Border container = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 10, 10, 8),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "Opções de Energia",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                Margin = new Thickness(6, 0, 0, 6)
            });

            Brush dangerFg = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            Brush dangerHover = new SolidColorBrush(Color.FromArgb(55, 239, 68, 68));

            sp.Children.Add(CreatePowerRow(
                VectorIcons.CreatePathIcon("M7,11 V7 A5,5 0 0,1 17,7 V11 M5,11 H19 V20 H5 Z", 14, _fgBrush, true),
                "Bloquear", _fgBrush, _hoverBrush,
                delegate
                {
                    SafeClose();
                    try { Process.Start("rundll32.exe", "user32.dll,LockWorkStation"); } catch { }
                }));

            sp.Children.Add(CreatePowerRow(
                VectorIcons.CreatePathIcon("M21,12.8 A9,9 0 1,1 11.2,3 A7,7 0 0,0 21,12.8 Z", 14, _fgBrush, true),
                "Suspender", _fgBrush, _hoverBrush,
                delegate
                {
                    SafeClose();
                    try { System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false); } catch { }
                }));

            sp.Children.Add(CreatePowerRow(
                VectorIcons.CreatePathIcon("M12,2 V6 M12,18 V22 M4.9,4.9 L7.8,7.8 M16.2,16.2 L19.1,19.1 M2,12 H6 M18,12 H22 M4.9,19.1 L7.8,16.2 M16.2,7.8 L19.1,4.9", 14, _fgBrush, true),
                "Hibernar", _fgBrush, _hoverBrush,
                delegate
                {
                    SafeClose();
                    try { System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Hibernate, false, false); } catch { }
                }));

            sp.Children.Add(CreatePowerRow(
                VectorIcons.CreatePathIcon("M9,21 H5 A2,2 0 0,1 3,19 V5 A2,2 0 0,1 5,3 H9 M16,17 L21,12 L16,7 M21,12 H9", 14, _fgBrush, true),
                "Sair da conta", _fgBrush, _hoverBrush,
                delegate
                {
                    SafeClose();
                    Win32Interop.SetTaskbarVisibility(true);
                    try { Process.Start(new ProcessStartInfo("shutdown", "/l") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
                }));

            sp.Children.Add(CreatePowerRow(
                VectorIcons.CreatePathIcon("M21,12 A9,9 0 1,1 18.4,5.6 M21,4 V9 H16", 14, _fgBrush, true),
                "Reiniciar", _fgBrush, _hoverBrush,
                delegate
                {
                    SafeClose();
                    Win32Interop.SetTaskbarVisibility(true);
                    try { Process.Start(new ProcessStartInfo("shutdown", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
                }));

            sp.Children.Add(CreatePowerRow(
                VectorIcons.CreatePowerIcon(dangerFg),
                "Desligar", dangerFg, dangerHover,
                delegate
                {
                    SafeClose();
                    Win32Interop.SetTaskbarVisibility(true);
                    try { Process.Start(new ProcessStartInfo("shutdown", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
                }));

            container.Child = sp;
            return container;
        }

        private Border CreatePowerRow(UIElement icon, string text, Brush fg, Brush hoverBg, Action onClick)
        {
            Border row = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 7, 8, 7),
                Margin = new Thickness(0, 1, 0, 1),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            DockPanel dp = new DockPanel();
            Border iconWrap = new Border
            {
                Width = 18,
                Height = 18,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = icon
            };
            DockPanel.SetDock(iconWrap, Dock.Left);
            TextBlock lbl = new TextBlock
            {
                Text = text,
                FontSize = 12.5,
                Foreground = fg,
                VerticalAlignment = VerticalAlignment.Center
            };
            dp.Children.Add(iconWrap);
            dp.Children.Add(lbl);
            row.Child = dp;
            row.MouseEnter += delegate { row.Background = hoverBg; };
            row.MouseLeave += delegate { row.Background = Brushes.Transparent; };
            row.MouseLeftButtonUp += delegate { onClick(); };
            return row;
        }

        private Border CreateSplitRadioTile(
            string title, string subtitle,
            out ContentControl iconHost, out TextBlock titleBlock, out TextBlock subtitleBlock,
            Action onTogglePower, Action onExpandList)
        {
            Border b = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(0)
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });

            // Left clickable area: toggle radio ON/OFF
            Border leftArea = new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(10, 10, 6, 10),
                Cursor = Cursors.Hand,
                ToolTip = "Clique para ligar ou desligar " + title
            };
            DockPanel dp = new DockPanel();
            iconHost = new ContentControl
            {
                Width = 22,
                Height = 22,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(iconHost, Dock.Left);

            StackPanel texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleBlock = new TextBlock { Text = title, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = _fgBrush, TextTrimming = TextTrimming.CharacterEllipsis };
            subtitleBlock = new TextBlock { Text = subtitle, FontSize = 10.5, Foreground = _subBrush, TextTrimming = TextTrimming.CharacterEllipsis };
            texts.Children.Add(titleBlock);
            texts.Children.Add(subtitleBlock);

            dp.Children.Add(iconHost);
            dp.Children.Add(texts);
            leftArea.Child = dp;
            leftArea.MouseLeftButtonUp += delegate { onTogglePower(); };
            Grid.SetColumn(leftArea, 0);

            // Subtle vertical divider
            Border div = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)),
                Margin = new Thickness(0, 8, 0, 8)
            };
            Grid.SetColumn(div, 1);

            // Right clickable chevron: open full list
            Border rightArea = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "Ver opções de " + title,
                Child = new TextBlock
                {
                    Text = "›",
                    FontSize = 18,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, -2, 0, 0)
                }
            };
            rightArea.MouseLeftButtonUp += delegate { onExpandList(); };
            Grid.SetColumn(rightArea, 2);

            g.Children.Add(leftArea);
            g.Children.Add(div);
            g.Children.Add(rightArea);
            b.Child = g;
            return b;
        }

        private void UpdateRadioTileVisuals(string connectedSsid)
        {
            // Wi-Fi tile
            _wifiTile.Background = _wifiOn ? _accentBrush : _cardBrush;
            Brush wFg = _wifiOn ? Brushes.White : _fgBrush;
            Brush wSub = _wifiOn ? new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)) : _subBrush;
            _wifiIconWrap.Content = VectorIcons.CreateWifiIcon(wFg, _wifiOn);
            _wifiTitle.Foreground = wFg;
            _wifiSubtitle.Foreground = wSub;
            _wifiSubtitle.Text = !_wifiOn ? "Desligado" : (!string.IsNullOrEmpty(connectedSsid) ? connectedSsid : "Ligado");

            // Bluetooth tile
            _btTile.Background = _btOn ? _accentBrush : _cardBrush;
            Brush bFg = _btOn ? Brushes.White : _fgBrush;
            Brush bSub = _btOn ? new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)) : _subBrush;
            _btIconWrap.Content = VectorIcons.CreatePathIcon("M7,7 L17,17 L12,21 V3 L17,7 L7,17", 15, bFg, true);
            _btTitle.Foreground = bFg;
            _btSubtitle.Foreground = bSub;
            _btSubtitle.Text = _btOn ? "Ligado" : "Desligado";
        }

        private void ToggleWifiRadio()
        {
            bool target = !_wifiOn;
            _wifiSubtitle.Text = target ? "Ligando..." : "Desligando...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                RadioService.SetRadioState(Windows.Devices.Radios.RadioKind.WiFi, target);
                Thread.Sleep(600);
                bool nowOn = RadioService.IsRadioOn(Windows.Devices.Radios.RadioKind.WiFi);
                string ssid = nowOn ? WifiService.GetConnectedSsid() : "";
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _wifiOn = nowOn;
                    UpdateRadioTileVisuals(ssid);
                    if (_wifiDrawer.Visibility == Visibility.Visible)
                    {
                        LoadWifiAsync(nowOn);
                    }
                }));
            });
        }

        private void ToggleBluetoothRadio()
        {
            bool target = !_btOn;
            _btSubtitle.Text = target ? "Ligando..." : "Desligando...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                RadioService.SetRadioState(Windows.Devices.Radios.RadioKind.Bluetooth, target);
                Thread.Sleep(600);
                bool nowOn = RadioService.IsRadioOn(Windows.Devices.Radios.RadioKind.Bluetooth);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _btOn = nowOn;
                    UpdateRadioTileVisuals(_wifiOn ? _wifiSubtitle.Text : "");
                    if (_btDrawer.Visibility == Visibility.Visible)
                    {
                        LoadBluetoothAsync(false);
                    }
                }));
            });
        }

        private Border CreateDrawerContainer(string title, StackPanel listPanel, string refreshText, Action onRefresh, string footerLabel, string settingsUri)
        {
            Border container = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel sp = new StackPanel();
            DockPanel header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            TextBlock titleLbl = new TextBlock
            {
                Text = title,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            Button refreshBtn = new Button
            {
                Content = refreshText,
                FontSize = 11,
                Foreground = _accentBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            refreshBtn.Click += delegate { onRefresh(); };
            DockPanel.SetDock(refreshBtn, Dock.Right);
            header.Children.Add(refreshBtn);
            header.Children.Add(titleLbl);
            sp.Children.Add(header);

            ScrollViewer listScroll = new ScrollViewer
            {
                MaxHeight = 190,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = listPanel
            };
            sp.Children.Add(listScroll);

            Button moreBtn = new Button
            {
                Content = footerLabel,
                FontSize = 11.5,
                Foreground = _accentBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 8, 0, 0),
                Cursor = Cursors.Hand
            };
            moreBtn.Click += delegate { OpenUri(settingsUri); Close(); };
            sp.Children.Add(moreBtn);

            container.Child = sp;
            return container;
        }

        private void LoadInitialHeaderInfo()
        {
            List<AudioOutputDevice> devs = AudioDeviceService.ListOutputDevices();
            foreach (AudioOutputDevice d in devs)
            {
                if (d.IsDefault)
                {
                    _audioDeviceLabel.Text = d.Name + " ▾";
                    break;
                }
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool wOn = RadioService.IsRadioOn(Windows.Devices.Radios.RadioKind.WiFi);
                bool bOn = RadioService.IsRadioOn(Windows.Devices.Radios.RadioKind.Bluetooth);
                string ssid = wOn ? WifiService.GetConnectedSsid() : "";
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _wifiOn = wOn;
                    _btOn = bOn;
                    UpdateRadioTileVisuals(ssid);
                }));
            });
        }

        private void LoadAppMixer()
        {
            _mixerListPanel.Children.Clear();
            List<AppAudioSessionInfo> sessions = AudioDeviceService.ListAppSessions();
            if (sessions.Count == 0)
            {
                _mixerListPanel.Children.Add(new TextBlock
                {
                    Text = "Nenhum aplicativo com áudio ativo.",
                    FontSize = 11.5,
                    Foreground = _subBrush,
                    Margin = new Thickness(2, 4, 2, 4)
                });
                return;
            }

            foreach (AppAudioSessionInfo sess in sessions)
            {
                AppAudioSessionInfo captured = sess;
                bool mutedState = captured.IsMuted;

                Border appCard = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(6, 6, 6, 6),
                    Margin = new Thickness(0, 2, 0, 4),
                    Background = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255))
                };

                StackPanel sp = new StackPanel();
                DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };

                TextBlock pctLbl = new TextBlock
                {
                    Text = mutedState ? "Mudo" : (Math.Round(captured.Volume * 100) + "%"),
                    FontSize = 11,
                    Foreground = _subBrush,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(pctLbl, Dock.Right);
                hdr.Children.Add(pctLbl);

                StackPanel leftInfo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                if (!captured.IsSystemSounds && !string.IsNullOrEmpty(captured.ExecutablePath))
                {
                    ImageSource ico = IconExtractor.GetIconForPath(captured.ExecutablePath, IntPtr.Zero);
                    if (ico != null)
                    {
                        Image img = new Image
                        {
                            Source = ico,
                            Width = 16,
                            Height = 16,
                            Margin = new Thickness(0, 0, 6, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                        leftInfo.Children.Add(img);
                    }
                }
                else
                {
                    Border sysIcon = new Border
                    {
                        Margin = new Thickness(0, 0, 6, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = VectorIcons.CreateVolumeIcon(_subBrush, false)
                    };
                    leftInfo.Children.Add(sysIcon);
                }

                leftInfo.Children.Add(new TextBlock
                {
                    Text = captured.Name,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = _fgBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 180
                });
                hdr.Children.Add(leftInfo);
                sp.Children.Add(hdr);

                DockPanel row = new DockPanel();
                Button appMuteBtn = new Button
                {
                    Content = VectorIcons.CreateVolumeIcon(_fgBrush, mutedState),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Padding = new Thickness(3),
                    Margin = new Thickness(0, 0, 6, 0),
                    ToolTip = "Silenciar " + captured.Name
                };
                Slider appSlider = new Slider
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = Math.Round(captured.Volume * 100),
                    VerticalAlignment = VerticalAlignment.Center
                };

                appMuteBtn.Click += delegate
                {
                    mutedState = !mutedState;
                    AudioDeviceService.SetAppVolume(captured, (float)(appSlider.Value / 100.0), mutedState);
                    appMuteBtn.Content = VectorIcons.CreateVolumeIcon(_fgBrush, mutedState);
                    pctLbl.Text = mutedState ? "Mudo" : (Math.Round(appSlider.Value) + "%");
                };

                appSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
                {
                    mutedState = false;
                    AudioDeviceService.SetAppVolume(captured, (float)(e.NewValue / 100.0), false);
                    appMuteBtn.Content = VectorIcons.CreateVolumeIcon(_fgBrush, false);
                    pctLbl.Text = Math.Round(e.NewValue) + "%";
                };

                appCard.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
                {
                    e.Handled = true;
                    double delta = e.Delta > 0 ? 4.0 : -4.0;
                    appSlider.Value = Math.Max(0.0, Math.Min(100.0, appSlider.Value + delta));
                };

                DockPanel.SetDock(appMuteBtn, Dock.Left);
                row.Children.Add(appMuteBtn);
                row.Children.Add(appSlider);
                sp.Children.Add(row);

                appCard.Child = sp;
                _mixerListPanel.Children.Add(appCard);
            }
        }

        private void LoadAudioDevices()
        {
            _audioListPanel.Children.Clear();
            List<AudioOutputDevice> devices = AudioDeviceService.ListOutputDevices();
            if (devices.Count == 0)
            {
                _audioListPanel.Children.Add(new TextBlock { Text = "Nenhuma saída encontrada", FontSize = 11.5, Foreground = _subBrush });
                return;
            }

            foreach (AudioOutputDevice dev in devices)
            {
                AudioOutputDevice captured = dev;
                Border row = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 6, 8, 6),
                    Margin = new Thickness(0, 2, 0, 2),
                    Background = captured.IsDefault ? new SolidColorBrush(Color.FromArgb(50, 56, 130, 246)) : Brushes.Transparent,
                    Cursor = Cursors.Hand
                };
                DockPanel dp = new DockPanel();
                TextBlock check = new TextBlock
                {
                    Text = captured.IsDefault ? "●" : "○",
                    FontSize = 11,
                    Foreground = captured.IsDefault ? _accentBrush : _subBrush,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                TextBlock name = new TextBlock
                {
                    Text = captured.Name,
                    FontSize = 12,
                    FontWeight = captured.IsDefault ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = _fgBrush,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                DockPanel.SetDock(check, Dock.Left);
                dp.Children.Add(check);
                dp.Children.Add(name);
                row.Child = dp;

                row.MouseLeftButtonUp += delegate
                {
                    AudioDeviceService.SetDefaultOutputDevice(captured.Id);
                    _audioDeviceLabel.Text = captured.Name + " ▾";
                    float v = AudioDeviceService.GetVolume();
                    bool m = AudioDeviceService.GetMute();
                    _volSlider.Value = Math.Round(v * 100);
                    _muteBtn.Content = VectorIcons.CreateVolumeIcon(_fgBrush, m);
                    _volPctText.Text = m ? "Mudo" : (Math.Round(v * 100) + "%");
                    LoadAudioDevices();
                };

                _audioListPanel.Children.Add(row);
            }
        }

        private void LoadWifiAsync(bool activeScan)
        {
            _wifiListPanel.Children.Clear();
            if (!_wifiOn)
            {
                _wifiListPanel.Children.Add(new TextBlock { Text = "Wi-Fi está desligado. Clique no botão Wi-Fi acima para ligar.", FontSize = 11.5, Foreground = _subBrush, TextWrapping = TextWrapping.Wrap });
                return;
            }
            _wifiListPanel.Children.Add(new TextBlock { Text = "Buscando todas as redes Wi-Fi...", FontSize = 11.5, Foreground = _subBrush });

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<WifiNetworkInfo> nets = WifiService.ScanNetworks(activeScan);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _wifiListPanel.Children.Clear();
                    if (nets.Count == 0)
                    {
                        _wifiListPanel.Children.Add(new TextBlock { Text = "Nenhuma rede Wi-Fi encontrada.", FontSize = 11.5, Foreground = _subBrush });
                        return;
                    }

                    foreach (WifiNetworkInfo net in nets)
                    {
                        WifiNetworkInfo captured = net;
                        StackPanel itemWrap = new StackPanel();
                        Border row = new Border
                        {
                            CornerRadius = new CornerRadius(8),
                            Padding = new Thickness(8, 6, 8, 6),
                            Margin = new Thickness(0, 2, 0, 2),
                            Background = captured.IsConnected ? new SolidColorBrush(Color.FromArgb(50, 56, 130, 246)) : Brushes.Transparent,
                            Cursor = Cursors.Hand
                        };
                        DockPanel dp = new DockPanel();
                        TextBlock rightLbl = new TextBlock
                        {
                            Text = captured.IsConnected ? "Conectado" : ((captured.IsSecured ? "🔒 " : "") + captured.SignalPercent + "%"),
                            FontSize = 11,
                            Foreground = captured.IsConnected ? new SolidColorBrush(Color.FromRgb(74, 222, 128)) : _subBrush,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        DockPanel.SetDock(rightLbl, Dock.Right);

                        TextBlock nameLbl = new TextBlock
                        {
                            Text = captured.Ssid,
                            FontSize = 12,
                            FontWeight = captured.IsConnected ? FontWeights.SemiBold : FontWeights.Normal,
                            Foreground = _fgBrush,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        };
                        dp.Children.Add(rightLbl);
                        dp.Children.Add(nameLbl);
                        row.Child = dp;
                        itemWrap.Children.Add(row);

                        StackPanel passBoxPanel = new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            Visibility = Visibility.Collapsed,
                            Margin = new Thickness(8, 4, 8, 6)
                        };
                        PasswordBox pwdBox = new PasswordBox { Width = 185, Height = 26, Margin = new Thickness(0, 0, 6, 0) };
                        Button connectBtn = CreateFooterBtn("Conectar", _accentBrush, Brushes.White, delegate
                        {
                            string pwd = pwdBox.Password;
                            if (!string.IsNullOrEmpty(pwd))
                            {
                                rightLbl.Text = "Conectando...";
                                passBoxPanel.Visibility = Visibility.Collapsed;
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    WifiService.ConnectWithPassword(captured.Ssid, pwd);
                                    Thread.Sleep(1800);
                                    Dispatcher.BeginInvoke(new Action(delegate { LoadWifiAsync(false); LoadInitialHeaderInfo(); }));
                                });
                            }
                        });
                        connectBtn.Width = 72;
                        connectBtn.Height = 26;
                        passBoxPanel.Children.Add(pwdBox);
                        passBoxPanel.Children.Add(connectBtn);
                        itemWrap.Children.Add(passBoxPanel);

                        row.MouseLeftButtonUp += delegate
                        {
                            if (captured.IsConnected)
                            {
                                rightLbl.Text = "Desconectando...";
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    WifiService.Disconnect();
                                    Thread.Sleep(800);
                                    Dispatcher.BeginInvoke(new Action(delegate { LoadWifiAsync(false); LoadInitialHeaderInfo(); }));
                                });
                            }
                            else if (captured.HasProfile || !captured.IsSecured)
                            {
                                rightLbl.Text = "Conectando...";
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    WifiService.ConnectSaved(!string.IsNullOrEmpty(captured.ProfileName) ? captured.ProfileName : captured.Ssid);
                                    Thread.Sleep(1800);
                                    Dispatcher.BeginInvoke(new Action(delegate { LoadWifiAsync(false); LoadInitialHeaderInfo(); }));
                                });
                            }
                            else
                            {
                                passBoxPanel.Visibility = passBoxPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                                if (passBoxPanel.Visibility == Visibility.Visible) pwdBox.Focus();
                            }
                        };

                        _wifiListPanel.Children.Add(itemWrap);
                    }
                }));
            });
        }

        private void LoadBluetoothAsync(bool scanNearby)
        {
            _btListPanel.Children.Clear();
            if (!_btOn)
            {
                _btListPanel.Children.Add(new TextBlock { Text = "Bluetooth está desligado. Clique no botão Bluetooth acima para ligar.", FontSize = 11.5, Foreground = _subBrush, TextWrapping = TextWrapping.Wrap });
                return;
            }
            _btListPanel.Children.Add(new TextBlock
            {
                Text = scanNearby ? "Procurando dispositivos Bluetooth próximos..." : "Carregando dispositivos Bluetooth...",
                FontSize = 11.5,
                Foreground = _subBrush
            });

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<BluetoothDeviceInfo> devs = BluetoothService.GetDevices(scanNearby);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _btListPanel.Children.Clear();
                    if (devs.Count == 0)
                    {
                        _btListPanel.Children.Add(new TextBlock { Text = "Nenhum dispositivo Bluetooth encontrado.", FontSize = 11.5, Foreground = _subBrush });
                        return;
                    }

                    foreach (BluetoothDeviceInfo dev in devs)
                    {
                        BluetoothDeviceInfo captured = dev;
                        Border row = new Border
                        {
                            CornerRadius = new CornerRadius(8),
                            Padding = new Thickness(8, 6, 8, 6),
                            Margin = new Thickness(0, 2, 0, 2),
                            Background = captured.IsConnected ? new SolidColorBrush(Color.FromArgb(50, 56, 130, 246)) : Brushes.Transparent,
                            Cursor = Cursors.Hand
                        };
                        DockPanel dp = new DockPanel();
                        string btStatus = captured.IsConnected ? "Conectado" : (captured.IsPaired ? "Pareado" : "Disponível");
                        if (captured.BatteryPercent >= 0)
                        {
                            btStatus = btStatus + " · " + captured.BatteryPercent + "%";
                        }
                        TextBlock statusLbl = new TextBlock
                        {
                            Text = btStatus,
                            FontSize = 11,
                            Foreground = captured.IsConnected ? new SolidColorBrush(Color.FromRgb(74, 222, 128)) : _subBrush,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        DockPanel.SetDock(statusLbl, Dock.Right);

                        TextBlock nameLbl = new TextBlock
                        {
                            Text = captured.Name,
                            FontSize = 12,
                            FontWeight = captured.IsConnected ? FontWeights.SemiBold : FontWeights.Normal,
                            Foreground = _fgBrush,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        };
                        dp.Children.Add(statusLbl);
                        dp.Children.Add(nameLbl);
                        row.Child = dp;

                        row.MouseLeftButtonUp += delegate
                        {
                            if (!captured.IsPaired)
                            {
                                OpenUri("ms-settings:bluetooth");
                                Close();
                                return;
                            }
                            bool targetConnect = !captured.IsConnected;
                            statusLbl.Text = targetConnect ? "Conectando..." : "Desconectando...";
                            ThreadPool.QueueUserWorkItem(delegate
                            {
                                BluetoothService.ToggleAudioConnection(captured, targetConnect);
                                Thread.Sleep(1200);
                                Dispatcher.BeginInvoke(new Action(delegate { LoadBluetoothAsync(false); }));
                            });
                        };

                        _btListPanel.Children.Add(row);
                    }
                }));
            });
        }

        private void LoadNotificationsAsync()
        {
            _notifListPanel.Children.Clear();
            _notifListPanel.Children.Add(new TextBlock
            {
                Text = "Verificando notificações...",
                FontSize = 11.5,
                Foreground = _subBrush,
                Margin = new Thickness(2, 6, 2, 6)
            });

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool granted;
                List<NotificationItemInfo> items = NotificationService.GetNotifications(out granted);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!IsLoaded) return;
                    _notifListPanel.Children.Clear();

                    if (granted && items.Count > 0)
                    {
                        _currentNotifications = items;
                        _notifCountBadge.Text = "(" + items.Count + ")";
                        _notifClearBtn.Visibility = Visibility.Visible;

                        foreach (NotificationItemInfo n in items)
                        {
                            NotificationItemInfo captured = n;
                            Border card = new Border
                            {
                                Background = _cardBrush,
                                CornerRadius = new CornerRadius(10),
                                Padding = new Thickness(10, 8, 10, 8),
                                Margin = new Thickness(0, 0, 0, 6),
                                Cursor = Cursors.Hand,
                                ToolTip = "Clique para abrir " + captured.AppName
                            };
                            card.MouseEnter += delegate { card.Background = _hoverBrush; };
                            card.MouseLeave += delegate { card.Background = _cardBrush; };
                            card.MouseLeftButtonUp += delegate
                            {
                                SafeClose();
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    NotificationService.OpenNotificationApp(captured);
                                    NotificationService.RemoveNotification(captured.Id);
                                });
                            };

                            StackPanel sp = new StackPanel();

                            DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
                            Border dismissBtn = new Border
                            {
                                Width = 20,
                                Height = 20,
                                CornerRadius = new CornerRadius(5),
                                Background = Brushes.Transparent,
                                Cursor = Cursors.Hand,
                                ToolTip = "Dispensar notificação",
                                Child = new TextBlock { Text = "✕", FontSize = 10.5, Foreground = _subBrush, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                            };
                            dismissBtn.MouseEnter += delegate
                            {
                                dismissBtn.Background = new SolidColorBrush(Color.FromArgb(75, 239, 68, 68));
                                ((TextBlock)dismissBtn.Child).Foreground = Brushes.White;
                            };
                            dismissBtn.MouseLeave += delegate
                            {
                                dismissBtn.Background = Brushes.Transparent;
                                ((TextBlock)dismissBtn.Child).Foreground = _subBrush;
                            };
                            dismissBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                            {
                                e.Handled = true;
                                ThreadPool.QueueUserWorkItem(delegate
                                {
                                    NotificationService.RemoveNotification(captured.Id);
                                    Thread.Sleep(120);
                                    Dispatcher.BeginInvoke(new Action(delegate { LoadNotificationsAsync(); }));
                                });
                            };
                            DockPanel.SetDock(dismissBtn, Dock.Right);

                            TextBlock timeTxt = new TextBlock
                            {
                                Text = captured.TimeText,
                                FontSize = 10.5,
                                Foreground = _subBrush,
                                Margin = new Thickness(0, 0, 6, 0),
                                VerticalAlignment = VerticalAlignment.Center
                            };
                            DockPanel.SetDock(timeTxt, Dock.Right);

                            TextBlock appTxt = new TextBlock
                            {
                                Text = captured.AppName,
                                FontSize = 10.5,
                                FontWeight = FontWeights.SemiBold,
                                Foreground = _accentBrush,
                                VerticalAlignment = VerticalAlignment.Center,
                                TextTrimming = TextTrimming.CharacterEllipsis
                            };

                            top.Children.Add(dismissBtn);
                            top.Children.Add(timeTxt);
                            top.Children.Add(appTxt);
                            sp.Children.Add(top);

                            sp.Children.Add(new TextBlock
                            {
                                Text = captured.Title,
                                FontSize = 12,
                                FontWeight = FontWeights.SemiBold,
                                Foreground = _fgBrush,
                                TextWrapping = TextWrapping.Wrap,
                                MaxHeight = 36,
                                TextTrimming = TextTrimming.CharacterEllipsis
                            });

                            if (!string.IsNullOrEmpty(captured.Body))
                            {
                                sp.Children.Add(new TextBlock
                                {
                                    Text = captured.Body,
                                    FontSize = 11,
                                    Foreground = _subBrush,
                                    TextWrapping = TextWrapping.Wrap,
                                    MaxHeight = 34,
                                    TextTrimming = TextTrimming.CharacterEllipsis,
                                    Margin = new Thickness(0, 2, 0, 0)
                                });
                            }

                            card.Child = sp;
                            _notifListPanel.Children.Add(card);
                        }
                    }
                    else
                    {
                        _notifCountBadge.Text = "";
                        _notifClearBtn.Visibility = Visibility.Collapsed;

                        StackPanel empty = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
                        empty.Children.Add(new TextBlock
                        {
                            Text = granted ? "Nenhuma notificação no momento." : "Notificações do Windows",
                            FontSize = 12,
                            Foreground = _subBrush,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Margin = new Thickness(0, 2, 0, 8)
                        });

                        Grid btns = new Grid();
                        btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                        btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                        Button openCenter = CreateFooterBtn("Abrir Central (Win+N)", _cardBrush, _fgBrush, delegate
                        {
                            SafeClose();
                            Win32Interop.SendWinCombo(0x4E /* N */);
                        });
                        Button cfgNotif = CreateFooterBtn("Config. Notificações", _cardBrush, _fgBrush, delegate
                        {
                            SafeClose();
                            OpenUri("ms-settings:notifications");
                        });

                        Grid.SetColumn(openCenter, 0);
                        Grid.SetColumn(cfgNotif, 2);
                        btns.Children.Add(openCenter);
                        btns.Children.Add(cfgNotif);
                        empty.Children.Add(btns);

                        _notifListPanel.Children.Add(empty);
                    }
                }));
            });
        }

        private void LoadMediaAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                MediaPreviewInfo info = MediaService.GetCurrentMedia();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (info.HasMedia)
                    {
                        _mediaTitle.Text = info.Title;
                        _mediaArtist.Text = !string.IsNullOrEmpty(info.Artist) ? info.Artist : info.AppName;
                        _mediaIsPlaying = info.IsPlaying;
                        _playPauseBtn.Content = VectorIcons.CreatePathIcon(
                            _mediaIsPlaying ? "M6,5 H10 V19 H6 Z M14,5 H18 V19 H14 Z" : "M6,4 L18,12 L6,20 Z",
                            13, _fgBrush, false);

                        if (info.Thumbnail != null)
                        {
                            _mediaThumb.Source = info.Thumbnail;
                            _mediaThumbPlaceholder.Child = _mediaThumb;
                        }
                    }
                    else
                    {
                        _mediaTitle.Text = "Nenhuma mídia ativa";
                        _mediaArtist.Text = "Reproduza áudio ou vídeo";
                        _playPauseBtn.Content = VectorIcons.CreatePathIcon("M6,4 L18,12 L6,20 Z", 13, _fgBrush, false);
                    }
                }));
            });
        }

        private Border CreateActionTile(UIElement icon, string title, string subtitle, Brush bg, Brush fg, Brush sub, out TextBlock subtitleBlock, Action onClick)
        {
            Border b = new Border
            {
                Background = bg,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Cursor = Cursors.Hand
            };
            DockPanel dp = new DockPanel();
            Border iconWrap = new Border
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = icon
            };
            DockPanel.SetDock(iconWrap, Dock.Left);

            StackPanel texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = title, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = fg, TextTrimming = TextTrimming.CharacterEllipsis });
            subtitleBlock = new TextBlock { Text = subtitle, FontSize = 11, Foreground = sub, TextTrimming = TextTrimming.CharacterEllipsis };
            texts.Children.Add(subtitleBlock);

            dp.Children.Add(iconWrap);
            dp.Children.Add(texts);
            b.Child = dp;
            b.MouseLeftButtonUp += delegate { onClick(); };
            return b;
        }

        private Button CreateSmallIconBtn(string pathData, Brush fg, string tooltip, Action onClick)
        {
            Button btn = new Button
            {
                Content = VectorIcons.CreatePathIcon(pathData, 13, fg, false),
                ToolTip = tooltip,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(7, 5, 7, 5),
                Cursor = Cursors.Hand
            };
            btn.Click += delegate { onClick(); };
            return btn;
        }

        private Button CreateFooterBtn(string text, Brush bg, Brush fg, Action onClick)
        {
            Button btn = new Button
            {
                Content = text,
                Height = 32,
                Background = bg,
                Foreground = fg,
                BorderThickness = new Thickness(0),
                FontSize = 12,
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;
            btn.Click += delegate { onClick(); };
            return btn;
        }

        private void OpenUri(string uri)
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch { }
        }
    }

    public class SystemMonitorPopupWindow : Window
    {
        private bool _isClosing = false;

        public void SafeClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try { Close(); } catch { }
            }));
        }

        private readonly Brush _cardBrush;
        private readonly Brush _fgBrush;
        private readonly Brush _subBrush;
        private readonly Brush _barBgBrush;

        private readonly TextBlock _cpuNameTxt;
        private readonly TextBlock _cpuStatTxt;
        private readonly TextBlock _cpuTempTxt;
        private readonly Border _cpuBarFill;

        private readonly TextBlock _ramStatTxt;
        private readonly TextBlock _ramDetailTxt;
        private readonly Border _ramBarFill;

        private readonly TextBlock _gpuNameTxt;
        private readonly TextBlock _gpuStatTxt;
        private readonly TextBlock _gpuTempTxt;
        private readonly TextBlock _gpuVramTxt;
        private readonly Border _gpuBarFill;

        private readonly TextBlock _diskActTxt;
        private readonly StackPanel _drivesPanel;

        private readonly System.Windows.Threading.DispatcherTimer _refreshTimer;
        private readonly Func<int> _getLatestCpu;

        public SystemMonitorPopupWindow(DockConfig config, Func<int> getLatestCpu, double anchorRightX, double topY)
        {
            _getLatestCpu = getLatestCpu;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 340;
            SizeToContent = SizeToContent.Height;

            ThemePalette pal = ThemePalette.Get(config.Theme);
            VectorIcons.ApplyModernScrollBar(this, pal.IsLight);
            Brush bgBrush = pal.PopupBg;
            _cardBrush = pal.CardBg;
            Brush borderBrush = pal.PopupBorder;
            _fgBrush = pal.Fg;
            _subBrush = pal.SubFg;
            _barBgBrush = pal.BarBg;

            Border shell = new Border
            {
                Background = bgBrush,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(14),
                Margin = new Thickness(8),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 6, Opacity = 0.5 }
            };

            StackPanel root = new StackPanel();

            // Header
            TextBlock header = new TextBlock
            {
                Text = "Monitor do Sistema",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                Margin = new Thickness(2, 0, 0, 10)
            };
            root.Children.Add(header);

            // 1. CPU Card
            Border cpuCard = CreateMetricCard(out _cpuNameTxt, out _cpuStatTxt, out _cpuTempTxt, out _cpuBarFill,
                "Processador (CPU)", Color.FromRgb(56, 130, 246));
            root.Children.Add(cpuCard);

            // 2. RAM Card
            Border ramCard = CreateMetricCard(out _ramDetailTxt, out _ramStatTxt, out _ramDetailTxt, out _ramBarFill,
                "Memória RAM", Color.FromRgb(168, 85, 247));
            // Fix separate title & detail on RAM card
            root.Children.Remove(ramCard);
            TextBlock ramTitleUnused;
            ramCard = CreateMetricCard(out ramTitleUnused, out _ramStatTxt, out _ramDetailTxt, out _ramBarFill,
                "Memória RAM", Color.FromRgb(168, 85, 247));
            root.Children.Add(ramCard);

            // 3. GPU Card
            Border gpuCard = CreateGpuCard(out _gpuNameTxt, out _gpuStatTxt, out _gpuTempTxt, out _gpuVramTxt, out _gpuBarFill);
            root.Children.Add(gpuCard);

            // 4. SSD / Drives Card
            Border ssdCard = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel ssdStack = new StackPanel();
            DockPanel ssdHdr = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            _diskActTxt = new TextBlock
            {
                Text = "Ativ. 0%",
                FontSize = 11.5,
                Foreground = _subBrush,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(_diskActTxt, Dock.Right);
            ssdHdr.Children.Add(_diskActTxt);
            ssdHdr.Children.Add(new TextBlock
            {
                Text = "Armazenamento (SSD / Discos)",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush
            });
            ssdStack.Children.Add(ssdHdr);

            _drivesPanel = new StackPanel();
            ssdStack.Children.Add(_drivesPanel);
            ssdCard.Child = ssdStack;
            root.Children.Add(ssdCard);

            // Footer: Task Manager button
            Button taskBtn = new Button
            {
                Content = "Abrir Gerenciador de Tarefas",
                Height = 32,
                Background = _cardBrush,
                Foreground = _fgBrush,
                BorderThickness = new Thickness(0),
                FontSize = 12,
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            taskBtn.Template = tpl;
            taskBtn.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); } catch { }
                Close();
            };
            root.Children.Add(taskBtn);

            shell.Child = root;
            Content = shell;

            _refreshTimer = new System.Windows.Threading.DispatcherTimer();
            _refreshTimer.Interval = TimeSpan.FromMilliseconds(1200);
            _refreshTimer.Tick += delegate { RefreshAsync(); };

            Loaded += delegate
            {
                Left = VectorIcons.ClampPopupLeft(config, this, anchorRightX - ActualWidth);
                Top = topY + 4;
                Activate();
                VectorIcons.AnimatePopupEntrance(shell);
                int cpuNow = _getLatestCpu != null ? _getLatestCpu() : 0;
                ApplySnapshot(HardwareMonitorService.GetCachedOrFastSnapshot(cpuNow));
                RefreshAsync();
                _refreshTimer.Start();
            };

            Closed += delegate { _refreshTimer.Stop(); };
            Closing += delegate { _isClosing = true; };
            Deactivated += delegate { SafeClose(); };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) SafeClose();
            };
        }

        private Border CreateMetricCard(out TextBlock titleTxt, out TextBlock pctTxt, out TextBlock rightSubTxt, out Border barFill, string defaultTitle, Color barColor)
        {
            Border card = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };
            StackPanel sp = new StackPanel();

            DockPanel topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            pctTxt = new TextBlock
            {
                Text = "0%",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = _fgBrush
            };
            DockPanel.SetDock(pctTxt, Dock.Right);

            titleTxt = new TextBlock
            {
                Text = defaultTitle,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 8, 0)
            };
            topRow.Children.Add(pctTxt);
            topRow.Children.Add(titleTxt);
            sp.Children.Add(topRow);

            rightSubTxt = new TextBlock
            {
                Text = "Carregando...",
                FontSize = 11,
                Foreground = _subBrush,
                Margin = new Thickness(0, 0, 0, 6)
            };
            sp.Children.Add(rightSubTxt);

            Border barTrack = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = _barBgBrush,
                ClipToBounds = true
            };
            barFill = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(barColor)
            };
            barTrack.Child = barFill;
            sp.Children.Add(barTrack);

            card.Child = sp;
            return card;
        }

        private Border CreateGpuCard(out TextBlock nameTxt, out TextBlock statTxt, out TextBlock tempTxt, out TextBlock vramTxt, out Border barFill)
        {
            Border card = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };
            StackPanel sp = new StackPanel();

            DockPanel topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            statTxt = new TextBlock
            {
                Text = "--%",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = _fgBrush
            };
            DockPanel.SetDock(statTxt, Dock.Right);

            nameTxt = new TextBlock
            {
                Text = "Placa de Vídeo (GPU)",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 8, 0)
            };
            topRow.Children.Add(statTxt);
            topRow.Children.Add(nameTxt);
            sp.Children.Add(topRow);

            DockPanel subRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            tempTxt = new TextBlock
            {
                Text = "Temp: --",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(tempTxt, Dock.Right);

            vramTxt = new TextBlock
            {
                Text = "VRAM: --",
                FontSize = 11,
                Foreground = _subBrush
            };
            subRow.Children.Add(tempTxt);
            subRow.Children.Add(vramTxt);
            sp.Children.Add(subRow);

            Border barTrack = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = _barBgBrush,
                ClipToBounds = true
            };
            barFill = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0,
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.FromRgb(34, 197, 94))
            };
            barTrack.Child = barFill;
            sp.Children.Add(barTrack);

            card.Child = sp;
            return card;
        }

        private bool _isRefreshing = false;

        private void RefreshAsync()
        {
            if (_isRefreshing) return;
            _isRefreshing = true;
            int cpuNow = _getLatestCpu != null ? _getLatestCpu() : 0;
            ThreadPool.QueueUserWorkItem(delegate
            {
                HardwareSnapshot snap = null;
                try
                {
                    snap = HardwareMonitorService.CaptureDetailedSnapshot(cpuNow);
                }
                finally
                {
                    _isRefreshing = false;
                }
                if (snap == null) return;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!IsLoaded) return;
                    ApplySnapshot(snap);
                }));
            });
        }

        private void ApplySnapshot(HardwareSnapshot snap)
        {
            if (snap == null) return;
            double maxBarW = 272.0;

            // CPU
            _cpuNameTxt.Text = snap.CpuName;
            _cpuStatTxt.Text = snap.CpuUsagePercent + "%";
            _cpuTempTxt.Text = snap.CpuTempCelsius > 0
                ? string.Format("Temperatura: {0:0}°C", snap.CpuTempCelsius)
                : "Temperatura: indisponível sem driver/admin";
            _cpuBarFill.Width = maxBarW * (snap.CpuUsagePercent / 100.0);

            // RAM
            _ramStatTxt.Text = snap.RamUsagePercent + "%";
            _ramDetailTxt.Text = string.Format("{0:0.0} GB em uso de {1:0.0} GB", snap.RamUsedGb, snap.RamTotalGb);
            _ramBarFill.Width = maxBarW * (snap.RamUsagePercent / 100.0);

            // GPU
            _gpuNameTxt.Text = snap.GpuName;
            _gpuStatTxt.Text = snap.GpuUsagePercent >= 0 ? (snap.GpuUsagePercent + "%") : "Ativa";
            _gpuTempTxt.Text = snap.GpuTempCelsius > 0
                ? string.Format("🌡 {0:0}°C", snap.GpuTempCelsius)
                : "Temp: N/D";
            _gpuVramTxt.Text = snap.GpuVramTotalGb > 0
                ? string.Format("VRAM: {0:0.1} / {1:0.1} GB", snap.GpuVramUsedGb, snap.GpuVramTotalGb)
                : "GPU integrada / sem leitura VRAM";
            _gpuBarFill.Width = snap.GpuUsagePercent >= 0 ? (maxBarW * (snap.GpuUsagePercent / 100.0)) : 0;

            // SSD / Drives
            _diskActTxt.Text = "Atividade: " + snap.DiskActivityPercent + "%";
            _drivesPanel.Children.Clear();
            foreach (DriveUsageInfo d in snap.Drives)
            {
                StackPanel ds = new StackPanel { Margin = new Thickness(0, 3, 0, 4) };
                DockPanel dr = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
                TextBlock freeTxt = new TextBlock
                {
                    Text = string.Format("{0:0.0} / {1:0.0} GB ({2:0}%)", d.UsedGb, d.TotalGb, d.PercentUsed),
                    FontSize = 11,
                    Foreground = _subBrush
                };
                DockPanel.SetDock(freeTxt, Dock.Right);
                dr.Children.Add(freeTxt);
                dr.Children.Add(new TextBlock
                {
                    Text = d.Name + " " + d.Label,
                    FontSize = 11.5,
                    Foreground = _fgBrush,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                ds.Children.Add(dr);

                Border track = new Border
                {
                    Height = 5,
                    CornerRadius = new CornerRadius(2.5),
                    Background = _barBgBrush,
                    ClipToBounds = true
                };
                Color dColor = d.PercentUsed > 85 ? Color.FromRgb(239, 68, 68) : Color.FromRgb(14, 165, 233);
                track.Child = new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Width = maxBarW * (Math.Min(100.0, d.PercentUsed) / 100.0),
                    CornerRadius = new CornerRadius(2.5),
                    Background = new SolidColorBrush(dColor)
                };
                ds.Children.Add(track);
                _drivesPanel.Children.Add(ds);
            }
        }
    }

    public class AppLauncherPopupWindow : Window
    {
        private class LauncherItem
        {
            public string Name { get; set; }
            public string IconPath { get; set; }
            public string LaunchPath { get; set; }
            public string PinPath { get; set; }
            public string Arguments { get; set; }
            public string Keywords { get; set; }
            public string NormName { get; set; }
            public string NormKeywords { get; set; }
            public int CategoryPriority { get; set; } // 0 = app, 1 = system/settings, 2 = recent file
            public bool CanPin { get; set; }
            public Action Action { get; set; }
            public Border CachedTile { get; set; }
            public Image CachedImage { get; set; }
            public bool IconLoadQueued { get; set; }
        }

        private bool _isClosing = false;
        private bool _allowRealClose = false;
        private bool _appsLoaded = false;
        private bool _suppressDeactivateHide = false;
        private bool _suppressSearchEvent = false;
        private string _lastRenderedQuery = null;
        private string _themeKey = "";
        private readonly System.Windows.Threading.DispatcherTimer _searchDebounceTimer;

        public string ThemeKey { get { return _themeKey; } }

        public void SafeClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try
                {
                    if (_allowRealClose) Close();
                    else Hide();
                }
                catch { }
                finally
                {
                    _isClosing = false;
                }
            }));
        }

        public void ForceClose()
        {
            _allowRealClose = true;
            _isClosing = true;
            try { Close(); } catch { }
        }

        public void ShowAt(double leftX, double topY)
        {
            _isClosing = false;
            _suppressDeactivateHide = true;
            _searchDebounceTimer.Stop();
            Left = leftX;
            Top = topY;

            // Show immediately before resetting search state so opening feels instant
            if (!IsVisible) Show();
            Activate();
            _searchBox.Focus();
            Keyboard.Focus(_searchBox);

            if (_appsLoaded)
            {
                if (!string.IsNullOrEmpty(_searchBox.Text))
                {
                    _suppressSearchEvent = true;
                    _searchBox.Text = "";
                    _suppressSearchEvent = false;
                    _maxShown = 36;
                    _selectedIndex = -1;
                    RenderFilteredApps("");
                }
                else
                {
                    _selectedIndex = -1;
                    UpdateLauncherSelectionVisual(false);
                }
            }

            Dispatcher.BeginInvoke(new Action(delegate
            {
                _suppressDeactivateHide = false;
            }), System.Windows.Threading.DispatcherPriority.Input);
        }

        private readonly DockConfig _config;
        private readonly DockWindow _dock;
        private readonly Brush _cardBrush;
        private readonly Brush _fgBrush;
        private readonly Brush _subBrush;
        private readonly Brush _accentBrush;
        private readonly TextBox _searchBox;
        private readonly WrapPanel _appsGrid;
        private readonly Button _moreButton;
        private int _maxShown = 36;
        private List<LauncherItem> _items = new List<LauncherItem>();
        private readonly List<LauncherItem> _renderedItems = new List<LauncherItem>();
        private readonly List<Border> _renderedTiles = new List<Border>();
        private int _selectedIndex = -1;
        private LauncherItem _firstMatch = null;

        public AppLauncherPopupWindow(DockConfig config, DockWindow dock, double leftX, double topY)
        {
            _config = config;
            _dock = dock;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 464;
            Height = 476;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            _themeKey = config.Theme ?? "Dark";
            ThemePalette palette = ThemePalette.Get(config.Theme);
            VectorIcons.ApplyModernScrollBar(this, palette.IsLight);
            Brush bgBrush = palette.PopupBg;
            _cardBrush = palette.CardBg;
            Brush borderBrush = palette.PopupBorder;
            _fgBrush = palette.Fg;
            _subBrush = palette.SubFg;
            _accentBrush = palette.Accent;

            Grid shellWrap = new Grid { Margin = new Thickness(0, 0, 10, 10) };
            Border shellShadow = new Border
            {
                Background = bgBrush,
                CornerRadius = new CornerRadius(0, 0, 16, 0),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 6, Opacity = 0.5 }
            };
            Border shell = new Border
            {
                Background = Brushes.Transparent,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 1, 1),
                CornerRadius = new CornerRadius(0, 0, 16, 0),
                Padding = new Thickness(14)
            };
            shellWrap.Children.Add(shellShadow);
            shellWrap.Children.Add(shell);

            DockPanel root = new DockPanel();

            // Top: Search input
            Border searchWrap = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 10)
            };
            DockPanel searchRow = new DockPanel();
            UIElement searchIcon = VectorIcons.CreateSearchIcon(_subBrush);
            Border iconPad = new Border { Margin = new Thickness(0, 0, 8, 0), Child = searchIcon, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(iconPad, Dock.Left);

            _searchBox = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = _fgBrush,
                CaretBrush = _fgBrush,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
            _searchDebounceTimer = new System.Windows.Threading.DispatcherTimer();
            _searchDebounceTimer.Interval = TimeSpan.FromMilliseconds(55);
            _searchDebounceTimer.Tick += delegate
            {
                _searchDebounceTimer.Stop();
                _maxShown = 36;
                _selectedIndex = -1;
                RenderFilteredApps(_searchBox.Text);
            };

            _searchBox.TextChanged += delegate
            {
                if (_suppressSearchEvent) return;
                _searchDebounceTimer.Stop();
                _searchDebounceTimer.Start();
            };
            _searchBox.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Tab)
                {
                    e.Handled = true;
                    bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                    MoveLauncherSelection(shift ? -1 : 1);
                }
                else if (e.Key == Key.Down)
                {
                    e.Handled = true;
                    MoveLauncherSelection(4);
                }
                else if (e.Key == Key.Up)
                {
                    e.Handled = true;
                    MoveLauncherSelection(-4);
                }
                else if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    // Flush any pending debounced search immediately so Enter hits the latest match
                    if (_searchDebounceTimer.IsEnabled)
                    {
                        _searchDebounceTimer.Stop();
                        _maxShown = 36;
                        _selectedIndex = -1;
                        RenderFilteredApps(_searchBox.Text);
                    }
                    LauncherItem target = (_selectedIndex >= 0 && _selectedIndex < _renderedItems.Count)
                        ? _renderedItems[_selectedIndex]
                        : _firstMatch;
                    if (target != null)
                    {
                        LaunchApp(target);
                    }
                }
            };

            searchRow.Children.Add(iconPad);
            searchRow.Children.Add(_searchBox);
            searchWrap.Child = searchRow;
            DockPanel.SetDock(searchWrap, Dock.Top);
            root.Children.Add(searchWrap);

            // Bottom: Native Start Menu button
            Button winStartBtn = new Button
            {
                Content = "Abrir Menu Iniciar nativo do Windows",
                Height = 32,
                Margin = new Thickness(0, 10, 0, 0),
                Background = _cardBrush,
                Foreground = _fgBrush,
                BorderThickness = new Thickness(0),
                FontSize = 12,
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            winStartBtn.Template = tpl;
            winStartBtn.Click += delegate { SafeClose(); Win32Interop.SendWinKey(); };
            DockPanel.SetDock(winStartBtn, Dock.Bottom);
            root.Children.Add(winStartBtn);

            // Pagination: keep the first render snappy, load more on demand
            _moreButton = new Button
            {
                Content = "Mostrar mais aplicativos...",
                Height = 28,
                Margin = new Thickness(0, 6, 0, 0),
                Background = _cardBrush,
                Foreground = _fgBrush,
                BorderThickness = new Thickness(0),
                FontSize = 11.5,
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            ControlTemplate moreTpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory moreBd = new FrameworkElementFactory(typeof(Border));
            moreBd.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            moreBd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            FrameworkElementFactory moreCp = new FrameworkElementFactory(typeof(ContentPresenter));
            moreCp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            moreCp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            moreBd.AppendChild(moreCp);
            moreTpl.VisualTree = moreBd;
            _moreButton.Template = moreTpl;
            _moreButton.Click += delegate
            {
                _maxShown += 36;
                _lastRenderedQuery = null;
                RenderFilteredApps(_searchBox.Text);
            };
            DockPanel.SetDock(_moreButton, Dock.Bottom);
            root.Children.Add(_moreButton);

            // Center: Scrollable 4-column balanced apps grid
            _appsGrid = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Width = 400
            };
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Content = _appsGrid
            };
            root.Children.Add(scroll);

            shell.Child = root;
            Content = shellWrap;

            Loaded += delegate
            {
                Left = leftX;
                Top = topY;
                Activate();
                _searchBox.Focus();
                Keyboard.Focus(_searchBox);
                if (!_appsLoaded)
                {
                    LoadAppsAsync();
                }
            };

            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                if (!_allowRealClose)
                {
                    e.Cancel = true;
                    Hide();
                    return;
                }
                _isClosing = true;
            };
            Deactivated += delegate
            {
                if (!_suppressDeactivateHide) SafeClose();
            };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) SafeClose();
            };
        }

        private List<LauncherItem> BuildLauncherItems()
        {
            List<LauncherItem> items = new List<LauncherItem>();
            try
            {
                foreach (InstalledAppInfo app in InstalledAppsService.GetInstalledApps(false))
                {
                    string launchPath = app.IsUwp && !string.IsNullOrEmpty(app.AppUserModelId)
                        ? ("shell:AppsFolder\\" + app.AppUserModelId)
                        : app.ShortcutPath;
                    string iconPath = !string.IsNullOrEmpty(app.ShortcutPath)
                        ? app.ShortcutPath
                        : (!string.IsNullOrEmpty(app.TargetPath) ? app.TargetPath : launchPath);

                    string kw = GetCommonAliases(app.Name);
                    items.Add(new LauncherItem
                    {
                        Name = app.Name,
                        IconPath = iconPath,
                        LaunchPath = launchPath,
                        PinPath = app.TargetPath,
                        Arguments = app.Arguments,
                        Keywords = kw,
                        NormName = NormalizeSearchText(app.Name),
                        NormKeywords = NormalizeSearchText(kw),
                        CategoryPriority = 0,
                        CanPin = !app.IsUwp && !string.IsNullOrEmpty(app.TargetPath)
                    });
                }
                AddQuickActions(items);
                AddRecentFiles(items);
                foreach (LauncherItem it in items)
                {
                    if (it.NormName == null) it.NormName = NormalizeSearchText(it.Name);
                    if (it.NormKeywords == null) it.NormKeywords = NormalizeSearchText(it.Keywords ?? "");
                }
            }
            catch { }
            return items;
        }

        private void LoadAppsAsync()
        {
            // Fast path: if background warm-up already finished, render immediately without flicker
            if (InstalledAppsService.IsCacheReady)
            {
                _items = BuildLauncherItems();
                _appsLoaded = true;
                _maxShown = 36;
                RenderFilteredApps(_searchBox.Text);
                return;
            }

            _appsGrid.Children.Clear();
            _appsGrid.Children.Add(new TextBlock
            {
                Text = "Carregando aplicativos instalados...",
                FontSize = 12,
                Foreground = _subBrush,
                Margin = new Thickness(6)
            });

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<LauncherItem> items = BuildLauncherItems();

                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!IsLoaded) return;
                    _items = items;
                    _appsLoaded = true;
                    _maxShown = 36;
                    RenderFilteredApps(_searchBox.Text);
                }));
            });
        }

        private static bool HasItem(List<LauncherItem> items, string name)
        {
            foreach (LauncherItem item in items)
            {
                if (string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string GetCommonAliases(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string n = NormalizeSearchText(name);
            if (n.Contains("calculadora")) return "calc calculator";
            if (n.Contains("prompt de comando")) return "cmd terminal console prompt";
            if (n.Contains("explorador de arquivos")) return "explorer file explorer arquivos pastas";
            if (n.Contains("gerenciador de tarefas")) return "taskmgr task manager processos";
            if (n.Contains("painel de controle")) return "control panel";
            if (n.Contains("bloco de notas")) return "notepad notas";
            if (n.Contains("configuracoes")) return "settings config";
            if (n.Contains("visual studio code")) return "vscode vs code";
            if (n.Contains("executar")) return "run";
            if (n.Contains("terminal")) return "wt powershell cmd";
            return "";
        }

        private static string NormalizeSearchText(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string formD = input.Normalize(System.Text.NormalizationForm.FormD);
            System.Text.StringBuilder sb = new System.Text.StringBuilder(formD.Length);
            foreach (char ch in formD)
            {
                System.Globalization.UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }

        private static int ComputeSearchScore(LauncherItem item, string rawQuery, string normQuery, string[] tokens)
        {
            if (string.IsNullOrEmpty(normQuery)) return 100 - (item.CategoryPriority * 10);

            string normName = item.NormName ?? NormalizeSearchText(item.Name);
            string normKeywords = item.NormKeywords ?? NormalizeSearchText(item.Keywords ?? "");

            // 1. Exact match
            if (normName == normQuery) return 1000 - item.CategoryPriority;

            // 2. Prefix match (e.g., "power" -> "PowerShell" before "Windows PowerShell")
            if (normName.StartsWith(normQuery)) return 800 - item.CategoryPriority;

            // 3. Word-start match (e.g., "edge" -> "Microsoft Edge", "code" -> "Visual Studio Code")
            string[] words = normName.Split(new char[] { ' ', '-', '_', '.', '(', ')', ':' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string w in words)
            {
                if (w.StartsWith(normQuery)) return 650 - item.CategoryPriority;
            }

            // 4. Keyword / alias match (e.g., "cmd" -> "Prompt de Comando", "calc" -> "Calculadora")
            if (!string.IsNullOrEmpty(normKeywords))
            {
                string[] kwWords = normKeywords.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string kw in kwWords)
                {
                    if (kw == normQuery) return 620 - item.CategoryPriority;
                    if (kw.StartsWith(normQuery)) return 520 - item.CategoryPriority;
                }
            }

            // 5. Substring match on full name
            if (normName.Contains(normQuery)) return 420 - item.CategoryPriority;

            // 6. Multi-token match (all words typed appear somewhere in name or keywords)
            if (tokens.Length > 1)
            {
                string combined = normName + " " + normKeywords;
                bool allFound = true;
                foreach (string t in tokens)
                {
                    if (!combined.Contains(t))
                    {
                        allFound = false;
                        break;
                    }
                }
                if (allFound) return 320 - item.CategoryPriority;
            }

            return 0;
        }

        private void AddQuickActions(List<LauncherItem> items)
        {
            string sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string controlExe = Path.Combine(sys, "control.exe");

            if (!HasItem(items, "Configurações do Windows") && !HasItem(items, "Configurações"))
                items.Add(new LauncherItem { Name = "Configurações", IconPath = controlExe, LaunchPath = "ms-settings:", Keywords = "settings configuracoes config", CategoryPriority = 1 });
            if (!HasItem(items, "Gerenciador de Tarefas"))
                items.Add(new LauncherItem { Name = "Gerenciador de Tarefas", IconPath = Path.Combine(sys, "taskmgr.exe"), LaunchPath = "taskmgr.exe", Keywords = "taskmgr task manager processos", CategoryPriority = 1 });
            if (!HasItem(items, "Explorador de Arquivos"))
            {
                string explorer = Path.Combine(win, "explorer.exe");
                items.Add(new LauncherItem { Name = "Explorador de Arquivos", IconPath = explorer, LaunchPath = explorer, PinPath = explorer, Keywords = "explorer file explorer arquivos pastas", CategoryPriority = 1, CanPin = true });
            }

            // Common Windows Settings pages (mirrors Windows Start Menu search)
            items.Add(new LauncherItem { Name = "Som", IconPath = controlExe, LaunchPath = "ms-settings:sound", Keywords = "audio volume microfone fone alto falante", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Wi-Fi", IconPath = controlExe, LaunchPath = "ms-settings:network-wifi", Keywords = "internet rede sem fio wireless", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Bluetooth", IconPath = controlExe, LaunchPath = "ms-settings:bluetooth", Keywords = "dispositivos fone parear", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Tela", IconPath = controlExe, LaunchPath = "ms-settings:display", Keywords = "display monitor brilho resolucao escala", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Energia e bateria", IconPath = controlExe, LaunchPath = "ms-settings:powersleep", Keywords = "bateria suspender desligar plano", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Windows Update", IconPath = controlExe, LaunchPath = "ms-settings:windowsupdate", Keywords = "atualizacao atualizacoes update", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Armazenamento", IconPath = controlExe, LaunchPath = "ms-settings:storagesense", Keywords = "disco ssd hd espaco limpeza", CategoryPriority = 1 });
            items.Add(new LauncherItem { Name = "Aplicativos instalados", IconPath = controlExe, LaunchPath = "ms-settings:appsfeatures", Keywords = "desinstalar programas apps", CategoryPriority = 1 });
        }

        private void AddRecentFiles(List<LauncherItem> items)
        {
            try
            {
                string recent = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Recent");
                if (!Directory.Exists(recent)) return;

                List<string> files = new List<string>(Directory.GetFiles(recent, "*.lnk"));
                files.Sort(delegate(string a, string b)
                {
                    return File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a));
                });

                for (int i = 0; i < files.Count && i < 25; i++)
                {
                    string lnk = files[i];
                    items.Add(new LauncherItem
                    {
                        Name = Path.GetFileNameWithoutExtension(lnk),
                        IconPath = lnk,
                        LaunchPath = lnk,
                        PinPath = lnk,
                        CategoryPriority = 2,
                        CanPin = true
                    });
                }
            }
            catch { }
        }

        private static string TryEvaluateMath(string q)
        {
            if (string.IsNullOrEmpty(q) || q.Length > 40) return null;
            bool digit = false;
            bool op = false;
            foreach (char c in q)
            {
                if (char.IsDigit(c)) { digit = true; continue; }
                if (c == '+' || c == '-' || c == '*' || c == '/') { op = true; continue; }
                if (c == '(' || c == ')' || c == '.' || c == ' ') continue;
                return null;
            }
            if (!digit || !op) return null;
            try
            {
                object value = new DataTable().Compute(q, "");
                if (value == null) return null;
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            catch { return null; }
        }

        private void RenderFilteredApps(string query)
        {
            string q = (query ?? "").Trim();
            if (_lastRenderedQuery != null && _lastRenderedQuery == q && _renderedItems.Count > 0 && _appsGrid.Children.Count > 0)
            {
                return;
            }
            _lastRenderedQuery = q;

            _appsGrid.Children.Clear();
            _renderedItems.Clear();
            _renderedTiles.Clear();
            _firstMatch = null;

            int shown = 0;
            int matched = 0;

            string math = TryEvaluateMath(q);
            if (math != null)
            {
                string result = math;
                LauncherItem calc = new LauncherItem
                {
                    Name = "= " + result,
                    Action = delegate
                    {
                        try { Clipboard.SetText(result); } catch { }
                        SafeClose();
                    }
                };
                _firstMatch = calc;
                RenderTile(calc, "Clique para copiar o resultado");
                shown++;
                matched++;
            }

            string normQuery = NormalizeSearchText(q);
            string[] tokens = normQuery.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            List<KeyValuePair<int, LauncherItem>> scored = new List<KeyValuePair<int, LauncherItem>>();
            foreach (LauncherItem item in _items)
            {
                if (string.IsNullOrEmpty(normQuery))
                {
                    // When search box is empty, show apps first (just like Start Menu "All apps")
                    if (item.CategoryPriority == 2) continue;
                    scored.Add(new KeyValuePair<int, LauncherItem>(100 - (item.CategoryPriority * 10), item));
                }
                else
                {
                    int score = ComputeSearchScore(item, q, normQuery, tokens);
                    if (score > 0)
                    {
                        scored.Add(new KeyValuePair<int, LauncherItem>(score, item));
                    }
                }
            }

            if (!string.IsNullOrEmpty(normQuery))
            {
                scored.Sort(delegate(KeyValuePair<int, LauncherItem> a, KeyValuePair<int, LauncherItem> b)
                {
                    int cmp = b.Key.CompareTo(a.Key);
                    if (cmp != 0) return cmp;
                    int lenCmp = a.Value.Name.Length.CompareTo(b.Value.Name.Length);
                    if (lenCmp != 0) return lenCmp;
                    return string.Compare(a.Value.Name, b.Value.Name, StringComparison.OrdinalIgnoreCase);
                });
            }

            foreach (KeyValuePair<int, LauncherItem> kvp in scored)
            {
                LauncherItem item = kvp.Value;
                matched++;
                if (_firstMatch == null) _firstMatch = item;
                if (shown >= _maxShown) continue;

                RenderTile(item, item.CanPin ? item.Name + " (clique direito para fixar na Dock)" : item.Name);
                shown++;
            }

            _moreButton.Visibility = shown < matched ? Visibility.Visible : Visibility.Collapsed;

            if (shown == 0)
            {
                _selectedIndex = -1;
                _appsGrid.Children.Add(new TextBlock
                {
                    Text = "Nenhum aplicativo encontrado.",
                    FontSize = 12,
                    Foreground = _subBrush,
                    Margin = new Thickness(6)
                });
            }
            else
            {
                if (!string.IsNullOrEmpty(q))
                {
                    // Auto-highlight first match when searching so Tab/Enter feel instant
                    _selectedIndex = 0;
                }
                else if (_selectedIndex >= _renderedItems.Count)
                {
                    _selectedIndex = 0;
                }
                UpdateLauncherSelectionVisual(false);
            }
        }

        private void MoveLauncherSelection(int delta)
        {
            if (_renderedItems.Count == 0) return;

            if (_selectedIndex < 0)
            {
                _selectedIndex = delta >= 0 ? 0 : (_renderedItems.Count - 1);
            }
            else
            {
                int next = (_selectedIndex + delta) % _renderedItems.Count;
                if (next < 0) next += _renderedItems.Count;
                _selectedIndex = next;
            }
            UpdateLauncherSelectionVisual(true);
        }

        private void UpdateLauncherSelectionVisual(bool scrollIntoView)
        {
            for (int i = 0; i < _renderedTiles.Count; i++)
            {
                bool isSel = (i == _selectedIndex);
                _renderedTiles[i].Background = isSel ? _cardBrush : Brushes.Transparent;
                _renderedTiles[i].BorderBrush = isSel ? _accentBrush : Brushes.Transparent;
            }

            if (scrollIntoView && _selectedIndex >= 0 && _selectedIndex < _renderedTiles.Count)
            {
                try { _renderedTiles[_selectedIndex].BringIntoView(); } catch { }
            }
        }

        private void RenderTile(LauncherItem item, string tooltip)
        {
            LauncherItem captured = item;
            int tileIndex = _renderedItems.Count;

            Border tile = captured.CachedTile;
            if (tile == null)
            {
                tile = new Border
                {
                    Width = 96,
                    Height = 84,
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1.4),
                    BorderBrush = Brushes.Transparent,
                    Margin = new Thickness(2, 4, 2, 4),
                    Padding = new Thickness(6, 8, 6, 6),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    ToolTip = tooltip
                };

                tile.MouseEnter += delegate
                {
                    if (tile.Tag is int)
                    {
                        _selectedIndex = (int)tile.Tag;
                        UpdateLauncherSelectionVisual(false);
                    }
                };
                tile.MouseLeave += delegate
                {
                    int idx = (tile.Tag is int) ? (int)tile.Tag : -1;
                    if (_selectedIndex == idx)
                    {
                        tile.Background = _cardBrush;
                        tile.BorderBrush = _accentBrush;
                    }
                    else
                    {
                        tile.Background = Brushes.Transparent;
                        tile.BorderBrush = Brushes.Transparent;
                    }
                };

                StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                Image img = new Image
                {
                    Width = 34,
                    Height = 34,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

                // Never block UI thread on Shell/disk icon extraction: check cache first, load async if missing
                ImageSource cachedIcon = IconExtractor.TryGetCachedIcon(captured.IconPath);
                if (cachedIcon != null)
                {
                    img.Source = cachedIcon;
                }
                else if (!string.IsNullOrEmpty(captured.IconPath) && !captured.IconLoadQueued)
                {
                    captured.IconLoadQueued = true;
                    string iconPath = captured.IconPath;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        ImageSource loaded = IconExtractor.GetIconForPath(iconPath, IntPtr.Zero);
                        if (loaded != null)
                        {
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                if (captured.CachedImage != null)
                                    captured.CachedImage.Source = loaded;
                            }));
                        }
                    });
                }

                TextBlock lbl = new TextBlock
                {
                    Text = captured.Name,
                    FontSize = 11,
                    Foreground = _fgBrush,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.Wrap,
                    MaxHeight = 30,
                    Margin = new Thickness(0, 5, 0, 0)
                };

                sp.Children.Add(img);
                sp.Children.Add(lbl);
                tile.Child = sp;

                tile.MouseLeftButtonUp += delegate { LaunchApp(captured); };

                // Build context menu lazily so rendering tiles stays instant
                tile.ContextMenu = new ContextMenu();
                tile.ContextMenuOpening += delegate
                {
                    ContextMenu cm = tile.ContextMenu;
                    if (cm == null || cm.Items.Count > 0) return;

                    MenuItem openMi = new MenuItem { Header = "Abrir" };
                    openMi.Click += delegate { LaunchApp(captured); };
                    cm.Items.Add(openMi);

                    if (captured.CanPin && !string.IsNullOrEmpty(captured.PinPath))
                    {
                        MenuItem pinMi = new MenuItem { Header = "Fixar na MyDock" };
                        pinMi.Click += delegate
                        {
                            if (PinnedAppsService.TryAdd(_config, captured.Name, captured.PinPath, captured.Arguments) != null)
                            {
                                _config.Save();
                                _dock.RefreshDockItems(true);
                            }
                        };
                        cm.Items.Add(pinMi);
                    }
                };

                captured.CachedTile = tile;
                captured.CachedImage = img;
            }
            else
            {
                // If icon finished caching while tile was detached, bind it immediately
                if (captured.CachedImage != null && captured.CachedImage.Source == null)
                {
                    ImageSource c = IconExtractor.TryGetCachedIcon(captured.IconPath);
                    if (c != null) captured.CachedImage.Source = c;
                }
                tile.Background = Brushes.Transparent;
                tile.BorderBrush = Brushes.Transparent;
            }

            tile.Tag = tileIndex;
            _renderedItems.Add(captured);
            _renderedTiles.Add(tile);
            _appsGrid.Children.Add(tile);
        }

        private void LaunchApp(LauncherItem app)
        {
            if (app.Action != null)
            {
                try { app.Action(); } catch { }
                return;
            }
            if (string.IsNullOrEmpty(app.LaunchPath)) return;

            SafeClose();
            try
            {
                if (app.LaunchPath.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", app.LaunchPath) { UseShellExecute = true });
                }
                else
                {
                    Process.Start(new ProcessStartInfo(app.LaunchPath) { UseShellExecute = true });
                }
            }
            catch { }
        }
    }

    public class TrayOverflowPopupWindow : Window
    {
        private bool _isClosing = false;

        public void SafeClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try { Close(); } catch { }
            }));
        }

        private readonly DockWindow _dock;
        private readonly Brush _hoverBrush;
        private readonly Brush _fgBrush;
        private readonly Brush _subBrush;
        private readonly WrapPanel _grid;

        public TrayOverflowPopupWindow(DockConfig config, DockWindow dock, double leftX, double topY)
        {
            _dock = dock;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 252; // 5 crisp icons per row (5 * 42 + padding)
            SizeToContent = SizeToContent.Height;

            ThemePalette pal = ThemePalette.Get(config.Theme);
            VectorIcons.ApplyModernScrollBar(this, pal.IsLight);
            Brush bgBrush = pal.PopupBg;
            _hoverBrush = pal.HoverBg;
            Brush borderBrush = pal.PopupBorder;
            _fgBrush = pal.Fg;
            _subBrush = pal.SubFg;

            _grid = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left
            };

            Border shell = new Border
            {
                Background = bgBrush,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12),
                Margin = new Thickness(8),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 20, ShadowDepth = 5, Opacity = 0.48 },
                Child = _grid
            };

            Content = shell;

            Loaded += delegate
            {
                Left = VectorIcons.ClampPopupLeft(config, this, leftX - 24);
                Top = topY + 4;
                Activate();
                VectorIcons.AnimatePopupEntrance(shell);
                LoadTrayAppsAsync();
            };

            Closing += delegate { _isClosing = true; };
            Deactivated += delegate { SafeClose(); };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) SafeClose();
            };
        }

        private void LoadTrayAppsAsync()
        {
            _grid.Children.Clear();
            _grid.Children.Add(new TextBlock
            {
                Text = "Carregando...",
                FontSize = 11.5,
                Foreground = _subBrush,
                Margin = new Thickness(4)
            });

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<TrayAppInfo> apps = TrayAppsService.GetBackgroundTrayApps();
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!IsLoaded) return;
                    _grid.Children.Clear();

                    if (apps.Count == 0)
                    {
                        _grid.Children.Add(new TextBlock
                        {
                            Text = "Nenhum app em segundo plano.",
                            FontSize = 11.5,
                            Foreground = _subBrush,
                            Margin = new Thickness(4)
                        });
                        return;
                    }

                    foreach (TrayAppInfo app in apps)
                    {
                        TrayAppInfo captured = app;
                        Border cell = new Border
                        {
                            Width = 40,
                            Height = 40,
                            CornerRadius = new CornerRadius(9),
                            Margin = new Thickness(1),
                            Background = Brushes.Transparent,
                            Cursor = Cursors.Hand,
                            ToolTip = captured.Name
                        };

                        cell.MouseEnter += delegate { cell.Background = _hoverBrush; };
                        cell.MouseLeave += delegate { cell.Background = Brushes.Transparent; };

                        Image img = new Image
                        {
                            Width = 22,
                            Height = 22,
                            Stretch = Stretch.Uniform,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Source = IconExtractor.GetIconForPath(captured.ExecutablePath, captured.MainWindowHandle)
                        };
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                        cell.Child = img;

                        cell.MouseLeftButtonUp += delegate { ActivateTrayApp(captured); };

                        ContextMenu cm = new ContextMenu();
                        MenuItem openMi = new MenuItem { Header = "Abrir " + captured.Name };
                        openMi.Click += delegate { ActivateTrayApp(captured); };
                        MenuItem folderMi = new MenuItem { Header = "Abrir local do arquivo" };
                        folderMi.Click += delegate
                        {
                            try { Process.Start("explorer.exe", "/select,\"" + captured.ExecutablePath + "\""); } catch { }
                            Close();
                        };
                        MenuItem killMi = new MenuItem { Header = "Encerrar processo" };
                        killMi.Click += delegate
                        {
                            try
                            {
                                Process proc = Process.GetProcessById(captured.ProcessId);
                                proc.Kill();
                            }
                            catch { }
                            LoadTrayAppsAsync();
                        };
                        cm.Items.Add(openMi);
                        cm.Items.Add(folderMi);
                        cm.Items.Add(new Separator());
                        cm.Items.Add(killMi);
                        cell.ContextMenu = cm;

                        _grid.Children.Add(cell);
                    }
                }));
            });
        }

        private void ActivateTrayApp(TrayAppInfo app)
        {
            SafeClose();
            string exeName = System.IO.Path.GetFileName(app.ExecutablePath);
            if (string.Equals(exeName, "MyDock.exe", StringComparison.OrdinalIgnoreCase))
            {
                _dock.OpenSettings();
                return;
            }
            if (string.Equals(exeName, "SecurityHealthSystray.exe", StringComparison.OrdinalIgnoreCase))
            {
                try { Process.Start(new ProcessStartInfo("windowsdefender:") { UseShellExecute = true }); } catch { }
                return;
            }

            IntPtr targetHwnd = Win32Interop.FindBestAppWindowForPid((uint)app.ProcessId, true);
            if (targetHwnd == IntPtr.Zero && app.MainWindowHandle != IntPtr.Zero && Win32Interop.IsRealAppWindow(app.MainWindowHandle, true))
            {
                targetHwnd = app.MainWindowHandle;
            }
            if (targetHwnd == IntPtr.Zero)
            {
                targetHwnd = Win32Interop.FindHiddenTrayWindowByPath(app.ExecutablePath, "");
            }

            if (targetHwnd != IntPtr.Zero)
            {
                Win32Interop.ForceForegroundWindow(targetHwnd);
                return;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(app.ExecutablePath) { UseShellExecute = true };
                if (File.Exists(app.ExecutablePath))
                {
                    string workDir = System.IO.Path.GetDirectoryName(app.ExecutablePath);
                    if (!string.IsNullOrEmpty(workDir) && Directory.Exists(workDir))
                        psi.WorkingDirectory = workDir;
                }
                Process.Start(psi);
            }
            catch { }
        }
    }

    public class SystemMenuPopupWindow : Window
    {
        private bool _isClosing = false;

        public void SafeClose()
        {
            if (_isClosing) return;
            _isClosing = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try { Close(); } catch { }
            }));
        }

        public SystemMenuPopupWindow(DockConfig config, DockWindow dock, TopBarWindow topBar, double leftX, double topY)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 264;
            SizeToContent = SizeToContent.Height;

            ThemePalette pal = ThemePalette.Get(config.Theme);
            VectorIcons.ApplyModernScrollBar(this, pal.IsLight);

            Brush bgBrush = pal.PopupBg;
            Brush hoverBrush = pal.HoverBg;
            Brush dangerHoverBrush = new SolidColorBrush(Color.FromArgb(55, 239, 68, 68));
            Brush borderBrush = pal.PopupBorder;
            Brush divBrush = pal.Divider;
            Brush fgBrush = pal.Fg;
            Brush dangerFg = new SolidColorBrush(Color.FromRgb(248, 113, 113));

            StackPanel root = new StackPanel();

            // Header with MyDock logo
            StackPanel header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 4, 8, 8)
            };
            try
            {
                string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                if (System.IO.File.Exists(logoPath))
                {
                    Image logoImg = new Image
                    {
                        Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPath, UriKind.Absolute)),
                        Width = 20,
                        Height = 20,
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
                    header.Children.Add(logoImg);
                }
            }
            catch { }

            header.Children.Add(new TextBlock
            {
                Text = "MyDock",
                FontFamily = new FontFamily("Segoe UI Semibold"),
                FontSize = 13,
                Foreground = fgBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            root.Children.Add(header);

            root.Children.Add(new Border { Height = 1, Background = divBrush, Margin = new Thickness(4, 0, 4, 6) });

            root.Children.Add(CreateMenuRow(
                VectorIcons.CreateLogoIcon(fgBrush),
                "Abrir Menu Iniciar do Windows",
                fgBrush, hoverBrush,
                delegate { SafeClose(); Win32Interop.SendWinKey(); }));

            if (topBar != null)
            {
                root.Children.Add(CreateMenuRow(
                    VectorIcons.CreateWifiIcon(fgBrush, true),
                    "Central de Controle",
                    fgBrush, hoverBrush,
                    delegate { SafeClose(); topBar.OpenControlCenter(); }));

                root.Children.Add(CreateMenuRow(
                    VectorIcons.CreatePathIcon("M3,12 H7 L10,5 L14,19 L17,12 H21", 14, fgBrush, true),
                    "Monitor do Sistema",
                    fgBrush, hoverBrush,
                    delegate { SafeClose(); topBar.OpenSystemMonitor(); }));

                root.Children.Add(CreateMenuRow(
                    VectorIcons.CreatePathIcon("M4,6 H20 V20 H4 Z M4,10 H20 M8,3 V6 M16,3 V6", 14, fgBrush, true),
                    "Calendário",
                    fgBrush, hoverBrush,
                    delegate { SafeClose(); topBar.OpenCalendar(); }));

                root.Children.Add(CreateMenuRow(
                    VectorIcons.CreateChevronDownIcon(fgBrush),
                    "Bandeja de apps ocultos",
                    fgBrush, hoverBrush,
                    delegate { SafeClose(); topBar.OpenTrayOverflow(); }));

                root.Children.Add(new Border { Height = 1, Background = divBrush, Margin = new Thickness(4, 6, 4, 6) });
            }

            root.Children.Add(CreateMenuRow(
                VectorIcons.CreatePathIcon("M12,15 A3,3 0 1,0 12,9 A3,3 0 1,0 12,15 M19.4,15 A1.6,1.6 0 0,0 19.7,16.8 L19.8,16.9 A2,2 0 1,1 16.9,19.8 L16.8,19.7 A1.6,1.6 0 0,0 15,19.4 A1.6,1.6 0 0,0 14,20.9 V21 A2,2 0 1,1 10,21 V20.9 A1.6,1.6 0 0,0 9,19.4 A1.6,1.6 0 0,0 7.2,19.7 L7.1,19.8 A2,2 0 1,1 4.2,16.9 L4.3,16.8 A1.6,1.6 0 0,0 4.6,15 A1.6,1.6 0 0,0 3.1,14 H3 A2,2 0 1,1 3,10 H3.1 A1.6,1.6 0 0,0 4.6,9 A1.6,1.6 0 0,0 4.3,7.2 L4.2,7.1 A2,2 0 1,1 7.1,4.2 L7.2,4.3 A1.6,1.6 0 0,0 9,4.6 A1.6,1.6 0 0,0 10,3.1 V3 A2,2 0 1,1 14,3 V3.1 A1.6,1.6 0 0,0 15,4.6 A1.6,1.6 0 0,0 16.8,4.3 L16.9,4.2 A2,2 0 1,1 19.8,7.1 L19.7,7.2 A1.6,1.6 0 0,0 19.4,9 A1.6,1.6 0 0,0 20.9,10 H21 A2,2 0 1,1 21,14 H20.9 A1.6,1.6 0 0,0 19.4,15 Z", 14, fgBrush, true),
                "Configurações do MyDock...",
                fgBrush, hoverBrush,
                delegate { SafeClose(); dock.OpenSettings(); }));

            root.Children.Add(CreateMenuRow(
                VectorIcons.CreatePathIcon("M4,6 H20 V18 H4 Z M4,10 H20", 14, fgBrush, true),
                "Configurações do Windows",
                fgBrush, hoverBrush,
                delegate
                {
                    SafeClose();
                    try { Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true }); } catch { }
                }));

            root.Children.Add(CreateMenuRow(
                VectorIcons.CreatePathIcon("M3,12 H7 L10,5 L14,19 L17,12 H21", 14, fgBrush, true),
                "Gerenciador de Tarefas",
                fgBrush, hoverBrush,
                delegate
                {
                    SafeClose();
                    try { Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); } catch { }
                }));

            root.Children.Add(new Border { Height = 1, Background = divBrush, Margin = new Thickness(4, 6, 4, 6) });

            root.Children.Add(CreateMenuRow(
                VectorIcons.CreatePathIcon("M3,17 H21 V20 H3 Z M12,4 V13 M8,9 L12,13 L16,9", 14, fgBrush, true),
                "Restaurar Barra de Tarefas",
                fgBrush, hoverBrush,
                delegate
                {
                    SafeClose();
                    config.HideWindowsTaskbar = false;
                    config.Save();
                    dock.ApplyConfig();
                }));

            root.Children.Add(CreateMenuRow(
                VectorIcons.CreatePathIcon("M9,21 H5 A2,2 0 0,1 3,19 V5 A2,2 0 0,1 5,3 H9 M16,17 L21,12 L16,7 M21,12 H9", 14, dangerFg, true),
                "Sair do MyDock",
                dangerFg, dangerHoverBrush,
                delegate { SafeClose(); Application.Current.Shutdown(); }));

            Border shell = new Border
            {
                Background = bgBrush,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(8),
                Margin = new Thickness(8),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 6, Opacity = 0.5 },
                Child = root
            };

            Content = shell;

            Loaded += delegate
            {
                Left = VectorIcons.ClampPopupLeft(config, this, leftX);
                Top = topY + 4;
                Activate();
                VectorIcons.AnimatePopupEntrance(shell);
            };

            Closing += delegate { _isClosing = true; };
            Deactivated += delegate { SafeClose(); };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) SafeClose();
            };
        }

        private Border CreateMenuRow(UIElement icon, string text, Brush fg, Brush hoverBg, Action onClick)
        {
            Border row = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 1, 0, 1),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            DockPanel dp = new DockPanel();
            Border iconWrap = new Border
            {
                Width = 18,
                Height = 18,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = icon
            };
            DockPanel.SetDock(iconWrap, Dock.Left);

            TextBlock lbl = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12.5,
                Foreground = fg,
                VerticalAlignment = VerticalAlignment.Center
            };

            dp.Children.Add(iconWrap);
            dp.Children.Add(lbl);
            row.Child = dp;

            row.MouseEnter += delegate { row.Background = hoverBg; };
            row.MouseLeave += delegate { row.Background = Brushes.Transparent; };
            row.MouseLeftButtonUp += delegate { onClick(); };
            return row;
        }
    }
}

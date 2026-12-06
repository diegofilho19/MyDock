using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace MyDock
{
    public class WindowPreviewPopup : Window
    {
        private readonly DockConfig _config;
        private readonly StackPanel _cardsPanel;
        private readonly Border _shellBorder;
        private readonly List<IntPtr> _registeredThumbnails = new List<IntPtr>();
        private readonly List<ThumbSlot> _slots = new List<ThumbSlot>();

        private IntPtr _hwnd = IntPtr.Zero;
        private bool _isPointerInside = false;

        public bool IsPointerInside { get { return _isPointerInside; } }
        public event Action PreviewDismissRequested;

        private class ThumbSlot
        {
            public IntPtr TargetHwnd;
            public Border Placeholder;
        }

        public WindowPreviewPopup(DockConfig config)
        {
            _config = config;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = false; // Required for native DWM live thumbnails
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            _cardsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(8)
            };

            _shellBorder = new Border
            {
                BorderThickness = new Thickness(1),
                Child = _cardsPanel
            };

            Content = _shellBorder;

            MouseEnter += delegate { _isPointerInside = true; };
            MouseLeave += delegate { _isPointerInside = false; };

            SourceInitialized += delegate
            {
                _hwnd = new WindowInteropHelper(this).Handle;
                Win32Interop.MakeNoActivateToolWindow(_hwnd);
                Win32Interop.SetRoundedCorners(_hwnd);
            };

            Closed += delegate { UnregisterAllThumbnails(); };
        }

        public void ShowForEntry(DockEntry entry, double anchorCenterX, double dockTopY)
        {
            if (entry == null || entry.Windows == null || entry.Windows.Count == 0)
            {
                HidePreview();
                return;
            }

            UnregisterAllThumbnails();
            _slots.Clear();
            _cardsPanel.Children.Clear();

            bool isLight = string.Equals(_config.Theme, "Light", StringComparison.OrdinalIgnoreCase);
            bool isMid = string.Equals(_config.Theme, "Midnight", StringComparison.OrdinalIgnoreCase);

            Brush bgBrush = isLight
                ? new SolidColorBrush(Color.FromRgb(242, 244, 248))
                : (isMid ? new SolidColorBrush(Color.FromRgb(14, 18, 32)) : new SolidColorBrush(Color.FromRgb(24, 26, 32)));
            Brush cardBrush = isLight
                ? new SolidColorBrush(Color.FromRgb(255, 255, 255))
                : new SolidColorBrush(Color.FromRgb(36, 39, 48));
            Brush hoverBrush = isLight
                ? new SolidColorBrush(Color.FromRgb(228, 234, 244))
                : new SolidColorBrush(Color.FromRgb(48, 52, 66));
            Brush borderBrush = isLight
                ? new SolidColorBrush(Color.FromArgb(60, 0, 0, 0))
                : new SolidColorBrush(Color.FromArgb(65, 255, 255, 255));
            Brush fgBrush = isLight ? new SolidColorBrush(Color.FromRgb(22, 24, 30)) : Brushes.White;
            Brush subBrush = isLight ? new SolidColorBrush(Color.FromRgb(95, 100, 115)) : new SolidColorBrush(Color.FromRgb(170, 176, 190));

            Background = bgBrush;
            _shellBorder.Background = bgBrush;
            _shellBorder.BorderBrush = borderBrush;

            int maxCards = Math.Min(4, entry.Windows.Count);
            for (int i = 0; i < maxCards; i++)
            {
                IntPtr targetHwnd = entry.Windows[i];
                string winTitle = Win32Interop.GetWindowTitle(targetHwnd);
                if (string.IsNullOrEmpty(winTitle)) winTitle = entry.Name;

                Border card = new Border
                {
                    Width = 216,
                    Background = cardBrush,
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(8, 6, 8, 8),
                    Margin = new Thickness(4),
                    Cursor = Cursors.Hand
                };

                card.MouseEnter += delegate { card.Background = hoverBrush; };
                card.MouseLeave += delegate { card.Background = cardBrush; };

                StackPanel sp = new StackPanel();

                // Header: App icon + window title + close X
                DockPanel header = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };

                Border closeBtn = new Border
                {
                    Width = 20,
                    Height = 20,
                    CornerRadius = new CornerRadius(5),
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand,
                    ToolTip = "Fechar janela",
                    Child = new TextBlock
                    {
                        Text = "✕",
                        FontSize = 10.5,
                        Foreground = subBrush,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                closeBtn.MouseEnter += delegate
                {
                    closeBtn.Background = new SolidColorBrush(Color.FromArgb(90, 239, 68, 68));
                    ((TextBlock)closeBtn.Child).Foreground = Brushes.White;
                };
                closeBtn.MouseLeave += delegate
                {
                    closeBtn.Background = Brushes.Transparent;
                    ((TextBlock)closeBtn.Child).Foreground = subBrush;
                };
                closeBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    Win32Interop.PostMessage(targetHwnd, Win32Interop.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    HidePreview();
                    if (PreviewDismissRequested != null) PreviewDismissRequested();
                };
                DockPanel.SetDock(closeBtn, Dock.Right);
                header.Children.Add(closeBtn);

                if (entry.Icon != null)
                {
                    Image miniIcon = new Image
                    {
                        Source = entry.Icon,
                        Width = 14,
                        Height = 14,
                        Margin = new Thickness(0, 0, 6, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    RenderOptions.SetBitmapScalingMode(miniIcon, BitmapScalingMode.HighQuality);
                    DockPanel.SetDock(miniIcon, Dock.Left);
                    header.Children.Add(miniIcon);
                }

                TextBlock titleLbl = new TextBlock
                {
                    Text = winTitle,
                    FontFamily = new FontFamily("Segoe UI Semibold"),
                    FontSize = 11.5,
                    Foreground = fgBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                header.Children.Add(titleLbl);
                sp.Children.Add(header);

                // Placeholder box where DWM draws the live thumbnail
                Border thumbBox = new Border
                {
                    Width = 198,
                    Height = 118,
                    CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0))
                };
                sp.Children.Add(thumbBox);

                card.Child = sp;
                card.MouseLeftButtonUp += delegate
                {
                    Win32Interop.FocusOrToggleWindow(targetHwnd);
                    HidePreview();
                    if (PreviewDismissRequested != null) PreviewDismissRequested();
                };

                _cardsPanel.Children.Add(card);
                _slots.Add(new ThumbSlot { TargetHwnd = targetHwnd, Placeholder = thumbBox });
            }

            if (!IsVisible)
            {
                Show();
            }

            UpdateLayout();

            // Clamp position to the Dock's target monitor
            System.Windows.Forms.Screen scr = Win32Interop.GetTargetScreen(_config.DockMonitor);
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

            double minLeft = (scr.Bounds.Left / dpiX) + 8.0;
            double maxLeft = ((scr.Bounds.Right / dpiX) - ActualWidth) - 8.0;
            double desiredLeft = anchorCenterX - (ActualWidth / 2.0);
            Left = maxLeft < minLeft ? minLeft : Math.Max(minLeft, Math.Min(maxLeft, desiredLeft));
            Top = Math.Max((scr.Bounds.Top / dpiY) + 8.0, dockTopY - ActualHeight - 10.0);

            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(delegate
            {
                RegisterLiveThumbnails();
            }));
        }

        private void RegisterLiveThumbnails()
        {
            if (_hwnd == IntPtr.Zero || !IsVisible) return;
            UnregisterAllThumbnails();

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

            foreach (ThumbSlot slot in _slots)
            {
                try
                {
                    IntPtr thumbId;
                    if (Win32Interop.DwmRegisterThumbnail(_hwnd, slot.TargetHwnd, out thumbId) != 0 || thumbId == IntPtr.Zero)
                        continue;

                    _registeredThumbnails.Add(thumbId);

                    Point topLeft = slot.Placeholder.TranslatePoint(new Point(0, 0), this);
                    double boxW = slot.Placeholder.ActualWidth * dpiX;
                    double boxH = slot.Placeholder.ActualHeight * dpiY;
                    double boxL = topLeft.X * dpiX;
                    double boxT = topLeft.Y * dpiY;

                    Win32Interop.PSIZE srcSize;
                    int destL = (int)Math.Round(boxL);
                    int destT = (int)Math.Round(boxT);
                    int destR = (int)Math.Round(boxL + boxW);
                    int destB = (int)Math.Round(boxT + boxH);

                    if (Win32Interop.DwmQueryThumbnailSourceSize(thumbId, out srcSize) == 0 && srcSize.x > 0 && srcSize.y > 0)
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

                    Win32Interop.DwmUpdateThumbnailProperties(thumbId, ref props);
                }
                catch { }
            }
        }

        public void HidePreview()
        {
            UnregisterAllThumbnails();
            _isPointerInside = false;
            if (IsVisible)
            {
                Hide();
            }
        }

        private void UnregisterAllThumbnails()
        {
            foreach (IntPtr id in _registeredThumbnails)
            {
                try { Win32Interop.DwmUnregisterThumbnail(id); } catch { }
            }
            _registeredThumbnails.Clear();
        }
    }
}

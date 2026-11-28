using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace MyDock
{
    public class SettingsWindow : Window
    {
        private readonly DockConfig _config;
        private readonly DockWindow _dock;

        public SettingsWindow(DockConfig config, DockWindow dock)
        {
            _config = config;
            _dock = dock;

            Title = "Configurações do MyDock";
            Width = 440;
            Height = 560;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = new SolidColorBrush(Color.FromRgb(26, 27, 32));
            Foreground = Brushes.White;
            FontFamily = new FontFamily("Segoe UI");
            VectorIcons.ApplyModernScrollBar(this, false);

            try
            {
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                if (File.Exists(logoPath))
                {
                    Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPath, UriKind.Absolute));
                }
            }
            catch { }

            ScrollViewer scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.Padding = new Thickness(22);

            StackPanel root = new StackPanel();

            StackPanel headerRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            };
            try
            {
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                if (File.Exists(logoPath))
                {
                    Image logoImg = new Image
                    {
                        Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPath, UriKind.Absolute)),
                        Width = 30,
                        Height = 30,
                        Margin = new Thickness(0, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
                    headerRow.Children.Add(logoImg);
                }
            }
            catch { }

            TextBlock title = new TextBlock
            {
                Text = "MyDock — Personalização",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brushes.White
            };
            headerRow.Children.Add(title);
            root.Children.Add(headerRow);

            // Icon size slider
            AddSlider(root, "Tamanho dos ícones", 32, 72, _config.IconSize, "px", delegate(double v)
            {
                _config.IconSize = Math.Round(v);
                _config.Save();
                _dock.ApplyConfig();
            });

            // Magnification slider
            AddSlider(root, "Zoom ao passar o mouse", 1.0, 2.0, _config.MagnificationScale, "x", delegate(double v)
            {
                _config.MagnificationScale = Math.Round(v, 2);
                _config.Save();
            });

            // Bottom margin slider
            AddSlider(root, "Margem inferior", 0, 40, _config.BottomMargin, "px", delegate(double v)
            {
                _config.BottomMargin = Math.Round(v);
                _config.Save();
                _dock.PositionWindow();
            });

            // Background opacity slider
            AddSlider(root, "Opacidade do fundo", 0.25, 0.98, _config.BackgroundOpacity, "", delegate(double v)
            {
                _config.BackgroundOpacity = Math.Round(v, 2);
                _config.Save();
                _dock.ApplyConfig();
            });

            // Theme picker
            TextBlock themeLabel = new TextBlock
            {
                Text = "Tema visual",
                Margin = new Thickness(0, 8, 0, 6),
                Foreground = new SolidColorBrush(Color.FromRgb(200, 205, 215))
            };
            root.Children.Add(themeLabel);

            ComboBox themeBox = new ComboBox
            {
                Height = 32,
                Margin = new Thickness(0, 0, 0, 14)
            };
            themeBox.Items.Add("Dark");
            themeBox.Items.Add("Midnight");
            themeBox.Items.Add("Light");
            themeBox.SelectedItem = _config.Theme;
            if (themeBox.SelectedIndex < 0) themeBox.SelectedIndex = 0;
            themeBox.SelectionChanged += delegate
            {
                string sel = themeBox.SelectedItem as string;
                if (!string.IsNullOrEmpty(sel))
                {
                    _config.Theme = sel;
                    _config.Save();
                    _dock.ApplyConfig();
                }
            };
            root.Children.Add(themeBox);

            // Checkboxes
            AddCheckBox(root, "Mostrar aplicativos abertos na Dock", _config.ShowRunningApps, delegate(bool v)
            {
                _config.ShowRunningApps = v;
                _config.Save();
                _dock.RefreshDockItems(true);
            });

            AddCheckBox(root, "Auto-ocultar Dock (revela ao encostar o mouse embaixo)", _config.AutoHide, delegate(bool v)
            {
                _config.AutoHide = v;
                _config.Save();
            });

            AddCheckBox(root, "Mostrar Barra Superior estilo macOS (relógio, Wi-Fi, Iniciar)", _config.ShowTopBar, delegate(bool v)
            {
                _config.ShowTopBar = v;
                _config.Save();
                _dock.ApplyConfig();
            });

            AddCheckBox(root, "Ocultar Barra de Tarefas do Windows (restaura ao sair)", _config.HideWindowsTaskbar, delegate(bool v)
            {
                _config.HideWindowsTaskbar = v;
                _config.Save();
                _dock.ApplyConfig();
            });

            AddCheckBox(root, "Iniciar MyDock junto com o Windows", _config.StartWithWindows, delegate(bool v)
            {
                _config.StartWithWindows = v;
                _config.Save();
                DockConfig.ApplyStartupSetting(v);
            });

            // Add app button
            Button addAppBtn = new Button
            {
                Content = "+ Adicionar aplicativo ou atalho à Dock",
                Height = 36,
                Margin = new Thickness(0, 14, 0, 8),
                Background = new SolidColorBrush(Color.FromRgb(45, 110, 230)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            addAppBtn.Click += delegate
            {
                OpenFileDialog dlg = new OpenFileDialog();
                dlg.Filter = "Aplicativos e Atalhos (*.exe;*.lnk)|*.exe;*.lnk|Todos os arquivos (*.*)|*.*";
                dlg.Title = "Escolha um aplicativo para fixar na Dock";
                if (dlg.ShowDialog() == true)
                {
                    string target;
                    string args;
                    string name;
                    IconExtractor.ResolveShortcut(dlg.FileName, out target, out args, out name);
                    _config.PinnedApps.Add(new PinnedApp(name, target, args));
                    _config.Save();
                    _dock.RefreshDockItems(true);
                }
            };
            root.Children.Add(addAppBtn);

            TextBlock tip = new TextBlock
            {
                Text = "Dica: você também pode arrastar qualquer atalho (.lnk) ou programa (.exe) direto para cima da Dock para fixar.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(150, 156, 170)),
                Margin = new Thickness(0, 6, 0, 0)
            };
            root.Children.Add(tip);

            scroll.Content = root;
            Content = scroll;
        }

        private void AddSlider(StackPanel parent, string label, double min, double max, double initial, string suffix, Action<double> onChanged)
        {
            DockPanel header = new DockPanel { Margin = new Thickness(0, 4, 0, 2) };
            TextBlock lbl = new TextBlock
            {
                Text = label,
                Foreground = new SolidColorBrush(Color.FromRgb(200, 205, 215))
            };
            TextBlock valText = new TextBlock
            {
                Text = FormatValue(initial, suffix),
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(valText, Dock.Right);
            header.Children.Add(valText);
            header.Children.Add(lbl);
            parent.Children.Add(header);

            Slider slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                Value = initial,
                Margin = new Thickness(0, 0, 0, 10)
            };
            slider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                valText.Text = FormatValue(e.NewValue, suffix);
                onChanged(e.NewValue);
            };
            parent.Children.Add(slider);
        }

        private string FormatValue(double val, string suffix)
        {
            if (suffix == "x" || suffix == "")
                return string.Format("{0:0.00}{1}", val, suffix);
            return string.Format("{0:0}{1}", Math.Round(val), suffix);
        }

        private void AddCheckBox(StackPanel parent, string text, bool initial, Action<bool> onChanged)
        {
            CheckBox cb = new CheckBox
            {
                Content = text,
                IsChecked = initial,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 6, 0, 6)
            };
            cb.Checked += delegate { onChanged(true); };
            cb.Unchecked += delegate { onChanged(false); };
            parent.Children.Add(cb);
        }
    }
}

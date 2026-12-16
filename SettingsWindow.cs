using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;

namespace MyDock
{
    public class SettingsWindow : Window
    {
        private readonly DockConfig _config;
        private readonly DockWindow _dock;

        private readonly Brush _cardBrush = new SolidColorBrush(Color.FromArgb(225, 34, 37, 46));
        private readonly Brush _cardBorder = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
        private readonly Brush _fgBrush = Brushes.White;
        private readonly Brush _subBrush = new SolidColorBrush(Color.FromRgb(158, 165, 180));
        private readonly Brush _accentBrush = new SolidColorBrush(Color.FromRgb(56, 130, 246));
        private readonly Dictionary<string, Border> _themeButtons = new Dictionary<string, Border>(StringComparer.OrdinalIgnoreCase);
        private StackPanel _monitorsPanel = null;

        public SettingsWindow(DockConfig config, DockWindow dock)
        {
            _config = config;
            _dock = dock;

            Title = "Configurações do MyDock";
            Width = 520;
            Height = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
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

            Border shell = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(248, 20, 22, 28)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(65, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Margin = new Thickness(10),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 26, ShadowDepth = 8, Opacity = 0.58 }
            };

            DockPanel frame = new DockPanel();

            // Custom draggable Title Bar
            Border titleBar = new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(18, 14, 14, 12),
                BorderThickness = new Thickness(0, 0, 0, 1),
                BorderBrush = new SolidColorBrush(Color.FromArgb(28, 255, 255, 255))
            };
            titleBar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton == MouseButton.Left) DragMove();
            };

            DockPanel titleRow = new DockPanel();

            // Close button
            Border closeBtn = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "Fechar",
                Child = new TextBlock
                {
                    Text = "✕",
                    FontSize = 13,
                    Foreground = _subBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            closeBtn.MouseEnter += delegate
            {
                closeBtn.Background = new SolidColorBrush(Color.FromArgb(75, 239, 68, 68));
                ((TextBlock)closeBtn.Child).Foreground = Brushes.White;
            };
            closeBtn.MouseLeave += delegate
            {
                closeBtn.Background = Brushes.Transparent;
                ((TextBlock)closeBtn.Child).Foreground = _subBrush;
            };
            closeBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                Close();
            };
            DockPanel.SetDock(closeBtn, Dock.Right);
            titleRow.Children.Add(closeBtn);

            // Logo + Title
            StackPanel brand = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            try
            {
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                if (File.Exists(logoPath))
                {
                    Image logoImg = new Image
                    {
                        Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPath, UriKind.Absolute)),
                        Width = 28,
                        Height = 28,
                        Margin = new Thickness(0, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
                    brand.Children.Add(logoImg);
                }
            }
            catch { }

            StackPanel titleTexts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleTexts.Children.Add(new TextBlock
            {
                Text = "MyDock",
                FontSize = 15.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush
            });
            titleTexts.Children.Add(new TextBlock
            {
                Text = "Personalização da Dock e Barra Superior",
                FontSize = 11,
                Foreground = _subBrush
            });
            brand.Children.Add(titleTexts);
            titleRow.Children.Add(brand);

            titleBar.Child = titleRow;
            DockPanel.SetDock(titleBar, Dock.Top);
            frame.Children.Add(titleBar);

            // Scrollable content area
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(18, 14, 18, 18)
            };

            StackPanel content = new StackPanel();

            // SECTION 1: APARÊNCIA & TEMA
            StackPanel appearanceCard = CreateSectionCard(content, "Aparência e Tema");
            AddThemeSelector(appearanceCard);
            double initialTopOp = _config.TopBarOpacity >= 0 ? _config.TopBarOpacity : _config.BackgroundOpacity;
            AddSlider(appearanceCard, "Opacidade da Barra Superior (Top Bar)", 0.0, 1.0, initialTopOp, "%", true, delegate(double v)
            {
                _config.TopBarOpacity = Math.Round(v, 2);
                _config.Save();
                _dock.ApplyConfig();
            });
            AddSlider(appearanceCard, "Opacidade da Dock (atalhos)", 0.0, 1.0, _config.BackgroundOpacity, "%", true, delegate(double v)
            {
                _config.BackgroundOpacity = Math.Round(v, 2);
                _config.Save();
                _dock.ApplyConfig();
            });

            // SECTION 1.5: MONITORES
            StackPanel monitorsCard = CreateSectionCard(content, "Monitores");
            monitorsCard.Children.Add(new TextBlock
            {
                Text = "Escolha em qual monitor exibir a Dock Inferior e a Barra Superior (clique novamente para ocultar):",
                FontSize = 11.5,
                Foreground = _subBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
            _monitorsPanel = new StackPanel();
            monitorsCard.Children.Add(_monitorsPanel);
            RefreshMonitorsList();

            // SECTION 2: BARRA SUPERIOR (TOP BAR)
            StackPanel topBarCard = CreateSectionCard(content, "Barra Superior (Top Bar)");
            AddToggleSwitch(topBarCard, "Mostrar Barra Superior", "Exibe a barra fixa estilo macOS no topo da tela", _config.ShowTopBar, delegate(bool v)
            {
                _config.ShowTopBar = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddSlider(topBarCard, "Altura da Barra Superior", 26, 40, _config.TopBarHeight, "px", false, delegate(double v)
            {
                _config.TopBarHeight = Math.Round(v);
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(topBarCard, "Indicador CPU · RAM", "Mostra uso em tempo real e Monitor do Sistema ao clicar", _config.TopBarShowHardware, delegate(bool v)
            {
                _config.TopBarShowHardware = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(topBarCard, "Bandeja de apps ocultos (⌄)", "Exibe a setinha de aplicativos em segundo plano", _config.TopBarShowTrayChevron, delegate(bool v)
            {
                _config.TopBarShowTrayChevron = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(topBarCard, "Ícone de Busca (🔍)", "Atalho rápido para a pesquisa do Windows", _config.TopBarShowSearch, delegate(bool v)
            {
                _config.TopBarShowSearch = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(topBarCard, "Mostrar segundos no relógio", "Exibe HH:mm:ss no relógio centralizado", _config.TopBarShowSeconds, delegate(bool v)
            {
                _config.TopBarShowSeconds = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(topBarCard, "Ocultar em tela cheia", "Esconde a Barra Superior e a Dock em vídeos e jogos", _config.AutoHideOnFullscreen, delegate(bool v)
            {
                _config.AutoHideOnFullscreen = v;
                _config.Save();
            });

            // SECTION 3: DOCK INFERIOR
            StackPanel dockCard = CreateSectionCard(content, "Dock Inferior");
            AddToggleSwitch(dockCard, "Mostrar Dock Inferior", "Exibe a dock de aplicativos na parte inferior da tela", _config.ShowDock, delegate(bool v)
            {
                _config.ShowDock = v;
                _config.Save();
                _dock.ApplyConfig();
                RefreshMonitorsList();
            });
            AddSlider(dockCard, "Tamanho dos ícones", 32, 72, _config.IconSize, "px", false, delegate(double v)
            {
                _config.IconSize = Math.Round(v);
                _config.Save();
                _dock.ApplyConfig();
            });
            AddSlider(dockCard, "Zoom ao passar o mouse", 1.0, 2.0, _config.MagnificationScale, "x", false, delegate(double v)
            {
                _config.MagnificationScale = Math.Round(v, 2);
                _config.Save();
            });
            AddSlider(dockCard, "Margem inferior", 0, 40, _config.BottomMargin, "px", false, delegate(double v)
            {
                _config.BottomMargin = Math.Round(v);
                _config.Save();
                _dock.PositionWindow();
            });
            AddToggleSwitch(dockCard, "Mostrar aplicativos abertos", "Exibe janelas em execução com indicador abaixo do ícone", _config.ShowRunningApps, delegate(bool v)
            {
                _config.ShowRunningApps = v;
                _config.Save();
                _dock.RefreshDockItems(true);
            });
            AddToggleSwitch(dockCard, "Auto-ocultar Dock", "Revela a Dock ao encostar o mouse na borda inferior", _config.AutoHide, delegate(bool v)
            {
                _config.AutoHide = v;
                _config.Save();
            });

            Border addAppBtn = new Border
            {
                Background = _accentBrush,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 8, 0, 2),
                Cursor = Cursors.Hand,
                Child = new TextBlock
                {
                    Text = "+ Adicionar aplicativo ou atalho à Dock",
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            };
            addAppBtn.MouseLeftButtonUp += delegate
            {
                OpenFileDialog dlg = new OpenFileDialog();
                dlg.Filter = "Aplicativos e Atalhos (*.exe;*.lnk)|*.exe;*.lnk|Todos os arquivos (*.*)|*.*";
                dlg.Title = "Escolha um aplicativo para fixar na Dock";
                if (dlg.ShowDialog() == true)
                {
                    string target, args, name;
                    IconExtractor.ResolveShortcut(dlg.FileName, out target, out args, out name);
                    _config.PinnedApps.Add(new PinnedApp(name, target, args));
                    _config.Save();
                    _dock.RefreshDockItems(true);
                }
            };
            dockCard.Children.Add(addAppBtn);

            // SECTION 4: SISTEMA
            StackPanel sysCard = CreateSectionCard(content, "Sistema");
            AddToggleSwitch(sysCard, "Alt+Tab customizado (estilo macOS)", "Substitui o Alt+Tab padrão por uma pílula translúcida com ícones grandes", _config.CustomAltTab, delegate(bool v)
            {
                _config.CustomAltTab = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(sysCard, "Ocultar Barra de Tarefas do Windows", "Usa apenas o MyDock (restaura automaticamente ao sair)", _config.HideWindowsTaskbar, delegate(bool v)
            {
                _config.HideWindowsTaskbar = v;
                _config.Save();
                _dock.ApplyConfig();
            });
            AddToggleSwitch(sysCard, "Iniciar com o Windows", "Abre o MyDock automaticamente ao ligar o PC", _config.StartWithWindows, delegate(bool v)
            {
                _config.StartWithWindows = v;
                _config.Save();
                DockConfig.ApplyStartupSetting(v);
            });

            TextBlock tip = new TextBlock
            {
                Text = "Dica: arraste qualquer atalho (.lnk) ou programa (.exe) direto para cima da Dock para fixar.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 11.5,
                Foreground = _subBrush,
                Margin = new Thickness(4, 2, 4, 4)
            };
            content.Children.Add(tip);

            scroll.Content = content;
            frame.Children.Add(scroll);

            shell.Child = frame;
            Content = shell;

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) Close();
            };
        }

        private StackPanel CreateSectionCard(StackPanel parent, string sectionTitle)
        {
            TextBlock hdr = new TextBlock
            {
                Text = sectionTitle.ToUpperInvariant(),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = _subBrush,
                Margin = new Thickness(4, 4, 0, 6)
            };
            parent.Children.Add(hdr);

            StackPanel inner = new StackPanel();
            Border card = new Border
            {
                Background = _cardBrush,
                BorderBrush = _cardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 14),
                Child = inner
            };
            parent.Children.Add(card);
            return inner;
        }

        private void AddThemeSelector(StackPanel parent)
        {
            TextBlock lbl = new TextBlock
            {
                Text = "Tema visual",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _fgBrush,
                Margin = new Thickness(0, 0, 0, 8)
            };
            parent.Children.Add(lbl);

            // Row 1: Classic themes
            Grid g1 = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddThemeOption(g1, 0, "Dark", "Escuro");
            AddThemeOption(g1, 2, "Midnight", "Meia-noite");
            AddThemeOption(g1, 4, "Light", "Claro");
            parent.Children.Add(g1);

            // Row 2: Liquid Glass themes
            Grid g2 = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddThemeOption(g2, 0, "LiquidDark", "✦ Liquid Glass Escuro");
            AddThemeOption(g2, 2, "LiquidLight", "✦ Liquid Glass Claro");
            parent.Children.Add(g2);

            RefreshThemeButtons();
        }

        private void AddThemeOption(Grid grid, int col, string themeKey, string label)
        {
            Border pill = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 8, 8, 8),
                BorderThickness = new Thickness(1.2),
                Cursor = Cursors.Hand,
                Child = new TextBlock
                {
                    Text = label,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            };
            pill.MouseLeftButtonUp += delegate
            {
                _config.Theme = themeKey;
                _config.Save();
                _dock.ApplyConfig();
                RefreshThemeButtons();
            };
            _themeButtons[themeKey] = pill;
            Grid.SetColumn(pill, col);
            grid.Children.Add(pill);
        }

        private void RefreshThemeButtons()
        {
            foreach (KeyValuePair<string, Border> kvp in _themeButtons)
            {
                bool active = string.Equals(kvp.Key, _config.Theme, StringComparison.OrdinalIgnoreCase);
                kvp.Value.Background = active
                    ? new SolidColorBrush(Color.FromArgb(65, 56, 130, 246))
                    : new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
                kvp.Value.BorderBrush = active
                    ? _accentBrush
                    : new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
            }
        }

        private void RefreshMonitorsList()
        {
            if (_monitorsPanel == null) return;
            _monitorsPanel.Children.Clear();

            System.Windows.Forms.Screen[] screens = System.Windows.Forms.Screen.AllScreens;
            System.Windows.Forms.Screen activeDockScr = Win32Interop.GetTargetScreen(_config.DockMonitor);
            System.Windows.Forms.Screen activeTopScr = Win32Interop.GetTargetScreen(_config.TopBarMonitor);

            for (int i = 0; i < screens.Length; i++)
            {
                System.Windows.Forms.Screen scr = screens[i];
                string devName = scr.DeviceName;
                bool isDockHere = _config.ShowDock && string.Equals(activeDockScr.DeviceName, devName, StringComparison.OrdinalIgnoreCase);
                bool isTopHere = _config.ShowTopBar && string.Equals(activeTopScr.DeviceName, devName, StringComparison.OrdinalIgnoreCase);

                Border row = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 3, 0, 3)
                };

                DockPanel dp = new DockPanel();

                StackPanel pills = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                Border dockPill = CreateMonitorPill("Dock", isDockHere, delegate
                {
                    if (isDockHere)
                    {
                        _config.ShowDock = false;
                    }
                    else
                    {
                        _config.DockMonitor = devName;
                        _config.ShowDock = true;
                    }
                    _config.Save();
                    _dock.ApplyConfig();
                    RefreshMonitorsList();
                });
                dockPill.Margin = new Thickness(0, 0, 6, 0);

                Border topPill = CreateMonitorPill("Top Bar", isTopHere, delegate
                {
                    if (isTopHere)
                    {
                        _config.ShowTopBar = false;
                    }
                    else
                    {
                        _config.TopBarMonitor = devName;
                        _config.ShowTopBar = true;
                    }
                    _config.Save();
                    _dock.ApplyConfig();
                    RefreshMonitorsList();
                });

                pills.Children.Add(dockPill);
                pills.Children.Add(topPill);
                DockPanel.SetDock(pills, Dock.Right);
                dp.Children.Add(pills);

                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                string label = "Monitor " + (i + 1) + (scr.Primary ? " (Principal)" : "");
                string res = scr.Bounds.Width + " × " + scr.Bounds.Height;
                info.Children.Add(new TextBlock { Text = label, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = _fgBrush });
                info.Children.Add(new TextBlock { Text = res, FontSize = 11, Foreground = _subBrush });
                dp.Children.Add(info);

                row.Child = dp;
                _monitorsPanel.Children.Add(row);
            }
        }

        private Border CreateMonitorPill(string text, bool active, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 5, 10, 5),
                BorderThickness = new Thickness(1),
                Background = active
                    ? new SolidColorBrush(Color.FromArgb(80, 56, 130, 246))
                    : new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
                BorderBrush = active
                    ? _accentBrush
                    : new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)),
                Cursor = Cursors.Hand,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = active ? Brushes.White : _subBrush
                }
            };
            b.MouseLeftButtonUp += delegate { onClick(); };
            return b;
        }

        private void AddSlider(StackPanel parent, string label, double min, double max, double initial, string suffix, bool isPercentRatio, Action<double> onChanged)
        {
            DockPanel header = new DockPanel { Margin = new Thickness(0, 4, 0, 2) };
            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                Foreground = _fgBrush
            };
            TextBlock valText = new TextBlock
            {
                Text = FormatValue(initial, suffix, isPercentRatio),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _subBrush,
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
                Value = Math.Max(min, Math.Min(max, initial)),
                Margin = new Thickness(0, 2, 0, 10)
            };
            slider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                valText.Text = FormatValue(e.NewValue, suffix, isPercentRatio);
                onChanged(e.NewValue);
            };
            parent.Children.Add(slider);
        }

        private string FormatValue(double val, string suffix, bool isPercentRatio)
        {
            if (isPercentRatio) return Math.Round(val * 100) + "%";
            if (suffix == "x") return string.Format("{0:0.00}x", val);
            return string.Format("{0:0}{1}", Math.Round(val), suffix);
        }

        private void AddToggleSwitch(StackPanel parent, string title, string subtitle, bool initial, Action<bool> onChanged)
        {
            bool state = initial;
            DockPanel row = new DockPanel
            {
                Margin = new Thickness(0, 6, 0, 6),
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent
            };

            // Modern pill toggle switch
            Border track = new Border
            {
                Width = 40,
                Height = 22,
                CornerRadius = new CornerRadius(11),
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(2),
                Margin = new Thickness(12, 0, 0, 0)
            };
            Border knob = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(9),
                Background = Brushes.White
            };
            track.Child = knob;

            Action updateVisual = delegate
            {
                track.Background = state ? _accentBrush : new SolidColorBrush(Color.FromArgb(65, 255, 255, 255));
                knob.HorizontalAlignment = state ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            };
            updateVisual();

            DockPanel.SetDock(track, Dock.Right);
            row.Children.Add(track);

            StackPanel texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = title, FontSize = 12.5, Foreground = _fgBrush });
            if (!string.IsNullOrEmpty(subtitle))
            {
                texts.Children.Add(new TextBlock { Text = subtitle, FontSize = 11, Foreground = _subBrush, TextWrapping = TextWrapping.Wrap });
            }
            row.Children.Add(texts);

            row.MouseLeftButtonUp += delegate
            {
                state = !state;
                updateVisual();
                onChanged(state);
            };

            parent.Children.Add(row);
        }
    }
}

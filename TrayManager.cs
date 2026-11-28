using System;
using System.Drawing;
using System.Windows.Forms;

namespace MyDock
{
    public class TrayManager : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly DockWindow _dock;

        public TrayManager(DockWindow dock)
        {
            _dock = dock;

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Text = "MyDock";
            _notifyIcon.Icon = CreateTrayIcon();
            _notifyIcon.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("Configurações...");
            settingsItem.Click += delegate
            {
                _dock.Dispatcher.BeginInvoke(new Action(delegate { _dock.OpenSettings(); }));
            };
            menu.Items.Add(settingsItem);

            ToolStripMenuItem toggleItem = new ToolStripMenuItem("Mostrar / Ocultar Dock");
            toggleItem.Click += delegate
            {
                _dock.Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_dock.Visibility == System.Windows.Visibility.Visible)
                        _dock.Visibility = System.Windows.Visibility.Hidden;
                    else
                        _dock.Visibility = System.Windows.Visibility.Visible;
                }));
            };
            menu.Items.Add(toggleItem);

            ToolStripMenuItem restoreTaskbar = new ToolStripMenuItem("Restaurar Barra de Tarefas do Windows");
            restoreTaskbar.Click += delegate
            {
                _dock.Dispatcher.BeginInvoke(new Action(delegate
                {
                    _dock.Config.HideWindowsTaskbar = false;
                    _dock.Config.Save();
                    _dock.ApplyConfig();
                }));
            };
            menu.Items.Add(restoreTaskbar);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Sair");
            exitItem.Click += delegate
            {
                _dock.Dispatcher.BeginInvoke(new Action(delegate
                {
                    System.Windows.Application.Current.Shutdown();
                }));
            };
            menu.Items.Add(exitItem);

            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.DoubleClick += delegate
            {
                _dock.Dispatcher.BeginInvoke(new Action(delegate { _dock.OpenSettings(); }));
            };
        }

        private Icon CreateTrayIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                Icon appIcon = Icon.ExtractAssociatedIcon(exePath);
                if (appIcon != null) return appIcon;
            }
            catch { }

            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (SolidBrush bg = new SolidBrush(Color.FromArgb(240, 32, 36, 46)))
                {
                    g.FillRectangle(bg, 2, 16, 28, 12);
                }
                using (SolidBrush dot1 = new SolidBrush(Color.FromArgb(255, 80, 160, 255)))
                using (SolidBrush dot2 = new SolidBrush(Color.FromArgb(255, 110, 220, 150)))
                using (SolidBrush dot3 = new SolidBrush(Color.FromArgb(255, 255, 160, 90)))
                {
                    g.FillEllipse(dot1, 5, 10, 6, 6);
                    g.FillEllipse(dot2, 13, 8, 6, 6);
                    g.FillEllipse(dot3, 21, 10, 6, 6);
                }

                IntPtr hIcon = bmp.GetHicon();
                return Icon.FromHandle(hIcon);
            }
        }

        public void Dispose()
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
        }
    }
}

using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace MyDock
{
    public static class Program
    {
        private static Mutex _mutex;

        private static void LogException(string source, Exception ex)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MyDock");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string logPath = Path.Combine(dir, "crash.log");
                string entry = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] ({1}) {2}\r\n\r\n",
                    DateTime.Now, source, ex != null ? ex.ToString() : "Unknown error");
                File.AppendAllText(logPath, entry);
            }
            catch { }
        }

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, "MyDock_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                return;
            }

            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                LogException("AppDomain", e.ExceptionObject as Exception);
                Win32Interop.SetTaskbarVisibility(true);
            };

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
            {
                LogException("Dispatcher", e.Exception);
                e.Handled = true;
            };

            DockConfig config = DockConfig.Load();
            DockWindow dock = new DockWindow(config);
            TopBarWindow topBar = new TopBarWindow(config, dock);
            dock.AttachTopBar(topBar);
            AltTabManager altTab = new AltTabManager(config, dock);
            dock.AttachAltTab(altTab);
            TrayManager tray = new TrayManager(dock);

            app.Exit += delegate
            {
                altTab.Dispose();
                topBar.UnregisterAppBar();
                Win32Interop.SetTaskbarVisibility(true);
                tray.Dispose();
                if (_mutex != null)
                {
                    try { _mutex.ReleaseMutex(); } catch { }
                    _mutex.Dispose();
                }
            };

            app.SessionEnding += delegate
            {
                topBar.UnregisterAppBar();
                Win32Interop.SetTaskbarVisibility(true);
            };

            if (config.ShowDock)
            {
                dock.Show();
            }
            if (config.ShowTopBar)
            {
                topBar.Show();
            }
            app.Run();
        }
    }
}

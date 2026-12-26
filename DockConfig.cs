using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace MyDock
{
    public class PinnedApp
    {
        public string Name { get; set; }
        public string ExecutablePath { get; set; }
        public string Arguments { get; set; }
        public string IconPath { get; set; }

        public PinnedApp()
        {
            Name = "";
            ExecutablePath = "";
            Arguments = "";
            IconPath = "";
        }

        public PinnedApp(string name, string path, string args)
        {
            Name = name;
            ExecutablePath = path;
            Arguments = args ?? "";
            IconPath = "";
        }
    }

    public class DockConfig
    {
        public double IconSize { get; set; }
        public double MagnificationScale { get; set; }
        public double BottomMargin { get; set; }
        public string Theme { get; set; }
        public double BackgroundOpacity { get; set; }
        public double TopBarOpacity { get; set; }
        public bool AutoHide { get; set; }
        public bool IntelliHide { get; set; }
        public double AutoHideDelaySeconds { get; set; }
        public bool HideWindowsTaskbar { get; set; }
        public bool ShowDock { get; set; }
        public bool ShowTopBar { get; set; }
        public string DockMonitor { get; set; }
        public string TopBarMonitor { get; set; }
        public double TopBarHeight { get; set; }
        public bool TopBarShowHardware { get; set; }
        public bool TopBarShowTrayChevron { get; set; }
        public bool TopBarShowSearch { get; set; }
        public bool TopBarShowSeconds { get; set; }
        public bool AutoHideOnFullscreen { get; set; }
        public bool ShowRunningApps { get; set; }
        public bool ShowRecycleBin { get; set; }
        public bool StartWithWindows { get; set; }
        public bool CustomAltTab { get; set; }
        public bool LauncherHotkeyEnabled { get; set; }
        public bool LauncherOnWinKey { get; set; }
        public List<PinnedApp> PinnedApps { get; set; }

        public DockConfig()
        {
            IconSize = 48.0;
            MagnificationScale = 1.55;
            BottomMargin = 12.0;
            Theme = "Dark";
            BackgroundOpacity = 0.72;
            TopBarOpacity = -1.0;
            AutoHide = false;
            IntelliHide = false;
            AutoHideDelaySeconds = 0.5;
            HideWindowsTaskbar = false;
            ShowDock = true;
            ShowTopBar = true;
            DockMonitor = "";
            TopBarMonitor = "";
            TopBarHeight = 32.0;
            TopBarShowHardware = true;
            TopBarShowTrayChevron = true;
            TopBarShowSearch = true;
            TopBarShowSeconds = false;
            AutoHideOnFullscreen = true;
            ShowRunningApps = true;
            ShowRecycleBin = true;
            StartWithWindows = false;
            CustomAltTab = true;
            LauncherHotkeyEnabled = true;
            LauncherOnWinKey = true;
            PinnedApps = new List<PinnedApp>();
        }

        public static string ConfigFilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MyDock");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return Path.Combine(dir, "config.xml");
            }
        }

        public static DockConfig Load()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(DockConfig));
                    using (FileStream fs = File.OpenRead(ConfigFilePath))
                    {
                        DockConfig cfg = (DockConfig)serializer.Deserialize(fs);
                        if (cfg.PinnedApps == null)
                            cfg.PinnedApps = new List<PinnedApp>();
                        if (cfg.TopBarOpacity < 0)
                            cfg.TopBarOpacity = cfg.BackgroundOpacity;
                        return cfg;
                    }
                }
            }
            catch
            {
            }

            DockConfig defaults = CreateDefault();
            if (defaults.TopBarOpacity < 0) defaults.TopBarOpacity = defaults.BackgroundOpacity;
            defaults.Save();
            return defaults;
        }

        public void Save()
        {
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(DockConfig));
                using (FileStream fs = File.Create(ConfigFilePath))
                {
                    serializer.Serialize(fs, this);
                }
            }
            catch
            {
            }
        }

        public static void ApplyStartupSetting(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        key.SetValue("MyDock", "\"" + exePath + "\"");
                    }
                    else
                    {
                        if (key.GetValue("MyDock") != null)
                        {
                            key.DeleteValue("MyDock", false);
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private static DockConfig CreateDefault()
        {
            DockConfig cfg = new DockConfig();
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string progFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            AddIfExists(cfg.PinnedApps, "Explorador de Arquivos", Path.Combine(winDir, "explorer.exe"), "");

            string chrome1 = Path.Combine(progFiles, @"Google\Chrome\Application\chrome.exe");
            string chrome2 = Path.Combine(progFilesX86, @"Google\Chrome\Application\chrome.exe");
            string edge = Path.Combine(progFilesX86, @"Microsoft\Edge\Application\msedge.exe");
            string brave = Path.Combine(progFiles, @"BraveSoftware\Brave-Browser\Application\brave.exe");
            string firefox = Path.Combine(progFiles, @"Mozilla Firefox\firefox.exe");

            if (File.Exists(chrome1)) AddIfExists(cfg.PinnedApps, "Google Chrome", chrome1, "");
            else if (File.Exists(chrome2)) AddIfExists(cfg.PinnedApps, "Google Chrome", chrome2, "");
            if (File.Exists(brave)) AddIfExists(cfg.PinnedApps, "Brave", brave, "");
            if (File.Exists(firefox)) AddIfExists(cfg.PinnedApps, "Firefox", firefox, "");
            if (File.Exists(edge)) AddIfExists(cfg.PinnedApps, "Microsoft Edge", edge, "");

            string wt = Path.Combine(localAppData, @"Microsoft\WindowsApps\wt.exe");
            if (File.Exists(wt))
                AddIfExists(cfg.PinnedApps, "Terminal", wt, "");
            else
                AddIfExists(cfg.PinnedApps, "PowerShell", Path.Combine(sysDir, @"WindowsPowerShell\v1.0\powershell.exe"), "");

            string vscode = Path.Combine(localAppData, @"Programs\Microsoft VS Code\Code.exe");
            if (File.Exists(vscode))
                AddIfExists(cfg.PinnedApps, "VS Code", vscode, "");

            AddIfExists(cfg.PinnedApps, "Bloco de Notas", Path.Combine(sysDir, "notepad.exe"), "");
            AddIfExists(cfg.PinnedApps, "Calculadora", Path.Combine(sysDir, "calc.exe"), "");

            return cfg;
        }

        private static void AddIfExists(List<PinnedApp> list, string name, string path, string args)
        {
            if (File.Exists(path))
            {
                list.Add(new PinnedApp(name, path, args));
            }
        }
    }
}

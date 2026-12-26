using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MyDock
{
    public class DriveUsageInfo
    {
        public string Name { get; set; }
        public string Label { get; set; }
        public double UsedGb { get; set; }
        public double TotalGb { get; set; }
        public double FreeGb { get; set; }
        public double PercentUsed { get; set; }
    }

    public class HardwareSnapshot
    {
        public string CpuName { get; set; }
        public int CpuUsagePercent { get; set; }
        public double CpuTempCelsius { get; set; } // <= 0 if unavailable

        public int RamUsagePercent { get; set; }
        public double RamUsedGb { get; set; }
        public double RamTotalGb { get; set; }

        public string GpuName { get; set; }
        public int GpuUsagePercent { get; set; } // -1 if unavailable
        public double GpuTempCelsius { get; set; } // <= 0 if unavailable
        public double GpuVramUsedGb { get; set; }
        public double GpuVramTotalGb { get; set; }

        public int DiskActivityPercent { get; set; }
        public List<DriveUsageInfo> Drives { get; set; }

        public HardwareSnapshot()
        {
            CpuName = "Processador";
            GpuName = "Placa de Vídeo";
            GpuUsagePercent = -1;
            Drives = new List<DriveUsageInfo>();
        }
    }

    public static class HardwareMonitorService
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private static ulong _prevIdle = 0;
        private static ulong _prevKernel = 0;
        private static ulong _prevUser = 0;
        private static bool _hasPrevTimes = false;

        private static string _cachedCpuName = null;
        private static string _cachedFallbackGpuName = null;
        private static PerformanceCounter _diskCounter = null;
        private static bool _diskCounterTried = false;
        private static List<PerformanceCounter> _thermalCounters = null;
        private static bool _thermalCountersTried = false;
        private static bool _wmiThermalFailed = false;
        private static HardwareSnapshot _lastSnapshot = null;
        private static bool _warmedUp = false;
        private static readonly object _snapLock = new object();

        private static ulong ToUInt64(FILETIME ft)
        {
            return ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;
        }

        public static int GetCpuUsagePercent()
        {
            FILETIME idleFt, kernelFt, userFt;
            if (!GetSystemTimes(out idleFt, out kernelFt, out userFt))
                return 0;

            ulong idle = ToUInt64(idleFt);
            ulong kernel = ToUInt64(kernelFt);
            ulong user = ToUInt64(userFt);

            if (!_hasPrevTimes)
            {
                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;
                _hasPrevTimes = true;
                return 0;
            }

            ulong idleDiff = idle - _prevIdle;
            ulong kernelDiff = kernel - _prevKernel;
            ulong userDiff = user - _prevUser;
            ulong total = kernelDiff + userDiff;

            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;

            if (total == 0) return 0;
            double usage = (double)(total - idleDiff) * 100.0 / (double)total;
            return Math.Max(0, Math.Min(100, (int)Math.Round(usage)));
        }

        public static void GetRamUsage(out int percent, out double usedGb, out double totalGb)
        {
            percent = 0;
            usedGb = 0;
            totalGb = 0;
            try
            {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref mem))
                {
                    percent = (int)mem.dwMemoryLoad;
                    totalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                    usedGb = Math.Max(0, totalGb - availGb);
                }
            }
            catch { }
        }

        public static string GetCpuName()
        {
            if (_cachedCpuName != null) return _cachedCpuName;
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (key != null)
                    {
                        string name = key.GetValue("ProcessorNameString") as string;
                        if (!string.IsNullOrEmpty(name))
                        {
                            _cachedCpuName = name.Trim();
                            return _cachedCpuName;
                        }
                    }
                }
            }
            catch { }
            _cachedCpuName = "Processador";
            return _cachedCpuName;
        }

        public static double GetCpuTemperatureCelsius()
        {
            // 1. Try Windows Thermal Zone Performance Counters (works without admin on most laptops)
            try
            {
                if (!_thermalCountersTried)
                {
                    _thermalCountersTried = true;
                    _thermalCounters = new List<PerformanceCounter>();
                    if (PerformanceCounterCategory.Exists("Thermal Zone Information"))
                    {
                        PerformanceCounterCategory cat = new PerformanceCounterCategory("Thermal Zone Information");
                        foreach (string inst in cat.GetInstanceNames())
                        {
                            try
                            {
                                _thermalCounters.Add(new PerformanceCounter("Thermal Zone Information", "Temperature", inst, true));
                            }
                            catch { }
                        }
                    }
                }

                if (_thermalCounters != null && _thermalCounters.Count > 0)
                {
                    double maxC = 0;
                    foreach (PerformanceCounter pc in _thermalCounters)
                    {
                        try
                        {
                            float kelvin = pc.NextValue();
                            if (kelvin > 200 && kelvin < 450)
                            {
                                double c = kelvin - 273.15;
                                if (c > maxC && c < 120) maxC = c;
                            }
                        }
                        catch { }
                    }
                    if (maxC > 10) return Math.Round(maxC, 0);
                }
            }
            catch { }

            // 2. Fallback: WMI MSAcpi_ThermalZoneTemperature (skip if already failed once without admin)
            if (_wmiThermalFailed) return 0;
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
                {
                    double maxC = 0;
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        double raw = Convert.ToDouble(obj["CurrentTemperature"]);
                        double c = (raw / 10.0) - 273.15;
                        if (c > maxC && c < 120) maxC = c;
                    }
                    if (maxC > 10) return Math.Round(maxC, 0);
                    _wmiThermalFailed = true;
                }
            }
            catch
            {
                _wmiThermalFailed = true;
            }

            return 0;
        }

        public static int GetDiskActivityPercent()
        {
            try
            {
                if (!_diskCounterTried)
                {
                    _diskCounterTried = true;
                    _diskCounter = new PerformanceCounter("PhysicalDisk", "% Disk Time", "_Total", true);
                    _diskCounter.NextValue();
                }
                if (_diskCounter != null)
                {
                    return Math.Max(0, Math.Min(100, (int)Math.Round(_diskCounter.NextValue())));
                }
            }
            catch { }
            return 0;
        }

        private static bool QueryNvidiaGpu(HardwareSnapshot snap)
        {
            try
            {
                string smiPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe");
                if (!File.Exists(smiPath)) return false;

                ProcessStartInfo psi = new ProcessStartInfo(smiPath,
                    "--query-gpu=name,utilization.gpu,temperature.gpu,memory.used,memory.total --format=csv,noheader,nounits")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(1000);
                    if (string.IsNullOrEmpty(output)) return false;

                    string firstLine = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
                    string[] parts = firstLine.Split(',');
                    if (parts.Length >= 5)
                    {
                        snap.GpuName = parts[0].Trim();
                        int util;
                        if (int.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out util))
                            snap.GpuUsagePercent = Math.Max(0, Math.Min(100, util));
                        double temp;
                        if (double.TryParse(parts[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out temp))
                            snap.GpuTempCelsius = temp;
                        double vUsed, vTotal;
                        if (double.TryParse(parts[3].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out vUsed))
                            snap.GpuVramUsedGb = vUsed / 1024.0;
                        if (double.TryParse(parts[4].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out vTotal))
                            snap.GpuVramTotalGb = vTotal / 1024.0;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static string GetFallbackGpuName()
        {
            if (_cachedFallbackGpuName != null) return _cachedFallbackGpuName;
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string n = obj["Name"] as string;
                        if (!string.IsNullOrEmpty(n))
                        {
                            _cachedFallbackGpuName = n.Trim();
                            return _cachedFallbackGpuName;
                        }
                    }
                }
            }
            catch { }
            _cachedFallbackGpuName = "Placa de Vídeo";
            return _cachedFallbackGpuName;
        }

        public static void WarmUpAsync()
        {
            if (_warmedUp) return;
            _warmedUp = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int cpu = GetCpuUsagePercent();
                    CaptureDetailedSnapshot(cpu);
                }
                catch { }
            });
        }

        public static HardwareSnapshot GetCachedOrFastSnapshot(int latestCpuPercent)
        {
            HardwareSnapshot snap = new HardwareSnapshot();
            snap.CpuName = GetCpuName();
            snap.CpuUsagePercent = latestCpuPercent;

            int ramPct;
            double ramUsed, ramTotal;
            GetRamUsage(out ramPct, out ramUsed, out ramTotal);
            snap.RamUsagePercent = ramPct;
            snap.RamUsedGb = ramUsed;
            snap.RamTotalGb = ramTotal;

            HardwareSnapshot prev;
            lock (_snapLock) { prev = _lastSnapshot; }
            if (prev != null)
            {
                snap.CpuTempCelsius = prev.CpuTempCelsius;
                snap.GpuName = prev.GpuName;
                snap.GpuUsagePercent = prev.GpuUsagePercent;
                snap.GpuTempCelsius = prev.GpuTempCelsius;
                snap.GpuVramUsedGb = prev.GpuVramUsedGb;
                snap.GpuVramTotalGb = prev.GpuVramTotalGb;
                snap.DiskActivityPercent = prev.DiskActivityPercent;
                if (prev.Drives != null && prev.Drives.Count > 0)
                {
                    snap.Drives = new List<DriveUsageInfo>(prev.Drives);
                }
            }
            if (snap.Drives.Count == 0)
            {
                PopulateDrives(snap);
            }
            return snap;
        }

        private static void PopulateDrives(HardwareSnapshot snap)
        {
            try
            {
                foreach (DriveInfo di in DriveInfo.GetDrives())
                {
                    if (di.DriveType == DriveType.Fixed && di.IsReady)
                    {
                        double totalGb = di.TotalSize / (1024.0 * 1024.0 * 1024.0);
                        double freeGb = di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                        double usedGb = Math.Max(0, totalGb - freeGb);
                        double pct = totalGb > 0 ? (usedGb * 100.0 / totalGb) : 0;

                        snap.Drives.Add(new DriveUsageInfo
                        {
                            Name = di.Name.TrimEnd('\\'),
                            Label = string.IsNullOrEmpty(di.VolumeLabel) ? "SSD / Disco" : di.VolumeLabel,
                            TotalGb = totalGb,
                            FreeGb = freeGb,
                            UsedGb = usedGb,
                            PercentUsed = pct
                        });
                    }
                }
            }
            catch { }
        }

        public static HardwareSnapshot CaptureDetailedSnapshot(int latestCpuPercent)
        {
            HardwareSnapshot snap = new HardwareSnapshot();
            snap.CpuName = GetCpuName();
            snap.CpuUsagePercent = latestCpuPercent;

            int ramPct;
            double ramUsed, ramTotal;
            GetRamUsage(out ramPct, out ramUsed, out ramTotal);
            snap.RamUsagePercent = ramPct;
            snap.RamUsedGb = ramUsed;
            snap.RamTotalGb = ramTotal;

            // Run GPU query in parallel with thermal/disk counters so opening is much faster
            bool hasNvidia = false;
            System.Threading.ManualResetEvent gpuDone = new System.Threading.ManualResetEvent(false);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try { hasNvidia = QueryNvidiaGpu(snap); }
                catch { }
                finally { gpuDone.Set(); }
            });

            snap.CpuTempCelsius = GetCpuTemperatureCelsius();
            snap.DiskActivityPercent = GetDiskActivityPercent();
            PopulateDrives(snap);

            gpuDone.WaitOne(1200);
            gpuDone.Close();

            if (!hasNvidia)
            {
                snap.GpuName = GetFallbackGpuName();
            }

            lock (_snapLock) { _lastSnapshot = snap; }
            return snap;
        }
    }
}

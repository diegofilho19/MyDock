using System;
using System.IO;

namespace MyDock
{
    public static class PinnedAppsService
    {
        // Single entry point for pinning apps. Resolves .lnk files, rejects anything
        // that is not an executable/shortcut and avoids duplicate entries.
        public static PinnedApp TryAdd(DockConfig config, string name, string path, string arguments)
        {
            if (config == null || string.IsNullOrEmpty(path)) return null;

            string candidate = path.Trim().Trim('"');
            string ext = Path.GetExtension(candidate);
            bool isShortcut = string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase);
            bool isExecutable = string.Equals(ext, ".exe", StringComparison.OrdinalIgnoreCase);
            if (!isShortcut && !isExecutable) return null;
            if (!File.Exists(candidate)) return null;

            string target;
            string resolvedArgs;
            string resolvedName;
            IconExtractor.ResolveShortcut(candidate, out target, out resolvedArgs, out resolvedName);

            if (string.IsNullOrEmpty(target) || !File.Exists(target)) return null;

            string normalized = NormalizePath(target);

            foreach (PinnedApp existing in config.PinnedApps)
            {
                if (existing == null || string.IsNullOrEmpty(existing.ExecutablePath)) continue;
                if (string.Equals(NormalizePath(existing.ExecutablePath), normalized, StringComparison.OrdinalIgnoreCase))
                    return null;
            }

            string finalName = string.IsNullOrEmpty(name) ? resolvedName : name.Trim();
            if (string.IsNullOrEmpty(finalName))
                finalName = Path.GetFileNameWithoutExtension(normalized);

            string finalArgs = arguments ?? resolvedArgs ?? "";

            PinnedApp added = new PinnedApp(finalName, normalized, finalArgs);
            config.PinnedApps.Add(added);
            return added;
        }

        private static string NormalizePath(string path)
        {
            try { return Path.GetFullPath(path); }
            catch { return path; }
        }
    }
}

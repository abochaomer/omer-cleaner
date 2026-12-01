using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using Microsoft.Win32;

namespace OmerCleaner
{
    internal class InstalledApp
    {
        public string Name;
        public string Publisher;
        public string Version;
        public long SizeBytes;
        public DateTime InstallDate;
        public string UninstallString;
        public string IconSpec;
        public string InstallLocation;
        public Bitmap Icon;
    }

    internal static class UninstallManager
    {
        private const string UninstallPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        public static List<InstalledApp> Load()
        {
            Dictionary<string, InstalledApp> map = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
            Read(map, RegistryHive.LocalMachine, RegistryView.Registry64);
            if (Environment.Is64BitOperatingSystem) Read(map, RegistryHive.LocalMachine, RegistryView.Registry32);
            Read(map, RegistryHive.CurrentUser, RegistryView.Default);
            List<InstalledApp> list = new List<InstalledApp>(map.Values);
            list.Sort(delegate (InstalledApp a, InstalledApp b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return list;
        }

        private static void Read(Dictionary<string, InstalledApp> map, RegistryHive hive, RegistryView view)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey root = baseKey.OpenSubKey(UninstallPath, false))
                {
                    if (root == null) return;
                    foreach (string subName in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey k = root.OpenSubKey(subName, false))
                            {
                                if (k == null) continue;
                                string name = k.GetValue("DisplayName") as string;
                                string un = k.GetValue("UninstallString") as string;
                                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(un)) continue;
                                object sys = k.GetValue("SystemComponent");
                                if (sys != null && Convert.ToInt32(sys) == 1) continue;
                                if (k.GetValue("ParentKeyName") != null) continue;
                                string rel = k.GetValue("ReleaseType") as string;
                                if (rel != null && (rel.IndexOf("Update", StringComparison.OrdinalIgnoreCase) >= 0 || rel.IndexOf("Hotfix", StringComparison.OrdinalIgnoreCase) >= 0)) continue;

                                InstalledApp a = new InstalledApp();
                                a.Name = name.Trim();
                                a.Publisher = (k.GetValue("Publisher") as string ?? "").Trim();
                                a.Version = (k.GetValue("DisplayVersion") as string ?? "").Trim();
                                a.UninstallString = un;
                                a.IconSpec = k.GetValue("DisplayIcon") as string;
                                a.InstallLocation = k.GetValue("InstallLocation") as string;
                                object est = k.GetValue("EstimatedSize");
                                if (est != null) { try { a.SizeBytes = Convert.ToInt64(est) * 1024L; } catch { } }
                                string date = k.GetValue("InstallDate") as string;
                                DateTime d;
                                if (!string.IsNullOrEmpty(date) && DateTime.TryParseExact(date.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                                    a.InstallDate = d;

                                string key = a.Name + "|" + a.Version;
                                if (!map.ContainsKey(key)) map[key] = a;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        public static void LoadIcons(List<InstalledApp> apps)
        {
            foreach (InstalledApp a in apps)
            {
                if (a.Icon != null) continue;
                Bitmap b = Util.IconFromSpec(a.IconSpec);
                if (b == null)
                {
                    string file, args;
                    Util.SplitCommand(a.UninstallString, out file, out args);
                    if (!file.EndsWith("msiexec.exe", StringComparison.OrdinalIgnoreCase)) b = Util.IconForFile(file, false);
                }
                a.Icon = b;
            }
        }

        /// <summary>Launches the program's own uninstaller and returns its process (may be null).</summary>
        public static Process Uninstall(InstalledApp app)
        {
            string file, args;
            string cmd = app.UninstallString;
            Util.SplitCommand(cmd, out file, out args);
            if (file.EndsWith("msiexec.exe", StringComparison.OrdinalIgnoreCase) || file.Equals("msiexec", StringComparison.OrdinalIgnoreCase))
            {
                // MsiExec.exe /I{GUID} opens "modify"; /X{GUID} uninstalls.
                args = args.Replace("/I{", "/X{").Replace("/i{", "/X{");
            }
            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = true;
            return Process.Start(psi);
        }
    }
}

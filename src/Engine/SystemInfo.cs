using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace OmerCleaner
{
    internal static class SystemInfo
    {
        public static string OsName()
        {
            try
            {
                using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    string name = k.GetValue("ProductName") as string ?? "Windows";
                    string build = k.GetValue("CurrentBuild") as string ?? "0";
                    string disp = k.GetValue("DisplayVersion") as string ?? "";
                    int bn;
                    if (int.TryParse(build, out bn) && bn >= 22000) name = name.Replace("Windows 10", "Windows 11");
                    return (name + " " + disp).Trim();
                }
            }
            catch { return Environment.OSVersion.VersionString; }
        }

        public static string CpuName()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    string s = k.GetValue("ProcessorNameString") as string;
                    return string.IsNullOrEmpty(s) ? "CPU" : System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
                }
            }
            catch { return "CPU"; }
        }

        public static void Memory(out ulong total, out ulong available, out uint loadPercent)
        {
            Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
            if (Native.GlobalMemoryStatusEx(m)) { total = m.ullTotalPhys; available = m.ullAvailPhys; loadPercent = m.dwMemoryLoad; }
            else { total = 0; available = 0; loadPercent = 0; }
        }

        public static List<DriveInfo> FixedDrives()
        {
            List<DriveInfo> list = new List<DriveInfo>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try { if (d.DriveType == DriveType.Fixed && d.IsReady) list.Add(d); } catch { }
            }
            return list;
        }

        public static DriveInfo SystemDrive()
        {
            string sys = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            try { return new DriveInfo(sys); } catch { return null; }
        }
    }

    internal static class Settings
    {
        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OmerCleaner");
                try { Directory.CreateDirectory(dir); } catch { }
                return Path.Combine(dir, "settings.ini");
            }
        }

        private static Dictionary<string, string> _values;

        private static Dictionary<string, string> Values
        {
            get
            {
                if (_values != null) return _values;
                _values = new Dictionary<string, string>();
                try
                {
                    if (File.Exists(FilePath))
                        foreach (string line in File.ReadAllLines(FilePath))
                        {
                            int i = line.IndexOf('=');
                            if (i > 0) _values[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                        }
                }
                catch { }
                return _values;
            }
        }

        public static string Get(string key, string def)
        {
            string v;
            return Values.TryGetValue(key, out v) ? v : def;
        }

        public static long GetLong(string key)
        {
            long v;
            return long.TryParse(Get(key, "0"), out v) ? v : 0;
        }

        public static void Set(string key, string value)
        {
            Values[key] = value;
            try
            {
                List<string> lines = new List<string>();
                foreach (KeyValuePair<string, string> kv in Values) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch { }
        }
    }
}

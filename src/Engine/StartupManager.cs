using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Microsoft.Win32;

namespace OmerCleaner
{
    internal enum StartupSource { UserRun, MachineRun, MachineRun32, UserFolder, CommonFolder }

    internal class StartupEntry
    {
        public string Name;
        public string Command;
        public string FilePath;
        public StartupSource Source;
        public bool Enabled;
        public Bitmap Icon;

        public bool NeedsAdmin
        {
            get { return Source != StartupSource.UserRun && Source != StartupSource.UserFolder; }
        }

        public string LocationKey
        {
            get
            {
                switch (Source)
                {
                    case StartupSource.UserRun: return "startup.src.userrun";
                    case StartupSource.MachineRun:
                    case StartupSource.MachineRun32: return "startup.src.machinerun";
                    case StartupSource.UserFolder: return "startup.src.userfolder";
                    default: return "startup.src.commonfolder";
                }
            }
        }
    }

    internal static class StartupManager
    {
        private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedBase = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        public static List<StartupEntry> Load()
        {
            List<StartupEntry> list = new List<StartupEntry>();
            ReadRun(list, RegistryHive.CurrentUser, RegistryView.Default, StartupSource.UserRun);
            ReadRun(list, RegistryHive.LocalMachine, RegistryView.Registry64, StartupSource.MachineRun);
            if (Environment.Is64BitOperatingSystem)
                ReadRun(list, RegistryHive.LocalMachine, RegistryView.Registry32, StartupSource.MachineRun32);
            ReadFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.Startup), StartupSource.UserFolder);
            ReadFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), StartupSource.CommonFolder);
            list.Sort(delegate (StartupEntry a, StartupEntry b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return list;
        }

        private static void ReadRun(List<StartupEntry> list, RegistryHive hive, RegistryView view, StartupSource src)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey run = baseKey.OpenSubKey(RunPath, false))
                {
                    if (run == null) return;
                    foreach (string name in run.GetValueNames())
                    {
                        if (string.IsNullOrEmpty(name)) continue;
                        string cmd = Convert.ToString(run.GetValue(name));
                        StartupEntry e = new StartupEntry { Name = name, Command = cmd, Source = src };
                        string file, args;
                        Util.SplitCommand(cmd, out file, out args);
                        e.FilePath = file;
                        e.Enabled = ReadApproved(src, name);
                        e.Icon = Util.IconForFile(file, false);
                        list.Add(e);
                    }
                }
            }
            catch { }
        }

        private static void ReadFolder(List<StartupEntry> list, string folder, StartupSource src)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
                foreach (string f in Directory.GetFiles(folder))
                {
                    string fn = Path.GetFileName(f);
                    if (fn.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    StartupEntry e = new StartupEntry
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        Command = f,
                        FilePath = f,
                        Source = src,
                    };
                    e.Enabled = ReadApproved(src, fn);
                    e.Icon = Util.IconForFile(f, false);
                    list.Add(e);
                }
            }
            catch { }
        }

        private static void ApprovedLocation(StartupSource src, out RegistryHive hive, out string sub)
        {
            switch (src)
            {
                case StartupSource.UserRun: hive = RegistryHive.CurrentUser; sub = ApprovedBase + "Run"; break;
                case StartupSource.MachineRun: hive = RegistryHive.LocalMachine; sub = ApprovedBase + "Run"; break;
                case StartupSource.MachineRun32: hive = RegistryHive.LocalMachine; sub = ApprovedBase + "Run32"; break;
                case StartupSource.UserFolder: hive = RegistryHive.CurrentUser; sub = ApprovedBase + "StartupFolder"; break;
                default: hive = RegistryHive.LocalMachine; sub = ApprovedBase + "StartupFolder"; break;
            }
        }

        private static string ValueName(StartupEntry e)
        {
            return (e.Source == StartupSource.UserFolder || e.Source == StartupSource.CommonFolder)
                ? Path.GetFileName(e.FilePath) : e.Name;
        }

        private static bool ReadApproved(StartupSource src, string valueName)
        {
            try
            {
                RegistryHive hive; string sub;
                ApprovedLocation(src, out hive, out sub);
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (RegistryKey k = baseKey.OpenSubKey(sub, false))
                {
                    if (k == null) return true;
                    byte[] b = k.GetValue(valueName) as byte[];
                    if (b == null || b.Length == 0) return true;
                    return (b[0] & 1) == 0; // 02/06 enabled, 03 disabled
                }
            }
            catch { return true; }
        }

        /// <summary>Same mechanism as Task Manager's Startup tab, so it is fully reversible.</summary>
        public static bool SetEnabled(StartupEntry e, bool enabled)
        {
            try
            {
                RegistryHive hive; string sub;
                ApprovedLocation(e.Source, out hive, out sub);
                byte[] data = new byte[12];
                data[0] = (byte)(enabled ? 2 : 3);
                if (!enabled)
                {
                    byte[] ft = BitConverter.GetBytes(DateTime.Now.ToFileTimeUtc());
                    Array.Copy(ft, 0, data, 4, 8);
                }
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (RegistryKey k = baseKey.CreateSubKey(sub))
                {
                    k.SetValue(ValueName(e), data, RegistryValueKind.Binary);
                }
                e.Enabled = enabled;
                return true;
            }
            catch { return false; }
        }
    }
}

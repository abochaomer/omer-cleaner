using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace OmerCleaner
{
    internal enum CleanGroup { Windows, Browsers, System }

    internal class CleanItem
    {
        public string Id;
        public string NameKey;      // Lang key
        public string Glyph;        // Segoe MDL2 glyph
        public CleanGroup Group;
        public bool NeedsAdmin;
        public bool Checked = true;
        public List<string> Roots = new List<string>();
        public string FilePattern;  // optional: only files whose name starts with this
        public bool SkipRecent;     // skip files modified in the last 24h (temp folders)
        public string[] Processes;  // browser processes that lock files
        public bool IsRecycleBin;

        public long Size;
        public long Files;
        public bool Scanned;

        public bool Available { get { return !NeedsAdmin || Util.IsAdmin(); } }

        public bool ProcessRunning
        {
            get
            {
                if (Processes == null) return false;
                foreach (string p in Processes)
                {
                    try { if (Process.GetProcessesByName(p).Length > 0) return true; } catch { }
                }
                return false;
            }
        }
    }

    internal class CleanResult
    {
        public long FreedBytes;
        public long DeletedFiles;
        public long SkippedFiles;
    }

    internal static class CleanerEngine
    {
        private static List<CleanItem> _items;

        public static List<CleanItem> Items
        {
            get
            {
                if (_items == null) _items = BuildItems();
                return _items;
            }
        }

        private static string Env(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }

        private static List<CleanItem> BuildItems()
        {
            string local = Env(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Env(Environment.SpecialFolder.ApplicationData);
            string progData = Env(Environment.SpecialFolder.CommonApplicationData);
            string win = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";

            List<CleanItem> list = new List<CleanItem>();

            CleanItem t = new CleanItem { Id = "usertemp", NameKey = "item.usertemp", Glyph = "\uE8B7", Group = CleanGroup.Windows, SkipRecent = true };
            t.Roots.Add(Path.GetTempPath());
            list.Add(t);

            CleanItem st = new CleanItem { Id = "wintemp", NameKey = "item.wintemp", Glyph = "\uE8B7", Group = CleanGroup.Windows, NeedsAdmin = true, SkipRecent = true };
            st.Roots.Add(Path.Combine(win, "Temp"));
            list.Add(st);

            list.Add(new CleanItem { Id = "recycle", NameKey = "item.recycle", Glyph = "\uE74D", Group = CleanGroup.Windows, IsRecycleBin = true });

            CleanItem th = new CleanItem { Id = "thumbs", NameKey = "item.thumbs", Glyph = "\uE8B9", Group = CleanGroup.Windows, FilePattern = "thumbcache_" };
            th.Roots.Add(Path.Combine(local, @"Microsoft\Windows\Explorer"));
            list.Add(th);

            CleanItem cr = new CleanItem { Id = "crash", NameKey = "item.crash", Glyph = "\uE7BA", Group = CleanGroup.System };
            cr.Roots.Add(Path.Combine(local, "CrashDumps"));
            cr.Roots.Add(Path.Combine(local, @"Microsoft\Windows\WER"));
            list.Add(cr);

            CleanItem wer = new CleanItem { Id = "wer", NameKey = "item.wer", Glyph = "\uE7BA", Group = CleanGroup.System, NeedsAdmin = true };
            wer.Roots.Add(Path.Combine(progData, @"Microsoft\Windows\WER\ReportArchive"));
            wer.Roots.Add(Path.Combine(progData, @"Microsoft\Windows\WER\ReportQueue"));
            list.Add(wer);

            CleanItem wu = new CleanItem { Id = "wupdate", NameKey = "item.wupdate", Glyph = "\uE895", Group = CleanGroup.System, NeedsAdmin = true };
            wu.Roots.Add(Path.Combine(win, @"SoftwareDistribution\Download"));
            list.Add(wu);

            CleanItem dobj = new CleanItem { Id = "delivery", NameKey = "item.delivery", Glyph = "\uE896", Group = CleanGroup.System, NeedsAdmin = true };
            dobj.Roots.Add(Path.Combine(win, @"ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"));
            list.Add(dobj);

            AddChromium(list, "chrome", "item.chrome", Path.Combine(local, @"Google\Chrome\User Data"), new[] { "chrome" });
            AddChromium(list, "edge", "item.edge", Path.Combine(local, @"Microsoft\Edge\User Data"), new[] { "msedge" });
            AddChromium(list, "brave", "item.brave", Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data"), new[] { "brave" });
            AddOpera(list, Path.Combine(local, @"Opera Software\Opera Stable"), Path.Combine(roaming, @"Opera Software\Opera Stable"));

            string ffProfiles = Path.Combine(local, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(ffProfiles))
            {
                CleanItem ff = new CleanItem { Id = "firefox", NameKey = "item.firefox", Glyph = "\uE774", Group = CleanGroup.Browsers, Processes = new[] { "firefox" } };
                try
                {
                    foreach (string p in Directory.GetDirectories(ffProfiles))
                    {
                        ff.Roots.Add(Path.Combine(p, "cache2"));
                        ff.Roots.Add(Path.Combine(p, "startupCache"));
                    }
                }
                catch { }
                list.Add(ff);
            }
            return list;
        }

        private static void AddChromium(List<CleanItem> list, string id, string key, string userData, string[] procs)
        {
            if (!Directory.Exists(userData)) return;
            CleanItem it = new CleanItem { Id = id, NameKey = key, Glyph = "\uE774", Group = CleanGroup.Browsers, Processes = procs };
            it.Roots.Add(Path.Combine(userData, "ShaderCache"));
            it.Roots.Add(Path.Combine(userData, "GrShaderCache"));
            try
            {
                foreach (string p in Directory.GetDirectories(userData))
                {
                    string n = Path.GetFileName(p);
                    if (n == "Default" || n.StartsWith("Profile ") || n == "Guest Profile")
                    {
                        it.Roots.Add(Path.Combine(p, "Cache"));
                        it.Roots.Add(Path.Combine(p, "Code Cache"));
                        it.Roots.Add(Path.Combine(p, "GPUCache"));
                    }
                }
            }
            catch { }
            list.Add(it);
        }

        private static void AddOpera(List<CleanItem> list, string localDir, string roamingDir)
        {
            if (!Directory.Exists(localDir) && !Directory.Exists(roamingDir)) return;
            CleanItem it = new CleanItem { Id = "opera", NameKey = "item.opera", Glyph = "\uE774", Group = CleanGroup.Browsers, Processes = new[] { "opera" } };
            it.Roots.Add(Path.Combine(localDir, "Cache"));
            it.Roots.Add(Path.Combine(roamingDir, "Code Cache"));
            it.Roots.Add(Path.Combine(roamingDir, "GPUCache"));
            list.Add(it);
        }

        private static bool Matches(CleanItem item, string path, DateTime modUtc)
        {
            if (item.FilePattern != null && !Path.GetFileName(path).StartsWith(item.FilePattern, StringComparison.OrdinalIgnoreCase)) return false;
            if (item.SkipRecent && modUtc > DateTime.UtcNow.AddHours(-24)) return false;
            return true;
        }

        public static void Scan(CleanItem item, CancellationToken ct)
        {
            item.Size = 0; item.Files = 0;
            if (item.IsRecycleBin)
            {
                Native.SHQUERYRBINFO info = new Native.SHQUERYRBINFO();
                info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.SHQUERYRBINFO));
                if (Native.SHQueryRecycleBin(null, ref info) == 0) { item.Size = info.i64Size; item.Files = info.i64NumItems; }
                item.Scanned = true;
                return;
            }
            if (!item.Available) { item.Scanned = true; return; }
            foreach (string root in item.Roots)
            {
                Util.WalkFiles(root, delegate (string p, long size, DateTime mod)
                {
                    if (Matches(item, p, mod)) { item.Size += size; item.Files++; }
                }, delegate { return ct.IsCancellationRequested; });
            }
            item.Scanned = true;
        }

        public static void Clean(CleanItem item, CleanResult result, CancellationToken ct, Action<string> progress)
        {
            if (item.IsRecycleBin)
            {
                if (item.Size > 0 || item.Files > 0)
                {
                    int hr = Native.SHEmptyRecycleBin(IntPtr.Zero, null, Native.SHERB_NOCONFIRMATION | Native.SHERB_NOPROGRESSUI | Native.SHERB_NOSOUND);
                    if (hr == 0) { result.FreedBytes += item.Size; result.DeletedFiles += item.Files; }
                }
                item.Size = 0; item.Files = 0;
                return;
            }
            if (!item.Available) return;
            long remainingSize = 0, remainingFiles = 0;
            foreach (string root in item.Roots)
            {
                if (ct.IsCancellationRequested) break;
                Util.WalkFiles(root, delegate (string p, long size, DateTime mod)
                {
                    if (!Matches(item, p, mod)) return;
                    try
                    {
                        File.SetAttributes(p, FileAttributes.Normal);
                        File.Delete(p);
                        result.FreedBytes += size; result.DeletedFiles++;
                        if (progress != null && (result.DeletedFiles % 200) == 0) progress(p);
                    }
                    catch
                    {
                        result.SkippedFiles++;
                        remainingSize += size; remainingFiles++;
                    }
                }, delegate { return ct.IsCancellationRequested; });
                if (item.FilePattern == null) Util.RemoveEmptyDirs(root);
            }
            item.Size = remainingSize; item.Files = remainingFiles;
        }
    }
}

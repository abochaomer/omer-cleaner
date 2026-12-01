using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace OmerCleaner
{
    internal static class Util
    {
        public static string FormatSize(long bytes)
        {
            if (bytes < 0) bytes = 0;
            string[] units = Lang.IsArabic
                ? new[] { "بايت", "ك.ب", "م.ب", "ج.ب", "ت.ب" }
                : new[] { "B", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < units.Length - 1) { v /= 1024; i++; }
            string num = i == 0 ? ((long)v).ToString() : v.ToString(v >= 100 ? "0" : (v >= 10 ? "0.0" : "0.00"));
            return num + " " + units[i];
        }

        public static bool IsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static void RestartAsAdmin()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                System.Windows.Forms.Application.Exit();
            }
            catch { /* user cancelled UAC */ }
        }

        public static void OpenInExplorer(string path)
        {
            try
            {
                if (File.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch { }
        }

        /// <summary>Walks files under root without following junctions; ignores access errors.</summary>
        public static void WalkFiles(string root, Action<string, long, DateTime> onFile, Func<bool> cancelled)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;
            Stack<string> stack = new Stack<string>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                if (cancelled != null && cancelled()) return;
                string dir = stack.Pop();
                Native.WIN32_FIND_DATA fd;
                IntPtr h = Native.FindFirstFileExW(Path.Combine(dir, "*"), Native.FindExInfoBasic, out fd,
                    Native.FindExSearchNameMatch, IntPtr.Zero, Native.FIND_FIRST_EX_LARGE_FETCH);
                if (h == Native.INVALID_HANDLE_VALUE) continue;
                try
                {
                    do
                    {
                        string name = fd.cFileName;
                        if (name == "." || name == "..") continue;
                        string full = Path.Combine(dir, name);
                        if ((fd.dwFileAttributes & Native.FILE_ATTRIBUTE_DIRECTORY) != 0)
                        {
                            if ((fd.dwFileAttributes & Native.FILE_ATTRIBUTE_REPARSE_POINT) == 0) stack.Push(full);
                        }
                        else
                        {
                            long size = ((long)fd.nFileSizeHigh << 32) | fd.nFileSizeLow;
                            long ft = ((long)(uint)fd.ftLastWriteTime.dwHighDateTime << 32) | (uint)fd.ftLastWriteTime.dwLowDateTime;
                            DateTime mod;
                            try { mod = DateTime.FromFileTimeUtc(ft); } catch { mod = DateTime.MinValue; }
                            onFile(full, size, mod);
                        }
                    } while (Native.FindNextFileW(h, out fd));
                }
                finally { Native.FindClose(h); }
            }
        }

        /// <summary>Removes empty sub-directories under root (root itself is kept).</summary>
        public static void RemoveEmptyDirs(string root)
        {
            try
            {
                foreach (string d in Directory.GetDirectories(root))
                {
                    try
                    {
                        if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                        RemoveEmptyDirs(d);
                        if (Directory.GetFileSystemEntries(d).Length == 0)
                        {
                            File.SetAttributes(d, FileAttributes.Normal);
                            Directory.Delete(d, false);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        public static Bitmap IconForFile(string path, bool small)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return null;
                Native.SHFILEINFO info = new Native.SHFILEINFO();
                uint flags = Native.SHGFI_ICON | (small ? Native.SHGFI_SMALLICON : Native.SHGFI_LARGEICON);
                Native.SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(info), flags);
                if (info.hIcon == IntPtr.Zero) return null;
                Bitmap bmp;
                using (Icon ic = Icon.FromHandle(info.hIcon)) bmp = ic.ToBitmap();
                Native.DestroyIcon(info.hIcon);
                return bmp;
            }
            catch { return null; }
        }

        /// <summary>Loads an icon given a "path,index" spec as found in DisplayIcon.</summary>
        public static Bitmap IconFromSpec(string spec)
        {
            try
            {
                if (string.IsNullOrEmpty(spec)) return null;
                string s = Environment.ExpandEnvironmentVariables(spec.Trim());
                int index = 0;
                int comma = s.LastIndexOf(',');
                if (comma > 2)
                {
                    int parsed;
                    if (int.TryParse(s.Substring(comma + 1).Trim(), out parsed)) { index = parsed; s = s.Substring(0, comma); }
                }
                s = s.Trim().Trim('"');
                if (!File.Exists(s)) return null;
                if (s.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                {
                    using (Icon ic = new Icon(s, 32, 32)) return ic.ToBitmap();
                }
                IntPtr[] large = new IntPtr[1];
                IntPtr[] small = new IntPtr[1];
                int n = Native.ExtractIconEx(s, index, large, small, 1);
                if (n > 0 && large[0] != IntPtr.Zero)
                {
                    Bitmap b;
                    using (Icon ic = Icon.FromHandle(large[0])) b = ic.ToBitmap();
                    Native.DestroyIcon(large[0]);
                    if (small[0] != IntPtr.Zero) Native.DestroyIcon(small[0]);
                    return b;
                }
                return IconForFile(s, false);
            }
            catch { return null; }
        }

        /// <summary>Splits a command line into the executable path and its arguments.</summary>
        public static void SplitCommand(string cmd, out string file, out string args)
        {
            file = ""; args = "";
            if (string.IsNullOrEmpty(cmd)) return;
            string s = Environment.ExpandEnvironmentVariables(cmd.Trim());
            if (s.StartsWith("\""))
            {
                int end = s.IndexOf('"', 1);
                if (end > 0) { file = s.Substring(1, end - 1); args = s.Substring(end + 1).Trim(); return; }
                file = s.Trim('"'); return;
            }
            int exe = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe > 0)
            {
                file = s.Substring(0, exe + 4);
                args = s.Substring(exe + 4).Trim();
                return;
            }
            int sp = s.IndexOf(' ');
            if (sp > 0) { file = s.Substring(0, sp); args = s.Substring(sp + 1); }
            else file = s;
        }
    }
}

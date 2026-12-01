using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace OmerCleaner
{
    internal class DirNode
    {
        public string Name;
        public string FullPath;
        public DirNode Parent;
        public List<DirNode> Children = new List<DirNode>();
        public long Size;        // total, recursive
        public long OwnFiles;    // size of files directly inside
        public int OwnFileCount;
        public long FileCount;   // recursive
    }

    internal class BigFile
    {
        public string Path;
        public long Size;
    }

    internal class ScanProgress
    {
        public long Bytes;
        public long Files;
        public string Current;
    }

    internal static class DiskAnalyzer
    {
        public const int TopFilesCount = 100;

        public static DirNode LastRoot;
        public static List<BigFile> LastTopFiles;

        public static DirNode Scan(string root, ScanProgress progress, CancellationToken ct, out List<BigFile> topFiles)
        {
            DirNode rootNode = new DirNode { Name = root, FullPath = root };
            // min-heap substitute: keep sorted list, small N
            List<BigFile> top = new List<BigFile>();
            long threshold = 0;

            Stack<DirNode> stack = new Stack<DirNode>();
            stack.Push(rootNode);
            List<DirNode> order = new List<DirNode>();

            while (stack.Count > 0)
            {
                if (ct.IsCancellationRequested) break;
                DirNode node = stack.Pop();
                order.Add(node);
                progress.Current = node.FullPath;
                Native.WIN32_FIND_DATA fd;
                IntPtr h = Native.FindFirstFileExW(Path.Combine(node.FullPath, "*"), Native.FindExInfoBasic, out fd,
                    Native.FindExSearchNameMatch, IntPtr.Zero, Native.FIND_FIRST_EX_LARGE_FETCH);
                if (h == Native.INVALID_HANDLE_VALUE) continue;
                try
                {
                    do
                    {
                        string name = fd.cFileName;
                        if (name == "." || name == "..") continue;
                        if ((fd.dwFileAttributes & Native.FILE_ATTRIBUTE_DIRECTORY) != 0)
                        {
                            if ((fd.dwFileAttributes & Native.FILE_ATTRIBUTE_REPARSE_POINT) != 0) continue;
                            DirNode child = new DirNode { Name = name, FullPath = Path.Combine(node.FullPath, name), Parent = node };
                            node.Children.Add(child);
                            stack.Push(child);
                        }
                        else
                        {
                            long size = ((long)fd.nFileSizeHigh << 32) | fd.nFileSizeLow;
                            node.OwnFiles += size;
                            node.OwnFileCount++;
                            progress.Bytes += size;
                            progress.Files++;
                            if (size > threshold || top.Count < TopFilesCount)
                            {
                                top.Add(new BigFile { Path = Path.Combine(node.FullPath, name), Size = size });
                                if (top.Count > TopFilesCount * 2)
                                {
                                    top.Sort(delegate (BigFile a, BigFile b) { return b.Size.CompareTo(a.Size); });
                                    top.RemoveRange(TopFilesCount, top.Count - TopFilesCount);
                                    threshold = top[top.Count - 1].Size;
                                }
                            }
                        }
                    } while (Native.FindNextFileW(h, out fd));
                }
                finally { Native.FindClose(h); }
            }

            // aggregate bottom-up
            for (int i = order.Count - 1; i >= 0; i--)
            {
                DirNode n = order[i];
                n.Size += n.OwnFiles;
                n.FileCount += n.OwnFileCount;
                if (n.Parent != null) { n.Parent.Size += n.Size; n.Parent.FileCount += n.FileCount; }
            }
            foreach (DirNode n in order)
                n.Children.Sort(delegate (DirNode a, DirNode b) { return b.Size.CompareTo(a.Size); });

            top.Sort(delegate (BigFile a, BigFile b) { return b.Size.CompareTo(a.Size); });
            if (top.Count > TopFilesCount) top.RemoveRange(TopFilesCount, top.Count - TopFilesCount);
            topFiles = top;
            return rootNode;
        }
    }
}

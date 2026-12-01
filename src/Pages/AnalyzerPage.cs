using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal class AnalyzerPage : PageBase
    {
        public override string TitleKey { get { return "an.title"; } }
        public override string SubtitleKey { get { return "an.subtitle"; } }
        public override bool Busy { get { return _busy; } }

        private bool _busy;
        private CancellationTokenSource _cts;
        private readonly Panel _pick, _scan, _result;
        private readonly FlowLayoutPanel _drives;
        private readonly TextLabel _scanCount, _scanPath, _pathLabel;
        private readonly AnalyzerList _list;
        private readonly ModernButton _tabFolders, _tabFiles;
        private readonly IconButton _back;
        private ScanProgress _progress;
        private readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer();

        public AnalyzerPage()
        {
            // ---------- pick ----------
            _pick = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(24)) };
            TextLabel pt = new TextLabel(Lang.T("an.choose"), Theme.H3, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(34) };
            _drives = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, AutoScroll = true, Padding = new Padding(0, Theme.S(10), 0, 0) };
            ModernButton folderBtn = new ModernButton(Lang.T("an.folder"), Glyphs.OpenFolder, ButtonKind.Secondary);
            Panel fb = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(50), BackColor = Color.Transparent };
            folderBtn.Top = Theme.S(6);
            fb.Controls.Add(folderBtn);
            fb.Resize += delegate { folderBtn.Left = Rtl ? fb.Width - folderBtn.Width : 0; };
            folderBtn.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) StartScan(d.SelectedPath);
                }
            };
            _pick.Controls.Add(_drives);
            _pick.Controls.Add(fb);
            _pick.Controls.Add(pt);

            // ---------- scanning ----------
            _scan = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(60)) };
            Panel center = new Panel { Dock = DockStyle.Top, Height = Theme.S(230), BackColor = Color.Transparent };
            GlyphBadge sb = new GlyphBadge(Glyphs.Disk, Theme.Accent, Theme.S(72));
            TextLabel st = new TextLabel(Lang.T("an.scanning"), Theme.H2, Theme.Text) { TextAlign = Align.Center };
            _scanCount = new TextLabel("", Theme.Body, Theme.TextDim) { TextAlign = Align.Center };
            ProgressBarX bar = new ProgressBarX { Indeterminate = true };
            _scanPath = new TextLabel("", Theme.Small, Theme.TextFaint) { TextAlign = Align.Center };
            ModernButton cancel = new ModernButton(Lang.T("common.cancel"), Glyphs.Cancel, ButtonKind.Secondary);
            cancel.Click += delegate { if (_cts != null) _cts.Cancel(); };
            center.Controls.AddRange(new Control[] { sb, st, _scanCount, bar, _scanPath, cancel });
            center.Resize += delegate
            {
                int w = center.Width;
                sb.Location = new Point((w - sb.Width) / 2, 0);
                st.SetBounds(0, Theme.S(84), w, Theme.S(34));
                _scanCount.SetBounds(0, Theme.S(118), w, Theme.S(24));
                bar.SetBounds(w / 6, Theme.S(152), w * 2 / 3, Theme.S(8));
                _scanPath.SetBounds(0, Theme.S(166), w, Theme.S(20));
                cancel.Location = new Point((w - cancel.Width) / 2, Theme.S(194));
            };
            _scan.Controls.Add(center);

            // ---------- results ----------
            _result = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            Card toolbar = new Card { Dock = DockStyle.Top, Height = Theme.S(64), Padding = new Padding(Theme.S(12)) };
            _back = new IconButton(Rtl ? Glyphs.Forward : Glyphs.Back, null) { Dock = Theme.StartDock };
            Panel g1 = new Panel { Dock = Theme.StartDock, Width = Theme.S(12), BackColor = Color.Transparent };
            _pathLabel = new TextLabel("", Theme.BodyBold, Theme.Text) { Dock = DockStyle.Fill };
            _tabFolders = new ModernButton(Lang.T("an.folders"), Glyphs.Folder, ButtonKind.Primary) { Dock = Theme.EndDock };
            _tabFiles = new ModernButton(Lang.T("an.bigfiles"), Glyphs.File, ButtonKind.Ghost) { Dock = Theme.EndDock };
            IconButton open = new IconButton(Glyphs.OpenFolder, Lang.T("common.open")) { Dock = Theme.EndDock };
            ModernButton again = new ModernButton(Lang.T("an.new"), Glyphs.Refresh, ButtonKind.Ghost) { Dock = Theme.EndDock };
            Panel g2 = new Panel { Dock = Theme.EndDock, Width = Theme.S(8), BackColor = Color.Transparent };
            Panel g3 = new Panel { Dock = Theme.EndDock, Width = Theme.S(8), BackColor = Color.Transparent };
            Panel g4 = new Panel { Dock = Theme.EndDock, Width = Theme.S(8), BackColor = Color.Transparent };
            toolbar.Controls.Add(_pathLabel);
            toolbar.Controls.Add(again);
            toolbar.Controls.Add(g4);
            toolbar.Controls.Add(open);
            toolbar.Controls.Add(g3);
            toolbar.Controls.Add(_tabFiles);
            toolbar.Controls.Add(g2);
            toolbar.Controls.Add(_tabFolders);
            toolbar.Controls.Add(g1);
            toolbar.Controls.Add(_back);

            Card listCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(8)) };
            _list = new AnalyzerList { Dock = DockStyle.Fill };
            listCard.Controls.Add(_list);
            _result.Controls.Add(listCard);
            _result.Controls.Add(new Panel { Dock = DockStyle.Top, Height = Theme.S(12), BackColor = Theme.Bg });
            _result.Controls.Add(toolbar);

            _back.Click += delegate { if (_list.Node != null && _list.Node.Parent != null && !_list.FilesMode) { _list.ShowNode(_list.Node.Parent); UpdateToolbar(); } };
            _tabFolders.Click += delegate { _list.FilesMode = false; _list.ScrollToTop(); _list.RefreshList(); UpdateToolbar(); };
            _tabFiles.Click += delegate { _list.FilesMode = true; _list.ScrollToTop(); _list.RefreshList(); UpdateToolbar(); };
            open.Click += delegate
            {
                string p = _list.SelectedPath ?? (_list.Node != null ? _list.Node.FullPath : null);
                if (p != null) Util.OpenInExplorer(p);
            };
            again.Click += delegate { ShowState(_pick); LoadDrives(); };
            _list.RowDoubleClick += delegate (object s, int i)
            {
                if (_list.FilesMode) { Util.OpenInExplorer(_list.SelectedPath); return; }
                DirNode n = _list.NodeAt(i);
                if (n != null && n.Children.Count + n.OwnFileCount > 0) { _list.ShowNode(n); UpdateToolbar(); }
            };

            Controls.Add(_pick);
            Controls.Add(_scan);
            Controls.Add(_result);

            _tick.Interval = 150;
            _tick.Tick += delegate
            {
                if (_progress == null) return;
                _scanCount.Text = Lang.F("an.progress", _progress.Files.ToString("N0"), Util.FormatSize(_progress.Bytes));
                _scanPath.Text = _progress.Current ?? "";
            };

            if (DiskAnalyzer.LastRoot != null)
            {
                _list.Load(DiskAnalyzer.LastRoot, DiskAnalyzer.LastTopFiles);
                ShowState(_result);
                UpdateToolbar();
            }
            else ShowState(_pick);
        }

        public override void OnShown() { if (_pick.Visible) LoadDrives(); }

        private void ShowState(Panel p)
        {
            _pick.Visible = p == _pick;
            _scan.Visible = p == _scan;
            _result.Visible = p == _result;
        }

        private void LoadDrives()
        {
            _drives.SuspendLayout();
            foreach (Control c in _drives.Controls) c.Dispose();
            _drives.Controls.Clear();
            foreach (DriveInfo d in SystemInfo.FixedDrives())
            {
                DriveCard card = new DriveCard(d) { Margin = new Padding(0, 0, Theme.S(14), Theme.S(14)) };
                if (Rtl) card.Margin = new Padding(Theme.S(14), 0, 0, Theme.S(14));
                string root = d.RootDirectory.FullName;
                card.Click += delegate { StartScan(root); };
                _drives.Controls.Add(card);
            }
            _drives.ResumeLayout();
        }

        private void StartScan(string root)
        {
            if (_busy) return;
            _busy = true;
            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            _progress = new ScanProgress();
            ScanProgress progress = _progress;
            ShowState(_scan);
            _tick.Start();
            DirNode node = null;
            List<BigFile> top = null;
            RunAsync(delegate { node = DiskAnalyzer.Scan(root, progress, ct, out top); }, delegate
            {
                _tick.Stop();
                _busy = false;
                if (ct.IsCancellationRequested)
                {
                    ShowState(_pick);
                    LoadDrives();
                    return;
                }
                DiskAnalyzer.LastRoot = node;
                DiskAnalyzer.LastTopFiles = top;
                _list.Load(node, top);
                ShowState(_result);
                UpdateToolbar();
            });
        }

        private void UpdateToolbar()
        {
            bool files = _list.FilesMode;
            _tabFolders.Kind = files ? ButtonKind.Ghost : ButtonKind.Primary;
            _tabFiles.Kind = files ? ButtonKind.Primary : ButtonKind.Ghost;
            _tabFolders.Invalidate(); _tabFiles.Invalidate();
            _back.Enabled = !files && _list.Node != null && _list.Node.Parent != null;
            if (files) _pathLabel.Text = Lang.T("an.bigfiles") + "  ·  " + (_list.Root != null ? _list.Root.FullPath : "");
            else if (_list.Node != null) _pathLabel.Text = _list.Node.FullPath + "   ·   " + Util.FormatSize(_list.Node.Size);
        }

        // ---------------- drive card ----------------
        private class DriveCard : DrawControl
        {
            private readonly string _name, _label;
            private readonly long _total, _free;

            public DriveCard(DriveInfo d)
            {
                Size = new Size(Theme.S(300), Theme.S(128));
                Cursor = Cursors.Hand;
                _name = d.Name.TrimEnd('\\');
                try { _label = d.VolumeLabel; } catch { _label = ""; }
                try { _total = d.TotalSize; _free = d.TotalFreeSpace; } catch { }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Smooth(g);
                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                Theme.FillRound(g, Hover ? Theme.CardActive : Theme.CardHover, r, Theme.Sf(14));
                Theme.StrokeRound(g, Hover ? Theme.Accent : Theme.Border, r, Theme.Sf(14), 1f);
                Rectangle gb = Theme.M(new Rectangle(Theme.S(18), Theme.S(18), Theme.S(44), Theme.S(44)), Width, Rtl);
                Theme.FillRound(g, Color.FromArgb(40, Theme.Accent), gb, Theme.Sf(12));
                Theme.DrawGlyph(g, Glyphs.Disk, Theme.Icon, Theme.Accent, gb);
                string title = string.IsNullOrEmpty(_label) ? _name : _name + "  " + _label;
                Rectangle t1 = Theme.M(new Rectangle(Theme.S(74), Theme.S(18), Width - Theme.S(90), Theme.S(24)), Width, Rtl);
                Rectangle t2 = Theme.M(new Rectangle(Theme.S(74), Theme.S(42), Width - Theme.S(90), Theme.S(20)), Width, Rtl);
                Theme.DrawText(g, title, Theme.BodyBold, Theme.Text, t1, Align.Start, Rtl);
                Theme.DrawText(g, Lang.F("an.drive.free", Util.FormatSize(_free), Util.FormatSize(_total)), Theme.Small, Theme.TextDim, t2, Align.Start, Rtl);
                float used = _total > 0 ? (float)(_total - _free) / _total : 0;
                RectangleF track = new RectangleF(Theme.S(18), Theme.S(84), Width - Theme.S(36), Theme.S(10));
                Theme.FillRound(g, Theme.Track, track, track.Height / 2);
                RectangleF fill = new RectangleF(track.X, track.Y, Math.Max(track.Height, track.Width * used), track.Height);
                if (Rtl) fill.X = track.Right - fill.Width;
                Color c = used > 0.9f ? Theme.Danger : used > 0.75f ? Theme.Warning : Theme.Accent;
                if (used > 0.75f) Theme.FillRound(g, c, fill, track.Height / 2);
                else using (System.Drawing.Drawing2D.LinearGradientBrush b = Theme.AccentBrush(fill, Rtl)) Theme.FillRound(g, b, fill, track.Height / 2);
                Rectangle pr = Theme.M(new Rectangle(Theme.S(18), Theme.S(98), Width - Theme.S(36), Theme.S(22)), Width, Rtl);
                Theme.DrawText(g, ((int)(used * 100)).ToString() + "% " + Lang.T("home.used"), Theme.Small, Theme.TextDim, pr, Align.End, Rtl);
            }
        }

        // ---------------- list ----------------
        private class AnalyzerList : OwnerList
        {
            public DirNode Root, Node;
            private List<BigFile> _top;
            public bool FilesMode;

            public AnalyzerList()
            {
                RowHeight = Theme.S(54);
                Selectable = true;
            }

            public void Load(DirNode root, List<BigFile> top)
            {
                Root = root; Node = root; _top = top ?? new List<BigFile>();
                FilesMode = false;
                SelectedIndex = -1;
                ScrollToTop();
                RefreshList();
            }

            public void ShowNode(DirNode n)
            {
                Node = n; SelectedIndex = -1; ScrollToTop(); RefreshList();
            }

            private bool HasFilesRow { get { return Node != null && Node.OwnFileCount > 0; } }

            protected override int RowCount
            {
                get
                {
                    if (FilesMode) return _top == null ? 0 : _top.Count;
                    if (Node == null) return 0;
                    return Node.Children.Count + (HasFilesRow ? 1 : 0);
                }
            }

            protected override string EmptyText { get { return Lang.T("an.empty"); } }

            public DirNode NodeAt(int i)
            {
                if (FilesMode || Node == null || i < 0 || i >= Node.Children.Count) return null;
                return Node.Children[i];
            }

            public string SelectedPath
            {
                get
                {
                    if (SelectedIndex < 0) return null;
                    if (FilesMode) return SelectedIndex < _top.Count ? _top[SelectedIndex].Path : null;
                    DirNode n = NodeAt(SelectedIndex);
                    return n != null ? n.FullPath : (Node != null ? Node.FullPath : null);
                }
            }

            protected override void PaintRow(Graphics g, int index, Rectangle b, bool hover, bool selected)
            {
                RowBackground(g, b, hover, selected);
                string name, glyph, sub; long size, parent;
                Color tint = Theme.Accent;
                if (FilesMode)
                {
                    BigFile f = _top[index];
                    name = Path.GetFileName(f.Path); sub = Path.GetDirectoryName(f.Path);
                    glyph = Glyphs.File; size = f.Size; parent = _top.Count > 0 ? _top[0].Size : 1;
                    tint = Theme.Accent2;
                }
                else
                {
                    DirNode n = NodeAt(index);
                    if (n != null)
                    {
                        name = n.Name; glyph = Glyphs.Folder; size = n.Size;
                        sub = Lang.F("an.items", n.FileCount.ToString("N0"));
                        tint = Theme.Warning;
                    }
                    else
                    {
                        name = Lang.F("an.files.here", Node.OwnFileCount.ToString("N0"));
                        glyph = Glyphs.File; size = Node.OwnFiles; sub = Node.FullPath;
                        tint = Theme.Accent2;
                    }
                    parent = Math.Max(1, Node.Size);
                }
                float pct = parent > 0 ? (float)size / parent : 0;

                Theme.Smooth(g);
                Rectangle gb = Mx(new Rectangle(b.X + Theme.S(16), b.Y + (b.Height - Theme.S(34)) / 2, Theme.S(34), Theme.S(34)));
                Theme.FillRound(g, Color.FromArgb(36, tint), gb, Theme.Sf(9));
                Theme.DrawGlyph(g, glyph, Theme.IconSmall, tint, gb);

                int tx = b.X + Theme.S(64);
                int endW = Theme.S(360);
                Rectangle nr = Mx(new Rectangle(tx, b.Y + Theme.S(8), b.Width - tx - endW, Theme.S(22)));
                Rectangle sr = Mx(new Rectangle(tx, b.Y + Theme.S(28), b.Width - tx - endW, Theme.S(18)));
                Theme.DrawText(g, name, Theme.BodyBold, Theme.Text, nr, Align.Start, Rtl);
                Theme.DrawText(g, sub, Theme.Small, Theme.TextFaint, sr, Align.Start, Rtl);

                // bar
                Rectangle barR = Mx(new Rectangle(b.Right - endW + Theme.S(10), b.Y + (b.Height - Theme.S(8)) / 2, Theme.S(170), Theme.S(8)));
                Theme.FillRound(g, Theme.Track, barR, Theme.Sf(4));
                RectangleF fill = new RectangleF(barR.X, barR.Y, Math.Max(Theme.S(8), barR.Width * pct), barR.Height);
                if (Rtl) fill.X = barR.Right - fill.Width;
                if (pct > 0) using (System.Drawing.Drawing2D.LinearGradientBrush br = Theme.AccentBrush(fill, Rtl)) Theme.FillRound(g, br, fill, Theme.Sf(4));
                Rectangle pr = Mx(new Rectangle(b.Right - endW + Theme.S(186), b.Y, Theme.S(56), b.Height));
                Theme.DrawText(g, (pct * 100).ToString(pct < 0.1f ? "0.0" : "0") + "%", Theme.Small, Theme.TextDim, pr, Align.End, false);
                Rectangle szr = Mx(new Rectangle(b.Right - Theme.S(110), b.Y, Theme.S(96), b.Height));
                Theme.DrawText(g, Util.FormatSize(size), Theme.BodyBold, Theme.Text, szr, Align.End, Rtl);
                Separator(g, b);
            }
        }
    }
}

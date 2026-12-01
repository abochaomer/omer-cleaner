using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal class UninstallPage : PageBase
    {
        public override string TitleKey { get { return "un.title"; } }
        public override string SubtitleKey { get { return "un.subtitle"; } }

        private static List<InstalledApp> _all;
        private readonly AppList _list;
        private readonly SearchBox _search;
        private readonly TextLabel _count;
        private readonly ModernButton _uninstall;
        private readonly ColHeader _header;
        private bool _loading;

        public UninstallPage()
        {
            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = Theme.S(44), BackColor = Theme.Bg };
            _search = new SearchBox(Lang.T("un.search"), Glyphs.Search) { Dock = Theme.StartDock, Width = Theme.S(360) };
            _search.Box.TextChanged += delegate { ApplyFilter(); };
            Panel g1 = new Panel { Dock = Theme.StartDock, Width = Theme.S(16), BackColor = Theme.Bg };
            _count = new TextLabel("", Theme.Body, Theme.TextDim) { Dock = DockStyle.Fill };
            _uninstall = new ModernButton(Lang.T("un.uninstall"), Glyphs.Uninstall, ButtonKind.Danger) { Dock = Theme.EndDock, Enabled = false };
            Panel g2 = new Panel { Dock = Theme.EndDock, Width = Theme.S(10), BackColor = Theme.Bg };
            IconButton refresh = new IconButton(Glyphs.Refresh, Lang.T("common.refresh")) { Dock = Theme.EndDock, Height = Theme.S(44), Width = Theme.S(44) };
            _uninstall.Height = Theme.S(44);
            toolbar.Controls.Add(_count);
            toolbar.Controls.Add(refresh);
            toolbar.Controls.Add(g2);
            toolbar.Controls.Add(_uninstall);
            toolbar.Controls.Add(g1);
            toolbar.Controls.Add(_search);

            Card listCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(8)) };
            _list = new AppList { Dock = DockStyle.Fill };
            _header = new ColHeader(_list) { Dock = DockStyle.Top };
            listCard.Controls.Add(_list);
            listCard.Controls.Add(_header);

            Controls.Add(listCard);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = Theme.S(14), BackColor = Theme.Bg });
            Controls.Add(toolbar);

            _list.SelectionChanged += delegate { _uninstall.Enabled = _list.Selected != null; };
            _list.RowDoubleClick += delegate { DoUninstall(); };
            _uninstall.Click += delegate { DoUninstall(); };
            refresh.Click += delegate { _all = null; Reload(); };
        }

        public override void OnShown()
        {
            if (_all == null) Reload();
            else { ApplyFilter(); }
        }

        private void Reload()
        {
            if (_loading) return;
            _loading = true;
            _count.Text = Lang.T("home.loading");
            List<InstalledApp> apps = null;
            RunAsync(delegate
            {
                apps = UninstallManager.Load();
                UninstallManager.LoadIcons(apps);
            }, delegate
            {
                _loading = false;
                _all = apps ?? new List<InstalledApp>();
                ApplyFilter();
            });
        }

        private void ApplyFilter()
        {
            if (_all == null) return;
            string q = _search.Box.Text.Trim();
            List<InstalledApp> view = new List<InstalledApp>();
            foreach (InstalledApp a in _all)
            {
                if (q.Length == 0 || a.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    a.Publisher.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0) view.Add(a);
            }
            _list.SetItems(view);
            long total = 0;
            foreach (InstalledApp a in view) total += a.SizeBytes;
            _count.Text = "   " + Lang.F("un.count", view.Count) + "  ·  " + Util.FormatSize(total);
            _uninstall.Enabled = _list.Selected != null;
        }

        private void DoUninstall()
        {
            InstalledApp a = _list.Selected;
            if (a == null) return;
            if (!Dialog.Confirm(FindForm(), Lang.T("un.confirm.title"), Lang.F("un.confirm.text", a.Name), Lang.T("un.uninstall"), true)) return;
            Process p = null;
            try { p = UninstallManager.Uninstall(a); }
            catch { Dialog.Info(FindForm(), a.Name, Lang.T("un.failed"), false); return; }
            if (p == null) return;
            RunAsync(delegate
            {
                try { p.WaitForExit(); } catch { }
                System.Threading.Thread.Sleep(800);
            }, delegate { _all = null; Reload(); });
        }

        // ---------------- columns ----------------
        internal enum SortCol { Name, Size, Date }

        private class ColHeader : DrawControl
        {
            private readonly AppList _list;

            public ColHeader(AppList list)
            {
                _list = list;
                Height = Theme.S(38);
                Cursor = Cursors.Hand;
            }

            private Rectangle Col(SortCol c, int width)
            {
                Rectangle r;
                int w = width - Theme.S(14);
                if (c == SortCol.Name) r = new Rectangle(Theme.S(64), 0, w - Theme.S(64) - Theme.S(320), Height);
                else if (c == SortCol.Size) r = new Rectangle(w - Theme.S(300), 0, Theme.S(130), Height);
                else r = new Rectangle(w - Theme.S(150), 0, Theme.S(130), Height);
                return Rtl ? new Rectangle(w - r.Right + Theme.S(14), r.Y, r.Width, r.Height) : r;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                foreach (SortCol c in new[] { SortCol.Name, SortCol.Size, SortCol.Date })
                {
                    string key = c == SortCol.Name ? "un.col.name" : c == SortCol.Size ? "un.col.size" : "un.col.date";
                    string txt = Lang.T(key);
                    if (_list.Sort == c) txt += _list.Desc ? "  ↓" : "  ↑";
                    Theme.DrawText(g, txt, Theme.Small, _list.Sort == c ? Theme.Text : Theme.TextDim, Col(c, Width), c == SortCol.Name ? Align.Start : Align.End, Rtl);
                }
                using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, Theme.S(12), Height - 1, Width - Theme.S(12), Height - 1);
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                Point p = e.Location;
                foreach (SortCol c in new[] { SortCol.Name, SortCol.Size, SortCol.Date })
                {
                    if (Col(c, Width).Contains(p))
                    {
                        if (_list.Sort == c) _list.Desc = !_list.Desc;
                        else { _list.Sort = c; _list.Desc = c != SortCol.Name; }
                        _list.ResortAndRefresh();
                        Invalidate();
                        return;
                    }
                }
                base.OnMouseClick(e);
            }
        }

        // ---------------- list ----------------
        private class AppList : OwnerList
        {
            private List<InstalledApp> _items = new List<InstalledApp>();
            public SortCol Sort = SortCol.Name;
            public bool Desc;

            public AppList()
            {
                RowHeight = Theme.S(58);
                Selectable = true;
            }

            public InstalledApp Selected
            {
                get { return SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null; }
            }

            public void SetItems(List<InstalledApp> items)
            {
                InstalledApp sel = Selected;
                _items = items;
                DoSort();
                SelectedIndex = sel != null ? _items.IndexOf(sel) : -1;
                RefreshList();
            }

            public void ResortAndRefresh()
            {
                InstalledApp sel = Selected;
                DoSort();
                SelectedIndex = sel != null ? _items.IndexOf(sel) : -1;
                Invalidate();
            }

            private void DoSort()
            {
                SortCol s = Sort; bool d = Desc;
                _items.Sort(delegate (InstalledApp a, InstalledApp b)
                {
                    int r;
                    if (s == SortCol.Size) r = a.SizeBytes.CompareTo(b.SizeBytes);
                    else if (s == SortCol.Date) r = a.InstallDate.CompareTo(b.InstallDate);
                    else r = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                    return d ? -r : r;
                });
            }

            protected override int RowCount { get { return _items.Count; } }
            protected override string EmptyText { get { return Lang.T("un.empty"); } }

            protected override void PaintRow(Graphics g, int index, Rectangle b, bool hover, bool selected)
            {
                InstalledApp a = _items[index];
                RowBackground(g, b, hover, selected);
                Theme.Smooth(g);
                Rectangle ir = Mx(new Rectangle(b.X + Theme.S(18), b.Y + (b.Height - Theme.S(32)) / 2, Theme.S(32), Theme.S(32)));
                if (a.Icon != null) g.DrawImage(a.Icon, ir);
                else
                {
                    Theme.FillRound(g, Color.FromArgb(36, Theme.Accent2), ir, Theme.Sf(8));
                    Theme.DrawGlyph(g, Glyphs.Apps, Theme.IconSmall, Theme.Accent2, ir);
                }
                int w = b.Width;
                int tx = Theme.S(64);
                Rectangle nr = Mx(new Rectangle(tx, b.Y + Theme.S(9), w - tx - Theme.S(320), Theme.S(22)));
                string pub = a.Publisher.Length > 0 ? a.Publisher : Lang.T("un.unknown");
                if (a.Version.Length > 0) pub += "  ·  " + a.Version;
                Rectangle pr = Mx(new Rectangle(tx, b.Y + Theme.S(30), w - tx - Theme.S(320), Theme.S(20)));
                Theme.DrawText(g, a.Name, Theme.BodyBold, Theme.Text, nr, Align.Start, Rtl);
                Theme.DrawText(g, pub, Theme.Small, Theme.TextFaint, pr, Align.Start, Rtl);
                Rectangle sr = Mx(new Rectangle(w - Theme.S(300), b.Y, Theme.S(130), b.Height));
                Theme.DrawText(g, a.SizeBytes > 0 ? Util.FormatSize(a.SizeBytes) : "—", Theme.Body, a.SizeBytes > 0 ? Theme.Text : Theme.TextFaint, sr, Align.End, Rtl);
                Rectangle dr = Mx(new Rectangle(w - Theme.S(150), b.Y, Theme.S(130), b.Height));
                Theme.DrawText(g, a.InstallDate > DateTime.MinValue ? a.InstallDate.ToString("yyyy/MM/dd") : "—", Theme.Body, Theme.TextDim, dr, Align.End, false);
                Separator(g, b);
            }
        }
    }
}

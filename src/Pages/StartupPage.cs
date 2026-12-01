using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal class StartupPage : PageBase
    {
        public override string TitleKey { get { return "startup.title"; } }
        public override string SubtitleKey { get { return "startup.subtitle"; } }

        private readonly StartupList _list;
        private readonly TextLabel _summary;
        private bool _loading;

        public StartupPage()
        {
            Card top = new Card { Dock = DockStyle.Top, Height = Theme.S(96), Padding = new Padding(Theme.S(22), Theme.S(16), Theme.S(22), Theme.S(16)) };
            GlyphBadge badge = new GlyphBadge(Glyphs.Startup, Theme.Warning, Theme.S(60));
            Panel bh = new Panel { Dock = Theme.StartDock, Width = Theme.S(60), BackColor = Color.Transparent };
            bh.Controls.Add(badge);
            Panel gap = new Panel { Dock = Theme.StartDock, Width = Theme.S(18), BackColor = Color.Transparent };
            Panel text = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            _summary = new TextLabel(Lang.T("home.loading"), Theme.H2, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(34) };
            TextLabel note = new TextLabel(Lang.T("startup.note"), Theme.Small, Theme.TextDim) { Dock = DockStyle.Top, Height = Theme.S(24) };
            text.Controls.Add(note);
            text.Controls.Add(_summary);
            ModernButton refresh = new ModernButton(Lang.T("common.refresh"), Glyphs.Refresh, ButtonKind.Secondary);
            refresh.Height = Theme.S(42);
            Panel bhost = new Panel { Dock = Theme.EndDock, Width = refresh.Width, BackColor = Color.Transparent };
            refresh.Top = Theme.S(10);
            bhost.Controls.Add(refresh);
            refresh.Click += delegate { Reload(); };
            top.Controls.Add(text);
            top.Controls.Add(bhost);
            top.Controls.Add(gap);
            top.Controls.Add(bh);

            Card listCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(8)) };
            _list = new StartupList { Dock = DockStyle.Fill };
            _list.Toggled += delegate { UpdateSummary(); };
            listCard.Controls.Add(_list);

            Controls.Add(listCard);
            if (!Util.IsAdmin())
            {
                Controls.Add(new Panel { Dock = DockStyle.Top, Height = Theme.S(14), BackColor = Theme.Bg });
                Controls.Add(CleanerPage.AdminBanner(Lang.T("startup.needadmin")));
            }
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = Theme.S(14), BackColor = Theme.Bg });
            Controls.Add(top);
        }

        public override void OnShown() { if (_list.Entries == null) Reload(); }

        private void Reload()
        {
            if (_loading) return;
            _loading = true;
            _summary.Text = Lang.T("home.loading");
            List<StartupEntry> entries = null;
            RunAsync(delegate { entries = StartupManager.Load(); }, delegate
            {
                _loading = false;
                _list.Entries = entries ?? new List<StartupEntry>();
                _list.RefreshList();
                UpdateSummary();
            });
        }

        private void UpdateSummary()
        {
            if (_list.Entries == null) return;
            int on = 0;
            foreach (StartupEntry e in _list.Entries) if (e.Enabled) on++;
            _summary.Text = Lang.F("startup.summary", on, _list.Entries.Count);
        }

        private class StartupList : OwnerList
        {
            public List<StartupEntry> Entries;
            public event EventHandler Toggled;
            private readonly ContextMenuStrip _menu = new ContextMenuStrip();
            private int _menuIndex = -1;

            public StartupList()
            {
                RowHeight = Theme.S(66);
                _menu.Renderer = new DarkMenuRenderer();
                _menu.BackColor = Theme.Card;
                _menu.ForeColor = Theme.Text;
                _menu.Font = Theme.Body;
                ToolStripMenuItem open = new ToolStripMenuItem(Lang.T("common.open"));
                open.Click += delegate
                {
                    if (_menuIndex >= 0 && _menuIndex < Entries.Count) Util.OpenInExplorer(Entries[_menuIndex].FilePath);
                };
                _menu.Items.Add(open);
                _menu.RightToLeft = Lang.IsArabic ? RightToLeft.Yes : RightToLeft.No;
            }

            protected override int RowCount { get { return Entries == null ? 0 : Entries.Count; } }
            protected override string EmptyText { get { return Entries == null ? Lang.T("home.loading") : Lang.T("startup.empty"); } }

            private Rectangle ToggleRect(Rectangle b)
            {
                return Mx(new Rectangle(b.Right - Theme.S(72), b.Y + (b.Height - Theme.S(24)) / 2, Theme.S(46), Theme.S(24)));
            }

            protected override void PaintRow(Graphics g, int index, Rectangle b, bool hover, bool selected)
            {
                StartupEntry e = Entries[index];
                RowBackground(g, b, hover, false);
                Rectangle ir = Mx(new Rectangle(b.X + Theme.S(18), b.Y + (b.Height - Theme.S(32)) / 2, Theme.S(32), Theme.S(32)));
                if (e.Icon != null) g.DrawImage(e.Icon, ir);
                else
                {
                    Theme.FillRound(g, Color.FromArgb(36, Theme.Warning), ir, Theme.Sf(8));
                    Theme.DrawGlyph(g, Glyphs.Startup, Theme.IconSmall, Theme.Warning, ir);
                }
                int tx = b.X + Theme.S(66);
                int endW = Theme.S(250);
                Rectangle nr = Mx(new Rectangle(tx, b.Y + Theme.S(11), b.Width - tx - endW, Theme.S(24)));
                Rectangle cr = Mx(new Rectangle(tx, b.Y + Theme.S(35), b.Width - tx - endW, Theme.S(20)));
                Theme.DrawText(g, e.Name, Theme.BodyBold, Theme.Text, nr, Align.Start, Rtl);
                Theme.DrawText(g, e.Command, Theme.Small, Theme.TextFaint, cr, Align.Start, false);

                // source pill + status
                string src = Lang.T(e.LocationKey);
                Size ps = Theme.Measure(src, Theme.Small);
                Rectangle pill = Mx(new Rectangle(b.Right - Theme.S(96) - ps.Width - Theme.S(16), b.Y + Theme.S(12), ps.Width + Theme.S(16), Theme.S(22)));
                Theme.Smooth(g);
                Theme.FillRound(g, Theme.Track, pill, Theme.Sf(11));
                Theme.DrawText(g, src, Theme.Small, Theme.TextDim, pill, Align.Center, Rtl);
                Rectangle st = Mx(new Rectangle(b.Right - Theme.S(96) - Theme.S(150), b.Y + Theme.S(36), Theme.S(150), Theme.S(20)));
                Theme.DrawText(g, Lang.T(e.Enabled ? "startup.enabled" : "startup.disabled"), Theme.Small,
                    e.Enabled ? Theme.Success : Theme.TextFaint, st, Align.End, Rtl);

                bool locked = e.NeedsAdmin && !Util.IsAdmin();
                Rectangle tr = ToggleRect(b);
                bool th = hover && tr.Contains(MousePosInRow(b));
                ToggleSwitch.PaintSwitch(g, tr, e.Enabled, th, Rtl, locked);
                Separator(g, b);
            }

            private Point MousePosInRow(Rectangle b)
            {
                return MousePos;
            }

            protected override void RowClick(int index, Point local, MouseButtons button)
            {
                StartupEntry e = Entries[index];
                if (button == MouseButtons.Right)
                {
                    _menuIndex = index;
                    _menu.Show(this, PointToClient(Cursor.Position));
                    return;
                }
                Rectangle tr = ToggleRect(new Rectangle(0, 0, ContentWidth, RowHeight));
                tr.Inflate(Theme.S(6), Theme.S(6));
                if (!tr.Contains(local)) return;
                if (e.NeedsAdmin && !Util.IsAdmin())
                {
                    Dialog.Info(FindForm(), e.Name, Lang.T("startup.needadmin"), false);
                    return;
                }
                if (!StartupManager.SetEnabled(e, !e.Enabled))
                    Dialog.Info(FindForm(), e.Name, Lang.T("startup.failed"), false);
                Invalidate();
                if (Toggled != null) Toggled(this, EventArgs.Empty);
            }
        }
    }

    internal class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColors()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Theme.Text;
            base.OnRenderItemText(e);
        }

        private class DarkColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
            public override Color MenuBorder { get { return Theme.Border; } }
            public override Color MenuItemSelected { get { return Theme.CardHover; } }
            public override Color MenuItemBorder { get { return Theme.CardHover; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
        }
    }
}

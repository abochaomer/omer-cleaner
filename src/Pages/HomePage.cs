using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal class HomePage : PageBase
    {
        public override string TitleKey { get { return "home.title"; } }
        public override string SubtitleKey { get { return "home.subtitle"; } }

        private RingGauge _ramGauge, _diskGauge;
        private TextLabel _ramText, _diskText, _startupText, _appsText, _lastClean;
        private readonly Timer _timer = new Timer();

        public HomePage()
        {
            TableLayoutPanel grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, BackColor = Theme.Bg };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(224)));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(214)));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(grid);

            // ---- hero ----
            HeroCard hero = new HeroCard { Dock = DockStyle.Fill, Margin = new Padding(Theme.S(6)) };
            grid.Controls.Add(hero, 0, 0);
            grid.SetColumnSpan(hero, 3);
            hero.Padding = new Padding(Theme.S(30), Theme.S(26), Theme.S(30), Theme.S(22));

            TextLabel ht = new TextLabel(Lang.T("home.hero.title"), Theme.H2, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(36) };
            TextLabel hx = new TextLabel(Lang.T("home.hero.text"), Theme.Body, Theme.TextDim) { Dock = DockStyle.Top, Height = Theme.S(48), Wrap = true };
            _lastClean = new TextLabel("", Theme.Small, Theme.TextDim) { Dock = DockStyle.Top, Height = Theme.S(24) };
            ModernButton scan = new ModernButton(Lang.T("home.hero.button"), Glyphs.Scan, ButtonKind.Primary);
            scan.Width += Theme.S(20);
            scan.Height = Theme.S(44);
            Panel btnRow = new Panel { Dock = DockStyle.Top, Height = Theme.S(54), BackColor = Color.Transparent };
            scan.Location = new Point(Rtl ? 0 : 0, Theme.S(8));
            scan.Anchor = Rtl ? (AnchorStyles.Top | AnchorStyles.Right) : (AnchorStyles.Top | AnchorStyles.Left);
            btnRow.Controls.Add(scan);
            btnRow.Resize += delegate { scan.Left = Rtl ? btnRow.Width - scan.Width : 0; };
            scan.Click += delegate
            {
                CleanerPage cp = Shell.GetPage<CleanerPage>("cleaner");
                cp.StartScan();
            };
            Panel heroText = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            heroText.Controls.Add(btnRow);
            heroText.Controls.Add(_lastClean);
            heroText.Controls.Add(hx);
            heroText.Controls.Add(ht);
            hero.Controls.Add(heroText);
            hero.Resize += delegate
            {
                int art = Math.Min(Theme.S(260), hero.Width / 3);
                heroText.Margin = Padding.Empty;
                hero.Padding = Rtl
                    ? new Padding(Theme.S(30) + art, Theme.S(26), Theme.S(30), Theme.S(22))
                    : new Padding(Theme.S(30), Theme.S(26), Theme.S(30) + art, Theme.S(22));
            };

            // ---- gauges ----
            _ramGauge = new RingGauge { Caption = Lang.T("home.used") };
            _ramText = new TextLabel("", Theme.Small, Theme.TextDim);
            grid.Controls.Add(GaugeCard(Lang.T("home.ram"), Glyphs.Memory, _ramGauge, _ramText), 0, 1);

            _diskGauge = new RingGauge { Caption = Lang.T("home.used") };
            _diskText = new TextLabel("", Theme.Small, Theme.TextDim);
            grid.Controls.Add(GaugeCard(Lang.T("home.disk"), Glyphs.Disk, _diskGauge, _diskText), 1, 1);

            grid.Controls.Add(SystemCard(), 2, 1);

            // ---- quick actions ----
            _startupText = new TextLabel(Lang.T("home.loading"), Theme.Small, Theme.TextDim);
            _appsText = new TextLabel(Lang.T("home.loading"), Theme.Small, Theme.TextDim);
            grid.Controls.Add(ActionCard(Lang.T("home.startup.title"), Glyphs.Startup, Theme.Warning, _startupText, "startup"), 0, 2);
            grid.Controls.Add(ActionCard(Lang.T("home.apps.title"), Glyphs.Apps, Theme.Accent2, _appsText, "uninstall"), 1, 2);
            TextLabel diskHint = new TextLabel(Lang.T("home.disk.text"), Theme.Small, Theme.TextDim);
            grid.Controls.Add(ActionCard(Lang.T("home.disk.title"), Glyphs.Disk, Theme.Accent, diskHint, "analyzer"), 2, 2);

            _timer.Interval = 2000;
            _timer.Tick += delegate { RefreshStats(); };
        }

        public override void OnShown()
        {
            RefreshStats();
            _timer.Start();
            long last = Settings.GetLong("lastClean");
            long total = Settings.GetLong("totalFreed");
            string when = last > 0
                ? DateTime.FromBinary(last).ToString(Lang.IsArabic ? "yyyy/MM/dd  HH:mm" : "MMM d, yyyy  HH:mm", System.Globalization.CultureInfo.InvariantCulture)
                : Lang.T("home.never");
            _lastClean.Text = Lang.F("home.lastclean", when) + "     ·     " + Lang.F("home.totalfreed", Util.FormatSize(total));

            List<StartupEntry> st = null;
            List<InstalledApp> apps = null;
            RunAsync(delegate
            {
                try { st = StartupManager.Load(); } catch { }
                try { apps = UninstallManager.Load(); } catch { }
            }, delegate
            {
                if (st != null)
                {
                    int on = 0;
                    foreach (StartupEntry s in st) if (s.Enabled) on++;
                    _startupText.Text = Lang.F("home.startup.text", on);
                }
                if (apps != null) _appsText.Text = Lang.F("home.apps.text", apps.Count);
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) _timer.Stop();
        }

        private void RefreshStats()
        {
            ulong total, avail; uint load;
            SystemInfo.Memory(out total, out avail, out load);
            if (total > 0)
            {
                _ramGauge.Value = (float)(total - avail) / total;
                _ramText.Text = Lang.F("home.of", Util.FormatSize((long)(total - avail)), Util.FormatSize((long)total));
            }
            DriveInfo d = SystemInfo.SystemDrive();
            if (d != null)
            {
                try
                {
                    long used = d.TotalSize - d.TotalFreeSpace;
                    _diskGauge.Value = (float)used / d.TotalSize;
                    _diskText.Text = d.Name.TrimEnd('\\') + "  ·  " + Lang.F("home.free", Util.FormatSize(d.TotalFreeSpace));
                }
                catch { }
            }
        }

        private Card GaugeCard(string title, string glyph, RingGauge gauge, TextLabel sub)
        {
            Card c = new Card { Dock = DockStyle.Fill, Margin = new Padding(Theme.S(6)), Padding = new Padding(Theme.S(20), Theme.S(16), Theme.S(20), Theme.S(12)) };
            Panel head = HeaderRow(title, glyph, Theme.Accent);
            sub.Dock = DockStyle.Bottom;
            sub.TextAlign = Align.Center;
            sub.Height = Theme.S(24);
            gauge.Dock = DockStyle.Fill;
            c.Controls.Add(gauge);
            c.Controls.Add(sub);
            c.Controls.Add(head);
            return c;
        }

        private Card SystemCard()
        {
            Card c = new Card { Dock = DockStyle.Fill, Margin = new Padding(Theme.S(6)), Padding = new Padding(Theme.S(20), Theme.S(16), Theme.S(20), Theme.S(12)) };
            Panel head = HeaderRow(Lang.T("home.system"), Glyphs.Windows, Theme.Accent2);
            Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, Theme.S(10), 0, 0) };
            ulong total, avail; uint load;
            SystemInfo.Memory(out total, out avail, out load);
            string[][] rows =
            {
                new[] { Glyphs.Windows, SystemInfo.OsName() },
                new[] { Glyphs.Cpu, SystemInfo.CpuName() },
                new[] { Glyphs.Memory, "RAM  " + Util.FormatSize((long)total) },
                new[] { Glyphs.Disk, SystemFixedDrivesText() },
            };
            for (int i = rows.Length - 1; i >= 0; i--)
                body.Controls.Add(new InfoRow(rows[i][0], rows[i][1]) { Dock = DockStyle.Top, Height = Theme.S(34) });
            c.Controls.Add(body);
            c.Controls.Add(head);
            return c;
        }

        private static string SystemFixedDrivesText()
        {
            List<string> parts = new List<string>();
            foreach (DriveInfo d in SystemInfo.FixedDrives())
            {
                try { parts.Add(d.Name.TrimEnd('\\') + " " + Util.FormatSize(d.TotalSize)); } catch { }
            }
            return string.Join("   ", parts.ToArray());
        }

        private Card ActionCard(string title, string glyph, Color tint, TextLabel sub, string page)
        {
            ClickCard c = new ClickCard { Dock = DockStyle.Fill, Margin = new Padding(Theme.S(6)), Padding = new Padding(Theme.S(20)) };
            GlyphBadge badge = new GlyphBadge(glyph, tint, Theme.S(46)) { Dock = Theme.StartDock };
            Panel spacer = new Panel { Dock = Theme.StartDock, Width = Theme.S(14), BackColor = Color.Transparent };
            Panel text = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            TextLabel t = new TextLabel(title, Theme.H3, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(26) };
            sub.Dock = DockStyle.Top;
            sub.Height = Theme.S(22);
            ModernButton go = new ModernButton(Lang.T("home.manage"), Rtl ? Glyphs.Back : Glyphs.Forward, ButtonKind.Secondary);
            go.Height = Theme.S(34);
            Panel goRow = new Panel { Dock = DockStyle.Top, Height = Theme.S(48), BackColor = Color.Transparent };
            go.Top = Theme.S(10);
            goRow.Controls.Add(go);
            goRow.Resize += delegate { go.Left = Rtl ? goRow.Width - go.Width : 0; };
            text.Controls.Add(goRow);
            text.Controls.Add(sub);
            text.Controls.Add(t);
            Panel badgeHost = new Panel { Dock = Theme.StartDock, Width = Theme.S(46), BackColor = Color.Transparent };
            badge.Dock = DockStyle.Top;
            badgeHost.Controls.Add(badge);
            c.Controls.Add(text);
            c.Controls.Add(spacer);
            c.Controls.Add(badgeHost);
            EventHandler nav = delegate { Shell.Navigate(page); };
            go.Click += nav;
            c.Click += nav;
            return c;
        }

        private Panel HeaderRow(string title, string glyph, Color tint)
        {
            Panel p = new Panel { Dock = DockStyle.Top, Height = Theme.S(30), BackColor = Color.Transparent };
            GlyphBadge b = new GlyphBadge(glyph, tint, Theme.S(28)) { Dock = Theme.StartDock };
            Panel sp = new Panel { Dock = Theme.StartDock, Width = Theme.S(10), BackColor = Color.Transparent };
            TextLabel t = new TextLabel(title, Theme.H3, Theme.Text) { Dock = DockStyle.Fill };
            p.Controls.Add(t);
            p.Controls.Add(sp);
            p.Controls.Add(b);
            return p;
        }

        private class InfoRow : DrawControl
        {
            private readonly string _glyph;
            public InfoRow(string glyph, string text) { _glyph = glyph; Text = text; }

            protected override void OnPaint(PaintEventArgs e)
            {
                Rectangle g = Theme.M(new Rectangle(0, 0, Theme.S(24), Height), Width, Rtl);
                Rectangle t = Theme.M(new Rectangle(Theme.S(32), 0, Width - Theme.S(32), Height), Width, Rtl);
                Theme.DrawGlyph(e.Graphics, _glyph, Theme.IconSmall, Theme.TextDim, g);
                Theme.DrawText(e.Graphics, Text, Theme.Small, Theme.Text, t, Align.Start, Rtl);
            }
        }

        private class ClickCard : Card
        {
            private bool _hover;
            public ClickCard() { Cursor = Cursors.Hand; }
            protected override void OnMouseEnter(EventArgs e) { _hover = true; Fill = Theme.CardHover; Invalidate(true); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e)
            {
                if (ClientRectangle.Contains(PointToClient(Cursor.Position))) return;
                _hover = false; Fill = Theme.Card; Invalidate(true); base.OnMouseLeave(e);
            }
        }

        private class HeroCard : Card
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Smooth(g);
                using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(34, 48, 96), Color.FromArgb(18, 66, 82), LinearGradientMode.ForwardDiagonal))
                    Theme.FillRound(g, b, r, Theme.Sf(16));
                Theme.StrokeRound(g, Color.FromArgb(60, 110, 170, 255), r, Theme.Sf(16), 1f);

                // decorative art: concentric glowing rings with a sparkle glyph
                bool rtl = Lang.IsArabic;
                int art = Math.Min(Theme.S(260), Width / 3);
                int cx = rtl ? art / 2 + Theme.S(30) : Width - art / 2 - Theme.S(30);
                int cy = Height / 2;
                using (GraphicsPath clip = Theme.Round(r, Theme.Sf(16))) g.SetClip(clip);
                for (int i = 4; i >= 1; i--)
                {
                    int rad = Theme.S(28) * i;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(14 + (4 - i) * 6, 120, 200, 255)))
                        g.FillEllipse(b, cx - rad, cy - rad, rad * 2, rad * 2);
                }
                Rectangle core = new Rectangle(cx - Theme.S(34), cy - Theme.S(34), Theme.S(68), Theme.S(68));
                using (LinearGradientBrush b = new LinearGradientBrush(core, Theme.Accent, Theme.Accent2, LinearGradientMode.ForwardDiagonal))
                    g.FillEllipse(b, core);
                Theme.DrawGlyph(g, Glyphs.Sparkle, Theme.IconBig, Color.White, core);
                g.ResetClip();
            }
        }
    }
}

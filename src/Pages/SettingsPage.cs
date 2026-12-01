using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal class SettingsPage : PageBase
    {
        public override string TitleKey { get { return "set.title"; } }
        public override string SubtitleKey { get { return "set.subtitle"; } }

        public SettingsPage()
        {
            Panel scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Bg };
            Controls.Add(scroll);

            // language
            Card lang = Section(Lang.T("set.lang"), Lang.T("set.lang.text"), Glyphs.Globe, Theme.Accent, Theme.S(210));
            FlowLayoutPanel choices = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, Theme.S(12), 0, 0) };
            LangChoice ar = new LangChoice("العربية", "عربي", true);
            LangChoice en = new LangChoice("English", "EN", false);
            ar.Margin = en.Margin = Rtl ? new Padding(Theme.S(14), 0, 0, 0) : new Padding(0, 0, Theme.S(14), 0);
            ar.Click += delegate { Shell.SetLanguage(true); };
            en.Click += delegate { Shell.SetLanguage(false); };
            choices.Controls.Add(ar);
            choices.Controls.Add(en);
            lang.Controls.Add(choices);
            choices.BringToFront();

            // admin
            Card admin = Section(Lang.T("set.admin"), Lang.T("set.admin.text"), Glyphs.Shield, Util.IsAdmin() ? Theme.Success : Theme.Warning, Theme.S(170));
            Panel ah = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            if (Util.IsAdmin())
            {
                TextLabel ok = new TextLabel(Lang.T("admin.on"), Theme.BodyBold, Theme.Success) { Dock = DockStyle.Top, Height = Theme.S(40) };
                ah.Controls.Add(ok);
            }
            else
            {
                ModernButton btn = new ModernButton(Lang.T("admin.restart"), Glyphs.Shield, ButtonKind.Primary);
                btn.Top = Theme.S(10);
                btn.Click += delegate { Util.RestartAsAdmin(); };
                ah.Controls.Add(btn);
                ah.Resize += delegate { btn.Left = Rtl ? ah.Width - btn.Width : 0; };
            }
            admin.Controls.Add(ah);
            ah.BringToFront();

            // about
            Card about = Section(Lang.T("app.name"), Lang.T("set.about.text"), Glyphs.Sparkle, Theme.Accent2, Theme.S(150));
            TextLabel safe = new TextLabel(Lang.T("set.about.safe"), Theme.Body, Theme.TextDim) { Dock = DockStyle.Fill, Wrap = true };
            Panel pad = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, Theme.S(8), 0, 0) };
            pad.Controls.Add(safe);
            about.Controls.Add(pad);
            pad.BringToFront();

            scroll.Controls.Add(about);
            scroll.Controls.Add(Gap());
            scroll.Controls.Add(admin);
            scroll.Controls.Add(Gap());
            scroll.Controls.Add(lang);
        }

        private Panel Gap() { return new Panel { Dock = DockStyle.Top, Height = Theme.S(14), BackColor = Theme.Bg }; }

        private Card Section(string title, string text, string glyph, Color tint, int height)
        {
            Card c = new Card { Dock = DockStyle.Top, Height = height, Padding = new Padding(Theme.S(24), Theme.S(20), Theme.S(24), Theme.S(18)) };
            Panel head = new Panel { Dock = DockStyle.Top, Height = Theme.S(48), BackColor = Color.Transparent };
            GlyphBadge b = new GlyphBadge(glyph, tint, Theme.S(44)) { Dock = Theme.StartDock };
            Panel gap = new Panel { Dock = Theme.StartDock, Width = Theme.S(14), BackColor = Color.Transparent };
            Panel tx = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            TextLabel t = new TextLabel(title, Theme.H3, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(24) };
            TextLabel s = new TextLabel(text, Theme.Small, Theme.TextDim) { Dock = DockStyle.Top, Height = Theme.S(22) };
            tx.Controls.Add(s); tx.Controls.Add(t);
            head.Controls.Add(tx); head.Controls.Add(gap); head.Controls.Add(b);
            c.Controls.Add(head);
            return c;
        }

        private class LangChoice : DrawControl
        {
            private readonly string _label, _short;
            private readonly bool _arabic;

            public LangChoice(string label, string shortText, bool arabic)
            {
                _label = label; _short = shortText; _arabic = arabic;
                Size = new Size(Theme.S(220), Theme.S(84));
                Cursor = Cursors.Hand;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Smooth(g);
                bool sel = Lang.IsArabic == _arabic;
                RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
                Theme.FillRound(g, sel ? Theme.CardActive : Hover ? Theme.CardHover : Theme.Card, r, Theme.Sf(14));
                if (sel) using (LinearGradientBrush b = Theme.AccentBrush(r, Rtl)) using (Pen p = new Pen(b, 2f)) using (GraphicsPath gp = Theme.Round(r, Theme.Sf(14))) g.DrawPath(p, gp);
                else Theme.StrokeRound(g, Theme.Border, r, Theme.Sf(14), 1f);
                Rectangle badge = Theme.M(new Rectangle(Theme.S(18), (Height - Theme.S(44)) / 2, Theme.S(44), Theme.S(44)), Width, Rtl);
                Theme.FillRound(g, Color.FromArgb(40, Theme.Accent), badge, Theme.Sf(12));
                Theme.DrawText(g, _short, Theme.BodyBold, Theme.Accent, badge, Align.Center, _arabic);
                Rectangle tr = Theme.M(new Rectangle(Theme.S(76), 0, Width - Theme.S(120), Height), Width, Rtl);
                Theme.DrawText(g, _label, Theme.H3, Theme.Text, tr, Align.Start, _arabic);
                if (sel)
                {
                    Rectangle ck = Theme.M(new Rectangle(Width - Theme.S(40), (Height - Theme.S(22)) / 2, Theme.S(22), Theme.S(22)), Width, Rtl);
                    using (LinearGradientBrush b = Theme.AccentBrush(ck, Rtl)) g.FillEllipse(b, ck);
                    Theme.DrawGlyph(g, Glyphs.Check, Theme.IconSmall, Color.White, ck);
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal abstract class PageBase : UserControl
    {
        public MainForm Shell;
        public abstract string TitleKey { get; }
        public abstract string SubtitleKey { get; }
        public virtual bool Busy { get { return false; } }
        public virtual void OnShown() { }

        protected PageBase()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            Dock = DockStyle.Fill;
        }

        protected bool Rtl { get { return Lang.IsArabic; } }

        /// <summary>Runs work on a background thread and marshals the continuation back to the UI.</summary>
        protected void RunAsync(Action work, Action done)
        {
            System.Threading.Tasks.Task.Factory.StartNew(work).ContinueWith(delegate (System.Threading.Tasks.Task t)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try { BeginInvoke(done); } catch { }
            });
        }

        protected void Ui(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }
    }

    internal class MainForm : Form
    {
        private Panel _sidebar, _content, _header, _host;
        private TextLabel _title, _subtitle;
        private readonly List<NavButton> _nav = new List<NavButton>();
        private readonly Dictionary<string, PageBase> _pages = new Dictionary<string, PageBase>();
        private string _current = "home";

        public MainForm()
        {
            Text = "Omer Cleaner";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(Theme.S(1040), Theme.S(680));
            Size = new Size(Theme.S(1220), Theme.S(780));
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BuildShell();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) Native.DwmSetWindowAttribute(Handle, 19, ref on, 4);
                int caption = ColorTranslator.ToWin32(Theme.Sidebar);
                Native.DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                int text = ColorTranslator.ToWin32(Theme.Text);
                Native.DwmSetWindowAttribute(Handle, 36, ref text, 4);
            }
            catch { }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED: flicker-free repaint
                return cp;
            }
        }

        private void BuildShell()
        {
            SuspendLayout();
            foreach (PageBase p in _pages.Values) p.Dispose();
            _pages.Clear();
            _nav.Clear();
            Controls.Clear();
            RightToLeft = Lang.IsArabic ? RightToLeft.Yes : RightToLeft.No;

            // ----- sidebar -----
            _sidebar = new SidebarPanel { Width = Theme.S(250), Dock = Theme.StartDock };
            Controls.Add(_sidebar);

            Panel logo = new LogoPanel { Dock = DockStyle.Top, Height = Theme.S(92) };

            Panel navHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, Padding = new Padding(0, Theme.S(8), 0, 0) };
            string[][] items =
            {
                new[] { "home", "nav.home", Glyphs.Home },
                new[] { "cleaner", "nav.cleaner", Glyphs.Clean },
                new[] { "startup", "nav.startup", Glyphs.Startup },
                new[] { "analyzer", "nav.analyzer", Glyphs.Disk },
                new[] { "uninstall", "nav.uninstall", Glyphs.Apps },
            };
            for (int i = items.Length - 1; i >= 0; i--)
            {
                NavButton b = new NavButton(Lang.T(items[i][1]), items[i][2], items[i][0]) { Dock = DockStyle.Top };
                b.Click += Nav_Click;
                _nav.Insert(0, b);
                navHost.Controls.Add(b);
            }

            Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(150), BackColor = Theme.Sidebar };
            NavButton settings = new NavButton(Lang.T("nav.settings"), Glyphs.Settings, "settings") { Dock = DockStyle.Top };
            settings.Click += Nav_Click;
            _nav.Add(settings);
            AdminBadge badge = new AdminBadge { Dock = DockStyle.Bottom, Height = Theme.S(70) };
            bottom.Controls.Add(badge);
            bottom.Controls.Add(settings);

            _sidebar.Controls.Add(navHost);
            _sidebar.Controls.Add(bottom);
            _sidebar.Controls.Add(logo);

            // ----- content -----
            _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(Theme.S(32), Theme.S(18), Theme.S(32), Theme.S(24)) };
            Controls.Add(_content);
            _content.BringToFront();

            _header = new Panel { Dock = DockStyle.Top, Height = Theme.S(84), BackColor = Theme.Bg };
            _title = new TextLabel("", Theme.H1, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(44) };
            _subtitle = new TextLabel("", Theme.Body, Theme.TextDim) { Dock = DockStyle.Top, Height = Theme.S(26) };
            ModernButton langBtn = new ModernButton(Lang.T("lang.switch"), Glyphs.Globe, ButtonKind.Secondary);
            langBtn.Click += delegate { ToggleLanguage(); };
            Panel langHost = new Panel { Dock = Theme.EndDock, Width = langBtn.Width + Theme.S(4), BackColor = Theme.Bg };
            langBtn.Location = new Point(Lang.IsArabic ? 0 : Theme.S(4), Theme.S(8));
            langHost.Controls.Add(langBtn);
            Panel titles = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            titles.Controls.Add(_subtitle);
            titles.Controls.Add(_title);
            _header.Controls.Add(titles);
            _header.Controls.Add(langHost);

            _host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(0, Theme.S(8), 0, 0) };
            _content.Controls.Add(_host);
            _content.Controls.Add(_header);

            ResumeLayout(true);
            Navigate(_current);
        }

        private void Nav_Click(object sender, EventArgs e)
        {
            NavButton b = (NavButton)sender;
            Navigate(b.PageId);
        }

        public bool AnyBusy
        {
            get
            {
                foreach (PageBase p in _pages.Values) if (p.Busy) return true;
                return false;
            }
        }

        public void Navigate(string id)
        {
            PageBase page;
            if (!_pages.TryGetValue(id, out page))
            {
                page = CreatePage(id);
                page.Shell = this;
                page.RightToLeft = RightToLeft;
                _pages[id] = page;
            }
            _current = id;
            foreach (NavButton n in _nav) n.Selected = n.PageId == id;
            _title.Text = Lang.T(page.TitleKey);
            _subtitle.Text = Lang.T(page.SubtitleKey);
            _host.SuspendLayout();
            _host.Controls.Clear();
            _host.Controls.Add(page);
            _host.ResumeLayout(true);
            page.OnShown();
        }

        public T GetPage<T>(string id) where T : PageBase
        {
            Navigate(id);
            return (T)_pages[id];
        }

        private PageBase CreatePage(string id)
        {
            switch (id)
            {
                case "cleaner": return new CleanerPage();
                case "startup": return new StartupPage();
                case "analyzer": return new AnalyzerPage();
                case "uninstall": return new UninstallPage();
                case "settings": return new SettingsPage();
                default: return new HomePage();
            }
        }

        public void SetLanguage(bool arabic)
        {
            if (arabic == Lang.IsArabic) return;
            if (AnyBusy) { Dialog.Info(this, Lang.T("app.name"), Lang.T("common.busy"), false); return; }
            Lang.Set(arabic);
            BuildShell();
        }

        public void ToggleLanguage() { SetLanguage(!Lang.IsArabic); }

        // ----- sidebar pieces -----
        private class SidebarPanel : Panel
        {
            public SidebarPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                BackColor = Theme.Sidebar;
            }
        }

        private class LogoPanel : Panel
        {
            public LogoPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                BackColor = Theme.Sidebar;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Smooth(g);
                bool rtl = Lang.IsArabic;
                Rectangle badge = Theme.M(new Rectangle(Theme.S(24), Theme.S(26), Theme.S(44), Theme.S(44)), Width, rtl);
                using (LinearGradientBrush b = new LinearGradientBrush(badge, Theme.Accent, Theme.Accent2, LinearGradientMode.ForwardDiagonal))
                    Theme.FillRound(g, b, badge, Theme.Sf(13));
                Theme.DrawGlyph(g, Glyphs.Sparkle, Theme.Icon, Color.White, badge);
                Rectangle t1 = Theme.M(new Rectangle(Theme.S(80), Theme.S(24), Width - Theme.S(90), Theme.S(26)), Width, rtl);
                Rectangle t2 = Theme.M(new Rectangle(Theme.S(80), Theme.S(48), Width - Theme.S(90), Theme.S(22)), Width, rtl);
                Theme.DrawText(g, Lang.T("app.name"), Theme.H3, Theme.Text, t1, Align.Start, rtl);
                Theme.DrawText(g, Lang.T("app.tagline"), Theme.Small, Theme.TextDim, t2, Align.Start, rtl);
            }
        }

        private class AdminBadge : DrawControl
        {
            public AdminBadge() { BackColor = Theme.Sidebar; Cursor = Cursors.Default; }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Smooth(g);
                bool admin = Util.IsAdmin();
                RectangleF r = new RectangleF(Theme.S(14), Theme.S(10), Width - Theme.S(28), Height - Theme.S(22));
                Theme.FillRound(g, Theme.Card, r, Theme.Sf(12));
                Color tint = admin ? Theme.Success : Theme.Warning;
                Rectangle gr = Theme.M(new Rectangle(Theme.S(24), Theme.S(10), Theme.S(30), Height - Theme.S(22)), Width, Rtl);
                Theme.DrawGlyph(g, Glyphs.Shield, Theme.IconSmall, tint, gr);
                Rectangle tr = Theme.M(new Rectangle(Theme.S(58), Theme.S(10), Width - Theme.S(78), Height - Theme.S(22)), Width, Rtl);
                Theme.DrawText(g, Lang.T(admin ? "admin.on" : "admin.off"), Theme.Small, Theme.TextDim, tr, Align.Start, Rtl);
            }
        }
    }
}

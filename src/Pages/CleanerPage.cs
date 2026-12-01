using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal class CleanerPage : PageBase
    {
        public override string TitleKey { get { return "clean.title"; } }
        public override string SubtitleKey { get { return "clean.subtitle"; } }
        public override bool Busy { get { return _busy; } }

        private bool _busy;
        private CancellationTokenSource _cts;
        private readonly CleanList _list;
        private readonly TextLabel _summary, _sub;
        private readonly ProgressBarX _progress;
        private readonly ModernButton _scanBtn, _cleanBtn;
        private readonly GlyphBadge _badge;
        private string _currentItem = "";
        private readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer();

        public CleanerPage()
        {
            // ---- top summary card ----
            Card top = new Card { Dock = DockStyle.Top, Height = Theme.S(118), Padding = new Padding(Theme.S(22), Theme.S(20), Theme.S(22), Theme.S(20)) };
            _badge = new GlyphBadge(Glyphs.Clean, Theme.Accent, Theme.S(64));
            Panel badgeHost = new Panel { Dock = Theme.StartDock, Width = Theme.S(64), BackColor = Color.Transparent };
            badgeHost.Controls.Add(_badge);
            _badge.Location = new Point(0, Theme.S(4));
            Panel gap = new Panel { Dock = Theme.StartDock, Width = Theme.S(18), BackColor = Color.Transparent };

            _scanBtn = new ModernButton(Lang.T("clean.scan"), Glyphs.Scan, ButtonKind.Secondary);
            _cleanBtn = new ModernButton(Lang.T("clean.clean"), Glyphs.Clean, ButtonKind.Primary);
            _scanBtn.Width = _cleanBtn.Width = Math.Max(Math.Max(_scanBtn.Width, _cleanBtn.Width), Theme.S(130));
            _scanBtn.Height = _cleanBtn.Height = Theme.S(44);
            _cleanBtn.Enabled = false;
            Panel buttons = new Panel { Dock = Theme.EndDock, Width = _scanBtn.Width * 2 + Theme.S(12), BackColor = Color.Transparent };
            buttons.Controls.Add(_scanBtn);
            buttons.Controls.Add(_cleanBtn);
            int by = Theme.S(16);
            if (Rtl) { _cleanBtn.Location = new Point(0, by); _scanBtn.Location = new Point(_cleanBtn.Width + Theme.S(12), by); }
            else { _scanBtn.Location = new Point(0, by); _cleanBtn.Location = new Point(_scanBtn.Width + Theme.S(12), by); }

            Panel text = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            _summary = new TextLabel(Lang.T("clean.idle"), Theme.H2, Theme.Text) { Dock = DockStyle.Top, Height = Theme.S(34) };
            _sub = new TextLabel("", Theme.Small, Theme.TextDim) { Dock = DockStyle.Top, Height = Theme.S(24) };
            _progress = new ProgressBarX { Dock = DockStyle.Top, Visible = false };
            Panel pgap = new Panel { Dock = DockStyle.Top, Height = Theme.S(6), BackColor = Color.Transparent };
            text.Controls.Add(_progress);
            text.Controls.Add(pgap);
            text.Controls.Add(_sub);
            text.Controls.Add(_summary);

            top.Controls.Add(text);
            top.Controls.Add(buttons);
            top.Controls.Add(gap);
            top.Controls.Add(badgeHost);

            // ---- admin banner ----
            Panel banner = null;
            if (!Util.IsAdmin()) banner = AdminBanner(Lang.T("admin.needed"));

            // ---- list ----
            Card listCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(Theme.S(8), Theme.S(10), Theme.S(8), Theme.S(8)) };
            _list = new CleanList { Dock = DockStyle.Fill };
            _list.Changed += delegate { UpdateSummary(); };
            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(44), BackColor = Color.Transparent };
            ModernButton all = new ModernButton(Lang.T("clean.selectall"), Glyphs.Check, ButtonKind.Ghost);
            ModernButton none = new ModernButton(Lang.T("clean.selectnone"), Glyphs.Cancel, ButtonKind.Ghost);
            all.Height = none.Height = Theme.S(34);
            all.Top = none.Top = Theme.S(6);
            footer.Controls.Add(all); footer.Controls.Add(none);
            footer.Resize += delegate
            {
                if (Rtl) { all.Left = footer.Width - all.Width - Theme.S(8); none.Left = all.Left - none.Width - Theme.S(6); }
                else { all.Left = Theme.S(8); none.Left = all.Right + Theme.S(6); }
            };
            all.Click += delegate { if (!_busy) { _list.SetAll(true); UpdateSummary(); } };
            none.Click += delegate { if (!_busy) { _list.SetAll(false); UpdateSummary(); } };
            listCard.Controls.Add(_list);
            listCard.Controls.Add(footer);

            Panel space1 = new Panel { Dock = DockStyle.Top, Height = Theme.S(14), BackColor = Theme.Bg };
            Controls.Add(listCard);
            if (banner != null)
            {
                Controls.Add(new Panel { Dock = DockStyle.Top, Height = Theme.S(14), BackColor = Theme.Bg });
                Controls.Add(banner);
            }
            Controls.Add(space1);
            Controls.Add(top);

            _scanBtn.Click += delegate { if (_busy) _cts.Cancel(); else StartScan(); };
            _cleanBtn.Click += delegate { StartClean(); };
            _tick.Interval = 120;
            _tick.Tick += delegate
            {
                if (_busy) _sub.Text = Lang.F(_cleaning ? "clean.cleaning" : "clean.scanning", _currentItem);
            };
            UpdateSummary();
        }

        private bool _cleaning;

        internal static Panel AdminBanner(string message)
        {
            Card b = new Card { Dock = DockStyle.Top, Height = Theme.S(58), Fill = Color.FromArgb(52, 44, 30), Padding = new Padding(Theme.S(16), Theme.S(9), Theme.S(12), Theme.S(9)) };
            GlyphBadge g = new GlyphBadge(Glyphs.Shield, Theme.Warning, Theme.S(38)) { Dock = Theme.StartDock };
            Panel gap = new Panel { Dock = Theme.StartDock, Width = Theme.S(12), BackColor = Color.Transparent };
            TextLabel t = new TextLabel(message, Theme.Body, Theme.Text) { Dock = DockStyle.Fill };
            ModernButton btn = new ModernButton(Lang.T("admin.restart"), Glyphs.Shield, ButtonKind.Secondary) { Dock = Theme.EndDock };
            btn.Click += delegate { Util.RestartAsAdmin(); };
            b.Controls.Add(t);
            b.Controls.Add(btn);
            b.Controls.Add(gap);
            b.Controls.Add(g);
            return b;
        }

        private void UpdateSummary()
        {
            if (_busy) return;
            long size = 0, files = 0; int sel = 0; bool any = false;
            foreach (CleanItem it in CleanerEngine.Items)
            {
                if (!it.Scanned) continue;
                any = true;
                if (it.Checked && it.Available) { size += it.Size; files += it.Files; sel++; }
            }
            if (!any) { _summary.Text = Lang.T("clean.idle"); _sub.Text = ""; _cleanBtn.Enabled = false; return; }
            _summary.Text = Lang.F("clean.found", Util.FormatSize(size));
            _sub.Text = Lang.F("clean.foundsub", files.ToString("N0"), sel);
            _cleanBtn.Enabled = size > 0 || files > 0;
        }

        private void SetBusy(bool busy, bool cleaning)
        {
            _busy = busy; _cleaning = cleaning;
            _list.Locked = busy;
            _progress.Visible = busy;
            _progress.Indeterminate = busy;
            _cleanBtn.Enabled = !busy;
            _scanBtn.Text = busy ? Lang.T("clean.stop") : Lang.T("clean.scan");
            _scanBtn.Glyph = busy ? Glyphs.Cancel : Glyphs.Scan;
            _scanBtn.Invalidate();
            if (cleaning) _scanBtn.Enabled = !busy;
            else _scanBtn.Enabled = true;
            if (busy) _tick.Start(); else _tick.Stop();
            _badge.Tint = busy ? Theme.Accent2 : Theme.Accent;
            _badge.Invalidate();
        }

        public void StartScan()
        {
            if (_busy) return;
            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            SetBusy(true, false);
            _summary.Text = Lang.T("an.scanning");
            List<CleanItem> items = CleanerEngine.Items;
            RunAsync(delegate
            {
                foreach (CleanItem it in items)
                {
                    if (ct.IsCancellationRequested) break;
                    _currentItem = Lang.T(it.NameKey);
                    CleanerEngine.Scan(it, ct);
                    Ui(delegate { _list.Invalidate(); });
                }
            }, delegate
            {
                SetBusy(false, false);
                _list.RefreshRows();
                UpdateSummary();
            });
        }

        private void StartClean()
        {
            if (_busy) return;
            long size = 0; int sel = 0;
            foreach (CleanItem it in CleanerEngine.Items)
                if (it.Checked && it.Available && it.Scanned) { size += it.Size; sel++; }
            if (sel == 0) { Dialog.Info(FindForm(), Lang.T("clean.title"), Lang.T("clean.nothing"), false); return; }
            if (!Dialog.Confirm(FindForm(), Lang.T("clean.confirm.title"), Lang.F("clean.confirm.text", Util.FormatSize(size)), Lang.T("clean.clean"), true)) return;

            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            SetBusy(true, true);
            _summary.Text = Lang.T("clean.clean") + "...";
            CleanResult result = new CleanResult();
            List<CleanItem> items = CleanerEngine.Items;
            RunAsync(delegate
            {
                foreach (CleanItem it in items)
                {
                    if (!it.Checked || !it.Available || !it.Scanned) continue;
                    _currentItem = Lang.T(it.NameKey);
                    CleanerEngine.Clean(it, result, ct, null);
                    Ui(delegate { _list.Invalidate(); });
                }
            }, delegate
            {
                SetBusy(false, false);
                Settings.Set("lastClean", DateTime.Now.ToBinary().ToString());
                Settings.Set("totalFreed", (Settings.GetLong("totalFreed") + result.FreedBytes).ToString());
                _list.RefreshRows();
                UpdateSummary();
                _summary.Text = Lang.F("clean.done", Util.FormatSize(result.FreedBytes));
                _sub.Text = Lang.F("clean.donesub", result.DeletedFiles.ToString("N0"), result.SkippedFiles.ToString("N0"));
                _badge.Tint = Theme.Success; _badge.Glyph = Glyphs.Check; _badge.Invalidate();
                Dialog.Info(FindForm(), Lang.F("clean.done", Util.FormatSize(result.FreedBytes)),
                    Lang.F("clean.donesub", result.DeletedFiles.ToString("N0"), result.SkippedFiles.ToString("N0")), true);
                _badge.Glyph = Glyphs.Clean; _badge.Tint = Theme.Accent; _badge.Invalidate();
            });
        }

        // ================= list =================
        private class Row
        {
            public bool Header;
            public CleanGroup Group;
            public CleanItem Item;
        }

        private class CleanList : OwnerList
        {
            private readonly List<Row> _rows = new List<Row>();
            public bool Locked;
            public event EventHandler Changed;
            private readonly Dictionary<string, bool> _running = new Dictionary<string, bool>();

            public CleanList()
            {
                RowHeight = Theme.S(58);
                RefreshRows();
            }

            public void RefreshRows()
            {
                _rows.Clear();
                _running.Clear();
                foreach (CleanGroup g in new[] { CleanGroup.Windows, CleanGroup.Browsers, CleanGroup.System })
                {
                    bool header = false;
                    foreach (CleanItem it in CleanerEngine.Items)
                    {
                        if (it.Group != g) continue;
                        if (!header) { _rows.Add(new Row { Header = true, Group = g }); header = true; }
                        _rows.Add(new Row { Item = it, Group = g });
                        if (it.Processes != null) _running[it.Id] = it.ProcessRunning;
                    }
                }
                RefreshList();
            }

            public void SetAll(bool on)
            {
                foreach (CleanItem it in CleanerEngine.Items) if (it.Available) it.Checked = on;
                Invalidate();
            }

            protected override int RowCount { get { return _rows.Count; } }

            private static string GroupKey(CleanGroup g)
            {
                return g == CleanGroup.Windows ? "clean.group.windows" : g == CleanGroup.Browsers ? "clean.group.browsers" : "clean.group.system";
            }

            protected override void PaintRow(Graphics g, int index, Rectangle b, bool hover, bool selected)
            {
                Row row = _rows[index];
                if (row.Header)
                {
                    long total = 0;
                    foreach (CleanItem it in CleanerEngine.Items) if (it.Group == row.Group && it.Scanned && it.Available) total += it.Size;
                    Rectangle tr = Mx(new Rectangle(b.X + Theme.S(18), b.Y + Theme.S(18), b.Width / 2, b.Height - Theme.S(18)));
                    Theme.DrawText(g, Lang.T(GroupKey(row.Group)), Theme.BodyBold, Theme.Accent, tr, Align.Start, Rtl);
                    if (total > 0)
                    {
                        Rectangle sr = Mx(new Rectangle(b.Right - Theme.S(220), b.Y + Theme.S(18), Theme.S(200), b.Height - Theme.S(18)));
                        Theme.DrawText(g, Util.FormatSize(total), Theme.BodyBold, Theme.TextDim, sr, Align.End, Rtl);
                    }
                    return;
                }

                CleanItem item = row.Item;
                bool avail = item.Available;
                RowBackground(g, b, hover && avail && !Locked, false);

                // checkbox
                Rectangle cb = Mx(new Rectangle(b.X + Theme.S(20), b.Y + (b.Height - Theme.S(20)) / 2, Theme.S(20), Theme.S(20)));
                Theme.Smooth(g);
                if (item.Checked && avail)
                {
                    using (System.Drawing.Drawing2D.LinearGradientBrush br = Theme.AccentBrush(cb, Rtl)) Theme.FillRound(g, br, cb, Theme.Sf(5));
                    Theme.DrawGlyph(g, Glyphs.Check, Theme.IconSmall, Color.White, cb);
                }
                else
                {
                    Theme.StrokeRound(g, avail ? Theme.TextDim : Theme.TextFaint, new RectangleF(cb.X + .5f, cb.Y + .5f, cb.Width - 1, cb.Height - 1), Theme.Sf(5), 1.4f);
                    if (!avail) Theme.DrawGlyph(g, Glyphs.Lock, Theme.IconSmall, Theme.TextFaint, cb);
                }

                // glyph badge
                Rectangle gb = Mx(new Rectangle(b.X + Theme.S(56), b.Y + (b.Height - Theme.S(36)) / 2, Theme.S(36), Theme.S(36)));
                Theme.FillRound(g, Color.FromArgb(avail ? 36 : 18, Theme.Accent), gb, Theme.Sf(10));
                Theme.DrawGlyph(g, item.Glyph, Theme.IconSmall, avail ? Theme.Accent : Theme.TextFaint, gb);

                // name + note
                int textX = b.X + Theme.S(106);
                int sizeW = Theme.S(170);
                Rectangle nr = Mx(new Rectangle(textX, b.Y + Theme.S(9), b.Width - textX - sizeW - Theme.S(20), Theme.S(22)));
                Theme.DrawText(g, Lang.T(item.NameKey), Theme.Body, avail ? Theme.Text : Theme.TextFaint, nr, Align.Start, Rtl);
                string note = null; Color noteColor = Theme.TextDim;
                bool running;
                if (!avail) { note = Lang.T("clean.note.admin"); noteColor = Theme.Warning; }
                else if (_running.TryGetValue(item.Id, out running) && running) { note = Lang.T("clean.note.running"); noteColor = Theme.Warning; }
                else if (item.Scanned) note = Lang.F("clean.files", item.Files.ToString("N0"));
                if (note != null)
                {
                    Rectangle sr = Mx(new Rectangle(textX, b.Y + Theme.S(30), b.Width - textX - sizeW - Theme.S(20), Theme.S(20)));
                    Theme.DrawText(g, note, Theme.Small, noteColor, sr, Align.Start, Rtl);
                }

                // size
                Rectangle szr = Mx(new Rectangle(b.Right - sizeW - Theme.S(20), b.Y, sizeW, b.Height));
                string size = item.Scanned && avail ? Util.FormatSize(item.Size) : Lang.T("clean.note.notscanned");
                Theme.DrawText(g, size, Theme.BodyBold, item.Scanned && item.Size > 0 && avail ? Theme.Text : Theme.TextFaint, szr, Align.End, Rtl);
                Separator(g, b);
            }

            protected override void RowClick(int index, Point local, MouseButtons button)
            {
                if (Locked || button != MouseButtons.Left) return;
                Row row = _rows[index];
                if (row.Header)
                {
                    bool anyOff = false;
                    foreach (CleanItem it in CleanerEngine.Items) if (it.Group == row.Group && it.Available && !it.Checked) anyOff = true;
                    foreach (CleanItem it in CleanerEngine.Items) if (it.Group == row.Group && it.Available) it.Checked = anyOff;
                }
                else if (row.Item.Available) row.Item.Checked = !row.Item.Checked;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }
    }
}

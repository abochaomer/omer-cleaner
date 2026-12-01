using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OmerCleaner
{
    /// <summary>Base for all owner-drawn controls: double buffered, transparent-friendly.</summary>
    internal class DrawControl : Control
    {
        protected bool Hover, Pressed;

        public DrawControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
            Font = Theme.Body;
        }

        /// <summary>When true, Click is raised from MouseUp ourselves (robust against focus changes).</summary>
        protected bool ManualClick = true;

        protected bool Rtl { get { return RightToLeft == RightToLeft.Yes; } }

        protected override void OnMouseEnter(EventArgs e) { Hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Hover = false; Pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool fire = ManualClick && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            Pressed = false;
            Invalidate();
            base.OnMouseUp(e);
            if (fire && Enabled && !IsDisposed) OnClick(EventArgs.Empty);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnRightToLeftChanged(EventArgs e) { Invalidate(); base.OnRightToLeftChanged(e); }
    }

    internal enum ButtonKind { Primary, Secondary, Danger, Ghost }

    internal class ModernButton : DrawControl
    {
        public ButtonKind Kind = ButtonKind.Primary;
        public string Glyph;

        public ModernButton(string text, string glyph, ButtonKind kind)
        {
            Text = text; Glyph = glyph; Kind = kind;
            Cursor = Cursors.Hand;
            Font = Theme.BodyBold;
            Height = Theme.S(40);
            AutoFit();
        }

        public void AutoFit()
        {
            int w = Theme.Measure(Text, Font).Width + Theme.S(36);
            if (!string.IsNullOrEmpty(Glyph)) w += Theme.S(26);
            Width = Math.Max(w, Theme.S(96));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float rad = Theme.Sf(9);
            bool en = Enabled;
            Color fg = Theme.Text;

            if (Kind == ButtonKind.Primary)
            {
                if (!en) Theme.FillRound(g, Theme.Track, r, rad);
                else using (LinearGradientBrush b = Theme.AccentBrush(r, Rtl))
                    {
                        Theme.FillRound(g, b, r, rad);
                        if (Hover) Theme.FillRound(g, Color.FromArgb(Pressed ? 40 : 25, 255, 255, 255), r, rad);
                    }
                fg = en ? Color.White : Theme.TextFaint;
            }
            else if (Kind == ButtonKind.Danger)
            {
                Color c = en ? (Pressed ? Theme.Blend(Theme.Danger, Color.Black, .2f) : Hover ? Theme.Blend(Theme.Danger, Color.White, .1f) : Theme.Danger) : Theme.Track;
                Theme.FillRound(g, c, r, rad);
                fg = en ? Color.White : Theme.TextFaint;
            }
            else if (Kind == ButtonKind.Secondary)
            {
                Theme.FillRound(g, Pressed ? Theme.CardActive : Hover ? Theme.CardHover : Theme.Card, r, rad);
                Theme.StrokeRound(g, Theme.Border, r, rad, 1f);
                fg = en ? Theme.Text : Theme.TextFaint;
            }
            else
            {
                if (Hover && en) Theme.FillRound(g, Theme.CardHover, r, rad);
                fg = en ? Theme.TextDim : Theme.TextFaint;
                if (Hover && en) fg = Theme.Text;
            }

            Size ts = Theme.Measure(Text, Font);
            int gw = string.IsNullOrEmpty(Glyph) ? 0 : Theme.S(22);
            int total = ts.Width + gw + (gw > 0 ? Theme.S(6) : 0);
            if (string.IsNullOrEmpty(Text)) total = gw;
            int x = (Width - total) / 2;
            Rectangle glyphR = new Rectangle(x, 0, gw, Height);
            Rectangle textR = new Rectangle(x + gw + (gw > 0 ? Theme.S(6) : 0), 0, ts.Width + 2, Height);
            glyphR = Theme.M(glyphR, Width, Rtl);
            textR = Theme.M(textR, Width, Rtl);
            if (gw > 0) Theme.DrawGlyph(g, Glyph, Theme.IconSmall, fg, glyphR);
            if (!string.IsNullOrEmpty(Text)) Theme.DrawText(g, Text, Font, fg, textR, Align.Center, Rtl);
        }

        protected override void OnClick(EventArgs e) { if (Enabled) base.OnClick(e); }
    }

    /// <summary>Square icon-only button.</summary>
    internal class IconButton : DrawControl
    {
        public string Glyph;
        public IconButton(string glyph, string tip)
        {
            Glyph = glyph;
            Size = new Size(Theme.S(38), Theme.S(38));
            Cursor = Cursors.Hand;
            if (!string.IsNullOrEmpty(tip)) new ToolTip().SetToolTip(this, tip);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Smooth(e.Graphics);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRound(e.Graphics, Pressed ? Theme.CardActive : Hover ? Theme.CardHover : Theme.Card, r, Theme.Sf(9));
            Theme.StrokeRound(e.Graphics, Theme.Border, r, Theme.Sf(9), 1f);
            Theme.DrawGlyph(e.Graphics, Glyph, Theme.IconSmall, Enabled ? Theme.Text : Theme.TextFaint, ClientRectangle);
        }
    }

    internal class NavButton : DrawControl
    {
        public string Glyph;
        public string PageId;
        private bool _selected;
        public bool Selected { get { return _selected; } set { _selected = value; Invalidate(); } }

        public NavButton(string text, string glyph, string pageId)
        {
            Text = text; Glyph = glyph; PageId = pageId;
            Height = Theme.S(46);
            Cursor = Cursors.Hand;
            Font = Theme.Body;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Smooth(g);
            RectangleF r = new RectangleF(Theme.S(12), Theme.S(3), Width - Theme.S(24), Height - Theme.S(6));
            if (_selected)
            {
                Theme.FillRound(g, Theme.CardActive, r, Theme.Sf(10));
                Rectangle bar = Theme.M(new Rectangle(Theme.S(12), Theme.S(13), Theme.S(4), Height - Theme.S(26)), Width, Rtl);
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(bar.X, bar.Y - 1, bar.Width, bar.Height + 2), Theme.Accent, Theme.Accent2, LinearGradientMode.Vertical))
                    Theme.FillRound(g, b, bar, Theme.Sf(2));
            }
            else if (Hover) Theme.FillRound(g, Theme.Card, r, Theme.Sf(10));

            Color fg = _selected ? Theme.Text : Hover ? Theme.Text : Theme.TextDim;
            Rectangle gr = Theme.M(new Rectangle(Theme.S(26), 0, Theme.S(28), Height), Width, Rtl);
            Rectangle tr = Theme.M(new Rectangle(Theme.S(62), 0, Width - Theme.S(76), Height), Width, Rtl);
            Theme.DrawGlyph(g, Glyph, Theme.Icon, _selected ? Theme.Accent : fg, gr);
            Theme.DrawText(g, Text, _selected ? Theme.BodyBold : Theme.Body, fg, tr, Align.Start, Rtl);
        }
    }

    /// <summary>Panel with a rounded card background.</summary>
    internal class Card : Panel
    {
        public Color Fill = Theme.Card;
        public bool Outline = true;
        public float Radius = 14;

        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Padding = new Padding(Theme.S(20));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Smooth(e.Graphics);
            using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRound(e.Graphics, Fill, r, Theme.Sf(Radius));
            if (Outline) Theme.StrokeRound(e.Graphics, Theme.Border, r, Theme.Sf(Radius), 1f);
            base.OnPaint(e);
        }
    }

    /// <summary>Simple transparent label that draws with logical alignment.</summary>
    internal class TextLabel : DrawControl
    {
        public Align TextAlign = Align.Start;
        public bool Wrap;

        public TextLabel(string text, Font font, Color color)
        {
            Text = text; Font = font; ForeColor = color;
            Height = Theme.Measure("Ag", font).Height + Theme.S(4);
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.DrawText(e.Graphics, Text, Font, ForeColor, ClientRectangle, TextAlign, Rtl, Wrap);
        }
    }

    internal class GlyphBadge : DrawControl
    {
        public string Glyph;
        public Color Tint;

        public GlyphBadge(string glyph, Color tint, int size)
        {
            Glyph = glyph; Tint = tint;
            Size = new Size(size, size);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Smooth(e.Graphics);
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Theme.FillRound(e.Graphics, Color.FromArgb(40, Tint), r, Width * 0.3f);
            using (Font f = new Font(Theme.IconFont, Width * 0.36f, GraphicsUnit.Pixel))
                Theme.DrawGlyph(e.Graphics, Glyph, f, Tint, ClientRectangle);
        }
    }

    internal class ToggleSwitch : DrawControl
    {
        private bool _on;
        public event EventHandler Toggled;
        public bool Locked;

        public bool On { get { return _on; } set { _on = value; Invalidate(); } }

        public ToggleSwitch()
        {
            Size = new Size(Theme.S(46), Theme.S(24));
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Toggled != null) Toggled(this, EventArgs.Empty);
        }

        public static void PaintSwitch(Graphics g, Rectangle bounds, bool on, bool hover, bool rtl, bool locked)
        {
            Theme.Smooth(g);
            RectangleF r = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1, bounds.Height - 1);
            if (on && !locked) using (LinearGradientBrush b = Theme.AccentBrush(r, rtl)) Theme.FillRound(g, b, r, r.Height / 2);
            else Theme.FillRound(g, on ? Theme.Blend(Theme.Accent, Theme.Track, .55f) : Theme.Track, r, r.Height / 2);
            if (hover && !locked) Theme.StrokeRound(g, Color.FromArgb(90, 255, 255, 255), r, r.Height / 2, 1f);
            float d = r.Height - 6;
            bool knobEnd = on != rtl;
            float x = knobEnd ? r.Right - d - 3 : r.X + 3;
            using (SolidBrush kb = new SolidBrush(locked ? Theme.TextFaint : Color.White))
                g.FillEllipse(kb, x, r.Y + 3, d, d);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintSwitch(e.Graphics, ClientRectangle, _on, Hover, Rtl, Locked);
        }
    }

    internal class ProgressBarX : DrawControl
    {
        private float _value;
        private bool _indeterminate;
        private float _phase;
        private readonly Timer _timer = new Timer();

        public float Value { get { return _value; } set { _value = Math.Max(0, Math.Min(1, value)); Invalidate(); } }

        public bool Indeterminate
        {
            get { return _indeterminate; }
            set { _indeterminate = value; _timer.Enabled = value && Visible; Invalidate(); }
        }

        public ProgressBarX()
        {
            Height = Theme.S(8);
            _timer.Interval = 16;
            _timer.Tick += delegate { _phase += 0.012f; if (_phase > 1.4f) _phase = -0.4f; Invalidate(); };
        }

        protected override void OnVisibleChanged(EventArgs e) { _timer.Enabled = _indeterminate && Visible; base.OnVisibleChanged(e); }
        protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, Theme.Track, r, r.Height / 2);
            RectangleF fill;
            if (_indeterminate)
            {
                float w = r.Width * 0.35f;
                float x = r.X + (r.Width + w) * _phase - w;
                fill = RectangleF.Intersect(new RectangleF(x, 0, w, r.Height), r);
                if (Rtl) fill.X = r.Width - fill.Right;
            }
            else
            {
                fill = new RectangleF(0, 0, Math.Max(r.Height, r.Width * _value), r.Height);
                if (_value <= 0) return;
                if (Rtl) fill.X = r.Width - fill.Width;
            }
            if (fill.Width <= 0) return;
            using (LinearGradientBrush b = Theme.AccentBrush(fill, Rtl)) Theme.FillRound(g, b, fill, r.Height / 2);
        }
    }

    /// <summary>Circular gauge with a big percentage in the middle.</summary>
    internal class RingGauge : DrawControl
    {
        private float _value;
        public float Value { get { return _value; } set { _value = Math.Max(0, Math.Min(1, value)); Invalidate(); } }
        public string Caption = "";
        public Color? Tint;

        public RingGauge() { Size = new Size(Theme.S(120), Theme.S(120)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Smooth(g);
            int side = Math.Min(Width, Height);
            float th = Math.Max(6, side * 0.09f);
            RectangleF r = new RectangleF((Width - side) / 2f + th / 2, (Height - side) / 2f + th / 2, side - th - 1, side - th - 1);
            using (Pen track = new Pen(Theme.Track, th)) g.DrawEllipse(track, r);
            Color tint = Tint.HasValue ? Tint.Value : (_value > 0.85f ? Theme.Danger : _value > 0.7f ? Theme.Warning : Theme.Accent);
            if (_value > 0)
            {
                using (Pen p = new Pen(tint, th))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    float sweep = 360f * _value * (Rtl ? -1 : 1);
                    g.DrawArc(p, r, -90, sweep);
                }
            }
            string pct = ((int)Math.Round(_value * 100)).ToString() + "%";
            using (Font f = new Font("Segoe UI Semibold", side * 0.2f, GraphicsUnit.Pixel))
            {
                Rectangle tr = new Rectangle(0, (int)(Height / 2 - side * 0.2f), Width, (int)(side * 0.28f));
                Theme.DrawText(g, pct, f, Theme.Text, tr, Align.Center, false);
            }
            using (Font f2 = new Font("Segoe UI", side * 0.095f, GraphicsUnit.Pixel))
            {
                Rectangle cr = new Rectangle(0, (int)(Height / 2 + side * 0.07f), Width, (int)(side * 0.16f));
                Theme.DrawText(g, Caption, f2, Theme.TextDim, cr, Align.Center, Rtl);
            }
        }
    }

    /// <summary>Rounded dark text box with an optional leading glyph.</summary>
    internal class SearchBox : Panel
    {
        public readonly TextBox Box = new TextBox();
        private readonly string _glyph;
        private string _placeholder;
        private readonly Label _ph = new Label();

        public SearchBox(string placeholder, string glyph)
        {
            _glyph = glyph; _placeholder = placeholder;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Bg;
            Height = Theme.S(40);
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Theme.Card;
            Box.ForeColor = Theme.Text;
            Box.Font = Theme.Body;
            _ph.Text = placeholder;
            _ph.ForeColor = Theme.TextFaint;
            _ph.BackColor = Theme.Card;
            _ph.Font = Theme.Body;
            _ph.AutoSize = false;
            _ph.Cursor = Cursors.IBeam;
            _ph.Click += delegate { Box.Focus(); };
            Box.TextChanged += delegate { _ph.Visible = Box.Text.Length == 0; };
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Controls.Add(_ph);
            Controls.Add(Box);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            bool rtl = RightToLeft == RightToLeft.Yes;
            int pad = Theme.S(12), gw = Theme.S(28);
            int th = Box.PreferredHeight;
            Rectangle r = new Rectangle(pad + gw, (Height - th) / 2, Width - pad * 2 - gw, th);
            Box.Bounds = Theme.M(r, Width, rtl);
            _ph.Bounds = Box.Bounds;
            _ph.TextAlign = rtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
            _ph.RightToLeft = RightToLeft;
            Box.RightToLeft = RightToLeft;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Smooth(e.Graphics);
            using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRound(e.Graphics, Theme.Card, r, Theme.Sf(10));
            Theme.StrokeRound(e.Graphics, Box.Focused ? Theme.Accent : Theme.Border, r, Theme.Sf(10), 1f);
            bool rtl = RightToLeft == RightToLeft.Yes;
            Rectangle gr = Theme.M(new Rectangle(Theme.S(10), 0, Theme.S(28), Height), Width, rtl);
            Theme.DrawGlyph(e.Graphics, _glyph, Theme.IconSmall, Theme.TextDim, gr);
        }
    }
}

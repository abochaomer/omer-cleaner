using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OmerCleaner
{
    internal enum Align { Start, Center, End }

    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(14, 17, 30);
        public static readonly Color Sidebar = Color.FromArgb(19, 23, 40);
        public static readonly Color Card = Color.FromArgb(26, 31, 52);
        public static readonly Color CardHover = Color.FromArgb(34, 40, 66);
        public static readonly Color CardActive = Color.FromArgb(40, 48, 80);
        public static readonly Color Border = Color.FromArgb(44, 51, 82);
        public static readonly Color Text = Color.FromArgb(234, 238, 248);
        public static readonly Color TextDim = Color.FromArgb(150, 160, 190);
        public static readonly Color TextFaint = Color.FromArgb(100, 110, 140);
        public static readonly Color Accent = Color.FromArgb(64, 140, 255);
        public static readonly Color Accent2 = Color.FromArgb(32, 205, 170);
        public static readonly Color Danger = Color.FromArgb(255, 92, 108);
        public static readonly Color Warning = Color.FromArgb(255, 181, 71);
        public static readonly Color Success = Color.FromArgb(46, 209, 139);
        public static readonly Color Track = Color.FromArgb(38, 44, 72);

        public const string IconFont = "Segoe MDL2 Assets";

        private static float _scale = 1f;
        public static void InitScale(float dpiX) { _scale = dpiX / 96f; }
        public static int S(int v) { return (int)Math.Round(v * _scale); }
        public static float Sf(float v) { return v * _scale; }

        private static Font _f(string family, float size, FontStyle st)
        {
            try { return new Font(family, size, st); } catch { return new Font(FontFamily.GenericSansSerif, size, st); }
        }

        public static string UiFamily { get { return "Segoe UI"; } }

        public static readonly Font Body = _f("Segoe UI", 10f, FontStyle.Regular);
        public static readonly Font BodyBold = _f("Segoe UI Semibold", 10f, FontStyle.Regular);
        public static readonly Font Small = _f("Segoe UI", 8.75f, FontStyle.Regular);
        public static readonly Font H1 = _f("Segoe UI Semibold", 20f, FontStyle.Regular);
        public static readonly Font H2 = _f("Segoe UI Semibold", 14f, FontStyle.Regular);
        public static readonly Font H3 = _f("Segoe UI Semibold", 11.5f, FontStyle.Regular);
        public static readonly Font Big = _f("Segoe UI Semibold", 26f, FontStyle.Regular);
        public static readonly Font Icon = _f(IconFont, 13f, FontStyle.Regular);
        public static readonly Font IconSmall = _f(IconFont, 10.5f, FontStyle.Regular);
        public static readonly Font IconBig = _f(IconFont, 22f, FontStyle.Regular);

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Color c, RectangleF r, float radius)
        {
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void FillRound(Graphics g, Brush b, RectangleF r, float radius)
        {
            using (GraphicsPath p = Round(r, radius)) g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Color c, RectangleF r, float radius, float width)
        {
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c, width)) g.DrawPath(pen, p);
        }

        public static LinearGradientBrush AccentBrush(RectangleF r, bool rtl)
        {
            if (r.Width < 1) r.Width = 1;
            if (r.Height < 1) r.Height = 1;
            return new LinearGradientBrush(r, rtl ? Accent2 : Accent, rtl ? Accent : Accent2, LinearGradientMode.Horizontal);
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }

        /// <summary>Draws text with logical alignment (Start = left in LTR, right in RTL).</summary>
        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle r, Align align, bool rtl, bool wrap = false)
        {
            TextFormatFlags f = TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
            f |= wrap ? TextFormatFlags.WordBreak : (TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (align == Align.Center) f |= TextFormatFlags.HorizontalCenter;
            else if ((align == Align.Start) != rtl) f |= TextFormatFlags.Left;
            else f |= TextFormatFlags.Right;
            if (rtl) f |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(g, text ?? "", font, r, color, f);
        }

        public static void DrawGlyph(Graphics g, string glyph, Font font, Color color, Rectangle r)
        {
            TextRenderer.DrawText(g, glyph, font, r, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        public static Size Measure(string text, Font font)
        {
            return TextRenderer.MeasureText(text ?? "", font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        /// <summary>Mirrors a rectangle horizontally inside a container of the given width.</summary>
        public static Rectangle M(Rectangle r, int width, bool rtl)
        {
            if (!rtl) return r;
            return new Rectangle(width - r.Right, r.Y, r.Width, r.Height);
        }

        public static bool IsRtl(Control c) { return c.RightToLeft == RightToLeft.Yes; }

        public static DockStyle StartDock { get { return Lang.IsArabic ? DockStyle.Right : DockStyle.Left; } }
        public static DockStyle EndDock { get { return Lang.IsArabic ? DockStyle.Left : DockStyle.Right; } }

        public static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    internal static class Glyphs
    {
        public const string Home = "";
        public const string Clean = "";
        public const string Startup = "";
        public const string Disk = "";
        public const string Apps = "";
        public const string Settings = "";
        public const string Search = "";
        public const string Refresh = "";
        public const string Shield = "";
        public const string Folder = "";
        public const string OpenFolder = "";
        public const string File = "";
        public const string Back = "";
        public const string Forward = "";
        public const string Globe = "";
        public const string Check = "";
        public const string Cancel = "";
        public const string Info = "";
        public const string Warning = "";
        public const string Lock = "";
        public const string Scan = "";
        public const string Memory = "";
        public const string Cpu = "";
        public const string Windows = "";
        public const string Language = "";
        public const string Sparkle = "";
        public const string Uninstall = "";
        public const string Clock = "";
    }
}

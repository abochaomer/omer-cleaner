using System;
using System.Drawing;
using System.Windows.Forms;

namespace OmerCleaner
{
    /// <summary>
    /// Virtual, owner-drawn list with a slim custom scrollbar. Subclasses paint rows in
    /// left-to-right coordinates and use Mx() to mirror for right-to-left layouts.
    /// </summary>
    internal abstract class OwnerList : DrawControl
    {
        protected int RowHeight = Theme.S(56);
        protected int Offset;
        protected int HoverIndex = -1;
        public int SelectedIndex = -1;
        public bool Selectable;
        private bool _dragThumb;
        private int _dragStartY, _dragStartOffset;
        protected Point MousePos;

        public event EventHandler SelectionChanged;
        public event EventHandler<int> RowDoubleClick;

        protected abstract int RowCount { get; }
        protected abstract void PaintRow(Graphics g, int index, Rectangle bounds, bool hover, bool selected);
        protected virtual void RowClick(int index, Point local, MouseButtons button) { }
        protected virtual string EmptyText { get { return ""; } }

        protected OwnerList()
        {
            BackColor = Theme.Card;
            SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
            ManualClick = false;
            TabStop = true;
        }

        protected int ScrollbarWidth { get { return Theme.S(10); } }
        protected int ContentWidth { get { return Width - ScrollbarWidth - Theme.S(4); } }
        protected int ContentHeight { get { return RowCount * RowHeight; } }
        protected int MaxOffset { get { return Math.Max(0, ContentHeight - Height); } }

        public void RefreshList()
        {
            Offset = Math.Max(0, Math.Min(Offset, MaxOffset));
            if (SelectedIndex >= RowCount) SelectedIndex = -1;
            Invalidate();
        }

        public void ScrollToTop() { Offset = 0; Invalidate(); }

        protected int XShift { get { return Rtl ? ScrollbarWidth + Theme.S(4) : 0; } }

        /// <summary>Mirrors a row-space rectangle for RTL and moves it past the left scrollbar.</summary>
        protected Rectangle Mx(Rectangle r)
        {
            if (!Rtl) return r;
            return new Rectangle(ContentWidth - r.Right + XShift, r.Y, r.Width, r.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            int count = RowCount;
            if (count == 0)
            {
                Theme.DrawText(g, EmptyText, Theme.Body, Theme.TextDim, new Rectangle(0, 0, Width, Math.Min(Height, Theme.S(120))), Align.Center, Rtl);
                return;
            }
            int first = Offset / RowHeight;
            int last = Math.Min(count - 1, (Offset + Height) / RowHeight);
            for (int i = first; i <= last; i++)
            {
                Rectangle rb = new Rectangle(0, i * RowHeight - Offset, ContentWidth, RowHeight);
                PaintRow(g, i, rb, i == HoverIndex, i == SelectedIndex);
            }
            // scrollbar
            if (ContentHeight > Height)
            {
                Theme.Smooth(g);
                int sbX = Rtl ? Theme.S(2) : Width - ScrollbarWidth + Theme.S(1);
                float ratio = Height / (float)ContentHeight;
                int thumbH = Math.Max(Theme.S(36), (int)(Height * ratio));
                int thumbY = (int)((Height - thumbH) * (Offset / (float)Math.Max(1, MaxOffset)));
                Theme.FillRound(g, Color.FromArgb(_dragThumb ? 140 : 80, Theme.TextDim), new RectangleF(sbX, thumbY + 2, Theme.S(6), thumbH - 4), Theme.Sf(3));
            }
        }

        private int IndexAt(Point p)
        {
            int i = (p.Y + Offset) / RowHeight;
            return (i >= 0 && i < RowCount) ? i : -1;
        }

        private bool OnScrollbar(Point p)
        {
            if (ContentHeight <= Height) return false;
            return Rtl ? p.X < ScrollbarWidth + Theme.S(4) : p.X > Width - ScrollbarWidth - Theme.S(4);
        }

        protected Point ToRowLocal(Point p)
        {
            int i = (p.Y + Offset) / RowHeight;
            return new Point(p.X, p.Y + Offset - i * RowHeight);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Offset = Math.Max(0, Math.Min(MaxOffset, Offset - e.Delta * RowHeight / 120 * 2));
            HoverIndex = IndexAt(e.Location);
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            MousePos = e.Location;
            if (_dragThumb)
            {
                float ratio = ContentHeight / (float)Height;
                Offset = Math.Max(0, Math.Min(MaxOffset, _dragStartOffset + (int)((e.Y - _dragStartY) * ratio)));
                Invalidate();
                return;
            }
            int h = OnScrollbar(e.Location) ? -1 : IndexAt(e.Location);
            if (h != HoverIndex) { HoverIndex = h; }
            Invalidate();
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { HoverIndex = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (OnScrollbar(e.Location) && e.Button == MouseButtons.Left)
            {
                _dragThumb = true; _dragStartY = e.Y; _dragStartOffset = Offset;
                Capture = true;
                return;
            }
            int i = IndexAt(e.Location);
            if (i >= 0)
            {
                if (Selectable && SelectedIndex != i)
                {
                    SelectedIndex = i;
                    if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                }
                RowClick(i, ToRowLocal(e.Location), e.Button);
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragThumb) { _dragThumb = false; Capture = false; Invalidate(); }
            base.OnMouseUp(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (i >= 0 && !OnScrollbar(e.Location) && RowDoubleClick != null) RowDoubleClick(this, i);
            base.OnMouseDoubleClick(e);
        }

        protected override void OnResize(EventArgs e) { RefreshList(); base.OnResize(e); }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Selectable && RowCount > 0 && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up))
            {
                int n = SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1);
                n = Math.Max(0, Math.Min(RowCount - 1, n));
                SelectedIndex = n;
                if (n * RowHeight < Offset) Offset = n * RowHeight;
                if ((n + 1) * RowHeight > Offset + Height) Offset = (n + 1) * RowHeight - Height;
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                Invalidate();
            }
            base.OnKeyDown(e);
        }

        /// <summary>Row separator line helper.</summary>
        protected void Separator(Graphics g, Rectangle b)
        {
            using (Pen p = new Pen(Color.FromArgb(30, 255, 255, 255)))
                g.DrawLine(p, b.X + XShift + Theme.S(16), b.Bottom - 1, b.Right + XShift - Theme.S(16), b.Bottom - 1);
        }

        protected void RowBackground(Graphics g, Rectangle b, bool hover, bool selected)
        {
            if (!hover && !selected) return;
            Theme.Smooth(g);
            RectangleF r = new RectangleF(b.X + XShift + Theme.S(6), b.Y + Theme.S(2), b.Width - Theme.S(12), b.Height - Theme.S(4));
            Theme.FillRound(g, selected ? Theme.CardActive : Theme.CardHover, r, Theme.Sf(10));
        }
    }
}

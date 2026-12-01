using System;
using System.Drawing;
using System.Windows.Forms;

namespace OmerCleaner
{
    /// <summary>Dark, localized message box.</summary>
    internal class Dialog : Form
    {
        private Dialog(string title, string message, string glyph, Color tint, string okText, string cancelText, bool danger)
        {
            bool rtl = Lang.IsArabic;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Border;
            Padding = new Padding(1);
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            Font = Theme.Body;
            int w = Theme.S(460);

            Card body = new Card { Dock = DockStyle.Fill, Fill = Theme.Sidebar, Outline = false, Radius = 0, BackColor = Theme.Sidebar };
            Controls.Add(body);

            GlyphBadge badge = new GlyphBadge(glyph, tint, Theme.S(44));
            TextLabel t = new TextLabel(title, Theme.H3, Theme.Text);
            TextLabel m = new TextLabel(message, Theme.Body, Theme.TextDim) { Wrap = true };
            Size ms = TextRenderer.MeasureText(message, Theme.Body, new Size(w - Theme.S(110), 1000), TextFormatFlags.WordBreak);
            int msgH = ms.Height + Theme.S(8);

            int pad = Theme.S(24);
            badge.Location = new Point(pad, pad);
            t.SetBounds(pad + Theme.S(60), pad, w - pad * 2 - Theme.S(60), Theme.S(26));
            m.SetBounds(pad + Theme.S(60), pad + Theme.S(30), w - pad * 2 - Theme.S(60), msgH);
            int btnY = pad + Theme.S(30) + msgH + Theme.S(18);
            int h = btnY + Theme.S(40) + pad;
            ClientSize = new Size(w, h);

            ModernButton ok = new ModernButton(okText, null, danger ? ButtonKind.Danger : ButtonKind.Primary);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            ok.Location = new Point(w - pad - ok.Width, btnY);
            body.Controls.Add(ok);
            if (cancelText != null)
            {
                ModernButton cancel = new ModernButton(cancelText, null, ButtonKind.Secondary);
                cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
                cancel.Location = new Point(ok.Left - Theme.S(10) - cancel.Width, btnY);
                body.Controls.Add(cancel);
                CancelButtonTarget = cancel;
            }
            body.Controls.Add(badge); body.Controls.Add(t); body.Controls.Add(m);

            if (rtl)
                foreach (Control c in body.Controls) c.Left = w - c.Right - 2;

            KeyPreview = true;
            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
                if (e.KeyCode == Keys.Enter) { DialogResult = DialogResult.OK; Close(); }
            };
        }

        private Control CancelButtonTarget;

        public static bool Confirm(IWin32Window owner, string title, string message, string okText, bool danger)
        {
            using (Dialog d = new Dialog(title, message, danger ? Glyphs.Warning : Glyphs.Info, danger ? Theme.Danger : Theme.Accent, okText, Lang.T("common.cancel"), danger))
                return d.ShowDialog(owner) == DialogResult.OK;
        }

        public static void Info(IWin32Window owner, string title, string message, bool success)
        {
            using (Dialog d = new Dialog(title, message, success ? Glyphs.Check : Glyphs.Info, success ? Theme.Success : Theme.Accent, Lang.T("common.ok"), null, false))
                d.ShowDialog(owner);
        }
    }
}

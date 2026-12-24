using System;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>A text box without a border or margins, and with a placeholder that follows the theme.</summary>
    internal sealed class PlainTextBox : TextBox
    {
        private const int EM_SETMARGINS = 0xD3, WM_PAINT = 0xF;
        private const int BothSides = 3;

        private string _placeholder = "";

        public PlainTextBox()
        {
            BorderStyle = BorderStyle.None;
        }

        /// <summary>Shown while the box is empty. The stock one is a fixed grey, too dim on a dark surface.</summary>
        public string Placeholder
        {
            get { return _placeholder; }
            set { _placeholder = value ?? ""; Invalidate(); }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WM_PAINT || _placeholder.Length == 0 || TextLength > 0) return;
            using (Graphics g = Graphics.FromHwnd(Handle))
                TextRenderer.DrawText(g, _placeholder, Font, ClientRectangle,
                    Enabled ? SashTheme.Current.InkMuted : SashTheme.Current.DisabledInk, BackColor,
                    TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            // Windows repaints only the letters that changed, and would leave the placeholder's.
            if (_placeholder.Length > 0) Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DropMargins();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            DropMargins();
        }

        // Windows adds a margin of its own in some fonts, and only to a box with several
        // lines, so two fields above each other would not line up.
        private void DropMargins()
        {
            if (IsHandleCreated) SashNative.SendMessage(Handle, EM_SETMARGINS, (IntPtr)BothSides, IntPtr.Zero);
        }
    }
}

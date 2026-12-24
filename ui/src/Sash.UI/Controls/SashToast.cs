using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.Automation;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A short message near the bottom of the window that goes away by itself, for something
    /// that worked and needs no answer. It never takes the keyboard. For an error, use
    /// <see cref="SashMessage"/>, which waits to be read.
    /// </summary>
    public static class SashToast
    {
        private static ToastForm _showing;

        /// <summary>
        /// Shows a message over the window, in place of any that is still showing. Longer ones
        /// stay longer, and one under the pointer stays until the pointer leaves.
        /// </summary>
        public static void Show(IWin32Window owner, string text, SashTone tone = SashTone.Success)
        {
            if (string.IsNullOrEmpty(text)) return;
            Hide();
            _showing = new ToastForm(OwnerFor(owner), text, tone);
            _showing.FormClosed += (s, e) => { if (_showing == s) _showing = null; };
            _showing.Open();
        }

        /// <summary>Takes the message away now.</summary>
        public static void Hide()
        {
            ToastForm old = _showing;
            _showing = null;
            if (old != null && !old.IsDisposed) old.Close();
        }

        internal static ToastForm Showing { get { return _showing; } }

        // A dialog often says "Saved" and closes, which would take the message with it. Use the
        // window behind the dialog.
        private static Form OwnerFor(IWin32Window window)
        {
            var control = window as Control;
            Form form = control == null ? Form.ActiveForm : control.TopLevelControl as Form;
            while (form != null && form.Modal && form.Owner != null) form = form.Owner;
            return form != null && form.Visible && form.WindowState != FormWindowState.Minimized ? form : null;
        }
    }

    internal sealed class ToastForm : Form
    {
        private readonly Timer _timer = new Timer();
        private readonly Form _over;
        private readonly string _text;
        private readonly SashTone _tone;

        public ToastForm(Form over, string text, SashTone tone)
        {
            _over = over;
            _text = text;
            _tone = tone;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            Text = AccessibleName = text;
            AccessibleRole = AccessibleRole.Alert;
            Font = over == null ? SystemFonts.MessageBoxFont : over.Font;
            // Reading speed is about 15 letters a second. Leave twice that, and time to notice it.
            _timer.Interval = Math.Min(10000, 2500 + text.Length * 65);
            _timer.Tick += (s, e) => { if (!Bounds.Contains(MousePosition)) Close(); };
        }

        public int Lasts { get { return _timer.Interval; } }

        private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;

        public void Open()
        {
            if (_over == null) TopMost = true;
            Rectangle area = _over == null ? Screen.PrimaryScreen.WorkingArea : _over.RectangleToScreen(_over.ClientRectangle);
            CreateHandle(); // The scaling is only known once the window exists.
            int margin = SashDraw.Px(this, 24);
            int most = Math.Max(SashDraw.Px(this, 120), Math.Min(SashDraw.Px(this, 420), area.Width - 2 * margin - TextLeft(0)));
            Size text = TextRenderer.MeasureText(_text, Font, new Size(most, int.MaxValue), Flags);
            int height = Math.Max(text.Height, SashDraw.Px(this, 20)) + 2 * SashDraw.Px(this, 12);
            Size = new Size(TextLeft(text.Width) + SashDraw.Px(this, 16), height);
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - margin);
            SashNative.RoundCorners(Handle);
            if (_over == null) Show();
            else Show(_over);
            _timer.Start();
            AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.ActionCompleted,
                AutomationNotificationProcessing.All, _text);
        }

        private int TextLeft(int more) { return SashDraw.Px(this, 14 + 20 + 10) + more; }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000, CS_DROPSHADOW = 0x20000;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            e.Graphics.Clear(t.Surface);
            using (var line = new Pen(t.Outline)) e.Graphics.DrawRectangle(line, 0, 0, Width - 1, Height - 1);
            int badge = SashDraw.Px(this, 20);
            SashDraw.Badge(e.Graphics, new Rectangle(SashDraw.Px(this, 14), (Height - badge) / 2, badge, badge), _tone);
            Size text = TextRenderer.MeasureText(e.Graphics, _text, Font, new Size(Width - TextLeft(0) - SashDraw.Px(this, 12), int.MaxValue), Flags);
            TextRenderer.DrawText(e.Graphics, _text, Font,
                new Rectangle(TextLeft(0), (Height - text.Height) / 2, Width - TextLeft(0) - SashDraw.Px(this, 12), text.Height), t.Ink, Flags);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}

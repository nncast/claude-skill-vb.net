using System;
using System.Drawing;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// Message boxes in the theme. The buttons say what they do, Esc always backs out, and
    /// Ctrl+C copies the text, as it does in a stock message box.
    /// </summary>
    public static class SashMessage
    {
        /// <summary>Shows a message with an OK button. The title is the owner's unless you give one.</summary>
        public static void Show(IWin32Window owner, string text, SashTone tone = SashTone.Neutral, string title = null)
        {
            using (var form = new MessageForm(Resolve(owner), text, title, tone, SashStrings.Ok, null)) form.Open();
        }

        /// <summary>
        /// Asks before doing something, and returns true only when the user chose to do it. Name
        /// the action on the button, such as "Delete". With <see cref="SashTone.Danger"/> the
        /// cursor starts on Cancel, so pressing Enter without reading does no harm.
        /// </summary>
        public static bool Confirm(IWin32Window owner, string text, string action, SashTone tone = SashTone.Neutral, string title = null, string cancel = null)
        {
            if (string.IsNullOrEmpty(action)) throw new ArgumentException("Say what the button does.", nameof(action));
            using (var form = new MessageForm(Resolve(owner), text, title, tone, action, cancel ?? SashStrings.Cancel))
                return form.Open() == DialogResult.OK;
        }

        private static IWin32Window Resolve(IWin32Window owner)
        {
            // A page inside a panel is a control. The dialog belongs to the window around it.
            var control = owner as Control;
            Form form = control == null ? null : control.FindForm();
            if (form != null && form.TopLevelControl is Form top) return top;
            return owner ?? Form.ActiveForm;
        }
    }

    internal sealed class MessageForm : Form
    {
        /// <summary>Set by tests, which should not beep.</summary>
        internal static bool Quiet;

        private readonly IWin32Window _owner;
        private readonly SashTone _tone;
        private readonly string _message;
        private readonly SashButton _yes;
        private readonly SashButton _no;
        private readonly Label _label;
        private readonly Panel _body;
        private Rectangle _badge;
        private int _strip;

        public MessageForm(IWin32Window owner, string text, string title, SashTone tone, string yes, string no)
        {
            _owner = owner;
            _tone = tone;
            _message = text ?? "";
            var parent = owner as Form;

            AutoScaleMode = AutoScaleMode.None;
            Font = parent != null ? parent.Font : SystemFonts.MessageBoxFont;
            Text = title ?? (parent != null && parent.Text.Length > 0 ? parent.Text : Application.ProductName);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowIcon = false;
            ShowInTaskbar = owner == null;
            StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            if (parent != null) RightToLeft = parent.RightToLeft;
            AccessibleRole = AccessibleRole.Dialog;
            AccessibleDescription = _message; // Read out when the dialog opens.

            _label = new Label { Text = _message, UseMnemonic = false, AutoSize = true, TabStop = false };
            _body = new Panel { AutoScroll = true };
            _body.Controls.Add(_label);
            _body.HandleCreated += (s, e) => SashNative.DarkScrollBars(_body);
            _yes = new SashButton { Text = yes, UseMnemonic = false, DialogResult = DialogResult.OK,
                Variant = tone == SashTone.Danger && no != null ? SashButtonVariant.Destructive : SashButtonVariant.Primary };
            Controls.Add(_yes);
            if (no != null)
            {
                _no = new SashButton { Text = no, UseMnemonic = false, DialogResult = DialogResult.Cancel, Variant = SashButtonVariant.Secondary };
                Controls.Add(_no);
            }
            Controls.Add(_body);
            CancelButton = _no ?? _yes;
            AcceptButton = _yes;
            if (tone == SashTone.Danger && _no != null)
            {
                AcceptButton = _no;
                ActiveControl = _no;
            }
            else ActiveControl = _yes;
            SashTheme.Apply(this);
        }

        public DialogResult Open() { return _owner == null ? ShowDialog() : ShowDialog(_owner); }

        protected override void OnLoad(EventArgs e)
        {
            Fit();
            base.OnLoad(e);
        }

        // Done once the window exists, because only then is its scaling known.
        private void Fit()
        {
            int pad = SashDraw.Px(this, 24), gap = SashDraw.Px(this, 16), badge = SashDraw.Px(this, 32);
            Rectangle screen = (_owner == null ? Screen.PrimaryScreen : Screen.FromHandle(_owner.Handle)).WorkingArea;
            int most = Math.Min(SashDraw.Px(this, 440), screen.Width / 2);
            _label.MaximumSize = new Size(most, 0);
            Size text = _label.PreferredSize;

            int height = Math.Min(text.Height, screen.Height / 2);
            int bar = text.Height > height ? SystemInformation.VerticalScrollBarWidth + 4 : 0;
            bool scrolls = bar > 0;

            int buttonHeight = Math.Max(Font.Height + SashDraw.Px(this, 16), SashDraw.Px(this, 36));
            int yes = ButtonWidth(_yes), no = _no == null ? 0 : ButtonWidth(_no) + SashDraw.Px(this, 8);
            int width = Math.Max(Math.Max(SashDraw.Px(this, 320), badge + gap + text.Width + bar), yes + no);
            int top = Math.Max(0, (badge - height) / 2);
            int bodyHeight = Math.Max(badge, height);

            _strip = pad + bodyHeight + pad;
            ClientSize = new Size(width + 2 * pad, _strip + buttonHeight + 2 * gap);
            _badge = new Rectangle(pad, pad, badge, badge);
            _body.SetBounds(pad + badge + gap, pad + top, width - badge - gap, height);
            _body.TabStop = scrolls;

            int right = ClientSize.Width - pad;
            _yes.SetBounds(right - yes - no, _strip + gap, yes, buttonHeight);
            if (_no != null) _no.SetBounds(right - no + SashDraw.Px(this, 8), _strip + gap, no - SashDraw.Px(this, 8), buttonHeight);
            if (RightToLeft != RightToLeft.Yes) return;
            _badge.X = ClientSize.Width - _badge.Right;
            foreach (Control c in Controls) c.Left = ClientSize.Width - c.Right;
        }

        private int ButtonWidth(Button button)
        {
            return Math.Max(SashDraw.Px(this, 96), TextRenderer.MeasureText(button.Text, Font).Width + SashDraw.Px(this, 32));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Quiet) return;
            switch (_tone)
            {
                case SashTone.Danger: SystemSounds.Hand.Play(); break;
                case SashTone.Warning: SystemSounds.Exclamation.Play(); break;
                default: SystemSounds.Asterisk.Play(); break;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            e.Graphics.Clear(t.Surface);
            using (var strip = new SolidBrush(t.Page)) e.Graphics.FillRectangle(strip, 0, _strip, Width, Height - _strip);
            using (var line = new Pen(t.SurfaceBorder)) e.Graphics.DrawLine(line, 0, _strip, Width, _strip);
            SashDraw.Badge(e.Graphics, _badge, _tone, _no != null);
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (_body != null) _body.BackColor = SashTheme.Current.Surface;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C))
            {
                try { Clipboard.SetText(Text + Environment.NewLine + _message); }
                catch (ExternalException) { } // Another program has the clipboard open.
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}

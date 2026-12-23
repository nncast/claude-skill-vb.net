using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>A text field of one or more lines, or a password field.</summary>
    [ToolboxItem(true)]
    [DefaultEvent("TextChanged"), DefaultProperty("Text"), DefaultBindingProperty("Text")]
    [Description("A text field with a built-in label, hint and error.")]
    public class SashTextBox : SashField
    {
        private readonly TextBox _box;
        private readonly FieldButton _reveal;
        private bool _isPassword;
        private bool _multiline;

        /// <summary>Creates an empty field.</summary>
        public SashTextBox() : this(new PlainTextBox { BorderStyle = BorderStyle.None }, new FieldButton(Glyph.Eye) { Visible = false })
        {
        }

        private SashTextBox(TextBox box, FieldButton reveal) : base(box, reveal)
        {
            _box = box;
            _reveal = reveal;
            _reveal.AccessibleName = SashStrings.ShowPassword;
            _reveal.Click += OnRevealClick;
        }

        /// <summary>The value typed into the field.</summary>
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Bindable(true), DefaultValue(""), Category("Appearance"), Localizable(true)]
        public override string Text { get { return base.Text; } set { base.Text = value; } }

        /// <summary>
        /// Makes this a password field: the value is hidden, and an eye button shows or hides it.
        /// </summary>
        [Category("Behavior"), DefaultValue(false)]
        [Description("Hides the value and adds an eye button that shows it.")]
        public bool UseSystemPasswordChar
        {
            get { return _isPassword; }
            set
            {
                _isPassword = value;
                _reveal.Visible = value;
                PasswordVisible = false;
                SetLines();
            }
        }

        private protected override bool HasButtons { get { return _isPassword; } }

        /// <summary>
        /// Lets the text run over several lines, in a field as tall as you make it. A password
        /// field always has one line.
        /// </summary>
        [Category("Behavior"), DefaultValue(false), RefreshProperties(RefreshProperties.All)]
        [Description("Lets the text run over several lines, in a field as tall as you make it.")]
        public bool Multiline
        {
            get { return _multiline; }
            set { _multiline = value; SetLines(); }
        }

        /// <summary>
        /// In a multi-line field, whether Enter starts a new line even when the form has an
        /// AcceptButton. Ctrl+Enter always does.
        /// </summary>
        [Category("Behavior"), DefaultValue(false)]
        [Description("In a multi-line field, whether Enter starts a new line even when the form has an AcceptButton.")]
        public bool AcceptsReturn
        {
            get { return _box.AcceptsReturn; }
            set { _box.AcceptsReturn = value; }
        }

        /// <summary>The scroll bars of a multi-line field.</summary>
        [Category("Appearance"), DefaultValue(ScrollBars.None), Localizable(true)]
        [Description("The scroll bars of a multi-line field.")]
        public ScrollBars ScrollBars
        {
            get { return _box.ScrollBars; }
            set { _box.ScrollBars = value; Arrange(); }
        }

        // A stock text box shows a password in the clear once it has several lines.
        private protected override bool Stretches { get { return _multiline && !_isPassword; } }

        private void SetLines()
        {
            _box.Multiline = Stretches;
            OnStretchesChanged();
        }

        private protected override void PlaceInner(Rectangle field, int right)
        {
            if (!Stretches)
            {
                base.PlaceInner(field, right);
                return;
            }
            // The first line sits where a one-line field has it. Scroll bars go to the edge.
            int left = field.X + SashDraw.Px(this, 10);
            int top = field.Y + (LineHeight - Font.Height + 1) / 2;
            if ((ScrollBars & ScrollBars.Vertical) != 0) right = field.Right - 3;
            int height = field.Bottom - top - (ScrollBars == ScrollBars.None ? SashDraw.Px(this, 6) : 3);
            // Without scroll bars, show whole lines only. Half a line looks like a mistake.
            if (ScrollBars == ScrollBars.None) height = Math.Max(1, height / Font.Height) * Font.Height;
            _box.SetBounds(left, top, Math.Max(1, right - left), Math.Max(1, height));
        }

        /// <summary>
        /// Whether the eye button has the password showing. Set it to false to hide the
        /// password again, for example when a sign-in form is reused.
        /// </summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool PasswordVisible
        {
            get { return _reveal.Glyph == Glyph.EyeOff; }
            set
            {
                // The icon and the name both say what a click will do next.
                bool show = _isPassword && value;
                _reveal.Glyph = show ? Glyph.EyeOff : Glyph.Eye;
                _reveal.AccessibleName = show ? SashStrings.HidePassword : SashStrings.ShowPassword;

                bool hide = _isPassword && !value;
                if (_box.UseSystemPasswordChar == hide) return;

                // Changing this rebuilds the native box, which drops the caret and focus.
                int start = _box.SelectionStart;
                int length = _box.SelectionLength;
                bool focused = _box.Focused;
                _box.UseSystemPasswordChar = hide;
                _box.Select(start, length);
                if (focused) _box.Focus();
            }
        }

        private void OnRevealClick(object sender, EventArgs e)
        {
            PasswordVisible = !PasswordVisible;
            // After a mouse click go back to typing. From the keyboard, stay on the button.
            if (e is MouseEventArgs) _box.Focus();
        }

        /// <summary>Shows the value without letting it be edited.</summary>
        [Category("Behavior"), DefaultValue(false)]
        public bool ReadOnly
        {
            get { return _box.ReadOnly; }
            set { _box.ReadOnly = value; ApplyTheme(); }
        }

        /// <summary>The most characters the field accepts.</summary>
        [Category("Behavior"), DefaultValue(32767)]
        public int MaxLength
        {
            get { return _box.MaxLength; }
            set { _box.MaxLength = value; }
        }

        /// <summary>The stock text box inside, for anything not exposed here.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TextBox InnerTextBox { get { return _box; } }

        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled) PasswordVisible = false;
            base.OnEnabledChanged(e);
        }

        // Windows adds a margin of its own in some fonts, and only to a box with several
        // lines, so two fields above each other would not line up.
        private sealed class PlainTextBox : TextBox
        {
            private const int EM_SETMARGINS = 0xD3;
            private const int BothSides = 3;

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

            private void DropMargins()
            {
                if (IsHandleCreated) SendMessage(Handle, EM_SETMARGINS, (IntPtr)BothSides, IntPtr.Zero);
            }

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        }
    }
}

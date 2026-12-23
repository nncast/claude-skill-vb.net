using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A text field with its label above and a hint or error below. The label is also the
    /// field's accessible name, so a screen reader announces it.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("TextChanged"), DefaultProperty("Text")]
    [Description("A text field with a built-in label, hint and error.")]
    public class SashTextBox : UserControl, ISashThemed
    {
        private readonly TextBox _box = new TextBox { TabIndex = 0 };
        private readonly RevealButton _reveal = new RevealButton { TabIndex = 1, Visible = false };
        private bool _isPassword;
        private string _label = "";
        private string _hint = "";
        private string _error = "";

        /// <summary>Creates an empty field.</summary>
        public SashTextBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.FixedHeight, true);
            AutoScaleMode = AutoScaleMode.None;
            base.BackColor = Color.Transparent;
            _box.BorderStyle = BorderStyle.None;
            _box.TextChanged += (s, e) => OnTextChanged(e);
            _box.GotFocus += (s, e) => Invalidate();
            _box.LostFocus += (s, e) => Invalidate();
            // Keys go to the inner box, so pass them on to handlers on this control.
            _box.KeyDown += (s, e) => OnKeyDown(e);
            _box.KeyPress += (s, e) => OnKeyPress(e);
            _box.KeyUp += (s, e) => OnKeyUp(e);
            _reveal.Click += OnRevealClick;
            Controls.Add(_box);
            Controls.Add(_reveal);
            ApplyTheme();
            Arrange();
        }

        /// <inheritdoc />
        protected override Size DefaultSize { get { return new Size(240, 76); } }

        /// <summary>Not used. The theme decides the colours.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get { return base.BackColor; } set { } }

        /// <summary>The text shown above the field.</summary>
        [Category("Sash"), DefaultValue(""), Localizable(true)]
        [Description("The text shown above the field.")]
        public string LabelText
        {
            get { return _label; }
            set { _label = value ?? ""; Describe(); }
        }

        /// <summary>Help shown below the field when there is no error.</summary>
        [Category("Sash"), DefaultValue(""), Localizable(true)]
        [Description("Help shown below the field when there is no error.")]
        public string HintText
        {
            get { return _hint; }
            set { _hint = value ?? ""; Describe(); }
        }

        /// <summary>What is wrong with the value. Set it to empty to clear the error.</summary>
        [Category("Sash"), DefaultValue(""), Localizable(true)]
        [Description("What is wrong with the value. Empty when nothing is.")]
        public string ErrorText
        {
            get { return _error; }
            set { _error = value ?? ""; Describe(); }
        }

        /// <summary>The value typed into the field.</summary>
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Bindable(true), DefaultValue(""), Category("Appearance")]
        public override string Text
        {
            get { return _box.Text; }
            set { _box.Text = value; }
        }

        /// <summary>Raised when the value changes.</summary>
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
        public new event EventHandler TextChanged
        {
            add { base.TextChanged += value; }
            remove { base.TextChanged -= value; }
        }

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
                Arrange();
            }
        }

        /// <summary>
        /// Whether the eye button has the password showing. Set it to false to hide the
        /// password again, for example when a sign-in form is reused.
        /// </summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool PasswordVisible
        {
            get { return _reveal.Revealed; }
            set
            {
                _reveal.Revealed = _isPassword && value;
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
        public void ApplyTheme()
        {
            SashTheme t = SashTheme.Current;
            _box.BackColor = Enabled ? t.Surface : t.Disabled;
            _box.ForeColor = Enabled ? t.Ink : t.DisabledInk;
            _reveal.BackColor = _box.BackColor;
            Invalidate();
        }

        private void Describe()
        {
            _box.AccessibleName = _label;
            _box.AccessibleDescription = _error.Length > 0 ? _error : _hint;
            Arrange();
            Invalidate();
        }

        private int LabelHeight { get { return _label.Length == 0 ? 0 : Font.Height + SashDraw.Px(this, 4); } }

        private Rectangle FieldBounds
        {
            get
            {
                // At least 30, so that the eye is no smaller than the 24 pixel minimum target.
                int height = Math.Max(_box.PreferredHeight + SashDraw.Px(this, 13), SashDraw.Px(this, 30));
                return new Rectangle(1, LabelHeight + 1, Math.Max(1, Width - 3), height);
            }
        }

        // Always leaves room for a message, so showing an error does not move the form around.
        private int FullHeight
        {
            get { return FieldBounds.Bottom + SashDraw.Px(this, 4) + Font.Height + 2; }
        }

        /// <summary>The height follows the font, as it does for a stock single-line text box.</summary>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            base.SetBoundsCore(x, y, width, FullHeight, specified);
        }

        private void Arrange()
        {
            if (Height != FullHeight) Height = FullHeight;
            Rectangle field = FieldBounds;
            int eye = _isPassword ? field.Height - 5 : 0;
            int inset = SashDraw.Px(this, 10);
            _reveal.SetBounds(field.Right - eye - 2, field.Y + 3, eye, eye);
            _box.SetBounds(field.X + inset, field.Y + (field.Height - _box.PreferredHeight + 1) / 2,
                Math.Max(1, field.Width - 2 * inset - eye), _box.PreferredHeight);
        }

        /// <inheritdoc />
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Arrange();
        }

        /// <inheritdoc />
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Arrange();
        }

        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) PasswordVisible = false;
            ApplyTheme();
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _box.Focus();
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            SashTheme t = SashTheme.Current;
            Rectangle field = FieldBounds;
            bool failed = _error.Length > 0;
            bool focused = _box.Focused;

            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.NoPadding |
                                          TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics, _label, Font,
                new Rectangle(0, 0, Width, Font.Height + 2), t.Ink, flags);

            // Error and focus also thicken the line, so neither is shown by colour alone.
            SashDraw.Box(e.Graphics, field, SashDraw.Px(this, t.CornerRadius), _box.BackColor,
                failed ? t.Danger : focused ? t.OutlineFocus : t.Outline, failed || focused ? 2f : 1f);

            TextRenderer.DrawText(e.Graphics, failed ? _error : _hint, Font,
                new Rectangle(0, field.Bottom + SashDraw.Px(this, 4), Width, Font.Height + 2), failed ? t.Danger : t.InkMuted, flags);
        }
    }
}

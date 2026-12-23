using System;
using System.ComponentModel;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>A text or password field.</summary>
    [ToolboxItem(true)]
    [DefaultEvent("TextChanged"), DefaultProperty("Text"), DefaultBindingProperty("Text")]
    [Description("A text field with a built-in label, hint and error.")]
    public class SashTextBox : SashField
    {
        private readonly TextBox _box;
        private readonly FieldButton _reveal;
        private bool _isPassword;

        /// <summary>Creates an empty field.</summary>
        public SashTextBox() : this(new TextBox { BorderStyle = BorderStyle.None }, new FieldButton(Glyph.Eye) { Visible = false })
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
                Arrange();
            }
        }

        private protected override bool HasButtons { get { return _isPassword; } }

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
    }
}

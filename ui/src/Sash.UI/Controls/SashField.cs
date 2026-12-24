using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// What every Sash field shares: a label above, an outlined box, and a hint or error
    /// below. The label is also the field's accessible name, so a screen reader announces it.
    /// </summary>
    [ToolboxItem(false)]
    public abstract class SashField : UserControl, ISashThemed
    {
        private readonly Control _inner;
        private readonly FieldButton[] _buttons;
        private string _label = "";
        private string _hint = "";
        private string _error = "";
        private string _ownError = "";
        private bool _refused;
        private bool _active;
        private bool _arranging;
        private int _askedHeight;
        private bool _compact;
        private int _rim;

        private protected SashField(Control inner, params FieldButton[] buttons)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.FixedHeight, true);
            AutoScaleMode = AutoScaleMode.None;
            base.BackColor = Color.Transparent;

            _buttons = buttons;
            _inner = inner;
            _inner.TextChanged += (s, e) => { ClearRefusal(); OnTextChanged(e); };
            // Keys go to the inner control, so pass them on to handlers on this one.
            _inner.KeyDown += (s, e) => OnKeyDown(e);
            _inner.KeyPress += (s, e) => OnKeyPress(e);
            _inner.KeyUp += (s, e) => OnKeyUp(e);
            _inner.HandleCreated += (s, e) => SashNative.DarkScrollBars(_inner);

            // Buttons go first in z-order, so they sit above the inner control.
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].TabIndex = i + 1;
                Controls.Add(buttons[i]);
            }
            _inner.TabIndex = 0;
            Controls.Add(_inner);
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
            set { _error = value ?? ""; _refused = false; Describe(); }
        }

        /// <summary>
        /// Leaves out the empty line below the field, for a row of filters. The field grows when
        /// it has a hint or an error to show, so leave room under it if it can have one.
        /// </summary>
        [Category("Sash"), DefaultValue(false), RefreshProperties(RefreshProperties.All)]
        [Description("Leaves out the line below the field until there is a hint or an error to show.")]
        public virtual bool Compact
        {
            get { return _compact; }
            set { _compact = value; Arrange(); }
        }

        /// <summary>True while the cursor is anywhere in the field, its buttons included.</summary>
        public override bool Focused { get { return ContainsFocus; } }

        /// <summary>
        /// Empties the field and removes its error. A number field goes back to 0, or to the
        /// nearest value it allows.
        /// </summary>
        public virtual void Clear()
        {
            Text = "";
            ErrorText = "";
        }

        /// <summary>Empties every one of these fields, for example to start a new record.</summary>
        public static void ClearAll(params SashField[] fields)
        {
            foreach (SashField field in fields) field.Clear();
        }

        /// <summary>
        /// Shows what is wrong with the value and puts the cursor in the field. The message
        /// goes away when the value changes, unlike one set through <see cref="ErrorText"/>.
        /// Always returns false, so a check can end with it.
        /// </summary>
        public bool Refuse(string message)
        {
            ShowRefusal(message);
            Focus();
            return false;
        }

        /// <summary>
        /// True when every one of these fields has a value. Each empty one says it is
        /// required, and the cursor goes to the first that has none. A date or time that
        /// cannot be read counts as having none, and keeps its own message.
        /// </summary>
        public static bool AllFilled(params SashField[] fields)
        {
            SashField first = null;
            foreach (SashField field in fields)
            {
                field.ClearRefusal();
                if (field.HasValue) continue;
                if (field.Text.Trim().Length == 0) field.ShowRefusal(SashStrings.Required);
                if (first == null) first = field;
            }
            if (first != null) first.Focus();
            return first == null;
        }

        private protected virtual bool HasValue { get { return Text.Trim().Length > 0; } }

        private void ShowRefusal(string message)
        {
            ErrorText = message;
            _refused = true;
        }

        private protected void ClearRefusal()
        {
            if (_refused) ErrorText = "";
        }

        // A problem the field found by itself. The app's own error is shown in preference.
        private protected string OwnError
        {
            get { return _ownError; }
            set { _ownError = value; Describe(); }
        }

        private string ShownError { get { return _error.Length > 0 ? _error : _ownError; } }

        /// <summary>The text in the field.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get { return _inner == null ? "" : _inner.Text; }
            set { _inner.Text = value; }
        }

        /// <summary>Raised when the text in the field changes.</summary>
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
        public new event EventHandler TextChanged
        {
            add { base.TextChanged += value; }
            remove { base.TextChanged -= value; }
        }

        /// <inheritdoc />
        public virtual void ApplyTheme()
        {
            SashTheme t = SashTheme.Current;
            _inner.BackColor = Enabled ? t.Surface : t.Disabled;
            _inner.ForeColor = Enabled ? t.Ink : t.DisabledInk;
            foreach (FieldButton button in _buttons) button.BackColor = _inner.BackColor;
            if (_rim != Rim) { _rim = Rim; Arrange(); } // The theme decides how round the corners are.
            SashNative.DarkScrollBars(_inner);
            Invalidate(true);
        }

        /// <summary>What a screen reader calls the field.</summary>
        private protected virtual string SpokenName { get { return _label; } }

        private protected void Describe()
        {
            _inner.AccessibleName = SpokenName;
            _inner.AccessibleDescription = ShownError.Length > 0 ? ShownError : _hint;
            Arrange();
            Invalidate();
        }

        private int LabelHeight { get { return _label.Length == 0 ? 0 : Font.Height + SashDraw.Px(this, 4); } }

        private protected Rectangle FieldBounds
        {
            get
            {
                int height = Stretches ? Math.Max(LineHeight, Height - LabelHeight - 1 - MessageHeight) : LineHeight;
                return new Rectangle(1, LabelHeight + 1, Math.Max(1, Width - 3), height);
            }
        }

        // The box around one line. High enough that buttons are no smaller than the 24 pixel
        // minimum target.
        private protected int LineHeight
        {
            get
            {
                int least = Math.Max(SashDraw.Px(this, 30), SashDraw.Px(this, 24) + 2 * Rim - 1);
                return Math.Max(Font.Height + SashDraw.Px(this, 13), least);
            }
        }

        /// <summary>How far square things inside the box stay from its edge, to miss the round corners.</summary>
        private protected int Rim
        {
            get
            {
                // A corner cuts in by 0.3 of its radius. One more for the line itself.
                int corner = (int)Math.Ceiling(SashDraw.Px(this, SashTheme.Current.CornerRadius) * 0.3);
                return Math.Max(3, corner + 1);
            }
        }

        // Always leaves room for a message, so showing an error does not move the form around.
        private int MessageHeight
        {
            get
            {
                if (_compact && _hint.Length == 0 && ShownError.Length == 0) return 2;
                return SashDraw.Px(this, 4) + Font.Height + 2;
            }
        }

        private int OneLineHeight { get { return LabelHeight + 1 + LineHeight + MessageHeight; } }

        /// <summary>Whether the box takes the height it is given, rather than fitting one line.</summary>
        private protected virtual bool Stretches { get { return false; } }

        /// <summary>Call this when <see cref="Stretches"/> changes.</summary>
        private protected void OnStretchesChanged()
        {
            SetStyle(ControlStyles.FixedHeight, !Stretches); // Or scaling the form leaves the height out.
            // The height may have been set first, while the field still had one line.
            if (Stretches && _askedHeight > 0) Height = _askedHeight;
            Arrange();
        }

        /// <summary>
        /// The height follows the font, as it does for a stock single-line text box, unless the
        /// field has several lines.
        /// </summary>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (!_arranging && height != Height) _askedHeight = height;
            base.SetBoundsCore(x, y, width, Stretches ? Math.Max(height, OneLineHeight) : OneLineHeight, specified);
        }

        private protected void Arrange()
        {
            if (_inner == null) return; // Still inside the base constructor.
            if (Stretches ? Height < OneLineHeight : Height != OneLineHeight)
            {
                _arranging = true;
                Height = OneLineHeight;
                _arranging = false;
            }

            Rectangle field = FieldBounds;
            int side = field.Height + 1 - 2 * Rim;
            int right = field.Right + 1 - Rim;
            for (int i = _buttons.Length - 1; i >= 0; i--)
            {
                int width = HasButtons ? side : 0;
                right -= width;
                _buttons[i].SetBounds(right, field.Y + Rim, width, width);
            }
            PlaceInner(field, HasButtons && _buttons.Length > 0 ? right : field.Right - SashDraw.Px(this, 10));
        }

        private protected virtual bool HasButtons { get { return true; } }

        /// <summary>The space left of the inner control.</summary>
        private protected virtual int Inset { get { return SashDraw.Px(this, 10); } }

        /// <summary>Puts the inner control in the field, left of <paramref name="right"/>.</summary>
        private protected virtual void PlaceInner(Rectangle field, int right)
        {
            int left = field.X + Inset;
            _inner.Width = Math.Max(1, right - left);
            _inner.Location = new Point(left, field.Y + (field.Height - _inner.Height + 1) / 2);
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
            ApplyTheme();
        }

        /// <inheritdoc />
        protected override void OnEnter(EventArgs e)
        {
            _active = true;
            Invalidate();
            base.OnEnter(e);
        }

        /// <inheritdoc />
        protected override void OnLeave(EventArgs e)
        {
            _active = false;
            Invalidate();
            base.OnLeave(e);
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _inner.Focus();
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            SashTheme t = SashTheme.Current;
            Rectangle field = FieldBounds;
            bool failed = ShownError.Length > 0;

            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.NoPadding |
                                          TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics, _label, Font,
                new Rectangle(0, 0, Width, Font.Height + 2), t.Ink, flags);

            // Error and focus also thicken the line, so neither is shown by colour alone.
            SashDraw.Box(e.Graphics, field, SashDraw.Px(this, t.CornerRadius), _inner.BackColor,
                failed ? t.Danger : _active ? t.OutlineFocus : t.Outline, failed || _active ? 2f : 1f);

            TextRenderer.DrawText(e.Graphics, failed ? ShownError : _hint, Font,
                new Rectangle(0, field.Bottom + SashDraw.Px(this, 4), Width, Font.Height + 2),
                failed ? t.Danger : t.InkMuted, flags);
        }
    }
}

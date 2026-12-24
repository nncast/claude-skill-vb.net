using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A number field with minus and plus buttons. The arrow keys work too. A typed value
    /// outside the range is moved to the nearest end of it when the user leaves the field.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged"), DefaultProperty("Value"), DefaultBindingProperty("Value")]
    [Description("A number field with a built-in label, hint and error.")]
    public class SashNumberBox : SashField
    {
        private readonly PlainUpDown _box;
        private readonly Timer _repeat = new Timer();
        private int _direction;

        /// <summary>Creates a field holding 0, for whole numbers from 0 to 999,999,999.</summary>
        public SashNumberBox() : this(new PlainUpDown(), new FieldButton(Glyph.Minus), new FieldButton(Glyph.Plus)) { }

        private SashNumberBox(PlainUpDown box, FieldButton minus, FieldButton plus) : base(box, minus, plus)
        {
            _box = box;
            _box.ValueChanged += (s, e) => ValueChanged?.Invoke(this, e);
            _repeat.Tick += (s, e) => { _repeat.Interval = 60; Step(_direction); };
            minus.AccessibleName = SashStrings.Decrease;
            plus.AccessibleName = SashStrings.Increase;
            Wire(minus, -1);
            Wire(plus, 1);
        }

        private void Wire(FieldButton button, int direction)
        {
            button.TabStop = false; // The arrow keys already do this from the field.
            button.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                Step(direction);
                _direction = direction;
                _repeat.Interval = 400;
                _repeat.Start();
            };
            button.MouseUp += (s, e) => _repeat.Stop();
            button.MouseCaptureChanged += (s, e) => _repeat.Stop();
            button.Click += (s, e) =>
            {
                // A mouse click has stepped already. This is a screen reader pressing the button.
                if (e is MouseEventArgs) _box.Focus();
                else Step(direction);
            };
        }

        private void Step(int direction)
        {
            if (direction > 0) _box.UpButton();
            else _box.DownButton();
        }

        /// <summary>Raised when <see cref="Value"/> changes.</summary>
        [Category("Action")]
        public event EventHandler ValueChanged;

        /// <summary>The number.</summary>
        [Category("Data"), Bindable(true), DefaultValue(typeof(decimal), "0")]
        [Description("The number.")]
        public decimal Value
        {
            get { return _box.Value; }
            set { _box.Value = value; }
        }

        /// <summary>The lowest value allowed.</summary>
        [Category("Data"), DefaultValue(typeof(decimal), "0"), RefreshProperties(RefreshProperties.All)]
        [Description("The lowest value allowed.")]
        public decimal Minimum
        {
            get { return _box.Minimum; }
            set { _box.Minimum = value; }
        }

        /// <summary>The highest value allowed. A stock NumericUpDown stops at 100; this does not.</summary>
        [Category("Data"), DefaultValue(typeof(decimal), "999999999"), RefreshProperties(RefreshProperties.All)]
        [Description("The highest value allowed.")]
        public decimal Maximum
        {
            get { return _box.Maximum; }
            set { _box.Maximum = value; }
        }

        /// <summary>How much one press of a button or arrow key adds.</summary>
        [Category("Data"), DefaultValue(typeof(decimal), "1")]
        [Description("How much one press of a button or arrow key adds.")]
        public decimal Increment
        {
            get { return _box.Increment; }
            set { _box.Increment = value; }
        }

        /// <summary>Digits after the decimal point. Use 2 for money.</summary>
        [Category("Data"), DefaultValue(0)]
        [Description("Digits after the decimal point. Use 2 for money.")]
        public int DecimalPlaces
        {
            get { return _box.DecimalPlaces; }
            set { _box.DecimalPlaces = value; }
        }

        /// <summary>Shows 1,000 rather than 1000.</summary>
        [Category("Data"), DefaultValue(false)]
        [Description("Shows 1,000 rather than 1000.")]
        public bool ThousandsSeparator
        {
            get { return _box.ThousandsSeparator; }
            set { _box.ThousandsSeparator = value; }
        }

        /// <summary>Shows the value without letting it be changed, by typing or by the buttons.</summary>
        [Category("Behavior"), DefaultValue(false)]
        public bool ReadOnly
        {
            get { return _box.ReadOnly; }
            set { _box.ReadOnly = value; ApplyTheme(); }
        }

        /// <summary>The stock control inside, for anything not exposed here.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public NumericUpDown InnerNumericUpDown { get { return _box; } }

        /// <inheritdoc />
        public override void Clear()
        {
            Value = Math.Max(Minimum, Math.Min(Maximum, 0));
            // A number that was typed but not left yet is still in the box when Value was 0 already.
            _box.Text = Value.ToString((ThousandsSeparator ? "N" : "F") + DecimalPlaces);
            ErrorText = "";
        }

        private protected override void PlaceInner(Rectangle field, int right)
        {
            // The stock control keeps room for the arrows it no longer shows. Let that part
            // run under our own buttons, which are in front.
            base.PlaceInner(field, right + SashDraw.Px(this, 17));
            if (_box != null) _box.Top += SashDraw.Px(this, 1.5f); // Its spare height is all below the text.
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing) _repeat.Dispose();
            base.Dispose(disposing);
        }

        private sealed class PlainUpDown : NumericUpDown
        {
            public PlainUpDown()
            {
                BorderStyle = BorderStyle.None;
                Maximum = 999999999m;
                Controls[0].Visible = false; // The stock arrows, which ignore the theme.
            }

            public override void UpButton()
            {
                if (!ReadOnly) base.UpButton();
            }

            public override void DownButton()
            {
                if (!ReadOnly) base.DownButton();
            }

            // Stock leaves a cleared field blank while Value keeps the old number, so what is
            // saved is not what is shown. Put the number back instead.
            protected override void ValidateEditText()
            {
                base.ValidateEditText();
                if (Text.Trim().Length == 0 || Text == "-") Text = Value.ToString((ThousandsSeparator ? "N" : "F") + DecimalPlaces);
            }
        }
    }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// What the date and time fields share: a value that can be typed, picked from a popup
    /// (F4 or Alt+Down), or left empty.
    /// </summary>
    [ToolboxItem(false)]
    public abstract class SashPickerBox<T> : SashField where T : struct
    {
        private readonly TextBox _box;
        private readonly FieldButton _open;
        private readonly string _defaultFormat;
        private ToolStripDropDown _popup;
        private T? _value;
        private string _format;
        private bool _edited;
        private bool _writing;
        private int _closedAt;

        private protected SashPickerBox(TextBox box, FieldButton open, string openName, string defaultFormat) : base(box, open)
        {
            _box = box;
            _open = open;
            _format = _defaultFormat = defaultFormat;
            _open.AccessibleName = openName;
            _open.Click += (s, e) =>
            {
                // The click that closes the popup must not open it again.
                if (unchecked(Environment.TickCount - _closedAt) > 250) OpenPopup();
            };
            _box.TextChanged += OnBoxTextChanged;
            _box.Leave += (s, e) => ReadText();
            _box.KeyDown += (s, e) => OnBoxKeyDown(e);
        }

        /// <summary>Raised when <see cref="Value"/> changes.</summary>
        [Category("Action")]
        public event EventHandler ValueChanged;

        /// <summary>
        /// The value, or null when the field is empty or what was typed cannot be used.
        /// <see cref="IsValid"/> tells those two apart.
        /// </summary>
        [Category("Data"), Bindable(true), DefaultValue(null)]
        [Description("The value, or empty.")]
        public T? Value
        {
            get { ReadText(); return _value; }
            set
            {
                T? whole = value.HasValue ? Trim(value.Value) : (T?)null;
                _edited = false;
                OwnError = "";
                Write(whole);
            }
        }

        /// <summary>False when the typed text cannot be read, or is outside the allowed range.</summary>
        [Browsable(false)]
        public bool IsValid
        {
            get { ReadText(); return OwnError.Length == 0; }
        }

        /// <summary>
        /// How the value is shown, as a .NET date and time format. The default is the short
        /// form of the user's region.
        /// </summary>
        [Category("Appearance")]
        [Description("How the value is shown, as a .NET date and time format.")]
        public string Format
        {
            get { return _format; }
            set
            {
                ReadText();
                _format = string.IsNullOrEmpty(value) ? _defaultFormat : value;
                if (IsValid) Write(_value.HasValue ? Trim(_value.Value) : (T?)null);
            }
        }

        private bool ShouldSerializeFormat() { return _format != _defaultFormat; }
        private void ResetFormat() { Format = _defaultFormat; }

        /// <summary>Shows the value without letting it be changed.</summary>
        [Category("Behavior"), DefaultValue(false)]
        public bool ReadOnly
        {
            get { return _box.ReadOnly; }
            set { _box.ReadOnly = value; _open.Enabled = !value; ApplyTheme(); }
        }

        /// <summary>The stock text box inside, for anything not exposed here.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TextBox InnerTextBox { get { return _box; } }

        /// <summary>Drops the part of a value that this field does not hold.</summary>
        private protected abstract T Trim(T value);

        private protected abstract string Show(T value);

        private protected abstract bool TryRead(string text, out T value);

        /// <summary>What to tell the user when the text cannot be read.</summary>
        private protected abstract string Unreadable { get; }

        /// <summary>What is wrong with a value that was read, or an empty string.</summary>
        private protected abstract string CheckRange(T value);

        /// <summary>Fills the popup and calls <see cref="ShowPopup"/>.</summary>
        private protected abstract void OpenPopup();

        /// <inheritdoc />
        public override void Clear()
        {
            Value = null;
            ErrorText = "";
        }

        private protected override bool HasValue { get { return Value.HasValue; } }

        private protected bool CanChange { get { return !ReadOnly && Enabled; } }

        private void Write(T? value)
        {
            _writing = true;
            _box.Text = value.HasValue ? Show(value.Value) : "";
            _writing = false;
            Store(value);
        }

        private void Store(T? value)
        {
            if (Equals(_value, value)) return;
            _value = value;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnBoxTextChanged(object sender, EventArgs e)
        {
            if (_writing) return;
            _edited = true;
            if (OwnError.Length > 0) OwnError = ""; // Judge it again once they finish typing.
        }

        // Typed text is only read when it is needed, so nobody is told off half way through.
        private void ReadText()
        {
            if (!_edited) return;
            _edited = false;

            string text = _box.Text.Trim();
            if (text.Length == 0)
            {
                OwnError = "";
                Write(null);
                return;
            }

            T value;
            string problem = Unreadable;
            if (TryRead(text, out value))
            {
                value = Trim(value);
                problem = CheckRange(value);
            }
            OwnError = problem;
            if (problem.Length > 0) Store(null); // Leave the text, so it can be corrected.
            else Write(value);
        }

        private protected virtual void OnBoxKeyDown(KeyEventArgs e)
        {
            if (e.KeyData == Keys.Enter) ReadText();
            if (e.KeyData != Keys.F4 && e.KeyData != (Keys.Alt | Keys.Down)) return;
            e.Handled = true;
            OpenPopup();
        }

        internal ToolStripDropDown Popup { get { return _popup; } }

        /// <summary>Shows a panel under the field. Pass the same panel every time.</summary>
        private protected void ShowPopup(Control panel)
        {
            if (_popup == null) CreatePopup(panel);
            _popup.BackColor = SashTheme.Current.Surface;
            Rectangle field = FieldBounds;
            _popup.Show(this, new Point(field.X, field.Bottom + 2), ToolStripDropDownDirection.BelowRight);
        }

        /// <summary>Takes a value picked in the popup, and closes it.</summary>
        private protected void Pick(T value)
        {
            _popup.Close(ToolStripDropDownCloseReason.ItemClicked);
            Value = value;
        }

        private void CreatePopup(Control panel)
        {
            var host = new ToolStripControlHost(panel) { Margin = Padding.Empty, Padding = Padding.Empty };
            _popup = new ToolStripDropDown { Padding = Padding.Empty };
            _popup.Items.Add(host);
            _popup.Closed += (s, e) =>
            {
                _closedAt = Environment.TickCount;
                if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked || e.CloseReason == ToolStripDropDownCloseReason.Keyboard)
                    _box.Focus();
            };
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing && _popup != null) _popup.Dispose();
            base.Dispose(disposing);
        }
    }
}

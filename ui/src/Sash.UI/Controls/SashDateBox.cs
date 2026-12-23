using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A date field that can be typed in or picked from a calendar (F4 or Alt+Down). Unlike a
    /// stock DateTimePicker it can be empty, in which case <see cref="Value"/> is null.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged"), DefaultProperty("Value"), DefaultBindingProperty("Value")]
    [Description("A date field with a built-in label, hint and error.")]
    public class SashDateBox : SashField
    {
        private readonly TextBox _box;
        private readonly FieldButton _open;
        private ToolStripDropDown _popup;
        private CalendarPanel _calendar;
        private DateTime? _value;
        private string _format = "d";
        private bool _edited;
        private bool _writing;
        private int _closedAt;

        /// <summary>Creates an empty field.</summary>
        public SashDateBox() : this(new TextBox { BorderStyle = BorderStyle.None }, new FieldButton(Glyph.Calendar)) { }

        private SashDateBox(TextBox box, FieldButton open) : base(box, open)
        {
            _box = box;
            _open = open;
            _open.AccessibleName = SashStrings.OpenCalendar;
            _open.Click += (s, e) =>
            {
                // The click that closes the calendar must not open it again.
                if (unchecked(Environment.TickCount - _closedAt) > 250) OpenCalendar();
            };
            _box.TextChanged += OnBoxTextChanged;
            _box.Leave += (s, e) => ReadText();
            _box.KeyDown += OnBoxKeyDown;
        }

        /// <summary>Raised when <see cref="Value"/> changes.</summary>
        [Category("Action")]
        public event EventHandler ValueChanged;

        /// <summary>
        /// The date, without a time, or null when the field is empty or what was typed cannot be
        /// used. <see cref="IsValid"/> tells those two apart.
        /// </summary>
        [Category("Data"), Bindable(true), DefaultValue(null)]
        [Description("The date, or empty.")]
        public DateTime? Value
        {
            get { ReadText(); return _value; }
            set
            {
                _edited = false;
                OwnError = "";
                Write(value.HasValue ? value.Value.Date : (DateTime?)null);
            }
        }

        /// <summary>False when the typed text is not a date, or is outside the allowed range.</summary>
        [Browsable(false)]
        public bool IsValid
        {
            get { ReadText(); return OwnError.Length == 0; }
        }

        /// <summary>The earliest date the user may enter, or null for no limit.</summary>
        [Category("Data"), DefaultValue(null)]
        [Description("The earliest date the user may enter.")]
        public DateTime? MinDate { get; set; }

        /// <summary>The latest date the user may enter, or null for no limit.</summary>
        [Category("Data"), DefaultValue(null)]
        [Description("The latest date the user may enter.")]
        public DateTime? MaxDate { get; set; }

        /// <summary>
        /// How the date is shown, as a .NET date format. The default, "d", is the short date of
        /// the user's region.
        /// </summary>
        [Category("Appearance"), DefaultValue("d")]
        [Description("How the date is shown, as a .NET date format.")]
        public string Format
        {
            get { return _format; }
            set
            {
                ReadText();
                _format = string.IsNullOrEmpty(value) ? "d" : value;
                if (IsValid) Write(_value);
            }
        }

        /// <summary>Shows the date without letting it be changed.</summary>
        [Category("Behavior"), DefaultValue(false)]
        public bool ReadOnly
        {
            get { return _box.ReadOnly; }
            set { _box.ReadOnly = value; _open.Enabled = !value; ApplyTheme(); }
        }

        /// <summary>The stock text box inside, for anything not exposed here.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TextBox InnerTextBox { get { return _box; } }

        private string Show(DateTime date)
        {
            return date.ToString(_format, CultureInfo.CurrentCulture);
        }

        private void Write(DateTime? date)
        {
            _writing = true;
            _box.Text = date.HasValue ? Show(date.Value) : "";
            _writing = false;
            Store(date);
        }

        private void Store(DateTime? date)
        {
            if (_value == date) return;
            _value = date;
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
            string problem = "";
            DateTime date = default(DateTime);
            if (text.Length > 0)
            {
                if (!TryRead(text, out date)) problem = string.Format(SashStrings.InvalidDate, Show(DateTime.Today));
                else if (MinDate.HasValue && date < MinDate.Value.Date) problem = string.Format(SashStrings.DateTooEarly, Show(MinDate.Value));
                else if (MaxDate.HasValue && date > MaxDate.Value.Date) problem = string.Format(SashStrings.DateTooLate, Show(MaxDate.Value));
            }

            OwnError = problem;
            if (problem.Length > 0) Store(null); // Leave the text, so it can be corrected.
            else Write(text.Length == 0 ? (DateTime?)null : date);
        }

        private bool TryRead(string text, out DateTime date)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            // Without NoCurrentDateDefault a bare time such as 10:30 would be read as today.
            const DateTimeStyles styles = DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.NoCurrentDateDefault;
            bool read = DateTime.TryParseExact(text, _format, culture, styles, out date) ||
                        DateTime.TryParse(text, culture, styles, out date);
            date = date.Date;
            return read && date >= CalendarPanel.Earliest && date <= CalendarPanel.Latest;
        }

        private void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData == Keys.Enter) ReadText();
            if (e.KeyData != Keys.F4 && e.KeyData != (Keys.Alt | Keys.Down)) return;
            e.Handled = true;
            OpenCalendar();
        }

        /// <summary>Opens the calendar, unless the field is read-only or disabled.</summary>
        public void OpenCalendar()
        {
            if (ReadOnly || !Enabled) return;
            ReadText();
            if (_popup == null) CreatePopup();
            _calendar.Font = Font;
            _calendar.Open(_value, MinDate, MaxDate);
            _popup.BackColor = SashTheme.Current.Surface;
            Rectangle field = FieldBounds;
            _popup.Show(this, new Point(field.X, field.Bottom + 2), ToolStripDropDownDirection.BelowRight);
            _calendar.FocusDay();
        }

        internal ToolStripDropDown Popup { get { return _popup; } }

        private void CreatePopup()
        {
            _calendar = new CalendarPanel();
            _calendar.Picked += date =>
            {
                _popup.Close(ToolStripDropDownCloseReason.ItemClicked);
                Value = date;
            };
            var host = new ToolStripControlHost(_calendar) { Margin = Padding.Empty, Padding = Padding.Empty };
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

using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A date field that can be typed in or picked from a calendar (F4 or Alt+Down). Unlike a
    /// stock DateTimePicker it can be empty, in which case Value is null. Value has no time.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged"), DefaultProperty("Value"), DefaultBindingProperty("Value")]
    [Description("A date field with a built-in label, hint and error.")]
    public class SashDateBox : SashPickerBox<DateTime>
    {
        private CalendarPanel _calendar;

        /// <summary>Creates an empty field.</summary>
        public SashDateBox()
            : base(new TextBox { BorderStyle = BorderStyle.None }, new FieldButton(Glyph.Calendar), SashStrings.OpenCalendar, "d") { }

        /// <summary>The earliest date the user may enter, or null for no limit.</summary>
        [Category("Data"), DefaultValue(null)]
        [Description("The earliest date the user may enter.")]
        public DateTime? MinDate { get; set; }

        /// <summary>The latest date the user may enter, or null for no limit.</summary>
        [Category("Data"), DefaultValue(null)]
        [Description("The latest date the user may enter.")]
        public DateTime? MaxDate { get; set; }

        private protected override DateTime Trim(DateTime value) { return value.Date; }

        private protected override string Show(DateTime value)
        {
            return value.ToString(Format, CultureInfo.CurrentCulture);
        }

        private protected override string Unreadable
        {
            get { return string.Format(SashStrings.InvalidDate, Show(DateTime.Today)); }
        }

        private protected override string CheckRange(DateTime value)
        {
            if (MinDate.HasValue && value < MinDate.Value.Date) return string.Format(SashStrings.DateTooEarly, Show(MinDate.Value));
            if (MaxDate.HasValue && value > MaxDate.Value.Date) return string.Format(SashStrings.DateTooLate, Show(MaxDate.Value));
            return "";
        }

        private protected override bool TryRead(string text, out DateTime value)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            // Without NoCurrentDateDefault a bare time such as 10:30 would be read as today.
            const DateTimeStyles styles = DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.NoCurrentDateDefault;
            bool read = DateTime.TryParseExact(text, Format, culture, styles, out value) ||
                        DateTime.TryParse(text, culture, styles, out value);
            return read && value >= CalendarPanel.Earliest && value.Date <= CalendarPanel.Latest;
        }

        private protected override void OpenPopup() { OpenCalendar(); }

        /// <summary>Opens the calendar, unless the field is read-only or disabled.</summary>
        public void OpenCalendar()
        {
            if (!CanChange) return;
            if (_calendar == null)
            {
                _calendar = new CalendarPanel();
                _calendar.Picked += Pick;
            }
            _calendar.Font = Font;
            _calendar.Open(Value, MinDate, MaxDate);
            ShowPopup(_calendar);
            _calendar.FocusDay();
        }
    }
}

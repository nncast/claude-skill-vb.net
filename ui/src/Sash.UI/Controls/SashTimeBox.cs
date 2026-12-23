using System;
using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A time of day that can be typed, stepped with the up and down arrow keys, or picked from
    /// a list (F4 or Alt+Down). It reads 9:30 AM, 9:30am, 930, 9p and 14:30 alike. Value is the
    /// time since midnight, or null when the field is empty.
    /// </summary>
    /// <remarks>
    /// Value holds only what is shown, so seconds are dropped unless <c>Format</c> shows them,
    /// as "T" does. Set Format first.
    /// </remarks>
    [ToolboxItem(true)]
    [DefaultEvent("ValueChanged"), DefaultProperty("Value"), DefaultBindingProperty("Value")]
    [Description("A time field with a built-in label, hint and error.")]
    public class SashTimeBox : SashPickerBox<TimeSpan>
    {
        private static readonly TimeSpan Day = TimeSpan.FromDays(1);

        // 9, 930, 9:30, 9.30, 9:30:15, each with or without a word for morning or afternoon.
        private static readonly Regex Typed = new Regex(
            @"^(?<h>[0-9]{1,2}?)(?:[:.]?(?<m>[0-9]{2})(?:[:.](?<s>[0-9]{2}))?)?\s*(?<half>\D*)$", RegexOptions.CultureInvariant);

        private TimeListPanel _list;
        private int _stepMinutes = 30;

        /// <summary>Creates an empty field.</summary>
        public SashTimeBox()
            : base(new TextBox { BorderStyle = BorderStyle.None }, new FieldButton(Glyph.Clock), SashStrings.OpenTimes, "t") { }

        /// <summary>The earliest time the user may enter, or null for no limit. The list starts here.</summary>
        [Category("Data"), DefaultValue(null)]
        [Description("The earliest time the user may enter. The list starts here.")]
        public TimeSpan? MinTime { get; set; }

        /// <summary>The latest time the user may enter, or null for no limit.</summary>
        [Category("Data"), DefaultValue(null)]
        [Description("The latest time the user may enter.")]
        public TimeSpan? MaxTime { get; set; }

        /// <summary>
        /// Minutes between the times in the list, and how far an arrow key moves. Any time can
        /// still be typed.
        /// </summary>
        [Category("Data"), DefaultValue(30)]
        [Description("Minutes between the times in the list.")]
        public int StepMinutes
        {
            get { return _stepMinutes; }
            set
            {
                if (value < 1 || value > 720) throw new ArgumentOutOfRangeException(nameof(value), "StepMinutes must be from 1 to 720.");
                _stepMinutes = value;
            }
        }

        private protected override TimeSpan Trim(TimeSpan value)
        {
            if (value < TimeSpan.Zero || value >= Day)
                throw new ArgumentOutOfRangeException(nameof(value), "A time of day must be from 00:00 to 23:59:59.");
            bool showsSeconds = Show(TimeSpan.Zero) != Show(TimeSpan.FromSeconds(1));
            return new TimeSpan(value.Hours, value.Minutes, showsSeconds ? value.Seconds : 0);
        }

        private protected override string Show(TimeSpan value)
        {
            return Show(value, IsAmbiguous ? "HH:mm" : Format);
        }

        private static string Show(TimeSpan value, string format)
        {
            return DateTime.MinValue.Add(value).ToString(format, CultureInfo.CurrentCulture);
        }

        // A format such as h:mm, or a region with no words for AM and PM, shows morning and
        // afternoon alike. Reading that back would move the time by half a day.
        private bool IsAmbiguous
        {
            get { return Show(TimeSpan.FromHours(9), Format) == Show(TimeSpan.FromHours(21), Format); }
        }

        private protected override string Unreadable
        {
            get { return string.Format(SashStrings.InvalidTime, Show(new TimeSpan(9, 30, 0))); }
        }

        private protected override string CheckRange(TimeSpan value)
        {
            if (MinTime.HasValue && value < MinTime.Value) return string.Format(SashStrings.TimeTooEarly, Show(MinTime.Value));
            if (MaxTime.HasValue && value > MaxTime.Value) return string.Format(SashStrings.TimeTooLate, Show(MaxTime.Value));
            return "";
        }

        private protected override bool TryRead(string text, out TimeSpan value)
        {
            value = TimeSpan.Zero;
            CultureInfo culture = CultureInfo.CurrentCulture;
            // The region's own way first, since some put a word before or after the time. Not
            // DateTime.TryParse, which would also take a date, and read it as midnight.
            DateTime exact;
            if (!IsAmbiguous && DateTime.TryParseExact(text, new[] { Format, "t", "T" }, culture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.NoCurrentDateDefault, out exact))
            {
                value = exact.TimeOfDay;
                return true;
            }

            Match match = Typed.Match(text);
            if (!match.Success) return false;
            int hour = Number(match, "h"), minute = Number(match, "m"), second = Number(match, "s");
            string half = match.Groups["half"].Value.Trim();
            if (half.Length > 0)
            {
                bool morning = Means(half, "AM", culture.DateTimeFormat.AMDesignator);
                bool afternoon = Means(half, "PM", culture.DateTimeFormat.PMDesignator);
                if (morning == afternoon || hour < 1 || hour > 12) return false;
                hour = hour % 12 + (afternoon ? 12 : 0);
            }
            if (hour > 23 || minute > 59 || second > 59) return false;
            value = new TimeSpan(hour, minute, second);
            return true;
        }

        private static int Number(Match match, string group)
        {
            return match.Groups[group].Success ? int.Parse(match.Groups[group].Value) : 0;
        }

        // Takes a, am, a.m. and the region's own word.
        private static bool Means(string typed, string english, string local)
        {
            string plain = typed.Replace(".", "").Replace(" ", "");
            return plain.Equals(english, StringComparison.OrdinalIgnoreCase) ||
                   plain.Equals(english.Substring(0, 1), StringComparison.OrdinalIgnoreCase) ||
                   local.Length > 0 && typed.Equals(local, StringComparison.CurrentCultureIgnoreCase);
        }

        private TimeSpan First { get { return MinTime > TimeSpan.Zero ? MinTime.Value : TimeSpan.Zero; } }
        private TimeSpan Last { get { return MaxTime < Day ? MaxTime.Value : Day - TimeSpan.FromTicks(1); } }

        private protected override void OnBoxKeyDown(KeyEventArgs e)
        {
            base.OnBoxKeyDown(e);
            if (e.KeyData != Keys.Up && e.KeyData != Keys.Down) return;
            e.Handled = true;
            if (CanChange && IsValid) Step(e.KeyData == Keys.Up ? 1 : -1);
        }

        // Moves to the next time in the list, so 9:10 goes to 9:30 or 9:00 and not to 9:40.
        private void Step(int direction)
        {
            double at = ((Value ?? DateTime.Now.TimeOfDay) - First).TotalMinutes / _stepMinutes;
            double next = !Value.HasValue ? Math.Floor(at) : direction > 0 ? Math.Floor(at) + 1 : Math.Ceiling(at) - 1;
            TimeSpan time = First + TimeSpan.FromMinutes(Math.Max(0, next) * _stepMinutes);
            if (time > Last) return;
            Value = time;
            InnerTextBox.SelectAll();
        }

        private protected override void OpenPopup() { OpenTimes(); }

        /// <summary>Opens the list of times, unless the field is read-only or disabled.</summary>
        public void OpenTimes()
        {
            if (!CanChange) return;
            if (_list == null)
            {
                _list = new TimeListPanel();
                _list.Picked += Pick;
            }
            _list.Font = Font;
            _list.Open(Value ?? DateTime.Now.TimeOfDay, First, Last, _stepMinutes, Show, LabelText, FieldBounds.Width + 1);
            if (_list.Count == 0) return; // MinTime is later than MaxTime.
            ShowPopup(_list);
            _list.FocusList();
        }
    }
}

namespace Sash.UI.Theming
{
    /// <summary>
    /// The words the controls supply themselves: messages, and names read out by screen
    /// readers. Set them once at startup to translate them.
    /// </summary>
    public static class SashStrings
    {
        /// <summary>Shown under an empty field by SashField.AllFilled.</summary>
        public static string Required { get; set; } = "This is required";
        /// <summary>Names the eye button while the password is hidden.</summary>
        public static string ShowPassword { get; set; } = "Show password";
        /// <summary>Names the eye button while the password is showing.</summary>
        public static string HidePassword { get; set; } = "Hide password";
        /// <summary>The button of a message.</summary>
        public static string Ok { get; set; } = "OK";
        /// <summary>The button that backs out of a question.</summary>
        public static string Cancel { get; set; } = "Cancel";
        /// <summary>Shown in an empty search box, and names it when it has no label.</summary>
        public static string Search { get; set; } = "Search";
        /// <summary>Names the cross in a search box.</summary>
        public static string ClearSearch { get; set; } = "Clear search";
        /// <summary>Names the plus button of a number field.</summary>
        public static string Increase { get; set; } = "Increase";
        /// <summary>Names the minus button of a number field.</summary>
        public static string Decrease { get; set; } = "Decrease";
        /// <summary>Names the calendar button of a date field.</summary>
        public static string OpenCalendar { get; set; } = "Open calendar";
        /// <summary>Names a calendar arrow.</summary>
        public static string PreviousMonth { get; set; } = "Previous month";
        /// <summary>Names a calendar arrow.</summary>
        public static string NextMonth { get; set; } = "Next month";
        /// <summary>Names a calendar arrow.</summary>
        public static string PreviousYear { get; set; } = "Previous year";
        /// <summary>Names a calendar arrow.</summary>
        public static string NextYear { get; set; } = "Next year";
        /// <summary>Names the clock button of a time field.</summary>
        public static string OpenTimes { get; set; } = "Show times";
        /// <summary>Shown when typed text is not a date. {0} is today, as an example.</summary>
        public static string InvalidDate { get; set; } = "Enter a date, such as {0}";
        /// <summary>Shown when a typed date is before MinDate, which is {0}.</summary>
        public static string DateTooEarly { get; set; } = "Enter {0} or later";
        /// <summary>Shown when a typed date is after MaxDate, which is {0}.</summary>
        public static string DateTooLate { get; set; } = "Enter {0} or earlier";
        /// <summary>Shown when typed text is not a time. {0} is half past nine, as an example.</summary>
        public static string InvalidTime { get; set; } = "Enter a time, such as {0}";
        /// <summary>Shown when a typed time is before MinTime, which is {0}.</summary>
        public static string TimeTooEarly { get; set; } = "Enter {0} or later";
        /// <summary>Shown when a typed time is after MaxTime, which is {0}.</summary>
        public static string TimeTooLate { get; set; } = "Enter {0} or earlier";
    }
}

using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// One month of days. The days are real buttons, so screen readers and the keyboard work:
    /// arrows move by day and week, Home and End within the week, Page Up and Page Down by
    /// month, and by year with Ctrl.
    /// </summary>
    internal sealed class CalendarPanel : UserControl
    {
        // The range of a stock DateTimePicker, which is also what SQL Server's datetime holds.
        public static readonly DateTime Earliest = new DateTime(1753, 1, 1);
        public static readonly DateTime Latest = new DateTime(9998, 12, 31);

        private readonly DayButton[] _days = new DayButton[42];
        private readonly FieldButton[] _arrows;
        private DateTime _cursor = DateTime.Today;
        private DateTime? _selected;
        private DateTime _min = Earliest;
        private DateTime _max = Latest;

        public event Action<DateTime> Picked;

        public CalendarPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoScaleMode = AutoScaleMode.None;
            _arrows = new[]
            {
                Arrow(Glyph.FarLeft, SashStrings.PreviousYear, -12), Arrow(Glyph.Left, SashStrings.PreviousMonth, -1),
                Arrow(Glyph.Right, SashStrings.NextMonth, 1), Arrow(Glyph.FarRight, SashStrings.NextYear, 12)
            };
            for (int i = 0; i < _days.Length; i++)
            {
                _days[i] = new DayButton { TabIndex = i + 4 };
                _days[i].Click += (s, e) => Picked?.Invoke(((DayButton)s).Date);
                Controls.Add(_days[i]);
            }
        }

        public DateTime CurrentDay { get { return _cursor; } }

        private FieldButton Arrow(Glyph glyph, string name, int months)
        {
            var arrow = new FieldButton(glyph) { AccessibleName = name, TabIndex = Controls.Count };
            arrow.Click += (s, e) => MoveTo(AddMonths(_cursor, months));
            Controls.Add(arrow);
            return arrow;
        }

        private static DateTime AddMonths(DateTime date, int months)
        {
            if (months < 0 && date < Earliest.AddMonths(-months)) return Earliest;
            if (months > 0 && date > Latest.AddMonths(-months)) return Latest;
            return date.AddMonths(months);
        }

        public void Open(DateTime? selected, DateTime? min, DateTime? max)
        {
            _selected = selected;
            _min = min.HasValue && min.Value.Date > Earliest ? min.Value.Date : Earliest;
            _max = max.HasValue && max.Value.Date < Latest ? max.Value.Date : Latest;
            BackColor = SashTheme.Current.Surface;
            foreach (FieldButton arrow in _arrows) arrow.BackColor = BackColor;
            Size = new Size(7 * Cell + 2 * Gap, 8 * Cell + 2 * Gap);
            MoveTo(selected ?? DateTime.Today);
        }

        public void FocusDay()
        {
            foreach (DayButton day in _days) if (day.Date == _cursor) day.Focus();
        }

        private int Cell { get { return Math.Max(SashDraw.Px(this, 34), Font.Height + SashDraw.Px(this, 12)); } }
        private int ArrowSize { get { return Cell * 3 / 4; } }
        private int Gap { get { return SashDraw.Px(this, 8); } }

        private void MoveTo(DateTime date)
        {
            // An empty range can come from a MinDate later than MaxDate. Then every day is off.
            _cursor = date > _max ? _max : date < _min ? _min : date;
            bool onDay = ActiveControl is DayButton;

            var first = new DateTime(_cursor.Year, _cursor.Month, 1);
            int lead = ((int)first.DayOfWeek - (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + 7) % 7;
            DateTime start = first.AddDays(-lead);

            SuspendLayout();
            for (int i = 0; i < _days.Length; i++)
            {
                DayButton day = _days[i];
                day.Date = start.AddDays(i);
                day.InMonth = day.Date.Month == _cursor.Month;
                day.IsSelected = day.Date == _selected;
                day.Enabled = day.Date >= _min && day.Date <= _max;
                day.TabStop = day.Date == _cursor;
                day.AccessibleName = day.Date.ToString("D", CultureInfo.CurrentCulture);
                day.SetBounds(Gap + i % 7 * Cell, Gap + (2 + i / 7) * Cell, Cell, Cell);
                day.Invalidate();
            }
            int right = Gap + 7 * Cell;
            int[] lefts = { Gap, Gap + ArrowSize, right - 2 * ArrowSize, right - ArrowSize };
            for (int i = 0; i < _arrows.Length; i++) _arrows[i].SetBounds(lefts[i], Gap + (Cell - ArrowSize) / 2, ArrowSize, ArrowSize);
            ResumeLayout();
            Invalidate();
            if (onDay) FocusDay();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter && ActiveControl is Button pressed)
            {
                pressed.PerformClick();
                return true;
            }
            if (!(ActiveControl is DayButton)) return base.ProcessCmdKey(ref msg, keyData);

            int column = ((int)_cursor.DayOfWeek - (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + 7) % 7;
            switch (keyData)
            {
                case Keys.Left: MoveTo(_cursor.AddDays(-1)); return true;
                case Keys.Right: MoveTo(_cursor.AddDays(1)); return true;
                case Keys.Up: MoveTo(_cursor.AddDays(-7)); return true;
                case Keys.Down: MoveTo(_cursor.AddDays(7)); return true;
                case Keys.Home: MoveTo(_cursor.AddDays(-column)); return true;
                case Keys.End: MoveTo(_cursor.AddDays(6 - column)); return true;
                case Keys.PageUp: MoveTo(AddMonths(_cursor, -1)); return true;
                case Keys.PageDown: MoveTo(AddMonths(_cursor, 1)); return true;
                case Keys.Control | Keys.PageUp: MoveTo(AddMonths(_cursor, -12)); return true;
                case Keys.Control | Keys.PageDown: MoveTo(AddMonths(_cursor, 12)); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            SashTheme t = SashTheme.Current;
            DateTimeFormatInfo names = CultureInfo.CurrentCulture.DateTimeFormat;
            const TextFormatFlags centred = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                            TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            var title = new Rectangle(Gap + 2 * ArrowSize, Gap, 7 * Cell - 4 * ArrowSize, Cell);
            using (var bold = new Font(Font, FontStyle.Bold))
            {
                string month = _cursor.ToString("Y", CultureInfo.CurrentCulture);
                if (TextRenderer.MeasureText(e.Graphics, month, bold, Size.Empty, TextFormatFlags.NoPadding).Width > title.Width)
                    month = _cursor.ToString("MMM yyyy", CultureInfo.CurrentCulture);
                TextRenderer.DrawText(e.Graphics, month, bold, title, t.Ink, centred | TextFormatFlags.NoPadding);
            }
            using (var edge = new Pen(t.Outline)) e.Graphics.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
            for (int i = 0; i < 7; i++)
                TextRenderer.DrawText(e.Graphics, names.ShortestDayNames[((int)names.FirstDayOfWeek + i) % 7], Font,
                    new Rectangle(Gap + i * Cell, Gap + Cell, Cell, Cell), t.InkMuted, centred);
        }

        internal sealed class DayButton : Button
        {
            private bool _hovered;

            public DayButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }

            public DateTime Date { get; set; }
            public bool InMonth { get; set; }
            public bool IsSelected { get; set; }

            protected override void OnPaint(PaintEventArgs e)
            {
                SashTheme t = SashTheme.Current;
                e.Graphics.Clear(t.Surface);
                var box = new Rectangle(1, 1, Width - 3, Height - 3);
                bool today = Date == DateTime.Today;
                Color fill = IsSelected ? t.Accent : _hovered && Enabled ? t.AccentSubtle : Color.Transparent;
                Color ink = IsSelected ? t.OnAccent : !Enabled ? t.DisabledInk : InMonth || _hovered ? t.Ink : t.InkMuted;
                SashDraw.Box(e.Graphics, box, SashDraw.Px(this, t.CornerRadius), fill, today ? t.Outline : Color.Transparent);
                if (Focused)
                    SashDraw.Box(e.Graphics, IsSelected ? Rectangle.Inflate(box, -3, -3) : box,
                        SashDraw.Px(this, Math.Max(0, t.CornerRadius - (IsSelected ? 2 : 0))), Color.Transparent, IsSelected ? t.OnAccent : t.OutlineFocus, 2f);

                // Days that cannot be picked are struck out, so they do not rely on being paler.
                using (var struck = new Font(Font, Enabled ? Font.Style : Font.Style | FontStyle.Strikeout))
                    TextRenderer.DrawText(e.Graphics, Date.Day.ToString(CultureInfo.CurrentCulture), struck, new Rectangle(0, 0, Width, Height), ink,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                _hovered = true;
                base.OnMouseEnter(e);
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _hovered = false;
                base.OnMouseLeave(e);
                Invalidate();
            }
        }
    }
}

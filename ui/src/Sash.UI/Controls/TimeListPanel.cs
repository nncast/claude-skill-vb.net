using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>The times to pick from. A real list box, so screen readers and the keyboard work.</summary>
    internal sealed class TimeListPanel : UserControl
    {
        private const int VisibleRows = 8;

        private readonly ListBox _box = new ListBox { BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false };
        private readonly List<TimeSpan> _times = new List<TimeSpan>();
        private Size _size;

        public event Action<TimeSpan> Picked;

        public TimeListPanel()
        {
            AutoScaleMode = AutoScaleMode.None;
            Padding = new Padding(1);
            _box.Dock = DockStyle.Fill;
            _box.DrawItem += OnDrawItem;
            _box.HandleCreated += (s, e) => SashNative.DarkScrollBars(_box);
            _box.MouseMove += (s, e) => PointAt(e.Location);
            _box.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && PointAt(e.Location)) PickSelected();
            };
            Controls.Add(_box);
        }

        public int Count { get { return _times.Count; } }
        public ListBox Box { get { return _box; } }

        public void Open(TimeSpan near, TimeSpan first, TimeSpan last, int stepMinutes, Func<TimeSpan, string> show, string name, int width)
        {
            _times.Clear();
            for (TimeSpan time = first; time <= last; time += TimeSpan.FromMinutes(stepMinutes)) _times.Add(time);

            SashTheme t = SashTheme.Current;
            BackColor = _box.BackColor = t.Surface;
            _box.ForeColor = t.Ink;
            SashNative.DarkScrollBars(_box);
            _box.AccessibleName = name;
            _box.ItemHeight = Font.Height + SashDraw.Px(this, 10);
            _box.BeginUpdate();
            _box.Items.Clear();
            foreach (TimeSpan time in _times) _box.Items.Add(show(time));
            _box.EndUpdate();
            Size = _size = new Size(width, _box.ItemHeight * Math.Max(1, Math.Min(VisibleRows, Count)) + 2);
            if (Count == 0) return;

            // The last time that is not after the one in the field.
            _box.SelectedIndex = Math.Max(0, _times.FindLastIndex(time => time <= near));
        }

        // The popup asks for this, and a docked list box would answer 0.
        public override Size GetPreferredSize(Size proposed) { return _size; }

        /// <summary>Call once the popup is showing. A list box forgets its scroll position before that.</summary>
        public void FocusList()
        {
            _box.TopIndex = Math.Max(0, _box.SelectedIndex - VisibleRows / 2 + 1); // Some earlier times above.
            _box.Focus();
        }

        private bool PointAt(Point point)
        {
            int index = _box.IndexFromPoint(point);
            if (index < 0 || index >= Count) return false;
            if (_box.SelectedIndex != index) _box.SelectedIndex = index;
            return true;
        }

        private void PickSelected()
        {
            if (_box.SelectedIndex >= 0) Picked?.Invoke(_times[_box.SelectedIndex]);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData != Keys.Enter) return base.ProcessCmdKey(ref msg, keyData);
            PickSelected();
            return true;
        }

        private void OnDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index >= 0)
                SashDraw.ListRow(e.Graphics, _box, (string)_box.Items[e.Index], e.Bounds, (e.State & DrawItemState.Selected) != 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var edge = new Pen(SashTheme.Current.Outline)) e.Graphics.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
        }
    }
}

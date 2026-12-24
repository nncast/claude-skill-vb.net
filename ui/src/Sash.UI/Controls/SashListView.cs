using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A list with columns. It is a real <see cref="ListView"/>, so Items, SelectedItems,
    /// Columns and the events work as usual. Other views than Details look as Windows draws them.
    /// </summary>
    [ToolboxItem(true)]
    [Description("A themed list with columns that can sort themselves.")]
    public class SashListView : ListView, ISashThemed
    {
        private const int LVM_FIRST = 0x1000, LVM_SETIMAGELIST = LVM_FIRST + 3, LVM_INSERTITEM = LVM_FIRST + 77, LVM_GETHEADER = LVM_FIRST + 31, LVM_SETCOLUMNWIDTH = LVM_FIRST + 30;
        private const int WM_PAINT = 0xF, WM_NCPAINT = 0x85, WM_SIZE = 5;

        private readonly ConditionalWeakTable<ListViewItem, object> _tones = new ConditionalWeakTable<ListViewItem, object>();
        private readonly HeaderWindow _header;
        private ImageList _rowHeight;
        private string _emptyText = "";
        private int _stretch = -1;
        private bool _stretching;
        private bool _showsEmpty;
        private bool _sortable;
        private bool _sortQueued;
        private int _sortColumn = -1;
        private SortOrder _sortOrder = SortOrder.None;
        private int _hot = -1;

        /// <summary>Creates an empty list in the Details view.</summary>
        public SashListView()
        {
            _header = new HeaderWindow(this);
            DoubleBuffered = true;
            base.OwnerDraw = true;
            base.View = View.Details;
            base.FullRowSelect = true;
            base.HideSelection = false;
            base.BorderStyle = BorderStyle.FixedSingle;
            ApplyTheme();
        }

        /// <summary>How the items are shown. Only Details is themed.</summary>
        [Category("Appearance"), DefaultValue(View.Details)]
        public new View View { get { return base.View; } set { base.View = value; } }

        /// <summary>Whether a click anywhere in a row selects it.</summary>
        [Category("Appearance"), DefaultValue(true)]
        public new bool FullRowSelect { get { return base.FullRowSelect; } set { base.FullRowSelect = value; } }

        /// <summary>The line around the list.</summary>
        [Category("Appearance"), DefaultValue(BorderStyle.FixedSingle)]
        public new BorderStyle BorderStyle { get { return base.BorderStyle; } set { base.BorderStyle = value; } }

        /// <summary>Not used. The selected row can always be seen.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool HideSelection { get { return false; } set { } }

        /// <summary>Not used. Rows always have a thin line between them.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool GridLines { get { return false; } set { } }

        /// <summary>Not used. The list draws itself.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool OwnerDraw { get { return true; } set { } }

        /// <summary>Comes from the theme, so it is not saved by the designer.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get { return base.BackColor; } set { base.BackColor = value; } }

        /// <summary>Comes from the theme, so it is not saved by the designer.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color ForeColor { get { return base.ForeColor; } set { base.ForeColor = value; } }

        /// <summary>Shown in the middle of the list while it has no rows, such as "No orders yet".</summary>
        [Category("Sash"), DefaultValue(""), Localizable(true)]
        [Description("Shown in the middle of the list while it has no rows.")]
        public string EmptyText
        {
            get { return _emptyText; }
            set { _emptyText = value ?? ""; Invalidate(); }
        }

        /// <summary>The position of the column that takes up the width the others leave, or -1 for none.</summary>
        [Category("Sash"), DefaultValue(-1)]
        [Description("The position of the column that takes up the width the others leave, or -1 for none.")]
        public int StretchColumn
        {
            get { return _stretch; }
            set { _stretch = value; Stretch(); }
        }

        /// <summary>
        /// Lets the user sort by clicking a column heading. Numbers, money and dates sort by
        /// value, and blanks go last. The order is kept when the list is filled again. Leave it
        /// off when the list shows one page of many, because only this page would be sorted.
        /// </summary>
        [Category("Sash"), DefaultValue(false)]
        [Description("Lets the user sort by clicking a column heading.")]
        public bool Sortable
        {
            get { return _sortable; }
            set { _sortable = value; if (!value) SortBy(-1, SortOrder.None); }
        }

        /// <summary>The column the list is sorted by, or -1.</summary>
        [Browsable(false)]
        public int SortColumn { get { return _sortColumn; } }

        /// <summary>The direction the list is sorted in.</summary>
        [Browsable(false)]
        public SortOrder SortDirection { get { return _sortOrder; } }

        /// <summary>
        /// Says what a row is about, by a colour that stays readable in every theme and when the
        /// row is selected. Say it in words in the row too, for people who cannot tell the colours apart.
        /// </summary>
        public void SetTone(ListViewItem item, SashTone tone)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _tones.Remove(item);
            if (tone != SashTone.Neutral) _tones.Add(item, tone);
            if (item.ListView == this && IsHandleCreated) Invalidate(item.Bounds);
        }

        /// <summary>The tone given to a row.</summary>
        public SashTone GetTone(ListViewItem item)
        {
            object tone;
            return item != null && _tones.TryGetValue(item, out tone) ? (SashTone)tone : SashTone.Neutral;
        }

        /// <inheritdoc />
        public void ApplyTheme()
        {
            SashTheme t = SashTheme.Current;
            BackColor = Enabled ? t.Surface : t.Disabled;
            ForeColor = Enabled ? t.Ink : t.DisabledInk;
            SashNative.DarkScrollBars(this);
            _header.Invalidate();
            Invalidate();
            SashNative.RedrawBorder(this);
        }

        #region Sorting

        /// <summary>Sorts the rows by a column. Rows that are equal keep their order.</summary>
        public void SortBy(int column, SortOrder order)
        {
            bool none = order == SortOrder.None || column < 0;
            _sortColumn = none ? -1 : column;
            _sortOrder = none ? SortOrder.None : order;
            _header.Invalidate();
            SortNow();
        }

        private void SortNow()
        {
            _sortQueued = false;
            if (_sortColumn < 0 || _sortColumn >= Columns.Count || VirtualMode || Items.Count < 2) return;
            ListViewItem[] rows = Items.Cast<ListViewItem>().ToArray();
            string[] cells = rows.Select(r => _sortColumn < r.SubItems.Count ? r.SubItems[_sortColumn].Text.Trim() : "").ToArray();
            int[] sorted = CellOrder.Sort(cells, _sortOrder == SortOrder.Descending);

            var ranks = new Dictionary<ListViewItem, int>(rows.Length);
            for (int i = 0; i < sorted.Length; i++) ranks[rows[sorted[i]]] = i;
            // Sorting in place, rather than filling the list again, keeps the selection. The
            // sorter is taken off again because the list would run it for every row added.
            ListViewItemSorter = new RankComparer(ranks);
            Sort();
            ListViewItemSorter = null;
        }

        /// <inheritdoc />
        protected override void OnColumnClick(ColumnClickEventArgs e)
        {
            base.OnColumnClick(e);
            if (!_sortable) return;
            bool again = _sortColumn == e.Column && _sortOrder == SortOrder.Ascending;
            SortBy(e.Column, again ? SortOrder.Descending : SortOrder.Ascending);
        }

        private sealed class RankComparer : System.Collections.IComparer
        {
            private readonly Dictionary<ListViewItem, int> _ranks;
            public RankComparer(Dictionary<ListViewItem, int> ranks) { _ranks = ranks; }
            public int Compare(object x, object y) { return _ranks[(ListViewItem)x].CompareTo(_ranks[(ListViewItem)y]); }
        }

        #endregion

        #region Painting

        /// <inheritdoc />
        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            if (View != View.Details)
            {
                e.DrawDefault = true;
                return;
            }
            // The cells paint themselves. Here only what lies right of them.
            int right = e.Bounds.Left + ColumnsWidth();
            if (right < ClientSize.Width)
                PaintRow(e.Graphics, e.Item, new Rectangle(right, e.Bounds.Y, ClientSize.Width - right, e.Bounds.Height), RowFill(e.Item));
        }

        private int ColumnsWidth()
        {
            int width = 0;
            foreach (ColumnHeader column in Columns) width += column.Width;
            return width;
        }

        private static bool PlainSelection { get { return SashTheme.IsHighContrast(); } }

        internal Color RowFill(ListViewItem item)
        {
            SashTheme t = SashTheme.Current;
            if (item.Selected) return PlainSelection ? SystemColors.Highlight : t.AccentSubtle;
            if (!Enabled) return t.Disabled;
            if (!PlainSelection && item.BackColor != BackColor && item.BackColor.A == 255) return item.BackColor;
            return item.Index == _hot ? t.Page : t.Surface;
        }

        internal Color CellInk(ListViewItem item, ListViewItem.ListViewSubItem cell)
        {
            SashTheme t = SashTheme.Current;
            if (item.Selected && PlainSelection) return SystemColors.HighlightText;
            if (!Enabled) return item.Selected ? t.Ink : t.DisabledInk;
            if (PlainSelection) return t.Ink;
            SashTone tone = GetTone(item);
            Color asked = tone != SashTone.Neutral ? t.ColorOf(tone)
                : item.UseItemStyleForSubItems ? item.ForeColor : cell.ForeColor;
            return SashContrast.Legible(asked, RowFill(item), t.Ink, t.OnAccent);
        }

        private static void PaintRow(Graphics g, ListViewItem item, Rectangle area, Color fill)
        {
            using (var brush = new SolidBrush(fill)) g.FillRectangle(brush, area);
            using (var line = new Pen(SashTheme.Current.SurfaceBorder)) g.DrawLine(line, area.Left, area.Bottom - 1, area.Right, area.Bottom - 1);
        }

        /// <inheritdoc />
        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            Rectangle cell = e.Bounds;
            if (e.ColumnIndex == 0) cell.Width = Columns[0].Width; // Windows gives the whole row.
            if (cell.Width == 0) return; // Lists often keep an id in a hidden column.
            Color fill = RowFill(e.Item);
            PaintRow(e.Graphics, e.Item, cell, fill);

            bool first = IsFirst(Columns[e.ColumnIndex]);
            if (first && e.Item.Selected && !PlainSelection)
                using (var bar = new SolidBrush(t.OutlineFocus)) // Not by a pale fill alone.
                    e.Graphics.FillRectangle(bar, cell.X, cell.Y, SashDraw.Px(this, 3), cell.Height);

            int pad = SashDraw.Px(this, 6);
            Rectangle text = Rectangle.FromLTRB(cell.X + pad, cell.Y, Math.Max(cell.X + pad, cell.Right - pad), cell.Bottom - 1);
            if (e.ColumnIndex == 0) text = PaintMarks(e.Graphics, e.Item, text);

            HorizontalAlignment side = Columns[e.ColumnIndex].TextAlign;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
                (side == HorizontalAlignment.Right ? TextFormatFlags.Right : side == HorizontalAlignment.Center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left);
            Font font = e.Item.UseItemStyleForSubItems ? e.Item.Font : e.SubItem.Font;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, font, text, CellInk(e.Item, e.SubItem), flags);

            // The ring runs around the whole row, so each cell draws its share of it.
            if (!Focused || !ShowFocusCues || !e.Item.Focused) return;
            Color ring = PlainSelection && e.Item.Selected ? SystemColors.HighlightText : t.OutlineFocus;
            using (var pen = new Pen(ring))
            {
                e.Graphics.DrawLine(pen, cell.Left, cell.Top, cell.Right, cell.Top);
                e.Graphics.DrawLine(pen, cell.Left, cell.Bottom - 2, cell.Right, cell.Bottom - 2);
                if (first) e.Graphics.DrawLine(pen, cell.Left, cell.Top, cell.Left, cell.Bottom - 2);
                if (cell.Right >= e.Item.Bounds.Left + ColumnsWidth())
                    e.Graphics.DrawLine(pen, cell.Right - 1, cell.Top, cell.Right - 1, cell.Bottom - 2);
            }
        }

        private bool IsFirst(ColumnHeader column)
        {
            foreach (ColumnHeader other in Columns)
                if (other.Width > 0 && other.DisplayIndex < column.DisplayIndex) return false;
            return true;
        }

        // The tick box and the image in front of the first cell. Returns what is left for text.
        private Rectangle PaintMarks(Graphics g, ListViewItem item, Rectangle area)
        {
            int left = area.X;
            if (CheckBoxes)
            {
                int size = SashDraw.Px(this, 16);
                ToggleDraw.Mark(g, this, new Rectangle(area.X - SashDraw.Px(this, 4), area.Y + (area.Height - size) / 2, size, size),
                    item.Checked ? CheckState.Checked : CheckState.Unchecked, false, false, Enabled);
                left += size + SashDraw.Px(this, 4);
            }
            if (SmallImageList != null)
            {
                int index = item.ImageIndex >= 0 ? item.ImageIndex : SmallImageList.Images.IndexOfKey(item.ImageKey);
                if (index >= 0 && index < SmallImageList.Images.Count)
                    SmallImageList.Draw(g, left, area.Y + (area.Height - SmallImageList.ImageSize.Height) / 2, index);
                left += SmallImageList.ImageSize.Width + SashDraw.Px(this, 6);
            }
            return Rectangle.FromLTRB(Math.Min(left, area.Right), area.Y, area.Right, area.Bottom);
        }

        /// <inheritdoc />
        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            Rectangle r = e.Bounds;
            if (r.Width == 0) return;
            HeaderWindow.Fill(e.Graphics, r);
            using (var line = new Pen(t.SurfaceBorder)) // Where to drag to resize.
                e.Graphics.DrawLine(line, r.Right - 1, r.Y + r.Height / 4, r.Right - 1, r.Bottom - r.Height / 4);

            int pad = SashDraw.Px(this, 6);
            Rectangle text = Rectangle.FromLTRB(r.X + pad, r.Y, Math.Max(r.X + pad, r.Right - pad), r.Bottom - 1);
            if (e.ColumnIndex == _sortColumn)
            {
                float w = SashDraw.Px(this, 8), x = r.Right - pad - w, y = r.Y + r.Height / 2f, h = w * 0.3f;
                if (_sortOrder == SortOrder.Descending) h = -h;
                SmoothingMode previous = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(t.Ink, SashDraw.Px(this, 1.6f)))
                    e.Graphics.DrawLines(pen, new[] { new PointF(x, y + h), new PointF(x + w / 2, y - h), new PointF(x + w, y + h) });
                e.Graphics.SmoothingMode = previous;
                text.Width = Math.Max(0, text.Width - (int)w - SashDraw.Px(this, 6));
            }
            HorizontalAlignment side = e.Header.TextAlign;
            using (var bold = new Font(Font, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, e.Header.Text, bold, text, e.ColumnIndex == _sortColumn ? t.Ink : t.InkMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
                    (side == HorizontalAlignment.Right ? TextFormatFlags.Right : side == HorizontalAlignment.Center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }

        private void PaintEmpty()
        {
            _showsEmpty = _emptyText.Length > 0 && Items.Count == 0 && View == View.Details;
            if (!_showsEmpty) return;
            int top = HeaderStyle == ColumnHeaderStyle.None ? 0 : _header.Height;
            int pad = SashDraw.Px(this, 12);
            var area = new Rectangle(pad, top, Math.Max(1, ClientSize.Width - 2 * pad), Math.Max(1, ClientSize.Height - top));
            const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            using (Graphics g = Graphics.FromHwnd(Handle))
            {
                Size text = TextRenderer.MeasureText(g, _emptyText, Font, area.Size, flags);
                area.Y += Math.Max(0, (area.Height - text.Height) / 2);
                area.Height = text.Height;
                TextRenderer.DrawText(g, _emptyText, Font, area, Enabled ? SashTheme.Current.InkMuted : SashTheme.Current.DisabledInk, BackColor, flags);
            }
        }

        /// <inheritdoc />
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            switch (m.Msg)
            {
                case WM_PAINT:
                    PaintEmpty();
                    break;
                case WM_SIZE:
                case LVM_SETCOLUMNWIDTH:
                    // While the list is being resized its columns are too wide for a moment. Windows
                    // shows a scroll bar for that, and does not take it off again.
                    if (Stretches && !_stretching && ColumnsWidth() <= ClientSize.Width) SashNative.DropHorizontalScroll(Handle);
                    break;
                case WM_NCPAINT:
                    if (BorderStyle == BorderStyle.FixedSingle)
                        SashNative.Border(this, Focused ? SashTheme.Current.OutlineFocus : SashTheme.Current.SurfaceBorder);
                    break;
                case LVM_INSERTITEM:
                    if (_showsEmpty) { _showsEmpty = false; Invalidate(); }
                    // Wait until the app has finished filling the list, then sort it once.
                    if (_sortColumn >= 0 && !_sortQueued)
                    {
                        _sortQueued = true;
                        BeginInvoke(new Action(SortNow));
                    }
                    break;
            }
        }

        #endregion

        #region Size

        private void SetRowHeight()
        {
            if (!IsHandleCreated || SmallImageList != null) return;
            // The only way to set the height of a row is through the size of its images.
            ImageList old = _rowHeight;
            int height = Math.Max(Font.Height + SashDraw.Px(this, 12), SashDraw.Px(this, 24));
            _rowHeight = new ImageList { ImageSize = new Size(1, Math.Min(256, height)) };
            SashNative.SendMessage(Handle, LVM_SETIMAGELIST, (IntPtr)1, _rowHeight.Handle);
            if (old != null) old.Dispose();
        }

        private bool Stretches { get { return _stretch >= 0 && _stretch < Columns.Count && View == View.Details; } }

        private int LeastStretch { get { return SashDraw.Px(this, 60); } }

        private int Others() { return ColumnsWidth() - Columns[_stretch].Width; }

        private void Stretch()
        {
            if (_stretching || !IsHandleCreated || !Stretches) return;
            int room = Math.Max(ClientSize.Width - Others(), LeastStretch);
            if (Columns[_stretch].Width == room) return;
            _stretching = true;
            Columns[_stretch].Width = room;
            _stretching = false;
        }

        /// <summary>Scales the columns with the list. A stock list leaves them, and cuts their text off.</summary>
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            _stretching = true;
            base.ScaleControl(factor, specified);
            if ((specified & BoundsSpecified.Width) != 0 && factor.Width != 1f)
                foreach (ColumnHeader column in Columns) column.Width = (int)Math.Round(column.Width * factor.Width);
            _stretching = false;
            Stretch();
        }

        /// <inheritdoc />
        protected override void OnColumnWidthChanged(ColumnWidthChangedEventArgs e)
        {
            base.OnColumnWidthChanged(e);
            Stretch();
        }

        /// <inheritdoc />
        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            Stretch();
        }

        /// <inheritdoc />
        protected override void OnHandleCreated(EventArgs e)
        {
            _header.ReleaseHandle();
            base.OnHandleCreated(e);
            _header.AssignHandle(SashNative.SendMessage(Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero));
            SetRowHeight();
            SashNative.DarkScrollBars(this);
            Stretch();
        }

        /// <inheritdoc />
        protected override void OnHandleDestroyed(EventArgs e)
        {
            _header.ReleaseHandle();
            _sortQueued = false;
            base.OnHandleDestroyed(e);
        }

        /// <inheritdoc />
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            SetRowHeight();
        }

        #endregion

        /// <inheritdoc />
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ListViewItem item = View == View.Details ? GetItemAt(e.X, e.Y) : null;
            SetHot(item == null ? -1 : item.Index);
        }

        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHot(-1);
        }

        private void SetHot(int index)
        {
            if (index == _hot) return;
            int old = _hot;
            _hot = index;
            foreach (int i in new[] { old, index })
                if (i >= 0 && i < Items.Count) Invalidate(new Rectangle(0, GetItemRect(i).Y, ClientSize.Width, GetItemRect(i).Height));
        }

        /// <inheritdoc />
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); SashNative.RedrawBorder(this); }
        /// <inheritdoc />
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); SashNative.RedrawBorder(this); }
        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); ApplyTheme(); }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && _rowHeight != null) _rowHeight.Dispose();
        }

        /// <summary>Paints the heading past the last column, which Windows leaves white, and makes it taller.</summary>
        private sealed class HeaderWindow : NativeWindow
        {
            private const int HDM_LAYOUT = 0x1205;
            private readonly SashListView _list;

            public HeaderWindow(SashListView list) { _list = list; }

            public int Height
            {
                get
                {
                    Rect r;
                    return Handle != IntPtr.Zero && GetClientRect(Handle, out r) ? r.Bottom : 0;
                }
            }

            public void Invalidate()
            {
                if (Handle != IntPtr.Zero) InvalidateRect(Handle, IntPtr.Zero, true);
            }

            public static void Fill(Graphics g, Rectangle r)
            {
                SashTheme t = SashTheme.Current;
                using (var brush = new SolidBrush(t.Page)) g.FillRectangle(brush, r);
                using (var line = new Pen(t.SurfaceBorder)) g.DrawLine(line, r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == HDM_LAYOUT && m.Result != IntPtr.Zero)
                {
                    var layout = (Layout)Marshal.PtrToStructure(m.LParam, typeof(Layout));
                    var area = (Rect)Marshal.PtrToStructure(layout.Area, typeof(Rect));
                    var place = (WindowPos)Marshal.PtrToStructure(layout.Place, typeof(WindowPos));
                    int height = _list.Font.Height + SashDraw.Px(_list, 14);
                    area.Top = height;
                    place.Height = height;
                    Marshal.StructureToPtr(area, layout.Area, false);
                    Marshal.StructureToPtr(place, layout.Place, false);
                }
                else if (m.Msg == WM_PAINT)
                {
                    Rect r;
                    int used = _list.ColumnsWidth();
                    if (!GetClientRect(Handle, out r) || r.Right <= used) return;
                    using (Graphics g = Graphics.FromHwnd(Handle)) Fill(g, new Rectangle(used, 0, r.Right - used, r.Bottom));
                }
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct Rect { public int Left, Top, Right, Bottom; }

            [StructLayout(LayoutKind.Sequential)]
            private struct Layout { public IntPtr Area, Place; }

            [StructLayout(LayoutKind.Sequential)]
            private struct WindowPos { public IntPtr Window, After; public int X, Y, Width, Height, Flags; }

            [DllImport("user32.dll")]
            private static extern bool GetClientRect(IntPtr window, out Rect area);

            [DllImport("user32.dll")]
            private static extern bool InvalidateRect(IntPtr window, IntPtr area, bool erase);
        }
    }

    /// <summary>Puts the cells of a column in order: by value when they are all numbers or all dates.</summary>
    internal static class CellOrder
    {
        /// <summary>The positions of the cells, first to last. Blanks are last either way.</summary>
        public static int[] Sort(string[] cells, bool descending)
        {
            Comparison<int> compare = Comparer(cells);
            int[] order = Enumerable.Range(0, cells.Length).ToArray();
            Array.Sort(order, (a, b) =>
            {
                bool blankA = cells[a].Length == 0, blankB = cells[b].Length == 0;
                if (blankA != blankB) return blankA ? 1 : -1;
                int result = blankA ? 0 : compare(a, b);
                if (result == 0) return a.CompareTo(b); // Equal cells keep their order.
                return descending ? -result : result;
            });
            return order;
        }

        private static Comparison<int> Comparer(string[] cells)
        {
            var numbers = new decimal[cells.Length];
            if (All(cells, i => TryNumber(cells[i], out numbers[i]))) return (a, b) => numbers[a].CompareTo(numbers[b]);
            var dates = new DateTime[cells.Length];
            if (All(cells, i => DateTime.TryParse(cells[i], CultureInfo.CurrentCulture, DateTimeStyles.None, out dates[i])))
                return (a, b) => dates[a].CompareTo(dates[b]);
            return (a, b) => string.Compare(cells[a], cells[b], CultureInfo.CurrentCulture, CompareOptions.IgnoreCase);
        }

        private static bool All(string[] cells, Func<int, bool> test)
        {
            for (int i = 0; i < cells.Length; i++) if (cells[i].Length > 0 && !test(i)) return false;
            return true;
        }

        // Also takes a currency sign that is not the one of the region, such as a peso sign on
        // a computer set to English (United States), and a percent sign.
        private static bool TryNumber(string text, out decimal value)
        {
            string plain = new string(text.Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.CurrencySymbol).ToArray()).Trim().TrimEnd('%');
            return decimal.TryParse(plain, NumberStyles.Currency, CultureInfo.CurrentCulture, out value);
        }
    }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A drop-down field. Items, DataSource, SelectedIndex and the rest work as they do on a
    /// stock ComboBox, except that by default the user picks from the list and cannot type.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedIndexChanged"), DefaultProperty("Items"), DefaultBindingProperty("SelectedValue")]
    [Description("A drop-down field with a built-in label, hint and error.")]
    public class SashComboBox : SashField
    {
        private readonly ThemedCombo _box;

        /// <summary>Creates an empty drop-down.</summary>
        public SashComboBox() : this(new ThemedCombo()) { }

        private SashComboBox(ThemedCombo box) : base(box)
        {
            _box = box;
            // The designer turns this on for every stock ComboBox. With it off, a list bound to a
            // table cannot be cleared: SelectedIndex = -1 jumps to the first row.
            _box.FormattingEnabled = true;
            _box.SelectedIndexChanged += (s, e) =>
            {
                ClearRefusal(); // Picking from the list does not raise TextChanged.
                SelectedIndexChanged?.Invoke(this, e);
            };
            _box.SelectedValueChanged += (s, e) => SelectedValueChanged?.Invoke(this, e);
            _box.SelectionChangeCommitted += (s, e) => SelectionChangeCommitted?.Invoke(this, e);
            Arrange();
        }

        /// <summary>Raised when another item is selected, by the user or by code.</summary>
        [Category("Behavior")]
        public event EventHandler SelectedIndexChanged;

        /// <summary>Raised when <see cref="SelectedValue"/> changes.</summary>
        [Category("Behavior")]
        public event EventHandler SelectedValueChanged;

        /// <summary>Raised only when the user picks an item.</summary>
        [Category("Behavior")]
        public event EventHandler SelectionChangeCommitted;

        /// <summary>The choices.</summary>
        [Category("Data"), Localizable(true), MergableProperty(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(UITypeEditor))]
        public ComboBox.ObjectCollection Items { get { return _box.Items; } }

        /// <summary>A list or table to take the choices from.</summary>
        [Category("Data"), DefaultValue(null), RefreshProperties(RefreshProperties.Repaint)]
        [AttributeProvider(typeof(IListSource))]
        public object DataSource
        {
            get { return _box.DataSource; }
            set { _box.DataSource = value; }
        }

        /// <summary>The column of <see cref="DataSource"/> to show.</summary>
        [Category("Data"), DefaultValue("")]
        public string DisplayMember
        {
            get { return _box.DisplayMember; }
            set { _box.DisplayMember = value; }
        }

        /// <summary>The column of <see cref="DataSource"/> to return as <see cref="SelectedValue"/>.</summary>
        [Category("Data"), DefaultValue("")]
        public string ValueMember
        {
            get { return _box.ValueMember; }
            set { _box.ValueMember = value; }
        }

        /// <summary>The position of the selected item, or -1.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get { return _box.SelectedIndex; }
            set { _box.SelectedIndex = value; }
        }

        /// <summary>The selected item, or null.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Bindable(true)]
        public object SelectedItem
        {
            get { return _box.SelectedItem; }
            set { _box.SelectedItem = value; }
        }

        /// <summary>The <see cref="ValueMember"/> of the selected item, or null.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Bindable(true)]
        public object SelectedValue
        {
            get { return _box.SelectedValue; }
            set { _box.SelectedValue = value; }
        }

        /// <summary>DropDownList to pick only, DropDown to also allow typing. Simple is not supported.</summary>
        [Category("Appearance"), DefaultValue(ComboBoxStyle.DropDownList)]
        [Description("DropDownList to pick only, DropDown to also allow typing.")]
        public ComboBoxStyle DropDownStyle
        {
            get { return _box.DropDownStyle; }
            set
            {
                if (value == ComboBoxStyle.Simple) throw new NotSupportedException("SashComboBox does not support the Simple style.");
                _box.DropDownStyle = value;
                Arrange();
            }
        }

        /// <summary>The stock combo box inside, for anything not exposed here.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ComboBox InnerComboBox { get { return _box; } }

        /// <summary>Selects nothing and removes the error. The choices stay.</summary>
        public override void Clear()
        {
            SelectedIndex = -1;
            base.Clear();
        }

        /// <summary>The words shown for an item, which are not always its ToString.</summary>
        public string GetItemText(object item) { return _box.GetItemText(item); }

        private protected override void PlaceInner(Rectangle field, int right)
        {
            if (_box == null) return; // Still inside the base constructor.
            int left = field.X + (DropDownStyle == ComboBoxStyle.DropDown ? SashDraw.Px(this, 7) : Rim);
            _box.Fit(field.Height + 1 - 2 * Rim);
            _box.SetBounds(left, field.Y + Rim, Math.Max(1, field.Right + 1 - Rim - left), _box.Height);
        }

        /// <summary>A stock combo box that paints its own face, arrow and rows.</summary>
        private sealed class ThemedCombo : ComboBox
        {
            private const int CB_SETITEMHEIGHT = 0x153, WM_SETFONT = 0x30, EM_SETMARGINS = 0xD3;
            private const int WM_CTLCOLOREDIT = 0x133, WM_CTLCOLORSTATIC = 0x138;
            private const uint SWP_NOZORDER_NOACTIVATE = 0x14;

            private IntPtr _brush, _font;
            private Color _brushColor;

            public ThemedCombo()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                DrawMode = DrawMode.OwnerDrawFixed;
                DropDownStyle = ComboBoxStyle.DropDownList;
                // Set once here. Setting it later, as DropDownHeight does, rebuilds the native
                // control, and OnDropDown is no time for that.
                IntegralHeight = false;
            }

            private int RowHeight { get { return Font.Height + SashDraw.Px(this, 10); } }

            /// <summary>Windows works out the height from the item height, plus 6 for the frame.</summary>
            public void Fit(int height)
            {
                if (ItemHeight != height - 6) ItemHeight = Math.Max(1, height - 6);
                SetRowHeight();
                FitEdit();
            }

            // With DropDown, Windows puts an edit window on the face. WinForms gives it no font
            // and no background when a control paints itself, so both are done here.
            private void FitEdit()
            {
                if (!IsHandleCreated || DropDownStyle != ComboBoxStyle.DropDown) return;
                IntPtr edit = FindWindowEx(Handle, IntPtr.Zero, "Edit", null);
                if (edit == IntPtr.Zero) return;
                IntPtr old = _font;
                _font = Font.ToHfont();
                SendMessage(edit, WM_SETFONT, _font, (IntPtr)1);
                if (old != IntPtr.Zero) DeleteObject(old);
                SendMessage(edit, EM_SETMARGINS, (IntPtr)3, IntPtr.Zero);
                int height = Math.Min(Height, Font.Height);
                SetWindowPos(edit, IntPtr.Zero, 4, (Height - height) / 2, Math.Max(1, Width - Height - 4), height, SWP_NOZORDER_NOACTIVATE);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                FitEdit();
            }

            protected override void OnFontChanged(EventArgs e)
            {
                base.OnFontChanged(e);
                FitEdit();
            }

            protected override void OnBackColorChanged(EventArgs e)
            {
                base.OnBackColorChanged(e);
                Invalidate(true); // The edit window too.
            }

            protected override void OnForeColorChanged(EventArgs e)
            {
                base.OnForeColorChanged(e);
                Invalidate(true);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_CTLCOLOREDIT || m.Msg == WM_CTLCOLORSTATIC)
                {
                    if (_brush == IntPtr.Zero || _brushColor != BackColor)
                    {
                        FreeBrush();
                        _brushColor = BackColor;
                        _brush = CreateSolidBrush(ColorTranslator.ToWin32(BackColor));
                    }
                    SetTextColor(m.WParam, ColorTranslator.ToWin32(ForeColor));
                    SetBkColor(m.WParam, ColorTranslator.ToWin32(BackColor));
                    m.Result = _brush;
                    return;
                }
                base.WndProc(ref m);
            }

            private void FreeBrush()
            {
                if (_brush != IntPtr.Zero) DeleteObject(_brush);
                _brush = IntPtr.Zero;
            }

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                FreeBrush();
                if (_font != IntPtr.Zero) DeleteObject(_font);
                _font = IntPtr.Zero;
            }

            // The list is a window of its own, with its own scroll bar.
            private void DarkList()
            {
                var info = new ComboInfo { Size = Marshal.SizeOf(typeof(ComboInfo)) };
                if (GetComboBoxInfo(Handle, ref info)) SashNative.DarkScrollBars(info.List);
            }

            // Rows in the list are taller than the face, which has to fit inside the field.
            private void SetRowHeight()
            {
                if (IsHandleCreated) SendMessage(Handle, CB_SETITEMHEIGHT, IntPtr.Zero, (IntPtr)RowHeight);
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                DarkList();
                SetRowHeight();
                FitEdit();
            }

            protected override void OnDropDown(EventArgs e)
            {
                DarkList(); // The theme may have changed since.
                SetRowHeight();
                DropDownHeight = RowHeight * Math.Max(1, Math.Min(Items.Count, MaxDropDownItems)) + 2;
                base.OnDropDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                int arrow = Height;
                if (DropDownStyle == ComboBoxStyle.DropDownList)
                    SashDraw.Label(e.Graphics, this, GetItemText(SelectedItem), new Rectangle(0, 0, Width - arrow, Height), ForeColor);

                float unit = SashDraw.Px(this, 100) / 100f;
                float x = Width - arrow / 2f, y = Height / 2f;
                SmoothingMode previous = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Enabled ? SashTheme.Current.InkMuted : ForeColor, 1.6f * unit) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    e.Graphics.DrawLines(pen, new[] { new PointF(x - 4.5f * unit, y - 2 * unit), new PointF(x, y + 2.5f * unit), new PointF(x + 4.5f * unit, y - 2 * unit) });
                e.Graphics.SmoothingMode = previous;
            }

            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                bool face = (e.State & DrawItemState.ComboBoxEdit) != 0;
                if (face)
                {
                    Invalidate(); // OnPaint draws the face.
                    return;
                }
                if (e.Index < 0) return;
                SashDraw.ListRow(e.Graphics, this, GetItemText(Items[e.Index]), e.Bounds, (e.State & DrawItemState.Selected) != 0);
            }

            protected override void OnSelectedIndexChanged(EventArgs e)
            {
                Invalidate();
                base.OnSelectedIndexChanged(e);
            }

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

            [StructLayout(LayoutKind.Sequential)]
            private struct ComboInfo
            {
                public int Size, ItemLeft, ItemTop, ItemRight, ItemBottom, ButtonLeft, ButtonTop, ButtonRight, ButtonBottom, State;
                public IntPtr Combo, Item, List;
            }

            [DllImport("user32.dll")]
            private static extern bool GetComboBoxInfo(IntPtr combo, ref ComboInfo info);

            [DllImport("user32.dll")]
            private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

            [DllImport("gdi32.dll")]
            private static extern IntPtr CreateSolidBrush(int color);

            [DllImport("gdi32.dll")]
            private static extern bool DeleteObject(IntPtr handle);

            [DllImport("gdi32.dll")]
            private static extern int SetTextColor(IntPtr dc, int color);

            [DllImport("gdi32.dll")]
            private static extern int SetBkColor(IntPtr dc, int color);
        }
    }
}

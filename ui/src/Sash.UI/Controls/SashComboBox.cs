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
            _box.SelectedIndexChanged += (s, e) => SelectedIndexChanged?.Invoke(this, e);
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

        private protected override void PlaceInner(Rectangle field, int right)
        {
            if (_box == null) return; // Still inside the base constructor.
            int left = field.X + (DropDownStyle == ComboBoxStyle.DropDown ? SashDraw.Px(this, 7) : 3);
            _box.Fit(field.Height - 5);
            _box.SetBounds(left, field.Y + 3, Math.Max(1, field.Right - 2 - left), _box.Height);
        }

        /// <summary>A stock combo box that paints its own face, arrow and rows.</summary>
        private sealed class ThemedCombo : ComboBox
        {
            private const int CB_SETITEMHEIGHT = 0x153;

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
            }

            // Rows in the list are taller than the face, which has to fit inside the field.
            private void SetRowHeight()
            {
                if (IsHandleCreated) SendMessage(Handle, CB_SETITEMHEIGHT, IntPtr.Zero, (IntPtr)RowHeight);
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                SetRowHeight();
            }

            protected override void OnDropDown(EventArgs e)
            {
                SetRowHeight();
                DropDownHeight = RowHeight * Math.Max(1, Math.Min(Items.Count, MaxDropDownItems)) + 2;
                base.OnDropDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                int arrow = Height;
                if (DropDownStyle == ComboBoxStyle.DropDownList)
                    DrawLabel(e.Graphics, GetItemText(SelectedItem),
                        new Rectangle(0, 0, Width - arrow, Height), SashDraw.Px(this, 8), ForeColor);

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
                SashTheme t = SashTheme.Current;
                bool picked = (e.State & DrawItemState.Selected) != 0;
                using (var brush = new SolidBrush(picked ? t.Accent : t.Surface)) e.Graphics.FillRectangle(brush, e.Bounds);
                DrawLabel(e.Graphics, GetItemText(Items[e.Index]), e.Bounds, SashDraw.Px(this, 8), picked ? t.OnAccent : t.Ink);
            }

            private void DrawLabel(Graphics g, string text, Rectangle area, int indent, Color ink)
            {
                area.X += indent;
                area.Width = Math.Max(0, area.Width - indent);
                TextRenderer.DrawText(g, text, Font, area, ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            protected override void OnSelectedIndexChanged(EventArgs e)
            {
                Invalidate();
                base.OnSelectedIndexChanged(e);
            }

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        }
    }
}

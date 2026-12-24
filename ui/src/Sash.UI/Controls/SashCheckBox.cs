using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>A check box. It is a real <see cref="CheckBox"/>, so data binding and mnemonics work as usual.</summary>
    [ToolboxItem(true)]
    [Description("A themed check box.")]
    public class SashCheckBox : CheckBox
    {
        private bool _hovered;

        /// <summary>Creates an unticked box.</summary>
        public SashCheckBox()
        {
            SetStyle(ToggleDraw.Styles, true);
            SetStyle(ControlStyles.Opaque, false);
            base.BackColor = Color.Transparent;
            AutoSize = true;
        }

        /// <summary>Sizes the control to its text.</summary>
        [DefaultValue(true)]
        public override bool AutoSize { get { return base.AutoSize; } set { base.AutoSize = value; } }

        /// <summary>Not used. The theme decides the colours.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get { return base.BackColor; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FlatStyle FlatStyle { get { return base.FlatStyle; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FlatButtonAppearance FlatAppearance { get { return base.FlatAppearance; } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new Appearance Appearance { get { return base.Appearance; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool UseVisualStyleBackColor { get { return false; } set { } }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposed) { return ToggleDraw.Measure(this, MaximumSize.Width); }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            ToggleDraw.Paint(e.Graphics, this, CheckState, false, _hovered, Focused && ShowFocusCues,
                UseMnemonic, ShowKeyboardCues);
        }

        /// <inheritdoc />
        protected override void OnMouseEnter(EventArgs eventargs) { _hovered = true; base.OnMouseEnter(eventargs); Invalidate(); }
        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs eventargs) { _hovered = false; base.OnMouseLeave(eventargs); Invalidate(); }
        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }

    /// <summary>
    /// One choice of several. It is a real <see cref="RadioButton"/>: the ones in the same
    /// container form a group, and the arrow keys move between them.
    /// </summary>
    [ToolboxItem(true)]
    [Description("A themed radio button.")]
    public class SashRadioButton : RadioButton
    {
        private bool _hovered;

        /// <summary>Creates an unselected choice.</summary>
        public SashRadioButton()
        {
            SetStyle(ToggleDraw.Styles, true);
            SetStyle(ControlStyles.Opaque, false);
            base.BackColor = Color.Transparent;
            AutoSize = true;
        }

        /// <summary>Sizes the control to its text.</summary>
        [DefaultValue(true)]
        public override bool AutoSize { get { return base.AutoSize; } set { base.AutoSize = value; } }

        /// <summary>Not used. The theme decides the colours.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get { return base.BackColor; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FlatStyle FlatStyle { get { return base.FlatStyle; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FlatButtonAppearance FlatAppearance { get { return base.FlatAppearance; } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new Appearance Appearance { get { return base.Appearance; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool UseVisualStyleBackColor { get { return false; } set { } }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposed) { return ToggleDraw.Measure(this, MaximumSize.Width); }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            ToggleDraw.Paint(e.Graphics, this, Checked ? CheckState.Checked : CheckState.Unchecked, true, _hovered,
                Focused && ShowFocusCues, UseMnemonic, ShowKeyboardCues);
        }

        /// <inheritdoc />
        protected override void OnMouseEnter(EventArgs eventargs) { _hovered = true; base.OnMouseEnter(eventargs); Invalidate(); }
        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs eventargs) { _hovered = false; base.OnMouseLeave(eventargs); Invalidate(); }
        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }

    /// <summary>The mark, label and focus ring that a check box, a radio button and a list share.</summary>
    internal static class ToggleDraw
    {
        public const ControlStyles Styles = ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor;

        private const TextFormatFlags Wrap = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak;

        private static int MarkSize(Control c) { return SashDraw.Px(c, 18); }
        private static int Indent(Control c) { return MarkSize(c) + SashDraw.Px(c, 2 + 8); }

        public static Size Measure(ButtonBase c, int maximumWidth)
        {
            int room = maximumWidth > 0 ? Math.Max(1, maximumWidth - Indent(c) - SashDraw.Px(c, 4)) : int.MaxValue;
            Size text = TextRenderer.MeasureText(c.Text, c.Font, new Size(room, int.MaxValue), Wrap | (c.UseMnemonic ? 0 : TextFormatFlags.NoPrefix));
            // 24 is the smallest target WCAG 2.2 allows.
            return new Size(Indent(c) + text.Width + SashDraw.Px(c, 4), Math.Max(text.Height + SashDraw.Px(c, 4), SashDraw.Px(c, 24)));
        }

        public static void Paint(Graphics g, ButtonBase c, CheckState state, bool round, bool hovered, bool ring, bool mnemonic, bool cues)
        {
            SashTheme t = SashTheme.Current;
            bool rtl = c.RightToLeft == RightToLeft.Yes;
            int size = MarkSize(c), indent = Indent(c), edge = SashDraw.Px(c, 2);
            // Beside the first line of a label that runs over several.
            Size text = TextRenderer.MeasureText(g, c.Text, c.Font, new Size(Math.Max(1, c.Width - indent), int.MaxValue), Wrap);
            int top = (c.Height - Math.Min(c.Height, text.Height)) / 2;
            int markTop = text.Height > c.Font.Height * 3 / 2 ? top + (c.Font.Height - size) / 2 : (c.Height - size) / 2;
            Mark(g, c, new Rectangle(rtl ? c.Width - edge - size : edge, Math.Max(0, markTop), size, size), state, round, hovered, c.Enabled);

            var area = new Rectangle(rtl ? 0 : indent, top, Math.Max(1, c.Width - indent), c.Height - top);
            TextFormatFlags flags = Wrap | (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left);
            if (!mnemonic) flags |= TextFormatFlags.NoPrefix;
            else if (!cues) flags |= TextFormatFlags.HidePrefix;
            TextRenderer.DrawText(g, c.Text, c.Font, area, c.Enabled ? t.Ink : t.DisabledInk, flags);

            if (ring)
                SashDraw.Box(g, new Rectangle(1, 1, c.Width - 3, c.Height - 3), SashDraw.Px(c, Math.Max(t.CornerRadius - 2, 0)),
                    Color.Transparent, t.OutlineFocus, SashDraw.Px(c, 1.5f));
        }

        public static void Mark(Graphics g, Control c, Rectangle r, CheckState state, bool round, bool hovered, bool enabled)
        {
            SashTheme t = SashTheme.Current;
            bool on = state != CheckState.Unchecked;
            Color fill = !enabled ? t.Disabled : on ? t.Accent : hovered ? t.AccentSubtle : t.Surface;
            // The outline is held to 3:1 even where the accent is too pale to be.
            Color line = !enabled ? t.DisabledInk : on ? t.OutlineFocus : t.Outline;
            Color ink = enabled ? t.OnAccent : t.DisabledInk;
            var box = new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1);
            SashDraw.Box(g, box, round ? r.Width : SashDraw.Px(c, Math.Min(t.CornerRadius, 4)), fill, line, SashDraw.Px(c, 1));
            if (!on) return;

            SmoothingMode previous = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = box.Width / 24f;
            if (round)
                using (var brush = new SolidBrush(ink)) g.FillEllipse(brush, r.X + 7.5f * u, r.Y + 7.5f * u, 9 * u, 9 * u);
            else
                using (var pen = new Pen(ink, 3 * u) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    if (state == CheckState.Indeterminate) g.DrawLine(pen, r.X + 7 * u, r.Y + 12 * u, r.X + 17 * u, r.Y + 12 * u);
                    else g.DrawLines(pen, new[] { new PointF(r.X + 6 * u, r.Y + 12.5f * u), new PointF(r.X + 10.5f * u, r.Y + 17 * u), new PointF(r.X + 18.5f * u, r.Y + 7.5f * u) });
                }
            g.SmoothingMode = previous;
        }
    }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>A rounded panel with an optional title. Docked children stay below the title.</summary>
    [ToolboxItem(true)]
    [Description("A rounded, themed panel with an optional title.")]
    public class SashCard : Panel, ISashThemed
    {
        private string _title = "";

        /// <summary>Creates an untitled card.</summary>
        public SashCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            Padding = new Padding(16);
            ApplyTheme();
        }

        /// <summary>The heading. Leave empty for none.</summary>
        [Category("Sash"), DefaultValue(""), Localizable(true)]
        [Description("The heading. Leave empty for none.")]
        public string Title
        {
            get { return _title; }
            set
            {
                _title = value ?? "";
                AccessibleName = _title.Length == 0 ? null : _title;
                PerformLayout();
                Invalidate();
            }
        }

        /// <summary>Comes from the theme, so it is not saved by the designer.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get { return base.BackColor; } set { base.BackColor = value; } }

        /// <summary>Comes from the theme, so it is not saved by the designer.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color ForeColor { get { return base.ForeColor; } set { base.ForeColor = value; } }

        /// <inheritdoc />
        public void ApplyTheme()
        {
            BackColor = SashTheme.Current.Surface;
            ForeColor = SashTheme.Current.Ink;
        }

        private int TitleHeight { get { return _title.Length == 0 ? 0 : Font.Height + SashDraw.Px(this, 10); } }

        /// <inheritdoc />
        public override Rectangle DisplayRectangle
        {
            get
            {
                Rectangle r = base.DisplayRectangle;
                int top = TitleHeight;
                return new Rectangle(r.X, r.Y + top, r.Width, Math.Max(0, r.Height - top));
            }
        }

        /// <inheritdoc />
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent == null ? SashTheme.Current.Page : Parent.BackColor);
            SashDraw.Box(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1),
                SashDraw.Px(this, SashTheme.Current.CornerRadius), BackColor, SashTheme.Current.SurfaceBorder);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            if (_title.Length > 0)
            {
                var area = new Rectangle(Padding.Left, Padding.Top,
                    Math.Max(0, Width - Padding.Horizontal), Font.Height + 2);
                using (var bold = new Font(Font, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, _title, bold, area, ForeColor,
                        TextFormatFlags.Left | TextFormatFlags.NoPadding |
                        TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
            base.OnPaint(e);
        }

        /// <inheritdoc />
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            PerformLayout();
            Invalidate();
        }
    }
}

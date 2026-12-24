using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>What a button is for, which decides how it is painted.</summary>
    public enum SashButtonVariant
    {
        /// <summary>The main action. Filled with the accent.</summary>
        Primary,
        /// <summary>A supporting action. Outlined.</summary>
        Secondary,
        /// <summary>Deletes or discards. Filled with the danger colour.</summary>
        Destructive,
        /// <summary>A low-weight action. Text only until hovered.</summary>
        Quiet,
        /// <summary>Deletes or discards, where a filled button would shout. Outlined until hovered.</summary>
        DestructiveOutline
    }

    /// <summary>
    /// A flat button. It is a real <see cref="Button"/>, so DialogResult, AcceptButton,
    /// mnemonics and screen readers work as usual.
    /// </summary>
    [ToolboxItem(true)]
    [Description("A flat, themed button.")]
    public class SashButton : Button
    {
        private SashButtonVariant _variant = SashButtonVariant.Primary;
        private Color _accentOverride = Color.Empty;
        private bool _tintImage;
        private bool _hovered;
        private bool _pressed;

        /// <summary>Creates a primary button.</summary>
        public SashButton()
        {
            // ButtonBase is opaque by default, which would leave the corners unpainted.
            SetStyle(ControlStyles.Opaque, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            base.FlatStyle = FlatStyle.Flat;
            base.FlatAppearance.BorderSize = 0;
            base.BackColor = Color.Transparent;
        }

        /// <summary>Not used. The variant decides how the button is painted.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FlatStyle FlatStyle { get { return base.FlatStyle; } set { } }

        /// <summary>Not used. The variant decides how the button is painted.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FlatButtonAppearance FlatAppearance { get { return base.FlatAppearance; } }

        /// <summary>Not used. See <see cref="Variant"/> and <see cref="AccentOverride"/>.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override Color BackColor { get { return base.BackColor; } set { } }

        /// <summary>Not used.</summary>
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool UseVisualStyleBackColor { get { return false; } set { } }

        /// <summary>
        /// Paints <see cref="ButtonBase.Image"/> in the label colour, keeping only its shape. For
        /// single-colour icons, so one icon works on every variant and theme.
        /// </summary>
        [Category("Sash"), DefaultValue(false)]
        [Description("Paints the image in the label colour. For single-colour icons.")]
        public bool TintImage
        {
            get { return _tintImage; }
            set { _tintImage = value; Invalidate(); }
        }

        /// <inheritdoc />
        protected override Size DefaultSize { get { return new Size(120, 40); } }

        /// <summary>What the button is for.</summary>
        [Category("Sash"), DefaultValue(SashButtonVariant.Primary)]
        [Description("What the button is for, which decides how it is painted.")]
        public SashButtonVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
        }

        /// <summary>
        /// Replaces the fill of this one Primary or Destructive button. The label colour is
        /// then chosen by contrast, so it stays at 4.5:1 or better.
        /// </summary>
        [Category("Sash"), DefaultValue(typeof(Color), "")]
        [Description("Replaces the fill of this one button.")]
        public Color AccentOverride
        {
            get { return _accentOverride; }
            set { _accentOverride = value; Invalidate(); }
        }

        // The user's own colours win in high contrast mode.
        private bool HasOverride
        {
            get { return !_accentOverride.IsEmpty && !SashTheme.IsHighContrast(); }
        }

        private bool IsFilled
        {
            get { return _variant == SashButtonVariant.Primary || _variant == SashButtonVariant.Destructive; }
        }

        /// <summary>The fill as painted now. Transparent for a resting Quiet button.</summary>
        [Browsable(false)]
        public Color CurrentFill
        {
            get
            {
                SashTheme t = SashTheme.Current;
                if (!Enabled) return _variant == SashButtonVariant.Quiet ? Color.Transparent : t.Disabled;
                if (_variant == SashButtonVariant.DestructiveOutline)
                    return _pressed ? t.DangerPressed : _hovered ? t.DangerHover : t.Surface;
                if (!IsFilled)
                {
                    if (_hovered || _pressed) return t.AccentSubtle;
                    return _variant == SashButtonVariant.Secondary ? t.Surface : Color.Transparent;
                }
                if (HasOverride) return OverrideFill();
                bool danger = _variant == SashButtonVariant.Destructive;
                if (_pressed) return danger ? t.DangerPressed : t.AccentPressed;
                if (_hovered) return danger ? t.DangerHover : t.AccentHover;
                return danger ? t.Danger : t.Accent;
            }
        }

        /// <summary>The label colour as painted now.</summary>
        [Browsable(false)]
        public Color CurrentInk
        {
            get
            {
                SashTheme t = SashTheme.Current;
                if (!Enabled) return t.DisabledInk;
                if (_variant == SashButtonVariant.DestructiveOutline) return _pressed || _hovered ? t.OnDanger : t.Danger;
                if (!IsFilled) return t.Ink;
                if (HasOverride) return OverrideInk();
                return _variant == SashButtonVariant.Destructive ? t.OnDanger : t.OnAccent;
            }
        }

        private Color OverrideInk()
        {
            SashTheme t = SashTheme.Current;
            return SashContrast.BestTextOn(_accentOverride, t.OnAccent, t.Ink);
        }

        private Color OverrideFill()
        {
            return SashContrast.Away(_accentOverride, OverrideInk(), _pressed ? 0.2 : _hovered ? 0.1 : 0);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color ink = CurrentInk;
            Color line = !Enabled ? Color.Transparent
                : _variant == SashButtonVariant.Secondary ? t.Outline
                : _variant == SashButtonVariant.DestructiveOutline ? t.Danger : Color.Transparent;

            int radius = SashDraw.Px(this, t.CornerRadius);
            SashDraw.Box(e.Graphics, bounds, radius, CurrentFill, line);
            Rectangle textArea = PaintImage(e.Graphics, bounds, ink);

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            if (!UseMnemonic) flags |= TextFormatFlags.NoPrefix;
            else if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(e.Graphics, Text, Font, textArea, ink, flags);

            // The label colour already contrasts with the fill, so the ring does too.
            if (Focused && ShowFocusCues)
                SashDraw.Box(e.Graphics, Rectangle.Inflate(bounds, -SashDraw.Px(this, 3), -SashDraw.Px(this, 3)),
                    Math.Max(radius - 2, 0), Color.Transparent, ink, SashDraw.Px(this, 1.5f));
        }

        // Centres the image and label as one group, and returns what is left for the label.
        private Rectangle PaintImage(Graphics g, Rectangle bounds, Color ink)
        {
            Image image = Image;
            if (image == null) return bounds;

            Size size = image.Size;
            int gap = 0;
            int label = 0;
            if (Text.Length > 0)
            {
                gap = SashDraw.Px(this, 8);
                label = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.SingleLine).Width;
            }
            label = Math.Max(0, Math.Min(label, bounds.Width - size.Width - gap - SashDraw.Px(this, 8)));
            int left = bounds.X + (bounds.Width - size.Width - gap - label) / 2;
            bool imageLast = (TextImageRelation == TextImageRelation.TextBeforeImage) != (RightToLeft == RightToLeft.Yes);
            var target = new Rectangle(imageLast ? left + label + gap : left,
                bounds.Y + (bounds.Height - size.Height + 1) / 2, size.Width, size.Height);

            if (_tintImage) DrawTinted(g, image, target, ink);
            else if (Enabled) g.DrawImage(image, target);
            else ControlPaint.DrawImageDisabled(g, image, target.X, target.Y, CurrentFill);

            return new Rectangle(imageLast ? left : left + size.Width + gap, bounds.Y, label, bounds.Height);
        }

        private static void DrawTinted(Graphics g, Image image, Rectangle target, Color ink)
        {
            var matrix = new ColorMatrix(new[]
            {
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new[] { ink.R / 255f, ink.G / 255f, ink.B / 255f, 0, 1 }
            });
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix);
                g.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        /// <inheritdoc />
        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = _pressed = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            _pressed = mevent.Button == MouseButtons.Left;
            base.OnMouseDown(mevent);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            base.OnMouseUp(mevent);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs kevent)
        {
            // Space holds a button down as the mouse does, so it should look held down too.
            if (kevent.KeyData == Keys.Space) { _pressed = true; Invalidate(); }
            base.OnKeyDown(kevent);
        }

        /// <inheritdoc />
        protected override void OnKeyUp(KeyEventArgs kevent)
        {
            _pressed = false;
            base.OnKeyUp(kevent);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnLostFocus(EventArgs e)
        {
            _pressed = false;
            base.OnLostFocus(e);
            Invalidate();
        }

        /// <inheritdoc />
        protected override void OnEnabledChanged(EventArgs e)
        {
            _hovered = _pressed = false;
            base.OnEnabledChanged(e);
            Invalidate();
        }
    }
}

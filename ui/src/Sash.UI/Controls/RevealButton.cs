using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>The eye inside a password field. Drawn as vectors, so it needs no icon font.</summary>
    internal sealed class RevealButton : Button
    {
        private bool _hovered;
        private bool _revealed;

        public RevealButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Revealed = false;
        }

        /// <summary>The icon and the name both say what a click will do next.</summary>
        public bool Revealed
        {
            get { return _revealed; }
            set
            {
                _revealed = value;
                AccessibleName = value ? "Hide password" : "Show password";
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            Graphics g = e.Graphics;
            bool lit = _hovered && Enabled;
            Color fill = lit ? t.AccentSubtle : BackColor;
            Color ink = !Enabled ? t.DisabledInk : lit ? t.Ink : t.InkMuted;
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);

            g.Clear(BackColor);
            SashDraw.Box(g, bounds, SashDraw.Px(this, Math.Max(t.CornerRadius - 2, 0)), fill,
                Focused && ShowFocusCues ? t.OutlineFocus : Color.Transparent, 2f);

            // The icon is drawn on a 24 unit grid and scaled to the button.
            float scale = Math.Min(Width, Height) * 0.72f / 24f;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform((Width - 24 * scale) / 2f, (Height - 24 * scale) / 2f);
            g.ScaleTransform(scale, scale);
            using (var eye = new GraphicsPath())
            using (var pen = new Pen(ink, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var gap = new Pen(fill, 6f))
            {
                eye.AddBezier(2, 12, 5, 7, 8.5f, 5, 12, 5);
                eye.AddBezier(12, 5, 15.5f, 5, 19, 7, 22, 12);
                eye.AddBezier(22, 12, 19, 17, 15.5f, 19, 12, 19);
                eye.AddBezier(12, 19, 8.5f, 19, 5, 17, 2, 12);
                eye.CloseFigure();
                g.DrawPath(pen, eye);
                g.DrawEllipse(pen, 9, 9, 6, 6);
                if (_revealed)
                {
                    g.DrawLine(gap, 4, 4, 20, 20);
                    g.DrawLine(pen, 4, 4, 20, 20);
                }
            }
            g.Restore(saved);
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

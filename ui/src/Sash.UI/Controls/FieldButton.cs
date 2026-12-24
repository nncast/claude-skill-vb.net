using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    internal enum Glyph { Eye, EyeOff, Minus, Plus, Calendar, Clock, Left, Right, FarLeft, FarRight, Cross }

    /// <summary>A small icon button inside a field or calendar. Drawn as vectors, so it needs no icon font.</summary>
    internal sealed class FieldButton : Button
    {
        private bool _hovered;
        private Glyph _glyph;

        public FieldButton(Glyph glyph)
        {
            _glyph = glyph;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public Glyph Glyph
        {
            get { return _glyph; }
            set { _glyph = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            SashTheme t = SashTheme.Current;
            Graphics g = e.Graphics;
            bool lit = _hovered && Enabled;
            Color fill = lit ? t.AccentSubtle : BackColor;
            Color ink = !Enabled ? t.DisabledInk : lit ? t.Ink : t.InkMuted;

            g.Clear(BackColor);
            SashDraw.Box(g, new Rectangle(0, 0, Width - 1, Height - 1),
                SashDraw.Px(this, Math.Max(t.CornerRadius - 2, 0)), fill,
                Focused && ShowFocusCues ? t.OutlineFocus : Color.Transparent, 2f);

            // Icons are drawn on a 24 unit grid and scaled to the button.
            float scale = Math.Min(Width, Height) * 0.72f / 24f;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform((Width - 24 * scale) / 2f, (Height - 24 * scale) / 2f);
            g.ScaleTransform(scale, scale);
            using (var pen = new Pen(ink, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                Draw(g, pen, fill);
            g.Restore(saved);
        }

        private void Draw(Graphics g, Pen pen, Color fill)
        {
            switch (_glyph)
            {
                case Glyph.Eye:
                case Glyph.EyeOff:
                    using (var eye = new GraphicsPath())
                    {
                        eye.AddBezier(2, 12, 5, 7, 8.5f, 5, 12, 5);
                        eye.AddBezier(12, 5, 15.5f, 5, 19, 7, 22, 12);
                        eye.AddBezier(22, 12, 19, 17, 15.5f, 19, 12, 19);
                        eye.AddBezier(12, 19, 8.5f, 19, 5, 17, 2, 12);
                        eye.CloseFigure();
                        g.DrawPath(pen, eye);
                    }
                    g.DrawEllipse(pen, 9, 9, 6, 6);
                    if (_glyph == Glyph.EyeOff)
                    {
                        using (var gap = new Pen(fill, 6f)) g.DrawLine(gap, 4, 4, 20, 20);
                        g.DrawLine(pen, 4, 4, 20, 20);
                    }
                    break;
                case Glyph.Plus:
                    g.DrawLine(pen, 12, 5, 12, 19);
                    g.DrawLine(pen, 5, 12, 19, 12);
                    break;
                case Glyph.Minus:
                    g.DrawLine(pen, 5, 12, 19, 12);
                    break;
                case Glyph.Calendar:
                    using (GraphicsPath page = SashDraw.RoundedRect(new Rectangle(3, 5, 18, 16), 2)) g.DrawPath(pen, page);
                    g.DrawLine(pen, 3, 10, 21, 10);
                    g.DrawLine(pen, 8, 2, 8, 6);
                    g.DrawLine(pen, 16, 2, 16, 6);
                    break;
                case Glyph.Clock:
                    g.DrawEllipse(pen, 3, 3, 18, 18);
                    g.DrawLines(pen, new[] { new PointF(12, 7), new PointF(12, 12), new PointF(15.5f, 14) });
                    break;
                case Glyph.Cross:
                    g.DrawLine(pen, 6, 6, 18, 18);
                    g.DrawLine(pen, 18, 6, 6, 18);
                    break;
                case Glyph.Left: Chevron(g, pen, 9, 6); break;
                case Glyph.Right: Chevron(g, pen, 15, -6); break;
                case Glyph.FarLeft: Chevron(g, pen, 5, 6); Chevron(g, pen, 12, 6); break;
                case Glyph.FarRight: Chevron(g, pen, 19, -6); Chevron(g, pen, 12, -6); break;
            }
        }

        private static void Chevron(Graphics g, Pen pen, float tip, float depth)
        {
            g.DrawLines(pen, new[] { new PointF(tip + depth, 6), new PointF(tip, 12), new PointF(tip + depth, 18) });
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

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sash.UI.Theming
{
    internal static class SashDraw
    {
        /// <summary>Set by tests, which cannot change the scaling of the display.</summary>
        internal static int? FakeDpi;

        /// <summary>Converts a length designed at 96 DPI to the control's own DPI.</summary>
        public static int Px(Control control, float length)
        {
            return (int)Math.Round(length * (FakeDpi ?? Dpi(control)) / 96f);
        }

#if NETFRAMEWORK
        // On .NET Framework, Control.DeviceDpi stays at 96 unless the app opts in through its
        // config file, even when the app is DPI aware and its forms have scaled. Ask Windows.
        private static readonly int _systemDpi = SystemDpi();

        private static int Dpi(Control control)
        {
            if (!control.IsHandleCreated) return _systemDpi;
            try
            {
                int dpi = GetDpiForWindow(control.Handle);
                return dpi > 0 ? dpi : _systemDpi;
            }
            catch (EntryPointNotFoundException) // Before Windows 10 1607.
            {
                return _systemDpi;
            }
        }

        private static int SystemDpi()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return (int)Math.Round(g.DpiX);
        }

        [DllImport("user32.dll")]
        private static extern int GetDpiForWindow(IntPtr window);
#else
        private static int Dpi(Control control)
        {
            return control.DeviceDpi;
        }
#endif

        /// <summary>A rounded rectangle. A radius of 0 or less gives square corners.</summary>
        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Box(Graphics g, Rectangle r, int radius, Color fill, Color line, float width = 1f)
        {
            SmoothingMode previous = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedRect(r, radius))
            {
                if (fill.A > 0)
                    using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (line.A > 0)
                    using (var pen = new Pen(line, width)) g.DrawPath(pen, path);
            }
            g.SmoothingMode = previous;
        }

        /// <summary>
        /// A round badge that says what a message is about by its shape as well as its colour:
        /// a tick, an exclamation mark, a cross or an i. A question about something dangerous
        /// gets the exclamation mark, because nothing has failed yet.
        /// </summary>
        public static void Badge(Graphics g, Rectangle r, SashTone tone, bool asking = false)
        {
            SashTheme t = SashTheme.Current;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(r.Width / 24f, r.Height / 24f);
            using (var fill = new SolidBrush(tone == SashTone.Neutral ? t.OutlineFocus : t.ColorOf(tone))) g.FillEllipse(fill, 1, 1, 22, 22);
            using (var pen = new Pen(t.Surface, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var dot = new SolidBrush(t.Surface))
            {
                switch (asking && tone == SashTone.Danger ? SashTone.Warning : tone)
                {
                    case SashTone.Success:
                        g.DrawLines(pen, new[] { new PointF(7, 12.5f), new PointF(10.5f, 16), new PointF(17, 8.5f) });
                        break;
                    case SashTone.Danger:
                        g.DrawLine(pen, 8, 8, 16, 16);
                        g.DrawLine(pen, 16, 8, 8, 16);
                        break;
                    case SashTone.Warning:
                        g.DrawLine(pen, 12, 6.5f, 12, 13);
                        g.FillEllipse(dot, 10.5f, 15.8f, 3, 3);
                        break;
                    default:
                        g.FillEllipse(dot, 10.5f, 5.4f, 3, 3);
                        g.DrawLine(pen, 12, 11.5f, 12, 17.5f);
                        break;
                }
            }
            g.Restore(saved);
        }

        /// <summary>One row of a drop-down list.</summary>
        public static void ListRow(Graphics g, Control list, string text, Rectangle bounds, bool picked)
        {
            SashTheme t = SashTheme.Current;
            using (var brush = new SolidBrush(picked ? t.Accent : t.Surface)) g.FillRectangle(brush, bounds);
            Label(g, list, text, bounds, picked ? t.OnAccent : t.Ink);
        }

        /// <summary>One line of text, indented as it is in a drop-down and its list.</summary>
        public static void Label(Graphics g, Control owner, string text, Rectangle area, Color ink)
        {
            int indent = Px(owner, 8);
            area.X += indent;
            area.Width = Math.Max(0, area.Width - indent);
            TextRenderer.DrawText(g, text, owner.Font, area, ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}

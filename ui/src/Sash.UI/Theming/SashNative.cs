using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sash.UI.Theming
{
    /// <summary>
    /// The parts Windows draws itself: scroll bars and title bars. Older versions of Windows
    /// ignore these calls and keep their usual colours.
    /// </summary>
    internal static class SashNative
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20, DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        public static void DarkScrollBars(Control control)
        {
            if (control.IsHandleCreated) DarkScrollBars(control.Handle);
        }

        public static void DarkScrollBars(IntPtr window)
        {
            SetWindowTheme(window, SashTheme.Current.IsDark ? "DarkMode_Explorer" : null, null);
        }

        public static void DarkTitleBar(IntPtr window, bool dark)
        {
            SetAttribute(window, DWMWA_USE_IMMERSIVE_DARK_MODE, dark ? 1 : 0);
        }

        /// <summary>The small rounding Windows 11 gives menus. Square on Windows 10.</summary>
        public static void RoundCorners(IntPtr window)
        {
            SetAttribute(window, DWMWA_WINDOW_CORNER_PREFERENCE, 3);
        }

        private static void SetAttribute(IntPtr window, int attribute, int value)
        {
            try { DwmSetWindowAttribute(window, attribute, ref value, sizeof(int)); }
            catch (DllNotFoundException) { } // Some server editions have no DWM.
        }

        /// <summary>Draws the one pixel line around a window that has the border style.</summary>
        public static void Border(Control control, Color colour)
        {
            IntPtr dc = GetWindowDC(control.Handle);
            if (dc == IntPtr.Zero) return;
            try
            {
                using (Graphics g = Graphics.FromHdc(dc))
                using (var pen = new Pen(colour))
                    g.DrawRectangle(pen, 0, 0, control.Width - 1, control.Height - 1);
            }
            finally { ReleaseDC(control.Handle, dc); }
        }

        /// <summary>Repaints the border, which Invalidate leaves alone.</summary>
        public static void RedrawBorder(Control control)
        {
            const uint RDW_FRAME = 0x400, RDW_INVALIDATE = 1;
            if (control.IsHandleCreated) RedrawWindow(control.Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME | RDW_INVALIDATE);
        }

        /// <summary>Takes the horizontal scroll bar off a window that has nothing to scroll that way.</summary>
        public static void DropHorizontalScroll(IntPtr window)
        {
            const int GWL_STYLE = -16, WS_HSCROLL = 0x100000, SB_HORZ = 0;
            if ((GetWindowLong(window, GWL_STYLE) & WS_HSCROLL) != 0) ShowScrollBar(window, SB_HORZ, false);
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        private static extern bool ShowScrollBar(IntPtr window, int bar, bool show);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string app, string ids);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr window);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr window, IntPtr area, IntPtr region, uint flags);
    }
}

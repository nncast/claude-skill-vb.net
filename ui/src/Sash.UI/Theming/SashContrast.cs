using System;
using System.Drawing;

namespace Sash.UI.Theming
{
    /// <summary>WCAG 2.1 contrast maths.</summary>
    public static class SashContrast
    {
        /// <summary>Minimum for normal text (WCAG 2.1 AA, 1.4.3).</summary>
        public const double AaText = 4.5;

        /// <summary>Minimum for a control boundary or state indicator (AA, 1.4.11).</summary>
        public const double AaNonText = 3.0;

        /// <summary>
        /// Relative luminance, 0 (black) to 1 (white). Alpha is ignored, so composite a
        /// translucent colour over its background first.
        /// </summary>
        public static double RelativeLuminance(Color c)
        {
            return 0.2126 * Linearise(c.R) + 0.7152 * Linearise(c.G) + 0.0722 * Linearise(c.B);
        }

        private static double Linearise(byte value)
        {
            double channel = value / 255.0;
            return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        /// <summary>Contrast ratio, 1 (identical) to 21 (black on white). Order does not matter.</summary>
        public static double Ratio(Color a, Color b)
        {
            double la = RelativeLuminance(a);
            double lb = RelativeLuminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        /// <summary>True when the pair reaches the threshold. Not rounded: 4.499 fails 4.5.</summary>
        public static bool Meets(Color foreground, Color background, double threshold)
        {
            return Ratio(foreground, background) >= threshold;
        }

        /// <summary>
        /// The better of two text colours on a background. If neither reaches 4.5:1, returns
        /// black or white, one of which always does.
        /// </summary>
        public static Color BestTextOn(Color background, Color first, Color second)
        {
            Color best = Better(background, first, second);
            return Meets(best, background, AaText) ? best : Better(background, Color.White, Color.Black);
        }

        internal static Color Mix(Color from, Color to, double amount)
        {
            return Color.FromArgb(Mix(from.R, to.R, amount), Mix(from.G, to.G, amount), Mix(from.B, to.B, amount));
        }

        private static int Mix(int from, int to, double amount)
        {
            return (int)Math.Round(from + (to - from) * amount);
        }

        /// <summary>Shifts a fill away from the colour of its label, which never lowers the contrast.</summary>
        internal static Color Away(Color fill, Color label, double amount)
        {
            bool lightLabel = RelativeLuminance(label) > RelativeLuminance(fill);
            return Mix(fill, lightLabel ? Color.Black : Color.White, amount);
        }

        /// <summary>The colour asked for if it can be read on this background, or one that can.</summary>
        internal static Color Legible(Color asked, Color background, Color first, Color second)
        {
            return Meets(asked, background, AaText) ? asked : BestTextOn(background, first, second);
        }

        private static Color Better(Color background, Color a, Color b)
        {
            return Ratio(a, background) >= Ratio(b, background) ? a : b;
        }
    }
}

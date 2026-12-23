using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Sash.UI.Theming
{
    /// <summary>
    /// The colours every Sash control reads. Fonts are not part of the theme: controls
    /// inherit the form's font, as stock WinForms controls do.
    /// </summary>
    public class SashTheme
    {
        private static SashTheme _current = Light();
        private static readonly SashTheme _system = HighContrast();

        /// <summary>Replaced by tests, which cannot turn the real setting on.</summary>
        internal static Func<bool> IsHighContrast = () => SystemInformation.HighContrast;

        /// <summary>
        /// The theme in use. While Windows is in high contrast mode this is always
        /// <see cref="HighContrast"/>. To switch on an open form, call <see cref="Apply"/>.
        /// </summary>
        public static SashTheme Current
        {
            get { return IsHighContrast() ? _system : _current; }
            set { _current = value ?? throw new ArgumentNullException(nameof(value)); }
        }

        /// <summary>The page behind everything.</summary>
        public Color Page { get; set; }
        /// <summary>A card or field sitting on the page.</summary>
        public Color Surface { get; set; }
        /// <summary>The hairline around a card. Decorative, so not held to a contrast minimum.</summary>
        public Color SurfaceBorder { get; set; }
        /// <summary>Body and heading text.</summary>
        public Color Ink { get; set; }
        /// <summary>Captions and hints.</summary>
        public Color InkMuted { get; set; }
        /// <summary>Anything active or clickable.</summary>
        public Color Accent { get; set; }
        /// <summary>Accent under the pointer.</summary>
        public Color AccentHover { get; set; }
        /// <summary>Accent while held down.</summary>
        public Color AccentPressed { get; set; }
        /// <summary>A pale wash of the accent, behind a hovered secondary or quiet button.</summary>
        public Color AccentSubtle { get; set; }
        /// <summary>Text on an accent or danger fill.</summary>
        public Color OnAccent { get; set; }
        /// <summary>Destructive actions and field errors.</summary>
        public Color Danger { get; set; }
        /// <summary>Danger under the pointer.</summary>
        public Color DangerHover { get; set; }
        /// <summary>Danger while held down.</summary>
        public Color DangerPressed { get; set; }
        /// <summary>The outline of a field or secondary button.</summary>
        public Color Outline { get; set; }
        /// <summary>The outline of a focused field.</summary>
        public Color OutlineFocus { get; set; }
        /// <summary>The fill of a disabled control.</summary>
        public Color Disabled { get; set; }
        /// <summary>Text on a disabled control.</summary>
        public Color DisabledInk { get; set; }
        /// <summary>Corner radius in pixels at 100% scaling. 0 gives square corners.</summary>
        public int CornerRadius { get; set; } = 6;

        /// <summary>White surfaces, midnight-blue ink, royal-blue accent.</summary>
        public static SashTheme Light()
        {
            return new SashTheme
            {
                Page = Hex(0xF7F9FC),
                Surface = Color.White,
                SurfaceBorder = Hex(0xE2E8F0),
                Ink = Color.MidnightBlue,
                InkMuted = Hex(0x4A5568),
                Accent = Color.RoyalBlue,
                AccentHover = Hex(0x355EC8),
                AccentPressed = Hex(0x2B4BA0),
                AccentSubtle = Hex(0xEDF3FE),
                OnAccent = Color.White,
                Danger = Color.Firebrick,
                DangerHover = Hex(0x9E1C1C),
                DangerPressed = Hex(0x821616),
                Outline = Color.Gray,
                OutlineFocus = Color.RoyalBlue,
                Disabled = Hex(0xE9ECF1),
                DisabledInk = Hex(0x5F6670)
            };
        }

        /// <summary>Dark surfaces, with light accents that carry dark text.</summary>
        public static SashTheme Dark()
        {
            return new SashTheme
            {
                Page = Hex(0x161A22),
                Surface = Hex(0x1E242E),
                SurfaceBorder = Hex(0x333B49),
                Ink = Hex(0xEDF1F7),
                InkMuted = Hex(0xA8B4C8),
                Accent = Hex(0x8AB4FF),
                AccentHover = Hex(0xA6C7FF),
                AccentPressed = Hex(0x6E9CEF),
                AccentSubtle = Hex(0x243047),
                OnAccent = Hex(0x101624),
                Danger = Hex(0xFF9A8F),
                DangerHover = Hex(0xFFB5AC),
                DangerPressed = Hex(0xEF8277),
                Outline = Hex(0x7A8799),
                OutlineFocus = Hex(0x8AB4FF),
                Disabled = Hex(0x2A313D),
                DisabledInk = Hex(0x97A1AF)
            };
        }

        /// <summary>
        /// The colours the user picked for Windows high contrast mode. Used on its own when
        /// that mode is on.
        /// </summary>
        public static SashTheme HighContrast()
        {
            // System colours stay live, so this follows a change of scheme. Only Window and
            // WindowText are paired for text, because Windows keeps those two legible.
            return new SashTheme
            {
                Page = SystemColors.Window,
                Surface = SystemColors.Window,
                SurfaceBorder = SystemColors.WindowText,
                Ink = SystemColors.WindowText,
                InkMuted = SystemColors.WindowText,
                Accent = SystemColors.WindowText,
                AccentHover = SystemColors.WindowText,
                AccentPressed = SystemColors.WindowText,
                AccentSubtle = SystemColors.Window,
                OnAccent = SystemColors.Window,
                Danger = SystemColors.WindowText,
                DangerHover = SystemColors.WindowText,
                DangerPressed = SystemColors.WindowText,
                Outline = SystemColors.WindowText,
                OutlineFocus = SystemColors.Highlight,
                Disabled = SystemColors.Window,
                DisabledInk = SystemColors.GrayText
            };
        }

        /// <summary>
        /// Makes <paramref name="theme"/> current and repaints <paramref name="root"/> and
        /// everything in it. Stock labels follow too, unless their colours were set by hand.
        /// </summary>
        public static void Apply(SashTheme theme, Control root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            Current = theme;
            root.SystemColorsChanged -= OnSystemColorsChanged;
            root.SystemColorsChanged += OnSystemColorsChanged;
            Paint(root);
        }

        // Turning high contrast on or off while the app is open lands here.
        private static void OnSystemColorsChanged(object sender, EventArgs e)
        {
            Paint((Control)sender);
        }

        private static void Paint(Control root)
        {
            if (!(root is ISashThemed))
            {
                root.BackColor = Current.Page;
                root.ForeColor = Current.Ink;
            }
            Refresh(root);
            root.Invalidate(true);
        }

        private static void Refresh(Control control)
        {
            if (control is ISashThemed themed) themed.ApplyTheme();
            foreach (Control child in control.Controls) Refresh(child);
        }

        /// <summary>
        /// The pairs in this theme that miss WCAG 2.1 AA, with their ratios. Empty when it is clean.
        /// Run it in a test if you build your own theme.
        /// </summary>
        public IList<string> Validate()
        {
            var problems = new List<string>();
            void Check(string name, Color fg, Color bg, double minimum)
            {
                if (SashContrast.Meets(fg, bg, minimum)) return;
                problems.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0}: {1:0.00}:1, needs {2:0.0}:1", name, SashContrast.Ratio(fg, bg), minimum));
            }

            const double text = SashContrast.AaText;
            const double line = SashContrast.AaNonText;

            Check("Ink on Page", Ink, Page, text);
            Check("Ink on Surface", Ink, Surface, text);
            Check("Ink on AccentSubtle", Ink, AccentSubtle, text);
            Check("InkMuted on Page", InkMuted, Page, text);
            Check("InkMuted on Surface", InkMuted, Surface, text);
            Check("OnAccent on Accent", OnAccent, Accent, text);
            Check("OnAccent on AccentHover", OnAccent, AccentHover, text);
            Check("OnAccent on AccentPressed", OnAccent, AccentPressed, text);
            Check("OnAccent on Danger", OnAccent, Danger, text);
            Check("OnAccent on DangerHover", OnAccent, DangerHover, text);
            Check("OnAccent on DangerPressed", OnAccent, DangerPressed, text);
            Check("Danger on Page", Danger, Page, text);
            Check("Danger on Surface", Danger, Surface, text);
            Check("DisabledInk on Disabled", DisabledInk, Disabled, text);
            Check("Outline on Page", Outline, Page, line);
            Check("Outline on Surface", Outline, Surface, line);
            Check("OutlineFocus on Page", OutlineFocus, Page, line);
            Check("OutlineFocus on Surface", OutlineFocus, Surface, line);
            return problems;
        }

        private static Color Hex(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }
    }

    /// <summary>A control that stores theme colours and must be told when the theme changes.</summary>
    public interface ISashThemed
    {
        /// <summary>Re-reads colours from <see cref="SashTheme.Current"/>.</summary>
        void ApplyTheme();
    }
}

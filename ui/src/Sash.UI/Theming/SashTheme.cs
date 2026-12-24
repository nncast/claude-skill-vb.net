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
        private Color _onDanger, _success, _warning;

        /// <summary>Replaced by tests, which cannot turn the real setting on.</summary>
        internal static Func<bool> IsHighContrast = () => SystemInformation.HighContrast;

        /// <summary>
        /// The theme in use. While Windows is in high contrast mode this is always
        /// <see cref="HighContrast"/>. To switch on an open form, call <see cref="Apply(SashTheme, Control)"/>.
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
        /// <summary>Text on a danger fill. The same as <see cref="OnAccent"/> unless you set it.</summary>
        public Color OnDanger { get { return _onDanger.IsEmpty ? OnAccent : _onDanger; } set { _onDanger = value; } }
        /// <summary>Something that went well. The same as <see cref="Ink"/> unless you set it.</summary>
        public Color Success { get { return _success.IsEmpty ? Ink : _success; } set { _success = value; } }
        /// <summary>Something to look at soon. The same as <see cref="Ink"/> unless you set it.</summary>
        public Color Warning { get { return _warning.IsEmpty ? Ink : _warning; } set { _warning = value; } }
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
                Success = Hex(0x1E7A3C),
                Warning = Hex(0x8A4B00),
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
                Success = Hex(0x7FD69B),
                Warning = Hex(0xF2B765),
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
        /// This theme with another accent. The label, hover, pressed, wash and focus colours are
        /// worked out from it, so any opaque accent gives a theme that passes
        /// <see cref="Validate"/> as long as the rest of this theme does.
        /// </summary>
        public SashTheme WithAccent(Color accent)
        {
            if (accent.A < 255) throw new ArgumentException("The accent must be opaque.", nameof(accent));
            var t = (SashTheme)MemberwiseClone();
            t.OnDanger = OnDanger; // Before OnAccent changes, because it may be following it.
            t.Accent = accent;
            t.OnAccent = SashContrast.BestTextOn(accent, OnAccent, Ink);
            t.AccentHover = SashContrast.Away(accent, t.OnAccent, 0.1);
            t.AccentPressed = SashContrast.Away(accent, t.OnAccent, 0.2);

            // A wash as strong as the text on it allows.
            for (int percent = 10; percent >= 0; percent--)
            {
                t.AccentSubtle = SashContrast.Mix(Surface, accent, percent / 100.0);
                if (SashContrast.Meets(Ink, t.AccentSubtle, SashContrast.AaText) &&
                    SashContrast.Meets(Danger, t.AccentSubtle, SashContrast.AaText) &&
                    SashContrast.Meets(Success, t.AccentSubtle, SashContrast.AaText) &&
                    SashContrast.Meets(Warning, t.AccentSubtle, SashContrast.AaText)) break;
            }
            // A pale accent moves toward the text colour until a line in it can be seen.
            for (int percent = 0; percent <= 100; percent += 5)
            {
                t.OutlineFocus = SashContrast.Mix(accent, Ink, percent / 100.0);
                if (SashContrast.Meets(t.OutlineFocus, Page, SashContrast.AaNonText) &&
                    SashContrast.Meets(t.OutlineFocus, Surface, SashContrast.AaNonText) &&
                    SashContrast.Meets(t.OutlineFocus, t.AccentSubtle, SashContrast.AaNonText)) break;
            }
            return t;
        }

        /// <summary>The text colour for a tone, on the page or a surface.</summary>
        public Color ColorOf(SashTone tone)
        {
            switch (tone)
            {
                case SashTone.Success: return Success;
                case SashTone.Warning: return Warning;
                case SashTone.Danger: return Danger;
                default: return Ink;
            }
        }

        /// <summary>Whether the page is dark, which decides the title bar and scroll bars.</summary>
        internal bool IsDark
        {
            get { return !IsHighContrast() && SashContrast.Ratio(Page, Color.White) > SashContrast.Ratio(Page, Color.Black); }
        }

        /// <summary>Repaints a form that was opened after the theme was chosen, in that theme.</summary>
        public static void Apply(Control root)
        {
            Apply(_current, root);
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
            if (root is Form form)
            {
                form.HandleCreated -= OnFormHandleCreated;
                form.HandleCreated += OnFormHandleCreated;
                if (form.IsHandleCreated) SashNative.DarkTitleBar(form.Handle, Current.IsDark);
            }
            Refresh(root);
            root.Invalidate(true);
        }

        private static void OnFormHandleCreated(object sender, EventArgs e)
        {
            SashNative.DarkTitleBar(((Form)sender).Handle, Current.IsDark);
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
            Check("OnDanger on Danger", OnDanger, Danger, text);
            Check("OnDanger on DangerHover", OnDanger, DangerHover, text);
            Check("OnDanger on DangerPressed", OnDanger, DangerPressed, text);
            foreach (SashTone tone in new[] { SashTone.Success, SashTone.Warning, SashTone.Danger })
            {
                Check(tone + " on Page", ColorOf(tone), Page, text);
                Check(tone + " on Surface", ColorOf(tone), Surface, text);
                Check(tone + " on AccentSubtle", ColorOf(tone), AccentSubtle, text);
            }
            Check("DisabledInk on Disabled", DisabledInk, Disabled, text);
            Check("Outline on Page", Outline, Page, line);
            Check("Outline on Surface", Outline, Surface, line);
            Check("OutlineFocus on Page", OutlineFocus, Page, line);
            Check("OutlineFocus on Surface", OutlineFocus, Surface, line);
            Check("OutlineFocus on AccentSubtle", OutlineFocus, AccentSubtle, line);
            return problems;
        }

        private static Color Hex(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }
    }

    /// <summary>What a message or a row in a list is about.</summary>
    public enum SashTone
    {
        /// <summary>Nothing special.</summary>
        Neutral,
        /// <summary>It worked.</summary>
        Success,
        /// <summary>Look at this soon.</summary>
        Warning,
        /// <summary>It failed, or it cannot be undone.</summary>
        Danger
    }

    /// <summary>A control that stores theme colours and must be told when the theme changes.</summary>
    public interface ISashThemed
    {
        /// <summary>Re-reads colours from <see cref="SashTheme.Current"/>.</summary>
        void ApplyTheme();
    }
}

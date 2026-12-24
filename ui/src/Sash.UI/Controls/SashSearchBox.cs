using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Sash.UI.Theming;

namespace Sash.UI.Controls
{
    /// <summary>
    /// A search field. <see cref="SearchChanged"/> waits until the user stops typing, so a
    /// query runs once per search rather than once per letter. Esc empties the field.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SearchChanged"), DefaultProperty("Text"), DefaultBindingProperty("Text")]
    [Description("A search field that waits until the user stops typing.")]
    public class SashSearchBox : SashField
    {
        private readonly PlainTextBox _box;
        private readonly FieldButton _clear;
        private readonly Timer _wait = new Timer { Interval = 300 };
        private string _searched = "";
        private string _placeholder;

        /// <summary>Creates an empty search field.</summary>
        public SashSearchBox() : this(new PlainTextBox(), new FieldButton(Glyph.Cross) { Visible = false }) { }

        private SashSearchBox(PlainTextBox box, FieldButton clear) : base(box, clear)
        {
            _box = box;
            _clear = clear;
            _clear.AccessibleName = SashStrings.ClearSearch;
            _clear.TabStop = false; // Esc does this from the field.
            _clear.Click += (s, e) => { Clear(); _box.Focus(); };
            _wait.Tick += (s, e) => SearchNow();
            _box.TextChanged += (s, e) => OnTyped();
            _box.Placeholder = PlaceholderText;
            Compact = true;
            Describe();
        }

        /// <inheritdoc />
        protected override Size DefaultSize { get { return new Size(240, 36); } }

        /// <summary>
        /// Raised when the text to search for has changed: a moment after the last key, or at
        /// once on Enter, on Esc and on the cross.
        /// </summary>
        [Category("Action")]
        [Description("Raised when the user stops typing.")]
        public event EventHandler SearchChanged;

        /// <summary>The text to search for.</summary>
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Bindable(true), DefaultValue(""), Category("Appearance")]
        public override string Text { get { return base.Text; } set { base.Text = value; } }

        /// <summary>
        /// Shown while the field is empty, such as "Search customers". It also names the field
        /// for a screen reader when there is no label.
        /// </summary>
        [Category("Sash"), Localizable(true)]
        [Description("Shown while the field is empty.")]
        public string PlaceholderText
        {
            get { return _placeholder ?? SashStrings.Search; }
            set
            {
                _placeholder = value;
                _box.Placeholder = PlaceholderText;
                Describe();
            }
        }

        private bool ShouldSerializePlaceholderText() { return _placeholder != null; }
        private void ResetPlaceholderText() { PlaceholderText = null; }

        /// <summary>How long to wait after the last key, in milliseconds.</summary>
        [Category("Behavior"), DefaultValue(300)]
        [Description("How long to wait after the last key, in milliseconds.")]
        public int Delay
        {
            get { return _wait.Interval; }
            set { _wait.Interval = value; }
        }

        /// <inheritdoc />
        [DefaultValue(true)]
        public override bool Compact { get { return base.Compact; } set { base.Compact = value; } }

        /// <summary>The stock text box inside, for anything not exposed here.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TextBox InnerTextBox { get { return _box; } }

        private protected override string SpokenName
        {
            get { return LabelText.Length > 0 || _box == null ? LabelText : PlaceholderText; }
        }

        private protected override bool HasButtons { get { return _box != null && _box.TextLength > 0; } }

        private protected override int Inset { get { return SashDraw.Px(this, 10 + 16 + 8); } }

        private void OnTyped()
        {
            _clear.Visible = _box.TextLength > 0;
            Arrange();
            _wait.Stop();
            _wait.Start();
        }

        private void SearchNow()
        {
            _wait.Stop();
            if (Text == _searched) return;
            _searched = Text;
            SearchChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Empties the field and searches at once.</summary>
        public override void Clear()
        {
            base.Clear();
            SearchNow();
        }

        /// <inheritdoc />
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Only while there is something to do. Otherwise Esc and Enter belong to the form.
            if (keyData == Keys.Escape && _box.TextLength > 0)
            {
                Clear();
                return true;
            }
            if (keyData == Keys.Enter && Text != _searched)
            {
                SearchNow();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <inheritdoc />
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle field = FieldBounds;
            float size = SashDraw.Px(this, 16), scale = size / 24f;
            Color ink = Enabled ? SashTheme.Current.InkMuted : SashTheme.Current.DisabledInk;
            GraphicsState saved = e.Graphics.Save();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TranslateTransform(field.X + SashDraw.Px(this, 10), field.Y + (field.Height - size) / 2f);
            e.Graphics.ScaleTransform(scale, scale);
            using (var pen = new Pen(ink, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                e.Graphics.DrawEllipse(pen, 3, 3, 14, 14);
                e.Graphics.DrawLine(pen, 15.5f, 15.5f, 21, 21);
            }
            e.Graphics.Restore(saved);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing) _wait.Dispose();
            base.Dispose(disposing);
        }
    }
}

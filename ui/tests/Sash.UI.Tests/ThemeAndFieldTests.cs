using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Sash.UI.Controls;
using Sash.UI.Theming;

namespace Sash.UI.Tests
{
    [STATestClass]
    public class ThemeAndFieldTests : TestBase
    {
        [TestMethod]
        public void Any_accent_gives_a_theme_that_passes()
        {
            foreach (SashTheme start in new[] { SashTheme.Light(), SashTheme.Dark() })
                for (int r = 0; r <= 255; r += 51)
                for (int g = 0; g <= 255; g += 51)
                for (int b = 0; b <= 255; b += 51)
                {
                    Color accent = Color.FromArgb(r, g, b);
                    SashTheme theme = start.WithAccent(accent);
                    Assert.AreEqual("", string.Join("; ", theme.Validate()), accent.ToString());
                    Assert.AreEqual(accent, theme.Accent);
                }
            SashTheme light = SashTheme.Light();
            light.WithAccent(Color.Gold);
            Assert.AreEqual(Color.RoyalBlue, light.Accent, "the original is left alone");
            Assert.ThrowsException<ArgumentException>(() => light.WithAccent(Color.FromArgb(10, Color.Red)));
        }

        [TestMethod]
        public void A_theme_made_before_these_colours_existed_still_works()
        {
            var theme = new SashTheme { Ink = Color.Navy, OnAccent = Color.White };
            Assert.AreEqual(Color.Navy, theme.Success);
            Assert.AreEqual(Color.Navy, theme.Warning);
            Assert.AreEqual(Color.White, theme.OnDanger);
        }

        private class Probe : SashButton
        {
            public void Hover() { OnMouseEnter(EventArgs.Empty); }
            public void Key(bool down) { if (down) OnKeyDown(new KeyEventArgs(Keys.Space)); else OnKeyUp(new KeyEventArgs(Keys.Space)); }
        }

        [TestMethod]
        public void Outlined_delete_can_be_read_in_every_state()
        {
            foreach (SashTheme theme in new[] { SashTheme.Light(), SashTheme.Dark(), SashTheme.Light().WithAccent(Color.Gold) })
            {
                SashTheme.Current = theme;
                using (var button = new Probe { Variant = SashButtonVariant.DestructiveOutline })
                {
                    Assert.AreEqual(theme.Surface, button.CurrentFill);
                    Assert.IsTrue(SashContrast.Ratio(button.CurrentInk, button.CurrentFill) >= 4.5);
                    button.Hover();
                    Assert.AreEqual(theme.DangerHover, button.CurrentFill);
                    Assert.IsTrue(SashContrast.Ratio(button.CurrentInk, button.CurrentFill) >= 4.5);
                    button.Key(true);
                    Assert.AreEqual(theme.DangerPressed, button.CurrentFill, "space holds it down");
                    button.Key(false);
                    Assert.AreEqual(theme.DangerHover, button.CurrentFill);
                }
            }
        }

        [TestMethod]
        public void A_compact_field_grows_only_for_a_message()
        {
            foreach (SashField field in new SashField[] { new SashTextBox(), new SashComboBox(), new SashNumberBox(), new SashDateBox(), new SashTimeBox() })
            {
                Show(field);
                int full = field.Height;
                field.Compact = true;
                int compact = field.Height;
                Assert.IsTrue(compact < full - 10, field.GetType().Name + " " + compact + " of " + full);
                Assert.IsTrue(field.Controls.Cast<Control>().All(c => c.Bottom < compact), field.GetType().Name);
                field.ErrorText = "No";
                Assert.AreEqual(full, field.Height);
                field.ErrorText = "";
                Assert.AreEqual(compact, field.Height);
            }
        }

        [TestMethod]
        public void Clear_empties_every_kind_of_field()
        {
            var text = new SashTextBox { Text = "x", ErrorText = "No" };
            var combo = new SashComboBox();
            combo.Items.AddRange(new object[] { "a", "b" });
            combo.SelectedIndex = 1;
            var number = new SashNumberBox { Minimum = 5, Value = 9 };
            var date = new SashDateBox { Value = new DateTime(2026, 1, 2) };
            var time = new SashTimeBox { Value = TimeSpan.FromHours(9) };
            var search = new SashSearchBox { Text = "x" };
            foreach (Control c in new Control[] { text, combo, number, date, time, search }) Show(c);
            date.InnerTextBox.Text = "nonsense";
            Assert.IsFalse(date.IsValid);

            SashField.ClearAll(text, combo, number, date, time, search);
            Assert.AreEqual("", text.Text);
            Assert.AreEqual("", text.ErrorText);
            Assert.AreEqual(-1, combo.SelectedIndex);
            Assert.AreEqual(2, combo.Items.Count);
            Assert.AreEqual(5m, number.Value);
            Assert.IsNull(date.Value);
            Assert.IsTrue(date.IsValid);
            Assert.AreEqual("", date.Text);
            Assert.IsNull(time.Value);
            Assert.AreEqual("", search.Text);
        }

        [TestMethod]
        public void A_cleared_number_shows_its_value()
        {
            var number = Show(new SashNumberBox { DecimalPlaces = 2 });
            number.InnerNumericUpDown.Text = "12"; // Typed, and not left yet.
            number.Clear();
            Assert.AreEqual("0.00", number.InnerNumericUpDown.Text);
            Assert.AreEqual(0m, number.Value);
        }

        [TestMethod]
        public void Focused_is_true_while_the_cursor_is_inside()
        {
            var field = Show(new SashTextBox());
            _form.Activate();
            _other.Focus();
            Assert.IsFalse(field.Focused);
            Assert.IsTrue(field.Focus());
            Assert.IsTrue(field.Focused);
            Assert.IsTrue(field.InnerTextBox.Focused, "and the cursor is in the box, not on the field around it");
            Assert.AreSame(field, _form.ActiveControl);
        }

        [TestMethod]
        public void Search_waits_until_the_typing_stops()
        {
            var search = Show(new SashSearchBox { Delay = 80 });
            int searches = 0, letters = 0;
            search.SearchChanged += (s, e) => searches++;
            search.TextChanged += (s, e) => letters++;
            foreach (string text in new[] { "a", "an", "ana" }) { search.Text = text; Wait(10); }
            Assert.AreEqual(3, letters);
            Assert.AreEqual(0, searches);
            Wait(150);
            Assert.AreEqual(1, searches);

            search.Text = "anab";
            search.Text = "ana"; // Back where it was, so there is nothing new to find.
            Wait(150);
            Assert.AreEqual(1, searches);
        }

        [TestMethod]
        public void Search_answers_enter_and_esc_at_once()
        {
            var search = Show(new SashSearchBox());
            int searches = 0;
            search.SearchChanged += (s, e) => searches++;
            Assert.IsFalse(Press(search, Keys.Escape), "Esc belongs to the form while the field is empty");
            search.Text = "ana";
            Assert.IsTrue(Press(search, Keys.Enter));
            Assert.AreEqual(1, searches);
            Assert.IsFalse(Press(search, Keys.Enter), "and Enter once there is nothing new");
            Assert.IsTrue(Press(search, Keys.Escape));
            Assert.AreEqual("", search.Text);
            Assert.AreEqual(2, searches);
        }

        [TestMethod]
        public void Search_shows_its_cross_only_with_text_and_names_itself()
        {
            var search = Show(new SashSearchBox { PlaceholderText = "Search customers" });
            Button cross = search.Controls.OfType<Button>().Single();
            Assert.IsFalse(cross.Visible);
            Assert.AreEqual("Search customers", search.InnerTextBox.AccessibleName);
            search.Text = "ana";
            Assert.IsTrue(cross.Visible && cross.Width >= 24 && cross.Height >= 24, cross.Bounds.ToString());
            Assert.IsTrue(search.InnerTextBox.Right <= cross.Left);
            cross.PerformClick();
            Assert.AreEqual("", search.Text);
            Assert.IsFalse(cross.Visible);
            search.LabelText = "Customer";
            Assert.AreEqual("Customer", search.InnerTextBox.AccessibleName);
        }

        [TestMethod]
        public void Check_box_and_radio_buttons_work_and_are_big_enough()
        {
            var check = Show(new SashCheckBox { Text = "Unpaid only" });
            var a = Show(new SashRadioButton { Text = "Delivery", Checked = true });
            var b = Show(new SashRadioButton { Text = "Pickup" });
            foreach (Control c in new Control[] { check, a, b })
            {
                Assert.IsTrue(c.Height >= 24 && c.Width > TextRenderer.MeasureText(c.Text, c.Font).Width, c.Text + " " + c.Size);
                int width = c.Width;
                c.Text += " and more";
                Assert.IsTrue(c.Width > width, "grows with the text");
            }
            b.PerformClick();
            Assert.IsFalse(a.Checked, "one choice at a time");

            Assert.AreEqual(SashTheme.Light().Surface.ToArgb(), Pixel(check, 6, check.Height / 2 - 4).ToArgb());
            check.Checked = true;
            Assert.AreEqual(SashTheme.Light().Accent.ToArgb(), Pixel(check, 6, check.Height / 2 - 4).ToArgb());
        }

        private static Color Pixel(Control control, int x, int y)
        {
            using (var image = new Bitmap(control.Width, control.Height))
            {
                control.DrawToBitmap(image, new Rectangle(Point.Empty, control.Size));
                return image.GetPixel(x, y);
            }
        }

        [TestMethod]
        public void Nothing_covers_the_round_corners()
        {
            foreach (int dpi in new[] { 96, 120, 144, 192, 288 })
            foreach (int radius in new[] { 0, 6, 12 })
            {
                SashDraw.FakeDpi = dpi;
                SashTheme theme = SashTheme.Light();
                theme.CornerRadius = radius;
                SashTheme.Current = theme;
                foreach (SashField field in new SashField[] { new SashTextBox { UseSystemPasswordChar = true }, new SashComboBox(), new SashNumberBox(), new SashDateBox(), new SashSearchBox { Text = "x" },
                    new SashTextBox { Multiline = true, ScrollBars = ScrollBars.Vertical } })
                {
                    field.Font = new Font("Segoe UI", 10.2f * dpi / 96f);
                    field.Width = 500;
                    if (field is SashTextBox box && box.Multiline) box.Height = 300;
                    Show(field);
                    string name = field.GetType().Name + " at " + dpi + ", radius " + radius + ": ";
                    int r = SashDraw.Px(field, radius);
                    Rectangle b = (Rectangle)typeof(SashField).GetProperty("FieldBounds", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(field);
                    using (var path = SashDraw.RoundedRect(b, r))
                    using (var pen = new Pen(Color.Black, 2))
                        foreach (Control c in field.Controls.Cast<Control>().Where(c => c.Visible && c.Width > 0))
                            foreach (var corner in new[] { new Point(c.Left, c.Top), new Point(c.Right - 1, c.Top), new Point(c.Left, c.Bottom - 1), new Point(c.Right - 1, c.Bottom - 1) })
                                if (corner.X < b.Right && !(c is NumericUpDown)) // Its unused right end runs under the buttons.
                                    Assert.IsTrue(path.IsVisible(corner) && !path.IsOutlineVisible(corner, pen), name + c.GetType().Name + " " + c.Bounds + " in " + b);
                    foreach (Button button in field.Controls.OfType<Button>().Where(c => c.Visible && c.Width > 0))
                        Assert.IsTrue(button.Width >= SashDraw.Px(field, 24) && button.Height >= SashDraw.Px(field, 24), name + button.Size);
                    field.Dispose();
                }
            }
        }

        [TestMethod]
        public void Everything_fits_at_high_scaling()
        {
            foreach (int dpi in new[] { 144, 192, 288 })
            {
                SashDraw.FakeDpi = dpi;
                float zoom = dpi / 96f;
                foreach (SashField field in new SashField[] { new SashTextBox { UseSystemPasswordChar = true }, new SashComboBox(), new SashNumberBox(), new SashDateBox(), new SashTimeBox(), new SashSearchBox { Text = "x" } })
                {
                    field.Font = new Font("Segoe UI", 10.2f * zoom);
                    field.LabelText = "Label";
                    field.Width = (int)(200 * zoom);
                    Show(field);
                    string name = field.GetType().Name + " at " + dpi + ": ";
                    Control inner = field.Controls.Cast<Control>().Single(c => !(c is Button));
                    Assert.IsTrue(inner.Top > field.Font.Height && inner.Bottom <= field.Height, name + inner.Bounds + " in " + field.Size);
                    Assert.IsTrue(inner.Height >= field.Font.Height, name + "text is cut off, " + inner.Height + " for " + field.Font.Height);
                    foreach (Button b in field.Controls.OfType<Button>().Where(b => b.Visible && b.Width > 0))
                        Assert.IsTrue(b.Width >= 24 * zoom && b.Height >= 24 * zoom, name + b.AccessibleName + " " + b.Size);
                    field.Dispose();
                }
                using (var list = new SashListView { Font = new Font("Segoe UI", 10.2f * zoom) })
                {
                    list.Columns.Add("Name");
                    list.Items.Add("a");
                    Show(list);
                    Assert.IsTrue(list.Items[0].Bounds.Height >= list.Font.Height + 8 * zoom, "row " + list.Items[0].Bounds.Height);
                }
            }
        }
    }
}

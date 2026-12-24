using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Sash.UI.Controls;
using Sash.UI.Theming;

namespace Sash.UI.Tests
{
    [STATestClass] // WinForms, and the designer above all, needs a single-threaded apartment.
    public class SashTests
    {
        [TestCleanup]
        public void ResetTheme()
        {
            SashTheme.IsHighContrast = () => SystemInformation.HighContrast;
            SashTheme.Current = SashTheme.Light();
        }

        // Exposes the protected mouse handlers, so no real input is needed.
        private class Probe : SashButton
        {
            public void Hover() { OnMouseEnter(EventArgs.Empty); }
            public void Press() { OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0)); }
        }

        [TestMethod]
        public void Ratio_matches_known_values()
        {
            Assert.AreEqual(21.0, SashContrast.Ratio(Color.Black, Color.White), 0.001);
            Assert.AreEqual(1.0, SashContrast.Ratio(Color.Red, Color.Red), 0.001);
            // #767676 on white is the well known lightest passing grey.
            Assert.IsTrue(SashContrast.Meets(Color.FromArgb(0x76, 0x76, 0x76), Color.White, 4.5));
            Assert.IsFalse(SashContrast.Meets(Color.FromArgb(0x77, 0x77, 0x77), Color.White, 4.5));
        }

        [TestMethod]
        public void Built_in_themes_pass_AA()
        {
            foreach (SashTheme theme in new[] { SashTheme.Light(), SashTheme.Dark() })
                Assert.AreEqual("", string.Join("; ", theme.Validate()));
        }

        [TestMethod]
        public void Validate_reports_a_bad_pair()
        {
            SashTheme theme = SashTheme.Light();
            theme.Accent = Color.DodgerBlue;
            Assert.AreEqual(1, theme.Validate().Count);
            StringAssert.StartsWith(theme.Validate()[0], "OnAccent on Accent: 3.24:1");
        }

        [TestMethod]
        public void Custom_fill_keeps_a_legible_label_in_every_state()
        {
            foreach (SashTheme theme in new[] { SashTheme.Light(), SashTheme.Dark() })
            {
                SashTheme.Current = theme;
                for (int r = 0; r <= 255; r += 51)
                for (int g = 0; g <= 255; g += 51)
                for (int b = 0; b <= 255; b += 51)
                    using (var button = new Probe { AccentOverride = Color.FromArgb(r, g, b) })
                    {
                        AssertLegible(button, "rest");
                        button.Hover();
                        AssertLegible(button, "hover");
                        button.Press();
                        AssertLegible(button, "pressed");
                    }
            }
        }

        private static void AssertLegible(SashButton button, string state)
        {
            double ratio = SashContrast.Ratio(button.CurrentInk, button.CurrentFill);
            Assert.IsTrue(ratio >= 4.5, button.AccentOverride + " " + state + ": " + ratio);
        }

        [TestMethod]
        public void Button_corners_show_the_parent()
        {
            using (var form = new Form { BackColor = Color.Lime, ClientSize = new Size(200, 80), ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) })
            using (var button = new SashButton { Location = new Point(10, 10) })
            using (var image = new Bitmap(120, 40))
            {
                form.Controls.Add(button);
                form.Show(); // Off screen. A control that was never shown does not paint.
                button.DrawToBitmap(image, new Rectangle(0, 0, 120, 40));
                Assert.AreEqual(Color.Lime.ToArgb(), image.GetPixel(0, 0).ToArgb());
                Assert.AreEqual(Color.RoyalBlue.ToArgb(), image.GetPixel(12, 20).ToArgb());
            }
        }

        [TestMethod]
        public void Card_keeps_docked_children_below_the_title()
        {
            using (var card = new SashCard { Size = new Size(200, 200), Title = "Stock" })
            using (var child = new Panel { Dock = DockStyle.Fill })
            {
                card.Controls.Add(child);
                Assert.IsTrue(child.Top >= card.Padding.Top + card.Font.Height);
                Assert.AreEqual(200 - card.Padding.Bottom, child.Bottom);
            }
        }

        [TestMethod]
        public void TextBox_forwards_text_and_names_itself()
        {
            using (var field = new SashTextBox { LabelText = "Price", HintText = "In pesos" })
            {
                int changes = 0;
                field.TextChanged += (s, e) => changes++;
                field.Text = "35";
                Assert.AreEqual("35", field.InnerTextBox.Text);
                Assert.AreEqual(1, changes);
                Assert.AreEqual("Price", field.InnerTextBox.AccessibleName);
                Assert.AreEqual("In pesos", field.InnerTextBox.AccessibleDescription);
                field.ErrorText = "Too low";
                Assert.AreEqual("Too low", field.InnerTextBox.AccessibleDescription);
            }
        }

        [TestMethod]
        public void Password_eye_shows_and_hides_without_losing_the_caret()
        {
            using (var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) })
            using (var field = new SashTextBox { UseSystemPasswordChar = true, Text = "secret" })
            {
                form.Controls.Add(field);
                form.Show(); // Off screen.
                Button eye = Eye(field);
                Assert.IsTrue(eye.Visible);
                Assert.IsTrue(eye.Width >= 24 && eye.Height >= 24, "target size " + eye.Size);
                Assert.IsTrue(field.InnerTextBox.Right <= eye.Left);
                Assert.IsTrue(field.InnerTextBox.UseSystemPasswordChar);
                Assert.AreEqual("Show password", eye.AccessibleName);

                field.InnerTextBox.Select(2, 3);
                eye.PerformClick();
                Assert.IsTrue(field.PasswordVisible);
                Assert.IsTrue(field.UseSystemPasswordChar, "still a password field");
                Assert.IsFalse(field.InnerTextBox.UseSystemPasswordChar);
                Assert.AreEqual("Hide password", eye.AccessibleName);
                Assert.AreEqual("secret", field.Text);
                Assert.AreEqual(2, field.InnerTextBox.SelectionStart);
                Assert.AreEqual(3, field.InnerTextBox.SelectionLength);

                field.Enabled = false;
                Assert.IsTrue(field.InnerTextBox.UseSystemPasswordChar, "disabling hides it again");
            }
        }

        private static Button Eye(SashTextBox field) { return field.Controls.OfType<Button>().Single(); }

        [TestMethod]
        public void Plain_field_has_no_eye()
        {
            using (var field = new SashTextBox { Text = "x" })
            {
                Assert.AreEqual(0, Eye(field).Width);
                field.PasswordVisible = true;
                Assert.IsFalse(field.PasswordVisible);
            }
        }

        [TestMethod]
        public void High_contrast_uses_the_system_colours_and_then_goes_back()
        {
            using (var form = new Form())
            using (var button = new SashButton { AccentOverride = Color.Gold })
            {
                var card = new SashCard();
                form.Controls.Add(card);
                card.Controls.Add(button);
                SashTheme.Apply(SashTheme.Dark(), form);

                SashTheme.IsHighContrast = () => true;
                RaiseSystemColorsChanged(form);
                Assert.AreEqual(SystemColors.Window, form.BackColor);
                Assert.AreEqual(SystemColors.Window, card.BackColor);
                Assert.AreEqual(SystemColors.WindowText, button.CurrentFill, "the custom fill gives way");
                Assert.AreEqual(SystemColors.Window, button.CurrentInk);

                SashTheme.IsHighContrast = () => false;
                RaiseSystemColorsChanged(form);
                Assert.AreEqual(SashTheme.Dark().Page, form.BackColor);
                Assert.AreEqual(Color.Gold.ToArgb(), button.CurrentFill.ToArgb());
            }
        }

        private static void RaiseSystemColorsChanged(Control control)
        {
            typeof(Control).GetMethod("OnSystemColorsChanged",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(control, new object[] { EventArgs.Empty });
        }

        [TestMethod]
        public void Tinted_image_takes_the_label_colour()
        {
            using (var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) })
            using (var icon = new Bitmap(16, 16))
            using (var button = new SashButton { Text = "", TintImage = true })
            using (var shot = new Bitmap(120, 40))
            {
                using (Graphics g = Graphics.FromImage(icon)) g.Clear(Color.Black);
                button.Image = icon;
                form.Controls.Add(button);
                form.Show(); // Off screen.
                button.Size = new Size(120, 40);
                button.DrawToBitmap(shot, new Rectangle(0, 0, 120, 40));
                Assert.AreEqual(Color.White.ToArgb(), shot.GetPixel(60, 20).ToArgb());
                Assert.AreEqual(Color.RoyalBlue.ToArgb(), shot.GetPixel(30, 20).ToArgb());
            }
        }

        [TestMethod]
        public void TextBox_height_follows_the_font()
        {
            using (var small = new SashTextBox { LabelText = "Name", Height = 5 })
            using (var large = new SashTextBox { LabelText = "Name", Font = new Font("Segoe UI", 20f) })
            {
                Assert.IsTrue(small.Height > 50);
                Assert.IsTrue(large.Height > small.Height);
                Assert.IsTrue(large.InnerTextBox.Bottom < large.Height - large.Font.Height);
            }
        }

        [TestMethod]
        public void Designer_can_host_the_controls_and_saves_no_theme_colours()
        {
            using (var surface = new DesignSurface(typeof(Form)))
            {
                Assert.IsTrue(surface.IsLoaded);
                var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost));
                foreach (Type type in new[] { typeof(SashButton), typeof(SashCard), typeof(SashTextBox), typeof(SashComboBox), typeof(SashNumberBox), typeof(SashDateBox), typeof(SashTimeBox), typeof(SashSearchBox), typeof(SashListView), typeof(SashCheckBox), typeof(SashRadioButton) })
                {
                    var control = (Control)host.CreateComponent(type);
                    ((Control)host.RootComponent).Controls.Add(control);
                    Assert.IsNotNull(host.GetDesigner(control), type.Name);
                    string[] saved = TypeDescriptor.GetProperties(control).Cast<PropertyDescriptor>()
                        .Where(p => p.SerializationVisibility != DesignerSerializationVisibility.Hidden && p.ShouldSerializeValue(control))
                        .Select(p => p.Name).ToArray();
                    foreach (string name in new[] { "BackColor", "ForeColor", "FlatStyle", "FlatAppearance", "Font", "AccentOverride", "Value", "Format", "DataSource", "Maximum", "Compact", "PlaceholderText", "View", "FullRowSelect", "HideSelection", "OwnerDraw", "BorderStyle", "AutoSize", "UseVisualStyleBackColor", "SmallImageList" })
                        CollectionAssert.DoesNotContain(saved, name, type.Name + " saves " + string.Join(", ", saved));
                }
            }
        }

        [TestMethod]
        public void Apply_reaches_nested_controls()
        {
            using (var form = new Form())
            {
                var card = new SashCard();
                var field = new SashTextBox();
                card.Controls.Add(field);
                form.Controls.Add(card);
                SashTheme dark = SashTheme.Dark();
                SashTheme.Apply(dark, form);
                Assert.AreEqual(dark.Page, form.BackColor);
                Assert.AreEqual(dark.Surface, card.BackColor);
                Assert.AreEqual(dark.Surface, field.InnerTextBox.BackColor);
            }
        }
    }
}

using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Sash.UI.Controls;
using Sash.UI.Theming;

namespace Sash.UI.Tests
{
    [STATestClass]
    public class FieldTests
    {
        private CultureInfo _culture;
        private Form _form;
        private Button _other;

        [TestInitialize]
        public void Open()
        {
            _culture = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US", false);
            _form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000), ClientSize = new Size(400, 400) };
            _other = new Button();
        }

        [TestCleanup]
        public void Close()
        {
            _form.Dispose();
            Thread.CurrentThread.CurrentCulture = _culture;
            SashTheme.Current = SashTheme.Light();
        }

        private T Show<T>(T field) where T : Control
        {
            _form.Controls.Add(field);
            _form.Controls.Add(_other);
            _form.Show(); // Off screen.
            return field;
        }

        private void Leave() { _form.ActiveControl = _other; }

        private static Button Named(Control field, string name)
        {
            return field.Controls.OfType<Button>().Single(b => b.AccessibleName == name);
        }

        [TestMethod]
        public void All_fields_are_the_same_height_and_named_by_their_label()
        {
            var fields = new SashField[] { new SashTextBox(), new SashComboBox(), new SashNumberBox(), new SashDateBox() };
            foreach (SashField field in fields)
            {
                field.LabelText = "Label";
                Show(field);
                Control inner = field.Controls.Cast<Control>().Single(c => !(c is Button));
                Assert.AreEqual("Label", inner.AccessibleName, field.GetType().Name);
                Assert.AreEqual(fields[0].Height, field.Height, field.GetType().Name);
                Assert.IsTrue(inner.Bottom <= field.Height && inner.Top > 0, field.GetType().Name);
                foreach (Button b in field.Controls.OfType<Button>().Where(b => b.Width > 0))
                    Assert.IsTrue(b.Width >= 24 && b.Height >= 24, b.AccessibleName + " " + b.Size);
            }
        }

        [TestMethod]
        public void Combo_selects_and_reports()
        {
            SashComboBox combo = Show(new SashComboBox());
            combo.Items.AddRange(new object[] { "Water", "Container" });
            int changes = 0;
            combo.SelectedIndexChanged += (s, e) => { Assert.AreSame(combo, s); changes++; };
            Assert.AreEqual(-1, combo.SelectedIndex);
            combo.SelectedIndex = 1;
            Assert.AreEqual("Container", combo.SelectedItem);
            Assert.AreEqual("Container", combo.Text);
            Assert.AreEqual(1, changes);
            Assert.ThrowsException<NotSupportedException>(() => combo.DropDownStyle = ComboBoxStyle.Simple);
        }

        [TestMethod]
        public void Combo_binds_to_a_table()
        {
            var table = new DataTable();
            table.Columns.Add("id", typeof(int));
            table.Columns.Add("name", typeof(string));
            table.Rows.Add(7, "Gallon");
            table.Rows.Add(9, "Bottle");
            SashComboBox combo = Show(new SashComboBox());
            combo.DisplayMember = "name";
            combo.ValueMember = "id";
            combo.DataSource = table;
            combo.SelectedValue = 9;
            Assert.AreEqual("Bottle", combo.Text);
            Assert.AreEqual(1, combo.SelectedIndex);
        }

        [TestMethod]
        public void Combo_items_can_be_edited_in_the_designer()
        {
            PropertyDescriptor items = TypeDescriptor.GetProperties(typeof(SashComboBox))["Items"];
            Assert.IsNotNull(items.GetEditor(typeof(UITypeEditor)));
        }

        [TestMethod]
        public void Combo_opens_and_picks_with_the_keyboard()
        {
            SashComboBox combo = Show(new SashComboBox());
            combo.Items.AddRange(new object[] { "One", "Two", "Three" });
            combo.InnerComboBox.DroppedDown = true;
            Application.DoEvents();
            Assert.IsTrue(combo.InnerComboBox.DroppedDown);
            int picks = 0;
            combo.SelectionChangeCommitted += (s, e) => picks++;
            foreach (Keys key in new[] { Keys.Down, Keys.Down, Keys.Enter })
                SendMessage(combo.InnerComboBox.Handle, 0x100 /* WM_KEYDOWN */, (IntPtr)(int)key, IntPtr.Zero);
            Assert.IsFalse(combo.InnerComboBox.DroppedDown);
            Assert.AreEqual("Two", combo.Text);
            Assert.IsTrue(picks > 0);

            IntPtr handle = combo.InnerComboBox.Handle;
            combo.InnerComboBox.DroppedDown = true;
            Assert.AreEqual(handle, combo.InnerComboBox.Handle, "opening must not rebuild the control");
            int face = (int)SendMessage(handle, 0x154 /* CB_GETITEMHEIGHT */, (IntPtr)(-1), IntPtr.Zero);
            int row = (int)SendMessage(handle, 0x154, IntPtr.Zero, IntPtr.Zero);
            Assert.AreEqual(combo.InnerComboBox.ItemHeight, face);
            Assert.AreEqual(row * 3 + 2, combo.InnerComboBox.DropDownHeight, "every row shows, every time");
            combo.InnerComboBox.DroppedDown = false;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [TestMethod]
        public void Number_steps_stops_at_the_ends_and_accepts_prices()
        {
            SashNumberBox number = Show(new SashNumberBox { Maximum = 200, Value = 199, DecimalPlaces = 2 });
            Button plus = Named(number, "Increase");
            plus.PerformClick();
            plus.PerformClick();
            Assert.AreEqual(200m, number.Value);
            Named(number, "Decrease").PerformClick();
            Assert.AreEqual(199m, number.Value);
            Assert.AreEqual("199.00", number.Text);
            number.ReadOnly = true;
            plus.PerformClick();
            Assert.AreEqual(199m, number.Value, "read-only");
        }

        [TestMethod]
        public void Number_shows_what_it_will_save()
        {
            SashNumberBox number = Show(new SashNumberBox { Value = 35, DecimalPlaces = 2 });
            number.InnerNumericUpDown.Focus();
            number.InnerNumericUpDown.Text = "150.5";
            Assert.AreEqual(150.5m, Typed(number));
            number.InnerNumericUpDown.Text = "";
            Leave();
            Assert.AreEqual(150.5m, number.Value);
            Assert.AreEqual("150.50", number.Text, "a cleared field must not hide the old value");
        }

        // Setting Text from code does not count as typing, so tell the control it was.
        private static decimal Typed(SashNumberBox number)
        {
            typeof(UpDownBase).GetProperty("UserEdit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(number.InnerNumericUpDown, true, null);
            return number.Value;
        }

        [TestMethod]
        public void Date_reads_what_was_typed()
        {
            SashDateBox date = Show(new SashDateBox());
            int changes = 0;
            date.ValueChanged += (s, e) => changes++;
            Assert.IsNull(date.Value);
            Assert.IsTrue(date.IsValid);

            date.InnerTextBox.Focus();
            date.InnerTextBox.Text = "24 dec 2026";
            Leave();
            Assert.AreEqual(new DateTime(2026, 12, 24), date.Value);
            Assert.AreEqual("12/24/2026", date.Text);
            Assert.AreEqual(1, changes);

            date.InnerTextBox.Text = "";
            Assert.IsNull(date.Value);
            Assert.IsTrue(date.IsValid, "empty is allowed");
        }

        [TestMethod]
        public void Date_rejects_nonsense_but_keeps_the_text()
        {
            SashDateBox date = Show(new SashDateBox { Value = new DateTime(2026, 1, 2) });
            foreach (string text in new[] { "soon", "13/45/2026", "10:30", "1/1/0001" })
            {
                date.InnerTextBox.Text = text;
                Assert.IsNull(date.Value, text);
                Assert.IsFalse(date.IsValid, text);
                Assert.AreEqual(text, date.Text);
                StringAssert.StartsWith(date.InnerTextBox.AccessibleDescription, "Enter a date");
            }
            Assert.AreEqual("", date.ErrorText, "the app's own error is left alone");
            date.Value = new DateTime(2026, 5, 6);
            Assert.IsTrue(date.IsValid);
            Assert.AreEqual("", date.InnerTextBox.AccessibleDescription);
        }

        [TestMethod]
        public void Date_keeps_to_its_range()
        {
            SashDateBox date = Show(new SashDateBox { MinDate = new DateTime(2026, 6, 1), MaxDate = new DateTime(2026, 6, 30) });
            date.InnerTextBox.Text = "5/31/2026";
            Assert.IsFalse(date.IsValid);
            Assert.AreEqual("Enter 6/1/2026 or later", date.InnerTextBox.AccessibleDescription);
            date.InnerTextBox.Text = "7/1/2026";
            Assert.IsFalse(date.IsValid);
            date.InnerTextBox.Text = "6/30/2026";
            Assert.AreEqual(new DateTime(2026, 6, 30), date.Value);
        }

        [TestMethod]
        public void Date_follows_the_region_and_drops_the_time()
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-GB", false);
            SashDateBox date = Show(new SashDateBox { Value = new DateTime(2026, 2, 3, 14, 30, 0) });
            Assert.AreEqual("03/02/2026", date.Text);
            Assert.AreEqual(new DateTime(2026, 2, 3), date.Value);
            date.InnerTextBox.Text = "4/5/2026";
            Assert.AreEqual(new DateTime(2026, 5, 4), date.Value);
            date.Format = "dd MMM yyyy";
            Assert.AreEqual("04 May 2026", date.Text);
        }

        [TestMethod]
        public void Calendar_opens_picks_and_closes()
        {
            SashDateBox date = Show(new SashDateBox { LabelText = "Date", Value = new DateTime(2026, 12, 24) });
            Named(date, "Open calendar").PerformClick();
            Application.DoEvents();
            Assert.IsTrue(date.Popup.Visible);
            var calendar = (CalendarPanel)((ToolStripControlHost)date.Popup.Items[0]).Control;
            var day = calendar.Controls.OfType<CalendarPanel.DayButton>().Single(d => d.Date == new DateTime(2026, 12, 25));
            Assert.AreEqual("Friday, December 25, 2026", day.AccessibleName);
            day.PerformClick();
            Application.DoEvents();
            Assert.IsFalse(date.Popup.Visible);
            Assert.AreEqual(new DateTime(2026, 12, 25), date.Value);
        }

        [TestMethod]
        public void Calendar_keyboard_moves_and_respects_the_range()
        {
            var calendar = Show(new CalendarPanel());
            calendar.Open(new DateTime(2026, 3, 31), new DateTime(2026, 2, 10), new DateTime(2027, 1, 15));
            calendar.FocusDay();
            Press(calendar, Keys.PageUp);
            Assert.AreEqual(new DateTime(2026, 2, 28), calendar.CurrentDay);
            Press(calendar, Keys.Home);
            Assert.AreEqual(DayOfWeek.Sunday, calendar.CurrentDay.DayOfWeek);
            for (int i = 0; i < 9; i++) Press(calendar, Keys.Up);
            Assert.AreEqual(new DateTime(2026, 2, 10), calendar.CurrentDay);
            Press(calendar, Keys.Control | Keys.PageDown);
            Assert.AreEqual(new DateTime(2027, 1, 15), calendar.CurrentDay);
            Assert.IsFalse(calendar.Controls.OfType<CalendarPanel.DayButton>().Single(d => d.Date == new DateTime(2027, 1, 16)).Enabled);

            calendar.Open(CalendarPanel.Latest, null, null);
            Press(calendar, Keys.PageDown);
            calendar.Open(CalendarPanel.Earliest, null, null);
            Press(calendar, Keys.Left);
            Assert.AreEqual(CalendarPanel.Earliest, calendar.CurrentDay);
        }

        private static void Press(CalendarPanel calendar, Keys key)
        {
            var message = new Message();
            typeof(CalendarPanel).GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(calendar, new object[] { message, key });
        }
    }
}

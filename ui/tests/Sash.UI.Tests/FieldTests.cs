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
            var fields = new SashField[] { new SashTextBox(), new SashComboBox(), new SashNumberBox(), new SashDateBox(), new SashTimeBox() };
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

        private static TimeSpan At(int hour, int minute, int second = 0) { return new TimeSpan(hour, minute, second); }

        [TestMethod]
        public void Time_reads_what_was_typed()
        {
            SashTimeBox time = Show(new SashTimeBox());
            Assert.IsNull(time.Value);
            Assert.IsTrue(time.IsValid);
            var typed = new System.Collections.Generic.Dictionary<string, TimeSpan>
            {
                { "9:30 AM", At(9, 30) }, { "9:30am", At(9, 30) }, { "930", At(9, 30) }, { "0930", At(9, 30) }, { "9.30 p.m.", At(21, 30) },
                { "9", At(9, 0) }, { "9p", At(21, 0) }, { "14", At(14, 0) }, { "1430", At(14, 30) }, { "14:30", At(14, 30) },
                { "12 am", At(0, 0) }, { "12:15 PM", At(12, 15) }, { "0:05", At(0, 5) }, { "23:59", At(23, 59) }, { "1030 pm", At(22, 30) },
                { "9:30\u202FPM", At(21, 30) } // What .NET 8 can put before PM.
            };
            foreach (var pair in typed)
            {
                time.InnerTextBox.Text = pair.Key;
                Assert.AreEqual(pair.Value, time.Value, pair.Key);
            }
            time.InnerTextBox.Text = "1:5";
            Assert.IsFalse(time.IsValid);
            time.InnerTextBox.Focus();
            time.InnerTextBox.Text = "1430";
            Leave();
            Assert.AreEqual(DateTime.Today.AddHours(14.5).ToString("t"), time.Text);
        }

        [TestMethod]
        public void Time_rejects_nonsense_dates_and_impossible_times()
        {
            SashTimeBox time = Show(new SashTimeBox { Value = At(8, 0) });
            foreach (string text in new[] { "soon", "25:00", "24:00", "9:60", "13 PM", "0 AM", "9 x", "1/1", "12/24/2026", "9:", "-5", "93015", "\u0669" })
            {
                time.InnerTextBox.Text = text;
                Assert.IsNull(time.Value, text);
                Assert.IsFalse(time.IsValid, text);
                Assert.AreEqual(text, time.Text);
                StringAssert.StartsWith(time.InnerTextBox.AccessibleDescription, "Enter a time, such as 9:30");
            }
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => time.Value = TimeSpan.FromHours(24));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => time.Value = TimeSpan.FromSeconds(-1));
        }

        [TestMethod]
        public void Time_shows_what_it_will_save()
        {
            SashTimeBox time = Show(new SashTimeBox { Value = At(8, 0, 45) });
            Assert.AreEqual(At(8, 0), time.Value, "seconds are not shown, so not kept");
            time.Format = "T";
            time.InnerTextBox.Text = "8:00:45 am";
            Assert.AreEqual(At(8, 0, 45), time.Value);
            time.Format = "HH:mm";
            Assert.AreEqual("08:00", time.Text);
            Assert.AreEqual(At(8, 0), time.Value);
            time.Format = "h:mm";
            time.Value = At(14, 30);
            Assert.AreEqual("14:30", time.Text, "2:30 alone would read back as the morning");
        }

        [TestMethod]
        public void Time_round_trips_in_every_region()
        {
            var failed = new System.Collections.Generic.List<string>();
            SashTimeBox time = Show(new SashTimeBox());
            foreach (CultureInfo culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture.Name, false);
                foreach (TimeSpan value in new[] { At(0, 5), At(9, 30), At(12, 0), At(21, 45) })
                {
                    time.Value = null;
                    time.Value = value;
                    string shown = time.Text;
                    time.InnerTextBox.Text = "";
                    time.InnerTextBox.Text = shown;
                    if (time.Value != value) failed.Add(culture.Name + " " + shown);
                }
            }
            Assert.AreEqual("", string.Join(", ", failed));
        }

        [TestMethod]
        public void Time_keeps_to_its_range_and_steps_through_the_list()
        {
            SashTimeBox time = Show(new SashTimeBox { MinTime = At(7, 0), MaxTime = At(17, 0), Format = "HH:mm" });
            time.InnerTextBox.Text = "6:59";
            Assert.IsFalse(time.IsValid);
            Assert.AreEqual("Enter 07:00 or later", time.InnerTextBox.AccessibleDescription);
            time.InnerTextBox.Text = "17:01";
            Assert.IsFalse(time.IsValid);
            Assert.AreEqual("Enter 17:00 or earlier", time.InnerTextBox.AccessibleDescription);

            time.Value = At(9, 10);
            Down(time, Keys.Up);
            Assert.AreEqual(At(9, 30), time.Value);
            Down(time, Keys.Down);
            Down(time, Keys.Down);
            Assert.AreEqual(At(8, 30), time.Value);
            time.Value = At(17, 0);
            Down(time, Keys.Up);
            Assert.AreEqual(At(17, 0), time.Value);
            time.Value = At(7, 0);
            Down(time, Keys.Down);
            Assert.AreEqual(At(7, 0), time.Value);
            time.ReadOnly = true;
            Down(time, Keys.Up);
            Assert.AreEqual(At(7, 0), time.Value, "read-only");
        }

        private static void Down(SashTimeBox time, Keys key)
        {
            SendMessage(time.InnerTextBox.Handle, 0x100 /* WM_KEYDOWN */, (IntPtr)(int)key, IntPtr.Zero);
        }

        [TestMethod]
        public void Time_list_opens_at_the_value_and_picks()
        {
            SashTimeBox time = Show(new SashTimeBox { LabelText = "Time", Format = "HH:mm", MinTime = At(7, 0), MaxTime = At(17, 0), Value = At(13, 10) });
            Named(time, "Show times").PerformClick();
            Application.DoEvents();
            Assert.IsTrue(time.Popup.Visible);
            var panel = (TimeListPanel)((ToolStripControlHost)time.Popup.Items[0]).Control;
            Assert.AreEqual(21, panel.Count);
            int rowHeight = panel.Box.ItemHeight;
            Assert.AreEqual(8 * rowHeight, panel.Box.Height);
            Assert.IsTrue(time.Popup.Height >= panel.Height && time.Popup.Width >= time.Width - 2, "popup " + time.Popup.Size);
            Assert.AreEqual("Time", panel.Box.AccessibleName);
            Assert.AreEqual("13:00", panel.Box.SelectedItem);
            Assert.AreEqual("11:30", panel.Box.Items[panel.Box.TopIndex], "with some earlier times above");
            Assert.AreEqual(At(13, 10), time.Value, "opening changes nothing");
            SendMessage(panel.Box.Handle, 0x100, (IntPtr)(int)Keys.Down, IntPtr.Zero);
            typeof(TimeListPanel).GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(panel, new object[] { new Message(), Keys.Enter });
            Application.DoEvents();
            Assert.IsFalse(time.Popup.Visible);
            Assert.AreEqual(At(13, 30), time.Value);

            time.OpenTimes();
            Rectangle row = panel.Box.GetItemRectangle(panel.Box.TopIndex);
            SendMessage(panel.Box.Handle, 0x201 /* WM_LBUTTONDOWN */, (IntPtr)1, (IntPtr)((row.Y + 5) << 16 | 20));
            SendMessage(panel.Box.Handle, 0x202 /* WM_LBUTTONUP */, IntPtr.Zero, (IntPtr)((row.Y + 5) << 16 | 20));
            Application.DoEvents();
            Assert.IsFalse(time.Popup.Visible);
            Assert.AreEqual(At(12, 0), time.Value);

            time.MinTime = At(16, 0);
            time.OpenTimes();
            Application.DoEvents();
            Assert.AreEqual(3 * rowHeight, panel.Box.Height, "a shorter list");
            Assert.IsTrue(time.Popup.Height < 4 * rowHeight, "popup " + time.Popup.Size);
            time.Popup.Close();
            time.MinTime = At(18, 0);
            time.OpenTimes();
            Assert.IsFalse(time.Popup.Visible, "nothing to pick");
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

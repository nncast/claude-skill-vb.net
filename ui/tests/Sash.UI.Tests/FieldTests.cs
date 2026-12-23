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
        public void Several_lines_keep_the_height_they_are_given()
        {
            foreach (bool heightFirst in new[] { true, false })
            {
                var field = new SashTextBox { LabelText = "Address" };
                int oneLine = field.Height;
                if (heightFirst) field.Size = new Size(300, 180);
                Assert.AreEqual(oneLine, field.Height);
                field.Multiline = true;
                if (!heightFirst) field.Size = new Size(300, 180);
                Show(field);
                Assert.AreEqual(new Size(300, 180), field.Size, "height first: " + heightFirst);
                Assert.IsTrue(field.InnerTextBox.Height > 90 && field.InnerTextBox.Bottom < field.Height, field.InnerTextBox.Bounds.ToString());

                field.Text = "Purok 1\r\nBrgy. San Isidro";
                Assert.AreEqual(2, field.InnerTextBox.Lines.Length);
                field.Font = new Font(field.Font.FontFamily, 14);
                field.Width = 260;
                Assert.AreEqual(new Size(260, 180), field.Size, "a new font keeps the height");
                field.Height = 10;
                Assert.IsTrue(field.Height >= oneLine, "never less than one line");
                field.Height = 180;
                field.Multiline = false;
                Assert.IsTrue(field.Height < 120, "back to one line: " + field.Height);
                field.Multiline = true;
                Assert.AreEqual(180, field.Height);
            }
        }

        [TestMethod]
        public void Several_lines_grow_with_the_form()
        {
            var field = new SashTextBox { Multiline = true, Size = new Size(200, 150) };
            var single = new SashTextBox { Size = new Size(200, 76) };
            int oneLine = single.Height;
            Show(single);
            Show(field);
            _form.Scale(new SizeF(1.5f, 1.5f));
            Assert.AreEqual(new Size(300, 225), field.Size, "scaled");
            Assert.AreEqual(oneLine, single.Height, "one line follows the font, not the scale");
            field.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            _form.Height += 40;
            Assert.AreEqual(265, field.Height, "anchored");
        }

        [TestMethod]
        public void The_first_line_lines_up_with_a_one_line_field()
        {
            SashTextBox one = Show(new SashTextBox { LabelText = "Name", Text = "Ana" });
            SashTextBox many = Show(new SashTextBox { LabelText = "Notes", Text = "Ana", Multiline = true, Height = 150 });
            foreach (string font in new[] { "Microsoft Sans Serif", "Segoe UI", "Candara" })
            {
                _form.Font = new Font(font, 12);
                Point a = one.InnerTextBox.Location + (Size)one.InnerTextBox.GetPositionFromCharIndex(0);
                Point b = many.InnerTextBox.Location + (Size)many.InnerTextBox.GetPositionFromCharIndex(0);
                Assert.IsTrue(Math.Abs(a.X - b.X) <= 1 && Math.Abs(a.Y - b.Y) <= 1, font + ": " + a + " and " + b);
            }
        }

        [TestMethod]
        public void A_password_never_gets_several_lines()
        {
            foreach (bool passwordFirst in new[] { true, false })
            {
                var field = new SashTextBox();
                if (passwordFirst) field.UseSystemPasswordChar = true;
                field.Multiline = true;
                field.UseSystemPasswordChar = true;
                field.Text = "secret";
                Show(field);
                Assert.IsFalse(field.InnerTextBox.Multiline);
                Assert.IsTrue(field.InnerTextBox.UseSystemPasswordChar);
                Assert.AreNotEqual('\0', field.InnerTextBox.PasswordChar);
                field.UseSystemPasswordChar = false;
                Assert.IsTrue(field.InnerTextBox.Multiline, "and has them once it is not a password");
            }
        }

        [TestMethod]
        public void Enter_saves_unless_the_field_accepts_it()
        {
            SashTextBox field = Show(new SashTextBox { Multiline = true, Height = 150 });
            int saves = 0;
            _other.Click += (s, e) => saves++;
            _form.AcceptButton = _other;
            field.InnerTextBox.Focus();
            Assert.IsTrue(PreProcess(field.InnerTextBox, Keys.Enter));
            Assert.AreEqual(1, saves);
            field.AcceptsReturn = true;
            Assert.IsFalse(PreProcess(field.InnerTextBox, Keys.Enter), "left for the text box");
            Assert.AreEqual(1, saves);
        }

        private static bool PreProcess(Control control, Keys key)
        {
            Message message = Message.Create(control.Handle, 0x100 /* WM_KEYDOWN */, (IntPtr)(int)key, IntPtr.Zero);
            return control.PreProcessMessage(ref message);
        }

        [TestMethod]
        public void A_refusal_goes_away_when_the_value_changes()
        {
            var combo = new SashComboBox();
            combo.Items.AddRange(new object[] { "Water", "Container" });
            var changes = new System.Collections.Generic.Dictionary<SashField, Action>();
            var text = new SashTextBox();
            var number = new SashNumberBox();
            var date = new SashDateBox();
            var time = new SashTimeBox();
            changes[text] = () => text.Text = "x";
            changes[number] = () => number.Value = 5;
            changes[combo] = () => combo.InnerComboBox.SelectedIndex = 1;
            changes[date] = () => date.Value = new DateTime(2026, 12, 24);
            changes[time] = () => time.InnerTextBox.Text = "9";
            foreach (var pair in changes)
            {
                SashField field = Show(pair.Key);
                string name = field.GetType().Name;
                Assert.IsFalse(field.Refuse("Not this"));
                Assert.AreEqual("Not this", field.ErrorText, name);
                Assert.IsTrue(field.ContainsFocus, name + " has the cursor");
                pair.Value();
                Assert.AreEqual("", field.ErrorText, name);
                field.ErrorText = "Stays";
                field.Text = "";
                Assert.AreEqual("Stays", field.ErrorText, name + ": the app's own error is the app's to clear");
            }
            text.Refuse("One");
            text.TextChanged += (s, e) => text.ErrorText = "Two";
            text.Text = "y";
            Assert.AreEqual("Two", text.ErrorText, "a handler can say something new");
        }

        [TestMethod]
        public void All_filled_marks_what_is_empty_and_goes_to_the_first()
        {
            SashTextBox name = Show(new SashTextBox { Text = "Ana" });
            SashTextBox address = Show(new SashTextBox { Text = "  " });
            SashComboBox kind = Show(new SashComboBox());
            SashDateBox date = Show(new SashDateBox());
            date.InnerTextBox.Text = "soon";
            Assert.IsFalse(SashField.AllFilled(name, address, kind, date));
            Assert.AreEqual("", name.ErrorText);
            Assert.AreEqual("This is required", address.ErrorText);
            Assert.AreEqual("This is required", kind.ErrorText);
            Assert.AreEqual("", date.ErrorText, "it explains itself");
            StringAssert.StartsWith(date.InnerTextBox.AccessibleDescription, "Enter a date");
            Assert.IsTrue(address.ContainsFocus);

            kind.Items.Add("Water");
            kind.SelectedIndex = 0;
            address.Text = "Purok 1";
            Assert.IsFalse(SashField.AllFilled(name, address, kind, date));
            Assert.IsTrue(date.ContainsFocus, "a date nobody can read is not filled in");
            date.InnerTextBox.Text = "12/24/2026";
            name.Refuse("Already used");
            Assert.IsTrue(SashField.AllFilled(name, address, kind, date));
            Assert.AreEqual("", name.ErrorText, "judged again on every save");
            Assert.IsTrue(SashField.AllFilled());
        }

        [TestMethod]
        public void Combo_bound_to_a_table_can_be_cleared()
        {
            var table = new DataTable();
            table.Columns.Add("id", typeof(int));
            table.Columns.Add("name", typeof(string));
            table.Rows.Add(1, "Mask");
            table.Rows.Add(2, "Scalpel");
            table.Rows.Add(3, "Syringe");
            SashComboBox combo = Show(new SashComboBox());
            combo.DataSource = table;
            combo.DisplayMember = "name";
            combo.ValueMember = "id";

            combo.SelectedValue = 3;
            Assert.AreEqual("Syringe", combo.Text);
            combo.SelectedIndex = -1;

            Assert.AreEqual(-1, combo.SelectedIndex);
            Assert.AreEqual("", combo.Text);
        }

        [TestMethod]
        public void Combo_that_allows_typing_draws_its_text_like_the_other_fields()
        {
            SashComboBox combo = Show(new SashComboBox { DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 12f) });
            combo.Text = "Typed in";
            IntPtr edit = FindWindowEx(combo.InnerComboBox.Handle, IntPtr.Zero, "Edit", null);
            Assert.AreNotEqual(IntPtr.Zero, edit);

            IntPtr font = SendMessage(edit, 0x31, IntPtr.Zero, IntPtr.Zero); // WM_GETFONT
            Assert.AreNotEqual(IntPtr.Zero, font, "the edit window was left with the system font");
            using (Font used = Font.FromHfont(font)) Assert.AreEqual("Segoe UI", used.Name);

            foreach (SashTheme theme in new[] { SashTheme.Light(), SashTheme.Dark() })
            {
                SashTheme.Apply(theme, _form);
                using (var bitmap = new Bitmap(1, 1))
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    IntPtr dc = g.GetHdc();
                    SendMessage(combo.InnerComboBox.Handle, 0x133, dc, edit); // WM_CTLCOLOREDIT
                    int back = GetBkColor(dc), ink = GetTextColor(dc);
                    g.ReleaseHdc(dc);
                    Assert.AreEqual(ColorTranslator.ToWin32(combo.InnerComboBox.BackColor), back);
                    Assert.AreEqual(ColorTranslator.ToWin32(combo.InnerComboBox.ForeColor), ink);
                }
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

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern int GetBkColor(IntPtr dc);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern int GetTextColor(IntPtr dc);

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

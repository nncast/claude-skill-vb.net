using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Sash.UI.Controls;
using Sash.UI.Theming;

namespace Sash.UI.Tests
{
    [STATestClass]
    public class ListTests : TestBase
    {
        private const string Peso = "\u20b1";

        private static SashListView List(params string[] rows)
        {
            var list = new SashListView { Size = new Size(400, 200), Sortable = true, MultiSelect = false };
            list.Columns.Add("Name", 120);
            list.Columns.Add("Value", 100);
            foreach (string row in rows) list.Items.Add(new ListViewItem(row.Split('|')));
            return list;
        }

        private static string Names(ListView list) { return string.Concat(list.Items.Cast<ListViewItem>().Select(i => i.Text)); }

        private static void AssertOrder(string expected, params string[] cells)
        {
            Assert.AreEqual(expected, string.Join(",", CellOrder.Sort(cells, false).Select(i => cells[i])));
        }

        [TestMethod]
        public void Numbers_sort_by_value()
        {
            AssertOrder("9,10,100", "10", "100", "9");
            AssertOrder("-5,(3.00),0,1200.50", "1200.50", "-5", "0", "(3.00)");
            CollectionAssert.AreEqual(new[] { 1, 0 }, CellOrder.Sort(new[] { "1,200", "300" }, false));
        }

        [TestMethod]
        public void Money_dates_percents_and_names_sort()
        {
            AssertOrder(Peso + "35.00," + Peso + "490.00," + Peso + "1120.00", Peso + "1120.00", Peso + "35.00", Peso + "490.00");
            AssertOrder("$5,$40", "$40", "$5");
            AssertOrder("5%,40%", "40%", "5%");
            AssertOrder("12/9/2025,1/2/2026,11/30/2026", "11/30/2026", "1/2/2026", "12/9/2025");
            AssertOrder("ana,Ben,carla", "carla", "Ben", "ana");
            AssertOrder("10,9,x", "x", "9", "10"); // One word makes the column text.
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-GB", false);
            AssertOrder("2/1/2026,30/11/2026", "30/11/2026", "2/1/2026");
        }

        [TestMethod]
        public void Blanks_are_last_both_ways_and_equal_cells_keep_their_order()
        {
            string[] cells = { "", "2", "1", "2", "" };
            CollectionAssert.AreEqual(new[] { 2, 1, 3, 0, 4 }, CellOrder.Sort(cells, false));
            CollectionAssert.AreEqual(new[] { 1, 3, 2, 0, 4 }, CellOrder.Sort(cells, true));
        }

        [TestMethod]
        public void Clicking_a_heading_sorts_then_reverses_and_keeps_the_selection()
        {
            SashListView list = Show(List("a|10", "b|9", "c|100"));
            list.Items[2].Selected = true;
            list.Items[0].Tag = "kept";
            Click(list, 1);
            Assert.AreEqual("bac", Names(list));
            Assert.AreEqual(SortOrder.Ascending, list.SortDirection);
            Assert.AreEqual("c", list.SelectedItems[0].Text);
            Assert.AreEqual("kept", list.Items[1].Tag);
            Click(list, 1);
            Assert.AreEqual("cab", Names(list));
            Click(list, 0);
            Assert.AreEqual("abc", Names(list), "another column starts ascending");

            list.Sortable = false;
            Assert.AreEqual(-1, list.SortColumn);
            Click(list, 1);
            Assert.AreEqual("abc", Names(list), "off");
        }

        private static void Click(ListView list, int column)
        {
            typeof(ListView).GetMethod("OnColumnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(list, new object[] { new ColumnClickEventArgs(column) });
        }

        [TestMethod]
        public void Filling_the_list_again_keeps_the_order()
        {
            SashListView list = Show(List("a|10", "b|9"));
            list.SortBy(1, SortOrder.Ascending);
            list.BeginUpdate();
            list.Items.Clear();
            foreach (string row in new[] { "x|30", "y|4", "z|20" }) list.Items.Add(new ListViewItem(row.Split('|')));
            list.EndUpdate();
            Wait(30);
            Assert.AreEqual("yzx", Names(list));
            list.Items.Add(new ListViewItem(new[] { "w", "25" }));
            Wait(30);
            Assert.AreEqual("yzwx", Names(list));
        }

        [TestMethod]
        public void Rows_with_missing_cells_sort_too()
        {
            SashListView list = Show(List("a", "b|2", "c|1"));
            list.SortBy(1, SortOrder.Ascending);
            Assert.AreEqual("cba", Names(list));
            list.SortBy(7, SortOrder.Ascending); // No such column.
        }

        [TestMethod]
        public void One_column_takes_up_the_spare_width_without_a_scroll_bar()
        {
            SashListView list = List();
            list.StretchColumn = 0;
            Show(list);
            Assert.AreEqual(list.ClientSize.Width, list.Columns[0].Width + list.Columns[1].Width);
            list.Width = 520;
            Assert.AreEqual(list.ClientSize.Width, list.Columns[0].Width + list.Columns[1].Width);
            list.Columns[1].Width = 150;
            Assert.AreEqual(list.ClientSize.Width, list.Columns[0].Width + list.Columns[1].Width);

            int before = list.ClientSize.Width;
            for (int i = 0; i < 60; i++) list.Items.Add(new ListViewItem(new[] { "row", "1" }));
            Wait(30);
            Assert.IsTrue(list.ClientSize.Width < before, "the vertical scroll bar shows");
            Assert.AreEqual(list.ClientSize.Width, list.Columns[0].Width + list.Columns[1].Width);
            Assert.AreEqual(0, GetWindowLong(list.Handle, -16) & 0x100000, "no horizontal scroll bar");

            list.Width = 120; // Too narrow for the others.
            Assert.IsTrue(list.Columns[0].Width >= 60);
        }

        [TestMethod]
        public void Shrinking_a_stretched_list_brings_one_scroll_bar_not_two()
        {
            SashListView list = List("a|1", "b|2", "c|3", "d|4", "e|5", "f|6");
            list.StretchColumn = 0;
            list.Size = new Size(400, 300);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Show(list);
            foreach (int widen in new[] { 120, 0, -100 })
            {
                _form.ClientSize = new Size(600, 400);
                Wait(20);
                Assert.AreEqual(0, GetWindowLong(list.Handle, -16) & 0x300000, "no scroll bars yet");
                _form.Size += new Size(widen, -180);
                Wait(20);
                Assert.AreEqual(0x200000, GetWindowLong(list.Handle, -16) & 0x300000, "widened by " + widen);
                Assert.AreEqual(list.ClientSize.Width, list.Columns[0].Width + list.Columns[1].Width);
            }
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr window, int index);

        [TestMethod]
        public void Columns_scale_with_the_form()
        {
            SashListView list = Show(List("a|1"));
            list.Columns.Add("Id", 0);
            _form.Scale(new SizeF(1.5f, 1.5f));
            CollectionAssert.AreEqual(new[] { 180, 150, 0 }, list.Columns.Cast<ColumnHeader>().Select(c => c.Width).ToArray());
            list.StretchColumn = 0;
            _form.Scale(new SizeF(2, 2));
            Assert.AreEqual(300, list.Columns[1].Width);
            Assert.AreEqual(list.ClientSize.Width, list.Columns[0].Width + 300);
        }

        [TestMethod]
        public void Rows_are_tall_enough_to_hit()
        {
            SashListView list = Show(List("a|1", "b|2"));
            Assert.IsTrue(list.Items[0].Bounds.Height >= 24, "row " + list.Items[0].Bounds.Height);
            int small = list.Items[0].Bounds.Height;
            list.Font = new Font("Segoe UI", 16);
            Assert.IsTrue(list.Items[0].Bounds.Height > small);
        }

        [TestMethod]
        public void Every_row_can_be_read_in_every_state()
        {
            foreach (SashTheme theme in new[] { SashTheme.Light(), SashTheme.Dark(), SashTheme.Light().WithAccent(Color.Yellow), SashTheme.Dark().WithAccent(Color.DarkRed) })
            {
                SashTheme.Current = theme;
                using (SashListView list = List("a|1", "b|2", "c|3", "d|4", "own|5", "fill|6"))
                {
                    _form.Controls.Add(list);
                    _form.Show();
                    list.SetTone(list.Items[1], SashTone.Success);
                    list.SetTone(list.Items[2], SashTone.Warning);
                    list.SetTone(list.Items[3], SashTone.Danger);
                    list.Items[4].ForeColor = Color.Yellow; // Unreadable on white, so not used as it is.
                    list.Items[5].BackColor = Color.Navy;
                    foreach (bool selected in new[] { false, true })
                    foreach (ListViewItem item in list.Items)
                    {
                        item.Selected = selected;
                        double ratio = SashContrast.Ratio(list.CellInk(item, item.SubItems[0]), list.RowFill(item));
                        Assert.IsTrue(ratio >= 4.5, item.Text + " selected " + selected + ": " + ratio);
                    }
                    list.SelectedItems.Clear();
                    Assert.AreEqual(theme.Danger, list.CellInk(list.Items[3], list.Items[3].SubItems[0]));
                }
            }
        }

        [TestMethod]
        public void High_contrast_uses_the_selection_colours_of_windows()
        {
            SashListView list = Show(List("a|1"));
            SashTheme.IsHighContrast = () => true;
            list.ApplyTheme();
            list.Items[0].ForeColor = Color.Lime;
            Assert.AreEqual(SystemColors.WindowText, list.CellInk(list.Items[0], list.Items[0].SubItems[0]));
            list.Items[0].Selected = true;
            Assert.AreEqual(SystemColors.Highlight, list.RowFill(list.Items[0]));
            Assert.AreEqual(SystemColors.HighlightText, list.CellInk(list.Items[0], list.Items[0].SubItems[0]));
        }

        [TestMethod]
        public void Settings_made_before_the_window_exists_survive()
        {
            SashListView list = List("b|2", "a|1");
            list.SortBy(0, SortOrder.Ascending);
            Show(list);
            Wait(30);
            Assert.AreEqual("ab", Names(list));
            SashTheme.Apply(SashTheme.Dark(), _form);
            Assert.AreEqual(SashTheme.Dark().Surface, list.BackColor);
            list.CheckBoxes = true; // Rebuilds the native window.
            Wait(30);
            Assert.AreEqual("ab", Names(list));
            Assert.IsTrue(list.Items[0].Bounds.Height >= 24);
        }

        [TestMethod]
        public void Removing_the_row_under_the_pointer_is_harmless()
        {
            SashListView list = Show(List("a|1", "b|2"));
            Rectangle row = list.Items[1].Bounds;
            typeof(Control).GetMethod("OnMouseMove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(list, new object[] { new MouseEventArgs(MouseButtons.None, 0, row.X + 20, row.Y + 5, 0) });
            Assert.AreEqual(SashTheme.Light().Page, list.RowFill(list.Items[1]));
            list.Items.Clear();
            typeof(Control).GetMethod("OnMouseLeave", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(list, new object[] { EventArgs.Empty });
        }
    }
}

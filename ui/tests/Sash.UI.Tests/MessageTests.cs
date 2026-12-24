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
    public class MessageTests : TestBase
    {
        // Runs something on the dialog as soon as it opens, then closes it if it is still there.
        private static T During<T>(Func<T> open, Action<MessageForm> act)
        {
            Exception failure = null;
            var timer = new Timer { Interval = 20 };
            timer.Tick += (s, e) =>
            {
                MessageForm form = Application.OpenForms.OfType<MessageForm>().FirstOrDefault();
                if (form == null) return;
                timer.Stop();
                try { act(form); } catch (Exception x) { failure = x; }
                if (form.Visible) form.Close();
            };
            timer.Start();
            T result = open();
            timer.Dispose();
            if (failure != null) throw new Exception(failure.Message, failure);
            return result;
        }

        private static SashButton Named(Form form, string text) { return form.Controls.OfType<SashButton>().Single(b => b.Text == text); }

        [TestMethod]
        public void Confirm_is_true_only_for_the_action()
        {
            _form.Show();
            Assert.IsTrue(During(() => SashMessage.Confirm(_form, "Save?", "Save"), f => Named(f, "Save").PerformClick()));
            Assert.IsFalse(During(() => SashMessage.Confirm(_form, "Save?", "Save"), f => Named(f, "Cancel").PerformClick()));
            Assert.IsFalse(During(() => SashMessage.Confirm(_form, "Save?", "Save"), f => f.CancelButton.PerformClick()), "Esc");
            Assert.IsFalse(During(() => SashMessage.Confirm(_form, "Save?", "Save"), f => f.Close()), "the title bar cross");
            Assert.ThrowsException<ArgumentException>(() => SashMessage.Confirm(_form, "Save?", ""));
        }

        [TestMethod]
        public void Enter_does_no_harm_when_the_action_is_dangerous()
        {
            _form.Show();
            _form.Text = "Orders";
            During(() => SashMessage.Confirm(_form, "Delete it?", "Delete", SashTone.Danger, cancel: "Keep it"), f =>
            {
                Assert.AreEqual("Keep it", ((Button)f.AcceptButton).Text);
                Assert.AreSame<object>(f.AcceptButton, f.ActiveControl);
                Assert.AreEqual(SashButtonVariant.Destructive, Named(f, "Delete").Variant);
                Assert.AreEqual("Orders", f.Text, "titled after the owner");
                Assert.AreEqual("Delete it?", f.AccessibleDescription);
            });
            During(() => SashMessage.Confirm(_form, "Save?", "Save"), f => Assert.AreSame<object>(Named(f, "Save"), f.ActiveControl));
        }

        [TestMethod]
        public void A_message_fits_its_text_and_buttons()
        {
            _form.Show();
            foreach (int dpi in new[] { 96, 144, 192 })
            {
                SashDraw.FakeDpi = dpi;
                foreach (string text in new[] { "Hi", new string('w', 300), string.Join(" ", Enumerable.Repeat("words", 80)), string.Join("\n", Enumerable.Range(1, 200)) })
                    During(() => SashMessage.Confirm(_form, text, "Delete every order that was cancelled", SashTone.Danger), f =>
                    {
                        Rectangle inside = f.ClientRectangle;
                        Panel body = f.Controls.OfType<Panel>().Single();
                        foreach (Control c in f.Controls) Assert.IsTrue(inside.Contains(c.Bounds), dpi + " " + c.GetType().Name + " " + c.Bounds + " in " + inside);
                        foreach (SashButton b in f.Controls.OfType<SashButton>())
                        {
                            Assert.IsTrue(b.Top >= body.Bottom);
                            Assert.IsTrue(b.Width >= TextRenderer.MeasureText(b.Text, b.Font).Width, b.Text);
                        }
                        Assert.IsTrue(f.Height <= Screen.PrimaryScreen.WorkingArea.Height);
                        Assert.IsTrue(body.Controls[0].Height <= body.ClientSize.Height || body.VerticalScroll.Visible, "the rest can be scrolled to");
                    });
            }
        }

        [TestMethod]
        public void A_page_in_a_panel_can_own_a_message()
        {
            var page = new Form { TopLevel = false };
            _form.Controls.Add(page);
            _form.Show();
            page.Show();
            During(() => { SashMessage.Show(page, "Saved"); return 0; }, f => Assert.AreSame(_form, f.Owner));
            SashToast.Show(page, "Saved");
            Assert.AreSame(_form, SashToast.Showing.Owner);
        }

        [TestMethod]
        public void A_toast_sits_in_the_window_and_leaves_the_keyboard_alone()
        {
            Show(new TextBox()).Focus();
            Control focused = _form.ActiveControl;
            SashToast.Show(_form, "Order saved");
            ToastForm first = SashToast.Showing;
            Wait(20);
            Assert.IsTrue(first.Visible);
            Assert.AreSame(focused, _form.ActiveControl);
            Rectangle inside = _form.RectangleToScreen(_form.ClientRectangle);
            Assert.IsTrue(inside.Contains(first.Bounds), first.Bounds + " in " + inside);

            SashToast.Show(_form, "Order printed");
            Assert.IsTrue(first.IsDisposed, "a new one takes its place");
            SashToast.Hide();
            Assert.IsNull(SashToast.Showing);
            SashToast.Show(_form, ""); // Nothing to say.
            Assert.IsNull(SashToast.Showing);
        }

        [TestMethod]
        public void A_toast_stays_long_enough_to_read()
        {
            _form.Show();
            SashToast.Show(_form, "Saved");
            int shortest = SashToast.Showing.Lasts;
            Assert.IsTrue(shortest >= 2500);
            SashToast.Show(_form, string.Join(" ", Enumerable.Repeat("words", 40)));
            Assert.IsTrue(SashToast.Showing.Lasts > shortest * 2);
            Assert.IsTrue(_form.RectangleToScreen(_form.ClientRectangle).Contains(SashToast.Showing.Bounds), "and it wraps");
        }

        [TestMethod]
        public void A_toast_outlives_the_dialog_that_showed_it()
        {
            _form.Show();
            using (var dialog = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) })
            {
                dialog.Shown += (s, e) => { SashToast.Show(dialog, "Saved"); dialog.Close(); };
                dialog.ShowDialog(_form);
            }
            Wait(20);
            Assert.IsNotNull(SashToast.Showing);
            Assert.IsTrue(SashToast.Showing.Visible);
            Assert.AreSame(_form, SashToast.Showing.Owner);
        }
    }
}

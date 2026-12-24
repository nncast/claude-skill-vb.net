using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Sash.UI.Controls;
using Sash.UI.Theming;

namespace Sash.UI.Tests
{
    /// <summary>An off screen form, in English and the light theme.</summary>
    public abstract class TestBase
    {
        private CultureInfo _culture;
        protected Form _form;
        protected Button _other;

        [TestInitialize]
        public void Open()
        {
            _culture = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US", false);
            MessageForm.Quiet = true;
            _form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000), ClientSize = new Size(600, 400) };
            _other = new Button { Location = new Point(500, 370) };
        }

        [TestCleanup]
        public void Close()
        {
            SashToast.Hide();
            _form.Dispose();
            Thread.CurrentThread.CurrentCulture = _culture;
            SashDraw.FakeDpi = null;
            SashTheme.IsHighContrast = () => SystemInformation.HighContrast;
            SashTheme.Current = SashTheme.Light();
        }

        protected T Show<T>(T control) where T : Control
        {
            _form.Controls.Add(control);
            _form.Controls.Add(_other);
            _form.Show();
            return control;
        }

        protected static void Wait(int milliseconds)
        {
            int start = Environment.TickCount;
            do { Application.DoEvents(); Thread.Sleep(5); } while (Environment.TickCount - start < milliseconds);
        }

        protected static bool Press(Control control, Keys key)
        {
            var message = new Message { Msg = 0x100, WParam = (IntPtr)(int)(key & Keys.KeyCode) };
            return (bool)typeof(Control).GetMethod("ProcessCmdKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(control, new object[] { message, key });
        }
    }
}

using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace SteamStudio
{
    internal static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        private static void Main(string[] args)
        {
            bool created;
            _mutex = new Mutex(true, "SteamStudio.OBlock.SingleInstance", out created);
            if (!created)
            {
                ActivateExisting();
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
            {
                try
                {
                    MessageBox.Show("Steam Studio столкнулся с ошибкой:\n" + e.Exception.Message,
                        "Steam Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try
                {
                    var ex = e.ExceptionObject as Exception;
                    MessageBox.Show("Steam Studio столкнулся с ошибкой:\n" + (ex != null ? ex.Message : "неизвестная ошибка"),
                        "Steam Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };

            bool startup = args != null && args.Any(a => string.Equals(a, "--startup", StringComparison.OrdinalIgnoreCase));
            try
            {
                Application.Run(new StudioForm(startup));
            }
            catch (Exception ex)
            {
                try
                {
                    System.IO.File.AppendAllText(System.IO.Path.Combine(Settings.DataDir, "crash.log"),
                        DateTime.Now.ToString("s") + Environment.NewLine + ex + Environment.NewLine);
                    MessageBox.Show("Steam Studio не смог запуститься:\n" + ex.Message, "Steam Studio",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            }
            GC.KeepAlive(_mutex);
        }

        private static void ActivateExisting()
        {
            try
            {
                IntPtr hwnd = FindWindow(null, "Steam Studio");
                if (hwnd != IntPtr.Zero)
                {
                    ShowWindow(hwnd, 9);
                    SetForegroundWindow(hwnd);
                }
            }
            catch { }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}
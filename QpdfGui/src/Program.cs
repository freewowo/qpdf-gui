using System;
using System.Threading;
using System.Windows.Forms;

namespace QpdfGui
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            int startPanel = 0;
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (a.StartsWith("--panel=", StringComparison.OrdinalIgnoreCase))
                    {
                        int v;
                        if (int.TryParse(a.Substring("--panel=".Length), out v)) startPanel = v;
                    }
                }
            }

            Application.ThreadException += (s, e) =>
                ShowFatal(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                ShowFatal(e.ExceptionObject as Exception);

            Application.Run(new MainForm(startPanel));
        }

        private static void ShowFatal(Exception ex)
        {
            string msg = ex == null ? "未知错误" : ex.Message;
            try
            {
                string dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QpdfGui");
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "error.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  "
                    + (ex == null ? "unknown" : ex.ToString()) + Environment.NewLine);
            }
            catch
            {
            }

            try
            {
                MessageBox.Show("程序遇到错误：\n\n" + msg, "qpdf GUI",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
                // 忽略
            }
        }
    }
}

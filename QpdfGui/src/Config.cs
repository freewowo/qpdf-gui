using System;
using System.IO;

namespace QpdfGui
{
    /// <summary>保存用户手动指定的 qpdf.exe 路径，避免每次启动重新探测。</summary>
    internal static class Config
    {
        private static string Dir
        {
            get
            {
                string d = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QpdfGui");
                try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); }
                catch { }
                return d;
            }
        }

        private static string FilePath
        {
            get { return Path.Combine(Dir, "qpdf.path"); }
        }

        public static string LoadQpdfPath()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                string p = File.ReadAllText(FilePath).Trim();
                return p.Length > 0 && File.Exists(p) ? p : null;
            }
            catch
            {
                return null;
            }
        }

        public static void SaveQpdfPath(string path)
        {
            try { File.WriteAllText(FilePath, path ?? ""); }
            catch { }
        }
    }
}

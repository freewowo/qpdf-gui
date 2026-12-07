using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace QpdfGui
{
    internal static class Util
    {
        public static string[] PickPdfFiles(IWin32Window owner, bool multi)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = multi ? "选择 PDF 文件（可多选）" : "选择 PDF 文件";
                dlg.Filter = "PDF 文件 (*.pdf)|*.pdf|所有文件 (*.*)|*.*";
                dlg.Multiselect = multi;
                dlg.CheckFileExists = true;
                if (dlg.ShowDialog(owner) != DialogResult.OK) return new string[0];
                return dlg.FileNames;
            }
        }

        public static string PickSavePdf(IWin32Window owner, string suggestedName)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "选择输出文件";
                dlg.Filter = "PDF 文件 (*.pdf)|*.pdf";
                dlg.OverwritePrompt = true;
                dlg.AddExtension = true;
                dlg.DefaultExt = "pdf";
                if (!string.IsNullOrEmpty(suggestedName)) dlg.FileName = suggestedName;
                if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
                return dlg.FileName;
            }
        }

        public static string PickFolder(IWin32Window owner, string description)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = description;
                dlg.ShowNewFolderButton = true;
                if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
                return dlg.SelectedPath;
            }
        }

        /// <summary>为输出建议一个不冲突的文件名。</summary>
        public static string SuggestOutput(string inputPath, string suffix)
        {
            if (string.IsNullOrEmpty(inputPath)) return "";
            string dir = Path.GetDirectoryName(inputPath);
            string name = Path.GetFileNameWithoutExtension(inputPath);
            string candidate = Path.Combine(dir, name + suffix + ".pdf");
            int i = 2;
            while (File.Exists(candidate))
            {
                candidate = Path.Combine(dir, name + suffix + "_" + i + ".pdf");
                i++;
            }
            return candidate;
        }

        /// <summary>页范围语法基本校验：允许数字、逗号、短横线、z、r、x、冒号修饰。</summary>
        public static bool IsPageRangeLooksValid(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            string t = text.Trim().ToLowerInvariant();
            if (t.Length == 0) return true;
            foreach (char c in t)
            {
                bool ok = (c >= '0' && c <= '9') || c == ',' || c == '-' || c == 'z' || c == 'r'
                          || c == 'x' || c == ':' || c == 'e' || c == 'v' || c == 'n' || c == 'o' || c == 'd';
                if (!ok) return false;
            }
            return true;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.00") + " MB";
        }

        /// <summary>生成命令行显示文本，敏感参数以星号替代。</summary>
        public static string DisplayArgs(IList<string> args)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < args.Count; i++)
            {
                if (i > 0) sb.Append(' ');
                string a = args[i];
                if (a.StartsWith("--password=") || a.StartsWith("--user-password=") || a.StartsWith("--owner-password="))
                {
                    int eq = a.IndexOf('=');
                    string val = a.Substring(eq + 1);
                    sb.Append(a.Substring(0, eq + 1));
                    sb.Append(val.Length > 0 ? "********" : "");
                    continue;
                }
                if (a == "--encrypt")
                {
                    sb.Append(a);
                    continue;
                }
                sb.Append(QpdfRunner.Quote(a));
            }
            return sb.ToString();
        }

        public static void RevealInExplorer(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\"");
                }
                else if (Directory.Exists(path))
                {
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + path + "\"");
                }
            }
            catch
            {
                // 忽略
            }
        }
    }
}

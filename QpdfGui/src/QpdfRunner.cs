using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace QpdfGui
{
    public enum LogKind
    {
        Info,
        Command,
        Output,
        Error,
        Success
    }

    public sealed class QpdfStep
    {
        public List<string> Args = new List<string>();
        public string DisplayArgs = "";
        public string WorkingDir = "";
    }

    public sealed class QpdfJob
    {
        public string Title = "";
        public List<QpdfStep> Steps = new List<QpdfStep>();
        /// <summary>单文件输出时的目标路径；为 null 表示批量输出（如拆分）。</summary>
        public string OutputFile;
        /// <summary>批量输出时的目录。</summary>
        public string OutputDirectory;
        /// <summary>某一步失败后是否继续执行后续步骤（信息查看类任务需要）。</summary>
        public bool ContinueOnError;
    }

    public sealed class QpdfResult
    {
        public int ExitCode;
        public string StdOut = "";
        public string StdErr = "";
        public bool Success { get { return ExitCode == 0; } }
    }

    /// <summary>
    /// qpdf 可执行文件的定位、调用与输出捕获。
    /// 兼容 .NET 4.0：不使用 async/await，不使用 ProcessStartInfo.ArgumentList。
    /// </summary>
    public sealed class QpdfRunner
    {
        public string ExePath { get; private set; }
        public string Version { get; private set; }
        public string LocateError { get; private set; }

        public bool Found { get { return !string.IsNullOrEmpty(ExePath); } }

        public static QpdfRunner Locate()
        {
            var r = new QpdfRunner();
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var candidates = new List<string>();

            // 0) 用户手动指定过的路径优先
            string saved = Config.LoadQpdfPath();
            if (!string.IsNullOrEmpty(saved)) candidates.Add(saved);

            // 1) 随程序分发的内置副本优先
            candidates.Add(Path.Combine(baseDir, "qpdf", "bin", "qpdf.exe"));
            candidates.Add(Path.Combine(baseDir, "qpdf", "qpdf.exe"));
            candidates.Add(Path.Combine(baseDir, "qpdf.exe"));

            // 2) PATH 环境变量
            string pathVar = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathVar))
            {
                foreach (string p in pathVar.Split(';'))
                {
                    string t = p.Trim();
                    if (t.Length > 0) candidates.Add(Path.Combine(t, "qpdf.exe"));
                }
            }

            // 3) 官方安装包默认路径
            candidates.Add(@"C:\Program Files\qpdf\bin\qpdf.exe");
            candidates.Add(@"C:\Program Files (x86)\qpdf\bin\qpdf.exe");
            candidates.Add(@"C:\Program Files\qpdf\qpdf.exe");
            candidates.Add(@"C:\Program Files (x86)\qpdf\qpdf.exe");

            foreach (string c in candidates)
            {
                try
                {
                    if (File.Exists(c))
                    {
                        r.ExePath = c;
                        break;
                    }
                }
                catch
                {
                    // 忽略无权限的路径
                }
            }

            if (r.Found)
            {
                r.Version = r.ProbeVersion();
                if (r.Version == null) r.LocateError = "找到了 qpdf.exe，但执行失败（可能缺少运行库）。";
            }
            else
            {
                r.LocateError = "未找到 qpdf.exe。请将 qpdf 的 bin 目录放到程序目录下的 qpdf\\bin，或安装官方版本。";
            }

            return r;
        }

        private string ProbeVersion()
        {
            try
            {
                var psi = new ProcessStartInfo(ExePath, "--version")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                using (var p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(8000))
                    {
                        try { p.Kill(); } catch { }
                        return null;
                    }
                    if (p.ExitCode != 0) return null;
                    string first = output.Replace("\r", "").Split('\n')[0].Trim();
                    if (first.Length == 0) return null;
                    // "qpdf version 12.4.3" -> "12.4.3"
                    int idx = first.ToLowerInvariant().IndexOf("version", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        string ver = first.Substring(idx + "version".Length).Trim();
                        if (ver.Length > 0) return ver;
                    }
                    return first;
                }
            }
            catch
            {
                return null;
            }
        }

        public QpdfResult Run(IList<string> args, string workingDir, Action<string, LogKind> log,
            Action<string> onStdOut = null, ManualResetEvent cancel = null)
        {
            var result = new QpdfResult();
            try
            {
                var psi = new ProcessStartInfo(ExePath, JoinArgs(args))
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                if (!string.IsNullOrEmpty(workingDir)) psi.WorkingDirectory = workingDir;

                var sbOut = new StringBuilder();
                var sbErr = new StringBuilder();

                using (var p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += (s, e) =>
                    {
                        if (e.Data == null) return;
                        sbOut.AppendLine(e.Data);
                        if (onStdOut != null) onStdOut(e.Data);
                    };
                    p.ErrorDataReceived += (s, e) =>
                    {
                        if (e.Data == null) return;
                        sbErr.AppendLine(e.Data);
                        if (log != null) log(e.Data, LogKind.Output);
                    };

                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();

                    while (!p.WaitForExit(200))
                    {
                        if (cancel != null && cancel.WaitOne(0))
                        {
                            try { p.Kill(); } catch { }
                            result.ExitCode = -1;
                            result.StdErr = "已取消。";
                            return result;
                        }
                    }
                    p.WaitForExit();
                    result.ExitCode = p.ExitCode;
                }

                result.StdOut = sbOut.ToString();
                result.StdErr = sbErr.ToString();
                return result;
            }
            catch (Exception ex)
            {
                result.ExitCode = -2;
                result.StdErr = ex.Message;
                return result;
            }
        }

        /// <summary>按 Windows 命令行规则为单个参数加引号并转义。</summary>
        public static string Quote(string s)
        {
            if (s == null) return "\"\"";
            bool needQuote = s.Length == 0 || s.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) >= 0;
            if (!needQuote) return s;

            var sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in s)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                    continue;
                }
                if (backslashes > 0)
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                }
                sb.Append(c);
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        public static string JoinArgs(IList<string> args)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < args.Count; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(Quote(args[i]));
            }
            return sb.ToString();
        }
    }
}

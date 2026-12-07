using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class InfoPanel : OperationPanel
    {
        private TextBox _input;
        private TextBox _result;

        public InfoPanel()
            : base("文件信息",
                   "查看页数、加密状态与结构检查结果，不修改原文件。",
                   "读取信息")
        {
            Build();
        }

        protected override string RunText { get { return "读取信息"; } }

        private void Build()
        {
            _input = Theme.MakeTextBox();
            AddField("PDF 文件", MakeFileRow(_input, "浏览…", (s, e) => BrowseInput()), null);

            _result = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = new Font("Consolas", 9F),
                BackColor = Color.White,
                ForeColor = Theme.TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            AddControl(_result, 340, 10);
        }

        private void BrowseInput()
        {
            string[] files = Util.PickPdfFiles(FindForm(), false);
            if (files.Length == 0) return;
            _input.Text = files[0];
            OnRunClicked();
        }

        protected override void OnRunClicked()
        {
            string path = _input.Text.Trim();
            if (path.Length == 0 || !File.Exists(path))
            {
                SetStatus("请选择存在的 PDF 文件。", true);
                return;
            }

            var job = new QpdfJob { Title = "读取文件信息", ContinueOnError = true };

            var a1 = new List<string> { path, "--show-npages" };
            var a2 = new List<string> { path, "--show-encryption" };
            var a3 = new List<string> { path, "--check" };

            string dir = Path.GetDirectoryName(path);
            job.Steps.Add(new QpdfStep { Args = a1, DisplayArgs = Util.DisplayArgs(a1), WorkingDir = dir });
            job.Steps.Add(new QpdfStep { Args = a2, DisplayArgs = Util.DisplayArgs(a2), WorkingDir = dir });
            job.Steps.Add(new QpdfStep { Args = a3, DisplayArgs = Util.DisplayArgs(a3), WorkingDir = dir });

            _result.Text = "正在读取…";
            Submit(job);
        }

        public override void HandleCompleted(QpdfJob job, List<QpdfResult> results, bool ok, string message)
        {
            if (results.Count < 3)
            {
                SetStatus(message, true);
                return;
            }

            string path = _input.Text.Trim();
            var sb = new StringBuilder();

            var fi = new FileInfo(path);
            sb.AppendLine("文件      " + path);
            sb.AppendLine("大小      " + Util.FormatSize(fi.Length));
            sb.AppendLine("修改时间  " + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));

            string npages = results[0].StdOut.Trim();
            sb.AppendLine("页数      " + (npages.Length > 0 ? npages : "（读取失败）"));

            string enc = results[1].StdOut.Trim();
            bool encrypted = results[1].Success && enc.Length > 0 &&
                             enc.IndexOf("not encrypted", StringComparison.OrdinalIgnoreCase) < 0;
            if (encrypted)
            {
                string bits = "未知强度";
                if (enc.IndexOf("AESV3", StringComparison.OrdinalIgnoreCase) >= 0) bits = "AES-256";
                else if (enc.IndexOf("AESV2", StringComparison.OrdinalIgnoreCase) >= 0) bits = "AES-128";
                else if (enc.IndexOf("RC4", StringComparison.OrdinalIgnoreCase) >= 0) bits = "RC4";
                sb.AppendLine("加密      是（" + bits + "）");
            }
            else
            {
                sb.AppendLine("加密      否");
            }

            bool checkOk = results[2].Success;
            sb.AppendLine("结构      " + (checkOk ? "正常（无语法错误）" : "存在错误，可尝试「修复与转换」"));
            sb.AppendLine();
            sb.AppendLine("──── 结构检查原始输出 ────");

            string detail = results[2].StdOut;
            if (results[2].StdErr.Length > 0)
                detail += (detail.Length > 0 ? Environment.NewLine : "") + results[2].StdErr;
            sb.AppendLine(detail.Trim());

            if (encrypted && enc.Length > 0)
            {
                sb.AppendLine();
                sb.AppendLine("──── 加密参数原始输出 ────");
                sb.AppendLine(enc);
            }

            _result.Text = sb.ToString();
            SetStatus(ok ? "读取完成。" : "部分项目读取失败，详见上方输出。", !ok);
        }

        public void ShowResult(bool ok, string message)
        {
            SetStatus(message, !ok);
        }
    }
}

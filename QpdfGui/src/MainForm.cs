using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class MainForm : Form
    {
        private const int HeaderH = 74;
        private const int NavW = 196;
        private const int LogH = 150;
        private const int StatusH = 26;

        private readonly QpdfRunner _runner;

        private Panel _header;
        private Panel _nav;
        private Panel _content;
        private Panel _logHost;
        private Panel _statusBar;
        private Panel _badge;
        private Label _title;
        private Label _subtitle;
        private Label _logTitle;
        private Label _statusLabel;
        private RichTextBox _log;
        private Button _clearLogBtn;
        private Button _stopBtn;

        private readonly List<NavItem> _navItems = new List<NavItem>();
        private readonly List<OperationPanel> _panels = new List<OperationPanel>();
        private OperationPanel _current;

        private BackgroundWorker _worker;
        private ManualResetEvent _cancel;
        private QpdfJob _currentJob;
        private bool _ready;

        public MainForm()
            : this(0)
        {
        }

        public MainForm(int startPanel)
        {
            _runner = QpdfRunner.Locate();

            Text = "qpdf GUI — PDF 结构处理工具";
            ClientSize = new Size(1040, 792);
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.F(9F);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            BuildHeader();
            BuildNav();
            BuildContent();
            BuildLog();
            BuildStatus();

            Controls.Add(_content);
            Controls.Add(_nav);
            Controls.Add(_logHost);
            Controls.Add(_statusBar);
            Controls.Add(_header);

            SelectPanel(startPanel);
            ApplyRunnerState();

            _ready = true;
            LayoutAll();
        }

        // ---------------- 界面构建 ----------------

        private void BuildHeader()
        {
            _header = new Panel { BackColor = Color.White };

            _title = Theme.MakeLabel("qpdf GUI", 18F, Theme.TextMain);
            _title.Font = Theme.FB(18F);

            _subtitle = Theme.MakeLabel("PDF 结构处理工具 · 所有操作在本机完成，文件不上传", 9F, Theme.TextMuted);

            _badge = new Panel { BackColor = Color.White, Cursor = Cursors.Hand };
            _badge.Paint += BadgePaint;
            _badge.Click += (s, e) => ChooseQpdf();
            var tip = new ToolTip();
            tip.SetToolTip(_badge, "点击可手动指定 qpdf.exe 的位置");

            _header.Controls.Add(_title);
            _header.Controls.Add(_subtitle);
            _header.Controls.Add(_badge);
        }

        private void BadgePaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new Rectangle(0, 0, _badge.Width - 1, _badge.Height - 1);
            using (var path = Round(rect, 8))
            {
                using (var b = new SolidBrush(_runner.Found ? Color.FromArgb(240, 253, 246) : Color.FromArgb(254, 242, 242)))
                    g.FillPath(b, path);
                using (var p = new Pen(_runner.Found ? Color.FromArgb(187, 234, 214) : Color.FromArgb(254, 202, 202)))
                    g.DrawPath(p, path);
            }

            var dot = new Rectangle(14, _badge.Height / 2 - 5, 10, 10);
            using (var b = new SolidBrush(_runner.Found ? Theme.Success : Theme.Danger))
                g.FillEllipse(b, dot);

            string main = _runner.Found ? "qpdf 已就绪" : "未找到 qpdf";
            string sub;
            if (_runner.Found)
            {
                sub = _runner.Version != null ? "版本 " + _runner.Version : "版本未知";
            }
            else
            {
                sub = "点击此处指定 qpdf.exe";
            }

            using (var b = new SolidBrush(Theme.TextMain))
                g.DrawString(main, Theme.FB(9.5F), b, 32, 8);
            using (var b = new SolidBrush(Theme.TextMuted))
                g.DrawString(sub, Theme.F(8.5F), b, 32, 24);
        }

        private static GraphicsPath Round(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private void BuildNav()
        {
            _nav = new Panel { BackColor = Color.White };

            string[] names = {
                "加密与解密",
                "合并文件",
                "拆分与提取",
                "页面处理",
                "修复与转换",
                "文件信息"
            };

            for (int i = 0; i < names.Length; i++)
            {
                var item = new NavItem(i, names[i]);
                int idx = i;
                item.Activate += (s, e) => SelectPanel(idx);
                _navItems.Add(item);
                _nav.Controls.Add(item);
            }
        }

        private void BuildContent()
        {
            _content = new Panel { BackColor = Theme.Bg };

            var panels = new OperationPanel[]
            {
                new EncryptPanel(),
                new MergePanel(),
                new SplitPanel(),
                new PagePanel(),
                new RepairPanel(),
                new InfoPanel()
            };

            foreach (OperationPanel p in panels)
            {
                p.Visible = false;
                p.RunRequested += RunJob;
                _panels.Add(p);
                _content.Controls.Add(p);
            }
        }

        private void BuildLog()
        {
            _logHost = new Panel { BackColor = Color.FromArgb(30, 34, 42) };

            _logTitle = Theme.MakeLabel("运行日志", 9F, Color.FromArgb(148, 163, 184));
            _logTitle.Font = Theme.FB(9F);

            _clearLogBtn = new Button
            {
                Text = "清空",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 51, 62),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = Theme.F(8.5F),
                Size = new Size(56, 24),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            _clearLogBtn.FlatAppearance.BorderSize = 0;
            _clearLogBtn.Click += (s, e) => { _log.Clear(); };

            _stopBtn = new Button
            {
                Text = "停止",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(153, 27, 27),
                ForeColor = Color.White,
                Font = Theme.F(8.5F),
                Size = new Size(56, 24),
                Cursor = Cursors.Hand,
                Visible = false,
                UseVisualStyleBackColor = false
            };
            _stopBtn.FlatAppearance.BorderSize = 0;
            _stopBtn.Click += (s, e) =>
            {
                if (_cancel != null) _cancel.Set();
                AppendLog("正在停止…", LogKind.Error);
            };

            _log = new RichTextBox
            {
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(30, 34, 42),
                ForeColor = Color.FromArgb(214, 222, 235),
                Font = new Font("Consolas", 9F),
                WordWrap = false,
                ScrollBars = RichTextBoxScrollBars.Both,
                DetectUrls = false
            };

            _logHost.Controls.Add(_logTitle);
            _logHost.Controls.Add(_clearLogBtn);
            _logHost.Controls.Add(_stopBtn);
            _logHost.Controls.Add(_log);
        }

        private void BuildStatus()
        {
            _statusBar = new Panel { BackColor = Color.FromArgb(238, 241, 245) };
            _statusLabel = Theme.MakeLabel("", 8.5F, Theme.TextMuted);
            _statusBar.Controls.Add(_statusLabel);
        }

        // ---------------- 布局 ----------------

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_ready) LayoutAll();
        }

        private void LayoutAll()
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            _header.Bounds = new Rectangle(0, 0, w, HeaderH);
            _title.Location = new Point(26, 14);
            _subtitle.Location = new Point(28, 46);
            _badge.Bounds = new Rectangle(w - 26 - 286, 16, 286, 46);

            _statusBar.Bounds = new Rectangle(0, h - StatusH, w, StatusH);
            _statusLabel.Location = new Point(14, 5);

            _nav.Bounds = new Rectangle(0, HeaderH, NavW, Math.Max(0, h - HeaderH - StatusH));
            int y = 12;
            foreach (NavItem item in _navItems)
            {
                item.Bounds = new Rectangle(0, y, NavW, 44);
                y += 46;
            }

            _logHost.Bounds = new Rectangle(NavW, h - StatusH - LogH, w - NavW, LogH);
            _logTitle.Location = new Point(16, 9);
            _clearLogBtn.Location = new Point(_logHost.Width - 16 - 56, 6);
            _stopBtn.Location = new Point(_logHost.Width - 16 - 56 - 8 - 56, 6);
            _log.Bounds = new Rectangle(10, 34, Math.Max(10, _logHost.Width - 20), Math.Max(10, LogH - 42));

            _content.Bounds = new Rectangle(NavW, HeaderH, Math.Max(0, w - NavW),
                Math.Max(0, h - HeaderH - StatusH - LogH));

            foreach (OperationPanel p in _panels) p.Bounds = _content.ClientRectangle;
        }

        // ---------------- 导航 ----------------

        private void SelectPanel(int index)
        {
            if (index < 0 || index >= _panels.Count) return;
            for (int i = 0; i < _navItems.Count; i++)
            {
                _navItems[i].Selected = i == index;
                _navItems[i].Invalidate();
            }
            foreach (OperationPanel p in _panels) p.Visible = false;
            _current = _panels[index];
            _current.Visible = true;
            _current.Bounds = _content.ClientRectangle;
        }

        // ---------------- 执行 ----------------

        private void RunJob(object sender, JobEventArgs e)
        {
            if (_worker != null && _worker.IsBusy) return;
            if (!_runner.Found)
            {
                MessageBox.Show(this,
                    "还没有找到 qpdf.exe。\n\n请点击右上角的「未找到 qpdf」徽章手动指定，\n" +
                    "或把 qpdf 的 bin 目录放到程序目录下的 qpdf\\bin 中。",
                    "缺少 qpdf", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _currentJob = e.Job;
            SetBusy(true);
            AppendLog("", LogKind.Info);
            AppendLog("▶ " + e.Job.Title, LogKind.Info);

            _cancel = new ManualResetEvent(false);
            _worker = new BackgroundWorker();
            _worker.WorkerReportsProgress = true;
            _worker.DoWork += WorkerDoWork;
            _worker.ProgressChanged += WorkerProgress;
            _worker.RunWorkerCompleted += WorkerCompleted;
            _worker.RunWorkerAsync(e.Job);
        }

        private void WorkerDoWork(object sender, DoWorkEventArgs e)
        {
            var worker = (BackgroundWorker)sender;
            var job = (QpdfJob)e.Argument;
            var results = new List<QpdfResult>();
            bool allOk = true;

            foreach (QpdfStep step in job.Steps)
            {
                worker.ReportProgress(0, new LogMsg("$ qpdf " + step.DisplayArgs, LogKind.Command));

                QpdfResult r = _runner.Run(
                    step.Args,
                    step.WorkingDir,
                    (text, kind) => worker.ReportProgress(0, new LogMsg("  " + text, kind)),
                    text => worker.ReportProgress(0, new LogMsg("  " + text, LogKind.Output)),
                    _cancel);

                results.Add(r);
                if (!r.Success)
                {
                    allOk = false;
                    if (!job.ContinueOnError) break;
                }
            }

            e.Result = new JobOutcome { Results = results, Ok = allOk };
        }

        private void WorkerProgress(object sender, ProgressChangedEventArgs e)
        {
            var msg = e.UserState as LogMsg;
            if (msg != null) AppendLog(msg.Text, msg.Kind);
        }

        private void WorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            SetBusy(false);
            if (_cancel != null) { _cancel.Close(); _cancel = null; }

            QpdfJob job = _currentJob;
            var outcome = e.Result as JobOutcome;

            if (e.Error != null)
            {
                AppendLog("✘ 执行异常：" + e.Error.Message, LogKind.Error);
                if (_current != null) _current.HandleCompleted(job, new List<QpdfResult>(), false, "执行异常：" + e.Error.Message);
                return;
            }
            if (outcome == null)
            {
                AppendLog("✘ 未获得执行结果。", LogKind.Error);
                return;
            }

            if (outcome.Ok)
            {
                string msg = "处理完成。";
                if (!string.IsNullOrEmpty(job.OutputFile) && File.Exists(job.OutputFile))
                {
                    var fi = new FileInfo(job.OutputFile);
                    msg = "完成，已保存 " + fi.Name + "（" + Util.FormatSize(fi.Length) + "）";
                    AppendLog("✔ " + msg, LogKind.Success);
                    AppendLog("  " + job.OutputFile, LogKind.Output);
                }
                else if (!string.IsNullOrEmpty(job.OutputDirectory) && Directory.Exists(job.OutputDirectory))
                {
                    AppendLog("✔ " + msg, LogKind.Success);
                    AppendLog("  输出目录 " + job.OutputDirectory, LogKind.Output);
                }
                else
                {
                    AppendLog("✔ " + msg, LogKind.Success);
                }

                if (_current != null) _current.HandleCompleted(job, outcome.Results, true, msg);
            }
            else
            {
                string err = FirstError(outcome.Results);
                AppendLog("✘ 处理失败：" + err, LogKind.Error);
                if (_current != null) _current.HandleCompleted(job, outcome.Results, false, "失败：" + err);
            }
        }

        private static string FirstError(List<QpdfResult> results)
        {
            for (int i = results.Count - 1; i >= 0; i--)
            {
                QpdfResult r = results[i];
                if (r.Success) continue;
                string text = (r.StdErr ?? "").Trim();
                if (text.Length > 0)
                {
                    string[] lines = text.Replace("\r", "").Split('\n');
                    for (int j = lines.Length - 1; j >= 0; j--)
                    {
                        if (lines[j].Trim().Length > 0) return lines[j].Trim();
                    }
                }
                if (r.ExitCode == -1) return "已取消。";
                return "qpdf 退出码 " + r.ExitCode;
            }
            return "未知错误";
        }

        private void SetBusy(bool busy)
        {
            foreach (OperationPanel p in _panels) p.SetBusy(busy);
            _stopBtn.Visible = busy;
            _stopBtn.Enabled = busy;
            if (!busy) ApplyRunnerState();
        }

        private void ApplyRunnerState()
        {
            if (_runner.Found)
            {
                _statusLabel.Text = "qpdf  " + (_runner.Version ?? "") + "    " + _runner.ExePath;
                _statusLabel.ForeColor = Theme.TextMuted;
                foreach (OperationPanel p in _panels) p.RunButton.Enabled = true;
            }
            else
            {
                _statusLabel.Text = "未找到 qpdf.exe — 点击右上角徽章手动指定";
                _statusLabel.ForeColor = Theme.Danger;
                foreach (OperationPanel p in _panels) p.RunButton.Enabled = false;
            }
            _badge.Invalidate();
        }

        private void ChooseQpdf()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择 qpdf.exe";
                dlg.Filter = "qpdf.exe|qpdf.exe|可执行文件 (*.exe)|*.exe";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string path = dlg.FileName;
                Config.SaveQpdfPath(path);

                // 用新路径重新探测
                var probe = QpdfRunner.Locate();
                if (!probe.Found)
                {
                    MessageBox.Show(this, "该文件无法执行，请确认选择了正确的 qpdf.exe。",
                        "无效的 qpdf", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show(this,
                    "已记录 qpdf 路径：\n" + path + "\n\n重启程序后生效。",
                    "已保存", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ---------------- 日志 ----------------

        private void AppendLog(string text, LogKind kind)
        {
            if (_log == null) return;
            if (_log.InvokeRequired)
            {
                try { _log.BeginInvoke(new Action<string, LogKind>(AppendLog), text, kind); }
                catch { }
                return;
            }

            Color color;
            switch (kind)
            {
                case LogKind.Command: color = Color.FromArgb(125, 211, 252); break;
                case LogKind.Output: color = Color.FromArgb(203, 213, 225); break;
                case LogKind.Error: color = Color.FromArgb(252, 165, 165); break;
                case LogKind.Success: color = Color.FromArgb(110, 231, 183); break;
                default: color = Color.FromArgb(226, 232, 240); break;
            }

            // 限制日志长度，避免长时间运行后卡顿
            if (_log.TextLength > 240000)
            {
                _log.Select(0, 60000);
                _log.SelectedText = "";
            }

            _log.SelectionStart = _log.TextLength;
            _log.SelectionLength = 0;
            _log.SelectionColor = color;
            _log.AppendText(text + Environment.NewLine);
            _log.SelectionColor = _log.ForeColor;
            _log.ScrollToCaret();
        }

        private sealed class LogMsg
        {
            public string Text;
            public LogKind Kind;
            public LogMsg(string text, LogKind kind) { Text = text; Kind = kind; }
        }

        private sealed class JobOutcome
        {
            public List<QpdfResult> Results;
            public bool Ok;
        }
    }
}

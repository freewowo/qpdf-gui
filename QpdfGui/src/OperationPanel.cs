using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QpdfGui
{
    /// <summary>
    /// 功能面板基类：统一的标题区、可滚动的参数区、底部执行条。
    /// 参数区采用自管理的流式布局，以便在 Win7 下稳定自适应窗口宽度。
    /// </summary>
    public abstract class OperationPanel : UserControl
    {
        private const int PadX = 26;
        private const int PadTop = 8;

        private readonly Panel _header;
        private readonly Panel _body;
        private readonly Panel _footer;
        private readonly Label _title;
        private readonly Label _desc;
        private Button _runButton;
        private Label _status;

        private readonly List<Row> _rows = new List<Row>();
        private int _contentHeight;

        private sealed class Row
        {
            public Control[] Items;
            public int Height;
            public int GapAfter;
        }

        protected Panel Body { get { return _body; } }
        public Button RunButton { get { return _runButton; } }

        /// <summary>请求执行任务，由主窗体接管。</summary>
        public event EventHandler<JobEventArgs> RunRequested;

        protected OperationPanel(string title, string description, string runText)
        {
            BackColor = Theme.Bg;
            Theme.EnableDoubleBuffer(this);

            _header = new Panel { BackColor = Theme.Bg };
            _title = Theme.MakeLabel(title, 15F, Theme.TextMain);
            _title.Font = Theme.FB(15F);
            _desc = Theme.MakeLabel(description, 9F, Theme.TextMuted);

            _header.Controls.Add(_title);
            _header.Controls.Add(_desc);

            _body = new Panel { BackColor = Theme.Bg, AutoScroll = true };
            _body.Resize += (s, e) => RelayoutRows();

            _footer = new Panel { BackColor = Theme.Bg };
            _runButton = Theme.PrimaryButton(runText);
            _runButton.Width = 140;
            _runButton.Click += (s, e) => OnRunClicked();
            _status = Theme.MakeLabel("", 9F, Theme.TextMuted);

            _footer.Controls.Add(_runButton);
            _footer.Controls.Add(_status);

            Controls.Add(_header);
            Controls.Add(_body);
            Controls.Add(_footer);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            _header.Bounds = new Rectangle(0, 0, w, 62);
            _title.Location = new Point(PadX, 8);
            _desc.Location = new Point(PadX + 1, 36);

            int footerH = 62;
            _footer.Bounds = new Rectangle(0, h - footerH, w, footerH);
            _runButton.Location = new Point(w - PadX - _runButton.Width, 13);
            _status.Location = new Point(PadX, 23);

            _body.Bounds = new Rectangle(0, 62, w, Math.Max(0, h - 62 - footerH));
            RelayoutRows();
        }

        private void RelayoutRows()
        {
            int availW = _body.ClientSize.Width - PadX * 2 - 2;
            if (availW < 120) availW = 120;

            int y = PadTop;
            foreach (Row row in _rows)
            {
                int x = PadX;
                int n = row.Items.Length;
                for (int i = 0; i < n; i++)
                {
                    Control c = row.Items[i];
                    if (c == null) continue;
                    int itemW = (availW - (n - 1) * 8) / n;
                    if (n == 1) itemW = availW;
                    c.Bounds = new Rectangle(x, y, itemW, row.Height);
                    x += itemW + 8;
                }
                y += row.Height + row.GapAfter;
            }
            _contentHeight = y;
        }

        protected void ClearRows()
        {
            foreach (Row row in _rows)
                foreach (Control c in row.Items)
                    if (c != null && c.Parent == _body) _body.Controls.Remove(c);
            _rows.Clear();
        }

        /// <summary>添加一行小标题。</summary>
        protected Label AddSection(string text)
        {
            var lbl = Theme.MakeLabel(text, 10.5F, Theme.TextMain);
            lbl.Font = Theme.FB(10.5F);
            lbl.AutoSize = false;
            lbl.TextAlign = ContentAlignment.BottomLeft;
            _body.Controls.Add(lbl);
            _rows.Add(new Row { Items = new[] { lbl }, Height = 26, GapAfter = 4 });
            RelayoutRows();
            return lbl;
        }

        /// <summary>添加「标签在上、控件在下」的标准字段。</summary>
        protected T AddField<T>(string label, T control, string hint = null) where T : Control
        {
            var lbl = Theme.FieldLabel(label);
            lbl.AutoSize = false;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            _body.Controls.Add(lbl);
            _rows.Add(new Row { Items = new[] { lbl }, Height = 20, GapAfter = 3 });

            _body.Controls.Add(control);
            if (string.IsNullOrEmpty(hint))
            {
                _rows.Add(new Row { Items = new[] { control }, Height = 28, GapAfter = 10 });
            }
            else
            {
                _rows.Add(new Row { Items = new[] { control }, Height = 28, GapAfter = 3 });
                var h = Theme.MakeLabel(hint, 8.5F, Theme.TextMuted);
                h.AutoSize = false;
                h.TextAlign = ContentAlignment.MiddleLeft;
                _body.Controls.Add(h);
                _rows.Add(new Row { Items = new[] { h }, Height = 16, GapAfter = 10 });
            }
            RelayoutRows();
            return control;
        }

        /// <summary>添加一行并排控件，labels 为对应标签。</summary>
        protected void AddFieldRow(string[] labels, Control[] controls, string hint = null)
        {
            var labelRow = new Control[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var lbl = Theme.FieldLabel(labels[i]);
                lbl.AutoSize = false;
                lbl.TextAlign = ContentAlignment.MiddleLeft;
                _body.Controls.Add(lbl);
                labelRow[i] = lbl;
            }
            _rows.Add(new Row { Items = labelRow, Height = 20, GapAfter = 3 });

            foreach (Control c in controls) _body.Controls.Add(c);
            _rows.Add(new Row { Items = controls, Height = 28, GapAfter = string.IsNullOrEmpty(hint) ? 10 : 3 });

            if (!string.IsNullOrEmpty(hint))
            {
                var h = Theme.MakeLabel(hint, 8.5F, Theme.TextMuted);
                h.AutoSize = false;
                h.TextAlign = ContentAlignment.MiddleLeft;
                _body.Controls.Add(h);
                _rows.Add(new Row { Items = new[] { h }, Height = 16, GapAfter = 10 });
            }
            RelayoutRows();
        }

        protected T AddControl<T>(T control, int height, int gapAfter = 14) where T : Control
        {
            _body.Controls.Add(control);
            _rows.Add(new Row { Items = new[] { control }, Height = height, GapAfter = gapAfter });
            RelayoutRows();
            return control;
        }

        protected void AddGap(int height)
        {
            _rows.Add(new Row { Items = new Control[0], Height = height, GapAfter = 0 });
            RelayoutRows();
        }

        protected int ContentHeight { get { return _contentHeight; } }

        protected void SetStatus(string text, bool isError)
        {
            _status.Text = text;
            _status.ForeColor = isError ? Theme.Danger : Theme.TextMuted;
        }

        public void SetBusy(bool busy)
        {
            _runButton.Enabled = !busy;
            _runButton.Text = busy ? "处理中…" : RunText;
            foreach (Control c in _body.Controls) c.Enabled = !busy;
        }

        protected abstract string RunText { get; }

        /// <summary>子类在此收集参数并触发 RunRequested。</summary>
        protected abstract void OnRunClicked();

        protected void Submit(QpdfJob job)
        {
            if (job == null || job.Steps.Count == 0) return;
            SetStatus("", false);
            var handler = RunRequested;
            if (handler != null) handler(this, new JobEventArgs(job));
        }

        /// <summary>任务结束后由主窗体回调。默认只更新状态文字。</summary>
        public virtual void HandleCompleted(QpdfJob job, List<QpdfResult> results, bool ok, string message)
        {
            SetStatus(message, !ok);
        }

        // ---- 通用控件构建辅助 ----

        protected Panel MakeFileRow(TextBox box, string buttonText, EventHandler onBrowse)
        {
            var host = new Panel { BackColor = Color.Transparent };
            var btn = Theme.GhostButton(buttonText);
            btn.Width = 88;
            host.Controls.Add(box);
            host.Controls.Add(btn);
            host.Resize += (s, e) =>
            {
                box.Bounds = new Rectangle(0, 0, Math.Max(60, host.Width - 96), 28);
                btn.Bounds = new Rectangle(host.Width - 88, 0, 88, 28);
            };
            btn.Click += onBrowse;
            return host;
        }

        /// <summary>把若干复选框排成一行，AutoSize 自适应文字宽度。</summary>
        protected Panel MakeCheckRow(params CheckBox[] boxes)
        {
            var host = new Panel { BackColor = Color.Transparent };
            foreach (CheckBox b in boxes)
            {
                b.AutoSize = true;
                host.Controls.Add(b);
            }
            Action arrange = () =>
            {
                int x = 0;
                foreach (CheckBox b in boxes)
                {
                    b.Location = new Point(x, 2);
                    x += b.Width + 22;
                }
            };
            host.Resize += (s, e) => arrange();
            arrange();
            return host;
        }

        protected Panel MakeMultiLineRow(params Control[] items)
        {
            var host = new Panel { BackColor = Color.Transparent };
            foreach (Control c in items) host.Controls.Add(c);
            host.Resize += (s, e) =>
            {
                int x = 0;
                foreach (Control c in items)
                {
                    c.Bounds = new Rectangle(x, 0, c.Width, 28);
                    x += c.Width + 8;
                }
            };
            return host;
        }
    }

    public sealed class JobEventArgs : EventArgs
    {
        public QpdfJob Job { get; private set; }
        public JobEventArgs(QpdfJob job) { Job = job; }
    }
}

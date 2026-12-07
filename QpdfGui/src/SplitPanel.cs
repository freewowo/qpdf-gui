using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class SplitPanel : OperationPanel
    {
        private ComboBox _mode;
        private TextBox _input;
        private TextBox _output;
        private TextBox _range;
        private NumericUpDown _perFile;
        private Label _outputHint;
        private int _modeIndex;
        private bool _building;

        public SplitPanel()
            : base("拆分与提取",
                   "从 PDF 中提取指定页面，或按页数把文件拆成多个小文件。",
                   "开始处理")
        {
            Build();
        }

        protected override string RunText { get { return "开始处理"; } }

        private void Build()
        {
            _building = true;
            // 模式索引只在用户切换时更新，避免控件句柄创建过程污染状态

            string inPath = _input != null ? _input.Text : "";
            string outPath = _output != null ? _output.Text : "";
            string range = _range != null ? _range.Text : "";
            decimal perFile = _perFile != null ? _perFile.Value : 1;

            ClearRows();

            _mode = Theme.MakeCombo();
            _mode.Items.AddRange(new object[] {
                "提取页范围：合并为一个新文件",
                "拆分为多个文件：每 N 页一个"
            });
            _mode.SelectedIndex = _modeIndex;
            _mode.SelectedIndexChanged += (s, e) =>
            {
                if (_building) return;
                _modeIndex = _mode.SelectedIndex;
                Build();
            };
            AddField("处理方式", _mode);

            _input = Theme.MakeTextBox();
            _input.Text = inPath;
            _input.TextChanged += (s, e) =>
            {
                if (_building) return;
                if (_output == null || _output.Text.Trim().Length > 0) return;
                if (_input.Text.Trim().Length == 0) return;
                _output.Text = Util.SuggestOutput(_input.Text.Trim(),
                    _modeIndex == 0 ? "_提取" : "_拆分");
            };
            AddField("输入 PDF", MakeFileRow(_input, "浏览…", (s, e) => BrowseInput()), null);

            if (_modeIndex == 0)
            {
                _range = Theme.MakeTextBox();
                _range.Text = range;
                AddField("要提取的页范围", _range,
                    "例如 1-5,8,z 表示第 1 至 5 页、第 8 页和最后一页；z 代表末页，r2 代表倒数第 2 页");
            }
            else
            {
                _perFile = new NumericUpDown
                {
                    Font = Theme.F(9.5F),
                    Minimum = 1,
                    Maximum = 10000,
                    Value = perFile < 1 ? 1 : perFile,
                    BorderStyle = BorderStyle.FixedSingle
                };
                AddField("每个文件包含的页数", _perFile,
                    "填 1 即拆成单页文件；输出文件会自动追加 -01、-02 等序号");
            }

            _output = Theme.MakeTextBox();
            _output.Text = outPath;
            AddField("输出位置", MakeFileRow(_output, "另存为…", (s, e) => BrowseOutput()), null);

            _outputHint = Theme.MakeLabel(
                _modeIndex == 0
                    ? "提取结果写入该文件。"
                    : "该路径作为命名模板，实际会生成多个带序号的文件。",
                8.5F, Theme.TextMuted);
            AddControl(_outputHint, 20, 10);

            _building = false;
            PerformLayout();
        }

        private void BrowseInput()
        {
            string[] files = Util.PickPdfFiles(FindForm(), false);
            if (files.Length == 0) return;
            _input.Text = files[0];
            _output.Text = Util.SuggestOutput(files[0], _modeIndex == 0 ? "_提取" : "_拆分");
        }

        private void BrowseOutput()
        {
            string suggested = _output.Text.Trim();
            if (suggested.Length == 0 && _input.Text.Trim().Length > 0)
                suggested = Path.GetFileName(Util.SuggestOutput(_input.Text.Trim(),
                    _modeIndex == 0 ? "_提取" : "_拆分"));
            string p = Util.PickSavePdf(FindForm(), suggested);
            if (p != null) _output.Text = p;
        }

        protected override void OnRunClicked()
        {
            string inPath = _input.Text.Trim();
            string outPath = _output.Text.Trim();

            if (inPath.Length == 0 || !File.Exists(inPath))
            {
                SetStatus("请选择存在的输入 PDF 文件。", true);
                return;
            }
            if (outPath.Length == 0)
            {
                SetStatus("请指定输出位置。", true);
                return;
            }

            var args = new List<string>();

            if (_modeIndex == 0)
            {
                string range = _range.Text.Trim();
                if (range.Length == 0)
                {
                    SetStatus("请填写要提取的页范围。", true);
                    return;
                }
                if (!Util.IsPageRangeLooksValid(range))
                {
                    SetStatus("页范围格式不合法。", true);
                    return;
                }
                args.Add(inPath);
                args.Add("--pages");
                args.Add(".");
                args.Add(range);
                args.Add("--");
                args.Add(outPath);
            }
            else
            {
                int n = (int)_perFile.Value;
                args.Add(inPath);
                args.Add("--split-pages=" + n);
                args.Add(outPath);
            }

            var job = new QpdfJob
            {
                Title = _modeIndex == 0 ? "提取页面" : "拆分文件",
                OutputFile = outPath,
                OutputDirectory = Path.GetDirectoryName(outPath)
            };
            job.Steps.Add(new QpdfStep
            {
                Args = args,
                DisplayArgs = Util.DisplayArgs(args),
                WorkingDir = Path.GetDirectoryName(inPath)
            });
            Submit(job);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class PagePanel : OperationPanel
    {
        private ComboBox _mode;
        private TextBox _input;
        private TextBox _output;
        private ComboBox _angle;
        private TextBox _scope;
        private TextBox _order;
        private CheckBox _flatten;
        private int _modeIndex;
        private bool _building;

        public PagePanel()
            : base("页面处理",
                   "旋转指定页面，或按自定义顺序重新排列、删除不需要的页面。",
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
            int angleIdx = _angle != null ? _angle.SelectedIndex : 0;
            string scope = _scope != null ? _scope.Text : "";
            string order = _order != null ? _order.Text : "";
            bool flatten = _flatten != null && _flatten.Checked;

            ClearRows();

            _mode = Theme.MakeCombo();
            _mode.Items.AddRange(new object[] {
                "旋转页面",
                "调整页面：删除、重排或按新顺序输出"
            });
            _mode.SelectedIndex = _modeIndex;
            _mode.SelectedIndexChanged += (s, e) =>
            {
                if (_building) return;
                _modeIndex = _mode.SelectedIndex;
                Build();
            };
            AddField("操作", _mode);

            _input = Theme.MakeTextBox();
            _input.Text = inPath;
            _input.TextChanged += (s, e) =>
            {
                if (_building) return;
                if (_output == null || _output.Text.Trim().Length > 0) return;
                if (_input.Text.Trim().Length == 0) return;
                _output.Text = Util.SuggestOutput(_input.Text.Trim(), "_页面处理");
            };
            AddField("输入 PDF", MakeFileRow(_input, "浏览…", (s, e) => BrowseInput()), null);

            if (_modeIndex == 0)
            {
                AddSection("旋转设置");
                _angle = Theme.MakeCombo();
                _angle.Items.AddRange(new object[] {
                    "顺时针 90°",
                    "顺时针 180°",
                    "顺时针 270°（逆时针 90°）"
                });
                _angle.SelectedIndex = angleIdx;
                AddField("旋转角度", _angle);

                _scope = Theme.MakeTextBox();
                _scope.Text = scope;
                AddField("作用页面", _scope, "留空表示全部页面；例如 1-3,5 只旋转第 1 至 3 页和第 5 页");

                _flatten = Theme.MakeCheck("把旋转写入页面内容（展平旋转，兼容性更好）");
                _flatten.Checked = flatten;
                AddControl(_flatten, 26, 10);
            }
            else
            {
                AddSection("页面顺序");
                _order = Theme.MakeTextBox();
                _order.Text = order;
                AddField("新的页面顺序", _order,
                    "按填写的顺序输出，未列出的页面被删除。例如 1-2,4-z 表示删除第 3 页；3,1,2 表示把第 3 页移到最前");
            }

            _output = Theme.MakeTextBox();
            _output.Text = outPath;
            AddField("输出 PDF", MakeFileRow(_output, "另存为…", (s, e) => BrowseOutput()), null);

            _building = false;
            PerformLayout();
        }

        private void BrowseInput()
        {
            string[] files = Util.PickPdfFiles(FindForm(), false);
            if (files.Length == 0) return;
            _input.Text = files[0];
            _output.Text = Util.SuggestOutput(files[0], "_页面处理");
        }

        private void BrowseOutput()
        {
            string suggested = _output.Text.Trim();
            if (suggested.Length == 0 && _input.Text.Trim().Length > 0)
                suggested = Path.GetFileName(Util.SuggestOutput(_input.Text.Trim(), "_页面处理"));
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
                SetStatus("请指定输出文件。", true);
                return;
            }

            var args = new List<string>();
            args.Add(inPath);

            if (_modeIndex == 0)
            {
                string deg = _angle.SelectedIndex == 0 ? "90" : (_angle.SelectedIndex == 1 ? "180" : "270");
                string scope = _scope.Text.Trim();
                if (scope.Length > 0 && !Util.IsPageRangeLooksValid(scope))
                {
                    SetStatus("作用页面的格式不合法。", true);
                    return;
                }
                args.Add(scope.Length > 0
                    ? "--rotate=+" + deg + ":" + scope
                    : "--rotate=+" + deg);
                if (_flatten.Checked) args.Add("--flatten-rotation");
                args.Add(outPath);
            }
            else
            {
                string order = _order.Text.Trim();
                if (order.Length == 0)
                {
                    SetStatus("请填写新的页面顺序。", true);
                    return;
                }
                if (!Util.IsPageRangeLooksValid(order))
                {
                    SetStatus("页面顺序格式不合法。", true);
                    return;
                }
                args.Add("--pages");
                args.Add(".");
                args.Add(order);
                args.Add("--");
                args.Add(outPath);
            }

            var job = new QpdfJob
            {
                Title = _modeIndex == 0 ? "旋转页面" : "调整页面",
                OutputFile = outPath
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

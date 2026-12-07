using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class RepairPanel : OperationPanel
    {
        private ComboBox _mode;
        private TextBox _input;
        private TextBox _output;
        private ComboBox _version;
        private CheckBox _linearize;
        private CheckBox _dropMetadata;
        private CheckBox _dropInfo;
        private int _modeIndex;
        private bool _building;

        public RepairPanel()
            : base("修复与转换",
                   "重建损坏或结构异常的 PDF，转换 PDF 版本，或做结构有效性检查。",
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
            int verIdx = _version != null ? _version.SelectedIndex : 0;
            bool lin = _linearize != null && _linearize.Checked;
            bool dm = _dropMetadata != null && _dropMetadata.Checked;
            bool di = _dropInfo != null && _dropInfo.Checked;

            ClearRows();

            _mode = Theme.MakeCombo();
            _mode.Items.AddRange(new object[] {
                "修复并重写文件",
                "检查文件结构（不生成新文件）"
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
                _output.Text = Util.SuggestOutput(_input.Text.Trim(), "_已修复");
            };
            AddField("输入 PDF", MakeFileRow(_input, "浏览…", (s, e) => BrowseInput()), null);

            if (_modeIndex == 0)
            {
                AddSection("输出设置");
                _version = Theme.MakeCombo();
                _version.Items.AddRange(new object[] {
                    "保持原有版本",
                    "1.4（Acrobat 5 及以上）",
                    "1.5（Acrobat 6 及以上）",
                    "1.6（Acrobat 7 及以上）",
                    "1.7（Acrobat 8 及以上）",
                    "2.0（Acrobat 9 及以上）"
                });
                _version.SelectedIndex = verIdx;
                AddField("目标 PDF 版本", _version,
                    "强制改写版本号。降低版本不会移除文件中的新特性，仅建议用于兼容性测试");

                _linearize = Theme.MakeCheck("线性化（网页快速打开，体积可能略增）");
                _linearize.Checked = lin;
                _dropMetadata = Theme.MakeCheck("移除 XMP 元数据");
                _dropMetadata.Checked = dm;
                _dropInfo = Theme.MakeCheck("移除文档信息（标题、作者等）");
                _dropInfo.Checked = di;
                AddControl(_linearize, 26, 4);
                AddControl(_dropMetadata, 26, 4);
                AddControl(_dropInfo, 26, 10);

                _output = Theme.MakeTextBox();
                _output.Text = outPath;
                AddField("输出 PDF", MakeFileRow(_output, "另存为…", (s, e) => BrowseOutput()), null);
            }
            else
            {
                AddControl(Theme.MakeLabel(
                    "检查结果会输出到下方运行日志。退出码为 0 表示结构正常，2 表示文件有错误但可恢复，3 表示无法处理。",
                    9F, Theme.TextMuted), 44, 8);
            }

            _building = false;
            PerformLayout();
        }

        private void BrowseInput()
        {
            string[] files = Util.PickPdfFiles(FindForm(), false);
            if (files.Length == 0) return;
            _input.Text = files[0];
            if (_output != null) _output.Text = Util.SuggestOutput(files[0], "_已修复");
        }

        private void BrowseOutput()
        {
            string suggested = _output.Text.Trim();
            if (suggested.Length == 0 && _input.Text.Trim().Length > 0)
                suggested = Path.GetFileName(Util.SuggestOutput(_input.Text.Trim(), "_已修复"));
            string p = Util.PickSavePdf(FindForm(), suggested);
            if (p != null) _output.Text = p;
        }

        protected override void OnRunClicked()
        {
            string inPath = _input.Text.Trim();
            if (inPath.Length == 0 || !File.Exists(inPath))
            {
                SetStatus("请选择存在的输入 PDF 文件。", true);
                return;
            }

            var args = new List<string>();

            if (_modeIndex == 1)
            {
                args.Add(inPath);
                args.Add("--check");
                var checkJob = new QpdfJob { Title = "检查文件结构" };
                checkJob.Steps.Add(new QpdfStep
                {
                    Args = args,
                    DisplayArgs = Util.DisplayArgs(args),
                    WorkingDir = Path.GetDirectoryName(inPath)
                });
                Submit(checkJob);
                return;
            }

            string outPath = _output.Text.Trim();
            if (outPath.Length == 0)
            {
                SetStatus("请指定输出文件。", true);
                return;
            }

            string[] versions = { null, "1.4", "1.5", "1.6", "1.7", "2.0" };
            string targetVer = versions[_version.SelectedIndex];
            if (targetVer != null) args.Add("--force-version=" + targetVer);
            if (_linearize.Checked) args.Add("--linearize");
            if (_dropMetadata.Checked) args.Add("--remove-metadata");
            if (_dropInfo.Checked) args.Add("--remove-info");

            bool sameFile = string.Equals(Path.GetFullPath(inPath), Path.GetFullPath(outPath),
                StringComparison.OrdinalIgnoreCase);

            if (sameFile)
            {
                args.Add("--replace-input");
                args.Add(inPath);
            }
            else
            {
                args.Add(inPath);
                args.Add(outPath);
            }

            var job = new QpdfJob
            {
                Title = "修复并重写",
                OutputFile = sameFile ? inPath : outPath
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

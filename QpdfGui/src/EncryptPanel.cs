using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class EncryptPanel : OperationPanel
    {
        private ComboBox _mode;
        private TextBox _input;
        private TextBox _output;
        private TextBox _userPwd;
        private TextBox _ownerPwd;
        private TextBox _openPwd;
        private ComboBox _bits;
        private ComboBox _print;
        private ComboBox _modify;
        private CheckBox _extract;
        private CheckBox _annotate;
        private CheckBox _accessibility;
        private CheckBox _showPwd;

        private bool _building;
        private int _modeIndex;

        public EncryptPanel()
            : base("加密与解密",
                   "为 PDF 设置打开密码与操作权限，或移除已有密码。",
                   "开始处理")
        {
            Build();
        }

        protected override string RunText { get { return "开始处理"; } }

        private bool IsEncryptMode
        {
            get { return _modeIndex == 0; }
        }

        private void Build()
        {
            _building = true;

            // 模式索引只在用户切换时更新，避免控件句柄创建过程污染状态

            string inPath = _input != null ? _input.Text : "";
            string outPath = _output != null ? _output.Text : "";
            string userPwd = _userPwd != null ? _userPwd.Text : "";
            string ownerPwd = _ownerPwd != null ? _ownerPwd.Text : "";
            string openPwd = _openPwd != null ? _openPwd.Text : "";
            int bitsIdx = _bits != null ? _bits.SelectedIndex : 0;
            int printIdx = _print != null ? _print.SelectedIndex : 2;
            int modifyIdx = _modify != null ? _modify.SelectedIndex : 4;
            bool extract = _extract == null || _extract.Checked;
            bool annotate = _annotate == null || _annotate.Checked;
            bool acc = _accessibility == null || _accessibility.Checked;
            bool showPwd = _showPwd != null && _showPwd.Checked;

            ClearRows();

            _mode = Theme.MakeCombo();
            _mode.Items.AddRange(new object[] { "加密：设置密码与权限", "解密：移除已有密码" });
            _mode.SelectedIndex = _modeIndex;
            _mode.SelectedIndexChanged += (s, e) => { if (!_building) { _modeIndex = _mode.SelectedIndex; Build(); } };
            AddField("操作类型", _mode);

            _input = Theme.MakeTextBox();
            _input.Text = inPath;
            _input.TextChanged += (s, e) => AutoFillOutput();
            AddField("输入 PDF", MakeFileRow(_input, "浏览…", (s, e) => BrowseInput()), null);

            _output = Theme.MakeTextBox();
            _output.Text = outPath;
            AddField("输出 PDF", MakeFileRow(_output, "另存为…", (s, e) => BrowseOutput()), null);

            if (IsEncryptMode)
            {
                AddSection("密码");
                _userPwd = Theme.MakeTextBox();
                _userPwd.Text = userPwd;
                _userPwd.UseSystemPasswordChar = !showPwd;

                _ownerPwd = Theme.MakeTextBox();
                _ownerPwd.Text = ownerPwd;
                _ownerPwd.UseSystemPasswordChar = !showPwd;

                AddFieldRow(new[] { "用户密码（打开文件时用）", "所有者密码（修改权限时用）" },
                            new Control[] { _userPwd, _ownerPwd });

                var pwdHint = Theme.MakeLabel("用户密码留空表示打开文件不需要密码；所有者密码建议设置，用于后续解除限制。",
                    8.5F, Theme.TextMuted);
                pwdHint.AutoSize = false;
                AddControl(pwdHint, 18, 4);

                _showPwd = Theme.MakeCheck("显示密码");
                _showPwd.Checked = showPwd;
                _showPwd.CheckedChanged += (s, e) =>
                {
                    _userPwd.UseSystemPasswordChar = !_showPwd.Checked;
                    _ownerPwd.UseSystemPasswordChar = !_showPwd.Checked;
                };
                AddControl(_showPwd, 24, 8);

                AddSection("加密强度");
                _bits = Theme.MakeCombo();
                _bits.Items.AddRange(new object[] {
                    "256 位 AES（推荐，安全性最高）",
                    "128 位 AES（兼容较旧的阅读器）",
                    "40 位 RC4（极不安全，仅测试用）"
                });
                _bits.SelectedIndex = bitsIdx;
                _bits.SelectedIndexChanged += (s, e) => { if (!_building) Build(); };
                AddField("密钥长度", _bits);

                AddSection("权限（在输入所有者密码后生效）");
                _print = Theme.MakeCombo();
                _print.Items.AddRange(new object[] { "禁止打印", "仅允许低分辨率打印", "允许完整打印" });
                _print.SelectedIndex = printIdx;

                _modify = Theme.MakeCombo();
                _modify.Items.AddRange(new object[] {
                    "禁止任何修改",
                    "仅允许文档组装（插入/旋转/删除页）",
                    "组装 + 填写表单与签名",
                    "填写表单 + 注释",
                    "允许完全修改"
                });
                _modify.SelectedIndex = modifyIdx;
                AddFieldRow(new[] { "打印", "修改" }, new Control[] { _print, _modify });

                _extract = Theme.MakeCheck("允许复制文字与图形");
                _extract.Checked = extract;
                _annotate = Theme.MakeCheck("允许添加注释");
                _annotate.Checked = annotate;
                _accessibility = Theme.MakeCheck("允许辅助功能读取");
                _accessibility.Checked = acc;
                AddControl(MakeCheckRow(_extract, _annotate, _accessibility), 26, 10);
            }
            else
            {
                AddSection("密码");
                _openPwd = Theme.MakeTextBox();
                _openPwd.Text = openPwd;
                _openPwd.UseSystemPasswordChar = !showPwd;
                AddField("文件密码", _openPwd, "输入当前 PDF 的打开密码；若文件本身无密码可留空");

                _showPwd = Theme.MakeCheck("显示密码");
                _showPwd.Checked = showPwd;
                _showPwd.CheckedChanged += (s, e) =>
                {
                    if (_openPwd != null) _openPwd.UseSystemPasswordChar = !_showPwd.Checked;
                };
                AddControl(_showPwd, 24, 8);
            }

            AddGap(10);
            _building = false;
            RelayoutSafe();
        }

        private int IsEncryptModeIndex
        {
            get { return _modeIndex; }
        }

        private void RelayoutSafe()
        {
            // 触发一次布局，让新增的行正确排布
            PerformLayout();
        }

        private void AutoFillOutput()
        {
            if (_building) return;
            if (_input == null || _output == null) return;
            if (_output.Text.Trim().Length > 0) return;
            if (_input.Text.Trim().Length == 0) return;
            _output.Text = Util.SuggestOutput(_input.Text.Trim(), IsEncryptMode ? "_已加密" : "_已解密");
        }

        private void BrowseInput()
        {
            string[] files = Util.PickPdfFiles(FindForm(), false);
            if (files.Length == 0) return;
            _input.Text = files[0];
            _output.Text = Util.SuggestOutput(files[0], IsEncryptMode ? "_已加密" : "_已解密");
        }

        private void BrowseOutput()
        {
            string suggested = _output.Text.Trim();
            if (suggested.Length == 0 && _input.Text.Trim().Length > 0)
                suggested = Path.GetFileName(Util.SuggestOutput(_input.Text.Trim(), "_已加密"));
            string path = Util.PickSavePdf(FindForm(), suggested);
            if (path != null) _output.Text = path;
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

            if (IsEncryptModeIndex == 0)
            {
                string userPwd = _userPwd.Text;
                string ownerPwd = _ownerPwd.Text;
                int bits = _bits.SelectedIndex == 0 ? 256 : (_bits.SelectedIndex == 1 ? 128 : 40);

                if (userPwd.Length == 0 && ownerPwd.Length == 0)
                {
                    SetStatus("加密至少需要设置一个密码（用户密码或所有者密码）。", true);
                    return;
                }
                if (bits == 40 && userPwd.Length == 0 && ownerPwd.Length == 0)
                {
                    SetStatus("40 位加密至少需要一个密码。", true);
                    return;
                }

                if (bits == 40) args.Add("--allow-weak-crypto");

                args.Add("--encrypt");
                if (userPwd.Length > 0) args.Add("--user-password=" + userPwd);
                if (ownerPwd.Length > 0) args.Add("--owner-password=" + ownerPwd);
                args.Add("--bits=" + bits);

                if (bits == 40)
                {
                    args.Add("--print=" + (_print.SelectedIndex > 0 ? "y" : "n"));
                    args.Add("--modify=" + (_modify.SelectedIndex >= 4 ? "y" : "n"));
                    args.Add("--extract=" + (_extract.Checked ? "y" : "n"));
                    args.Add("--annotate=" + (_annotate.Checked ? "y" : "n"));
                }
                else
                {
                    string printOpt = _print.SelectedIndex == 0 ? "none" : (_print.SelectedIndex == 1 ? "low" : "full");
                    string[] modifyOpts = { "none", "assembly", "form", "annotate", "all" };
                    args.Add("--print=" + printOpt);
                    args.Add("--modify=" + modifyOpts[_modify.SelectedIndex]);
                    args.Add("--extract=" + (_extract.Checked ? "y" : "n"));
                    args.Add("--annotate=" + (_annotate.Checked ? "y" : "n"));
                    args.Add("--accessibility=" + (_accessibility.Checked ? "y" : "n"));
                    if (bits == 128) args.Add("--use-aes=y");
                    if (bits == 256 && ownerPwd.Length == 0 && userPwd.Length > 0) args.Add("--allow-insecure");
                }
                args.Add("--");
            }
            else
            {
                string pwd = _openPwd.Text;
                if (pwd.Length > 0) args.Add("--password=" + pwd);
                args.Add("--decrypt");
            }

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
                Title = IsEncryptModeIndex == 0 ? "加密 PDF" : "解密 PDF",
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

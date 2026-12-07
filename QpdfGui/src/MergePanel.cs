using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace QpdfGui
{
    public sealed class MergePanel : OperationPanel
    {
        private sealed class Item
        {
            public string Path;
            public string Range = "";
            public override string ToString()
            {
                string name = System.IO.Path.GetFileName(Path);
                if (string.IsNullOrEmpty(Range)) return name + "    （全部页面）";
                return name + "    第 " + Range + " 页";
            }
        }

        private readonly List<Item> _items = new List<Item>();
        private ListBox _list;
        private TextBox _rangeBox;
        private TextBox _output;
        private CheckBox _keepOutline;
        private bool _syncing;

        public MergePanel()
            : base("合并文件",
                   "把多个 PDF 按顺序拼成一个文件，可为每个文件指定要取用的页范围。",
                   "开始合并")
        {
            Build();
        }

        protected override string RunText { get { return "开始合并"; } }

        private void Build()
        {
            _list = new ListBox
            {
                Font = Theme.F(9.5F),
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false,
                BackColor = Color.White,
                ForeColor = Theme.TextMain
            };
            _list.SelectedIndexChanged += (s, e) => SyncRangeFromSelection();
            _list.DoubleClick += (s, e) => RemoveSelected();
            AddControl(_list, 150, 8);

            var btnAdd = Theme.GhostButton("添加文件…");
            btnAdd.Width = 100;
            btnAdd.Click += (s, e) => AddFiles();

            var btnRemove = Theme.GhostButton("移除选中");
            btnRemove.Width = 92;
            btnRemove.Click += (s, e) => RemoveSelected();

            var btnUp = Theme.GhostButton("上移");
            btnUp.Width = 70;
            btnUp.Click += (s, e) => MoveSelected(-1);

            var btnDown = Theme.GhostButton("下移");
            btnDown.Width = 70;
            btnDown.Click += (s, e) => MoveSelected(1);

            var btnClear = Theme.GhostButton("清空");
            btnClear.Width = 70;
            btnClear.Click += (s, e) => { _items.Clear(); RefreshList(); };

            AddControl(MakeMultiLineRow(btnAdd, btnRemove, btnUp, btnDown, btnClear), 30, 12);

            _rangeBox = Theme.MakeTextBox();
            _rangeBox.TextChanged += (s, e) =>
            {
                if (_syncing) return;
                int i = _list.SelectedIndex;
                if (i < 0 || i >= _items.Count) return;
                _items[i].Range = _rangeBox.Text.Trim();
                RefreshListKeepSelection();
            };
            AddField("选中文件的页范围", _rangeBox,
                "例如 1-3,5,z 表示第 1 至 3 页、第 5 页和最后一页；留空表示全部页面");

            _keepOutline = Theme.MakeCheck("保留第一个文件的书签与大纲");
            AddControl(_keepOutline, 26, 12);

            _output = Theme.MakeTextBox();
            AddField("输出 PDF", MakeFileRow(_output, "另存为…", (s, e) => BrowseOutput()), null);
        }

        private void AddFiles()
        {
            string[] files = Util.PickPdfFiles(FindForm(), true);
            if (files.Length == 0) return;
            foreach (string f in files) _items.Add(new Item { Path = f });
            RefreshList();
            _list.SelectedIndex = _items.Count - 1;
        }

        private void RemoveSelected()
        {
            int i = _list.SelectedIndex;
            if (i < 0 || i >= _items.Count) return;
            _items.RemoveAt(i);
            RefreshList();
            if (_items.Count > 0) _list.SelectedIndex = Math.Min(i, _items.Count - 1);
        }

        private void MoveSelected(int delta)
        {
            int i = _list.SelectedIndex;
            int j = i + delta;
            if (i < 0 || i >= _items.Count || j < 0 || j >= _items.Count) return;
            Item tmp = _items[i];
            _items[i] = _items[j];
            _items[j] = tmp;
            RefreshList();
            _list.SelectedIndex = j;
        }

        private void RefreshList()
        {
            _syncing = true;
            int keep = _list.SelectedIndex;
            _list.BeginUpdate();
            _list.Items.Clear();
            for (int i = 0; i < _items.Count; i++)
                _list.Items.Add((i + 1) + ".  " + _items[i].ToString());
            _list.EndUpdate();
            if (keep >= 0 && keep < _list.Items.Count) _list.SelectedIndex = keep;
            _syncing = false;
        }

        private void RefreshListKeepSelection()
        {
            int keep = _list.SelectedIndex;
            int caret = _rangeBox.SelectionStart;
            RefreshList();
            if (keep >= 0 && keep < _list.Items.Count) _list.SelectedIndex = keep;
            _rangeBox.Focus();
            try { _rangeBox.SelectionStart = caret; } catch { }
        }

        private void SyncRangeFromSelection()
        {
            if (_syncing) return;
            int i = _list.SelectedIndex;
            _syncing = true;
            _rangeBox.Text = (i >= 0 && i < _items.Count) ? _items[i].Range : "";
            _syncing = false;
        }

        private void BrowseOutput()
        {
            string suggested = _output.Text.Trim();
            if (suggested.Length == 0 && _items.Count > 0)
                suggested = Path.GetFileName(Util.SuggestOutput(_items[0].Path, "_合并"));
            string p = Util.PickSavePdf(FindForm(), suggested);
            if (p != null) _output.Text = p;
        }

        protected override void OnRunClicked()
        {
            if (_items.Count < 2)
            {
                SetStatus("至少需要添加两个文件才能合并。", true);
                return;
            }
            string outPath = _output.Text.Trim();
            if (outPath.Length == 0)
            {
                SetStatus("请指定输出文件。", true);
                return;
            }

            foreach (Item it in _items)
            {
                if (!File.Exists(it.Path))
                {
                    SetStatus("文件不存在：" + it.Path, true);
                    return;
                }
                if (!Util.IsPageRangeLooksValid(it.Range))
                {
                    SetStatus("页范围格式不合法：" + it.Range, true);
                    return;
                }
            }

            var args = new List<string>();
            if (_keepOutline.Checked)
            {
                args.Add(_items[0].Path);
                args.Add("--pages");
            }
            else
            {
                args.Add("--empty");
                args.Add("--pages");
            }

            foreach (Item it in _items)
            {
                args.Add("--file=" + it.Path);
                if (!string.IsNullOrEmpty(it.Range)) args.Add("--range=" + it.Range);
            }

            args.Add("--");
            args.Add(outPath);

            var job = new QpdfJob { Title = "合并 PDF", OutputFile = outPath };
            job.Steps.Add(new QpdfStep
            {
                Args = args,
                DisplayArgs = Util.DisplayArgs(args),
                WorkingDir = Path.GetDirectoryName(_items[0].Path)
            });
            Submit(job);
        }
    }
}

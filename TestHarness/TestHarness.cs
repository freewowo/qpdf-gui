using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using QpdfGui;

namespace TestHarness
{
    /// <summary>
    /// 直接驱动各功能面板的 OnRunClicked，捕获其生成的 qpdf 命令并实际执行，
    /// 用于验证参数拼接与端到端产出是否正确。
    /// </summary>
    internal static class Program
    {
        private static string _dir;
        private static string _out;
        private static int _pass;
        private static int _fail;
        private static QpdfRunner _runner;

        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();

            _dir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "..", "..", "..", "..", "QpdfGui", "testdata"));
            _out = Path.Combine(_dir, "harness");
            if (Directory.Exists(_out)) Directory.Delete(_out, true);
            Directory.CreateDirectory(_out);

            _runner = QpdfRunner.Locate();
            if (!_runner.Found)
            {
                Console.WriteLine("FATAL: qpdf not found");
                return 1;
            }
            Console.WriteLine("qpdf " + _runner.Version + " @ " + _runner.ExePath);
            Console.WriteLine("testdata: " + _dir);
            Console.WriteLine();

            string s5 = Path.Combine(_dir, "sample5.pdf");
            string s3 = Path.Combine(_dir, "sample3.pdf");
            if (!File.Exists(s5) || !File.Exists(s3))
            {
                Console.WriteLine("FATAL: sample pdf missing");
                return 1;
            }

            TestEncrypt(s5);
            TestDecrypt();
            TestMerge(s5, s3);
            TestExtract(s5);
            TestSplit(s5);
            TestRotate(s5);
            TestReorder(s5);
            TestRepair(s5);
            TestCheck(s5);

            Console.WriteLine();
            Console.WriteLine("==== " + _pass + " passed, " + _fail + " failed ====");
            return _fail == 0 ? 0 : 1;
        }

        // ---------------- 各面板测试 ----------------

        private static void TestEncrypt(string src)
        {
            var p = new EncryptPanel();
            string outp = Path.Combine(_out, "enc256.pdf");

            SetText(p, "_input", src);
            SetText(p, "_output", outp);
            SetText(p, "_userPwd", "u123");
            SetText(p, "_ownerPwd", "o456");

            QpdfJob job = Capture(p);
            if (job == null) { Fail("加密: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("加密 含 --encrypt", a.Contains("--encrypt"));
            Check("加密 含 --bits=256", a.Contains("--bits=256"));
            Check("加密 含 --print=full", a.Contains("--print=full"));
            Check("加密 含 --modify=all", a.Contains("--modify=all"));
            Check("加密 含 --accessibility=y", a.Contains("--accessibility=y"));

            RunJob(job, "加密 256 位");
            Check("加密 输出文件存在", File.Exists(outp));

            if (File.Exists(outp))
            {
                string enc = ShowEncryption(outp, "u123");
                Check("加密 实际已加密(R=6)", enc.Contains("R = 6"));
            }
        }

        private static void TestDecrypt()
        {
            var p = new EncryptPanel();
            // 切到解密模式：ComboBox 选第二项
            SetComboIndex(p, "_mode", 1);
            SetText(p, "_input", Path.Combine(_out, "enc256.pdf"));
            SetText(p, "_output", Path.Combine(_out, "dec.pdf"));
            SetText(p, "_openPwd", "u123");

            QpdfJob job = Capture(p);
            if (job == null) { Fail("解密: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("解密 含 --decrypt", a.Contains("--decrypt"));
            Check("解密 含 --password", a.Contains("--password=u123"));

            RunJob(job, "解密");
            string enc = ShowEncryption(Path.Combine(_out, "dec.pdf"), null);
            Check("解密 结果未加密", enc.Contains("not encrypted"));
        }

        private static void TestMerge(string s5, string s3)
        {
            var p = new MergePanel();
            AddMergeItem(p, s5, "1-3");
            AddMergeItem(p, s3, "");
            SetText(p, "_output", Path.Combine(_out, "merged.pdf"));

            QpdfJob job = Capture(p);
            if (job == null) { Fail("合并: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("合并 含 --empty", a.Contains("--empty"));
            Check("合并 含 --file=", a.Contains("--file="));
            Check("合并 含 --range=1-3", a.Contains("--range=1-3"));

            RunJob(job, "合并");
            Check("合并 页数=6", PageCount(Path.Combine(_out, "merged.pdf")) == 6);
        }

        private static void TestExtract(string src)
        {
            var p = new SplitPanel();
            SetText(p, "_input", src);
            SetText(p, "_range", "1-2,4");
            SetText(p, "_output", Path.Combine(_out, "extract.pdf"));

            QpdfJob job = Capture(p);
            if (job == null) { Fail("提取: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("提取 含 --pages", a.Contains("--pages"));

            RunJob(job, "提取");
            Check("提取 页数=3", PageCount(Path.Combine(_out, "extract.pdf")) == 3);
        }

        private static void TestSplit(string src)
        {
            var p = new SplitPanel();
            SetComboIndex(p, "_mode", 1);
            SetText(p, "_input", src);
            SetNumber(p, "_perFile", 2);
            SetText(p, "_output", Path.Combine(_out, "sp.pdf"));

            QpdfJob job = Capture(p);
            if (job == null) { Fail("拆分: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("拆分 含 --split-pages=2", a.Contains("--split-pages=2"));

            RunJob(job, "拆分");
            int n = Directory.GetFiles(_out, "sp-*.pdf").Length;
            Check("拆分 生成 3 个文件", n == 3);
        }

        private static void TestRotate(string src)
        {
            var p = new PagePanel();
            SetText(p, "_input", src);
            SetText(p, "_scope", "1-2");
            SetText(p, "_output", Path.Combine(_out, "rot.pdf"));

            QpdfJob job = Capture(p);
            if (job == null) { Fail("旋转: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("旋转 含 --rotate=+90:1-2", a.Contains("--rotate=+90:1-2"));

            RunJob(job, "旋转");
            Check("旋转 输出存在", File.Exists(Path.Combine(_out, "rot.pdf")));
        }

        private static void TestReorder(string src)
        {
            var p = new PagePanel();
            SetComboIndex(p, "_mode", 1);
            SetText(p, "_input", src);
            SetText(p, "_order", "1-2,4-z");
            SetText(p, "_output", Path.Combine(_out, "del3.pdf"));

            QpdfJob job = Capture(p);
            if (job == null) { Fail("重排: 未生成任务"); return; }

            RunJob(job, "删除第3页");
            Check("重排 页数=4", PageCount(Path.Combine(_out, "del3.pdf")) == 4);
        }

        private static void TestRepair(string src)
        {
            var p = new RepairPanel();
            SetText(p, "_input", src);
            SetText(p, "_output", Path.Combine(_out, "v14.pdf"));
            SetComboIndex(p, "_version", 1);
            SetCheck(p, "_linearize", true);

            QpdfJob job = Capture(p);
            if (job == null) { Fail("修复: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("修复 含 --force-version=1.4", a.Contains("--force-version=1.4"));
            Check("修复 含 --linearize", a.Contains("--linearize"));

            RunJob(job, "修复+版本");
            Check("修复 输出存在", File.Exists(Path.Combine(_out, "v14.pdf")));
        }

        private static void TestCheck(string src)
        {
            var p = new RepairPanel();
            SetComboIndex(p, "_mode", 1);
            SetText(p, "_input", src);

            QpdfJob job = Capture(p);
            if (job == null) { Fail("检查: 未生成任务"); return; }

            string a = string.Join(" ", job.Steps[0].Args.ToArray());
            Check("检查 含 --check", a.Contains("--check"));

            QpdfResult r = _runner.Run(job.Steps[0].Args, _dir, null);
            Check("检查 退出码 0", r.ExitCode == 0);
        }

        // ---------------- 反射与执行辅助 ----------------

        private static QpdfJob Capture(OperationPanel panel)
        {
            QpdfJob job = null;
            panel.RunRequested += (s, e) => job = e.Job;
            MethodInfo m = panel.GetType().GetMethod("OnRunClicked",
                BindingFlags.Instance | BindingFlags.NonPublic);
            m.Invoke(panel, null);
            return job;
        }

        private static void RunJob(QpdfJob job, string label)
        {
            foreach (QpdfStep step in job.Steps)
            {
                QpdfResult r = _runner.Run(step.Args, step.WorkingDir, null);
                if (!r.Success)
                {
                    Fail(label + " 执行失败(exit " + r.ExitCode + "): " + r.StdErr.Trim());
                    return;
                }
            }
        }

        private static object GetField(object obj, string name)
        {
            FieldInfo f = obj.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f == null) throw new Exception("field not found: " + name);
            return f.GetValue(obj);
        }

        private static void SetText(object panel, string field, string value)
        {
            var tb = GetField(panel, field) as TextBox;
            if (tb == null) throw new Exception("not a TextBox: " + field);
            tb.Text = value;
        }

        private static void SetComboIndex(object panel, string field, int index)
        {
            var cb = GetField(panel, field) as ComboBox;
            if (cb == null) throw new Exception("not a ComboBox: " + field);
            cb.SelectedIndex = index;
        }

        private static void SetNumber(object panel, string field, decimal value)
        {
            var n = GetField(panel, field) as NumericUpDown;
            if (n == null) throw new Exception("not a NumericUpDown: " + field);
            n.Value = value;
        }

        private static void SetCheck(object panel, string field, bool value)
        {
            var c = GetField(panel, field) as CheckBox;
            if (c == null) throw new Exception("not a CheckBox: " + field);
            c.Checked = value;
        }

        private static void AddMergeItem(MergePanel panel, string path, string range)
        {
            FieldInfo itemsField = typeof(MergePanel).GetField("_items",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var list = (IList)itemsField.GetValue(panel);
            Type itemType = list.GetType().GetGenericArguments()[0];
            object item = Activator.CreateInstance(itemType, true);
            itemType.GetField("Path").SetValue(item, path);
            itemType.GetField("Range").SetValue(item, range ?? "");
            list.Add(item);

            MethodInfo refresh = typeof(MergePanel).GetMethod("RefreshList",
                BindingFlags.Instance | BindingFlags.NonPublic);
            refresh.Invoke(panel, null);
        }

        private static int PageCount(string path)
        {
            if (!File.Exists(path)) return -1;
            QpdfResult r = _runner.Run(new List<string> { path, "--show-npages" }, null, null);
            int n;
            return int.TryParse(r.StdOut.Trim(), out n) ? n : -1;
        }

        private static string ShowEncryption(string path, string pwd)
        {
            var args = new List<string>();
            if (!string.IsNullOrEmpty(pwd)) args.Add("--password=" + pwd);
            args.Add(path);
            args.Add("--show-encryption");
            QpdfResult r = _runner.Run(args, null, null);
            return r.StdOut + r.StdErr;
        }

        private static void Check(string name, bool ok)
        {
            if (ok) { _pass++; Console.WriteLine("  PASS  " + name); }
            else { _fail++; Console.WriteLine("  FAIL  " + name); }
        }

        private static void Fail(string name)
        {
            _fail++;
            Console.WriteLine("  FAIL  " + name);
        }
    }
}

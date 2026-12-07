using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QpdfGui
{
    /// <summary>
    /// 统一配色与控件工厂。为兼容 Windows 7，字体使用 Vista 起自带的「微软雅黑」，
    /// 不使用 Win8 才有的「Microsoft YaHei UI」。
    /// </summary>
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(246, 247, 249);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(226, 230, 236);
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);
        public static readonly Color PrimaryDark = Color.FromArgb(29, 78, 216);
        public static readonly Color PrimarySoft = Color.FromArgb(239, 245, 255);
        public static readonly Color TextMain = Color.FromArgb(31, 41, 55);
        public static readonly Color TextMuted = Color.FromArgb(110, 118, 130);
        public static readonly Color Success = Color.FromArgb(5, 150, 105);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color LogBg = Color.FromArgb(30, 34, 42);
        public static readonly Color LogText = Color.FromArgb(214, 222, 235);

        public const string FontName = "Microsoft YaHei";

        public static Font F(float size)
        {
            return new Font(FontName, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font FB(float size)
        {
            return new Font(FontName, size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static Label MakeLabel(string text, float size, Color color)
        {
            return new Label
            {
                Text = text,
                Font = F(size),
                ForeColor = color,
                AutoSize = true,
                BackColor = Color.Transparent
            };
        }

        public static Label FieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Font = F(9F),
                ForeColor = TextMuted,
                AutoSize = true,
                BackColor = Color.Transparent
            };
        }

        public static TextBox MakeTextBox()
        {
            return new TextBox
            {
                Font = F(9.5F),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                ForeColor = TextMain,
                Height = 28
            };
        }

        public static ComboBox MakeCombo()
        {
            return new ComboBox
            {
                Font = F(9.5F),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.System,
                Height = 28
            };
        }

        public static CheckBox MakeCheck(string text)
        {
            return new CheckBox
            {
                Text = text,
                Font = F(9.5F),
                ForeColor = TextMain,
                AutoSize = true,
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.System
            };
        }

        public static Button PrimaryButton(string text)
        {
            var b = new Button
            {
                Text = text,
                Font = FB(9.5F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Primary,
                ForeColor = Color.White,
                Height = 36,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = PrimaryDark;
            b.FlatAppearance.MouseDownBackColor = PrimaryDark;
            return b;
        }

        public static Button GhostButton(string text)
        {
            var b = new Button
            {
                Text = text,
                Font = F(9F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = TextMain,
                Height = 30,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(243, 245, 248);
            return b;
        }

        /// <summary>绘制 1 像素直角边框，避免 FlatStyle 在 Win7 上的立体阴影。</summary>
        public static void DrawCardBorder(Graphics g, Rectangle r, Color color)
        {
            using (var p = new Pen(color))
            {
                g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }

        public static void EnableDoubleBuffer(Control c)
        {
            var pi = typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (pi != null) pi.SetValue(c, true, null);
        }
    }
}

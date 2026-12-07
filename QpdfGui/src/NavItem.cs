using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QpdfGui
{
    /// <summary>左侧导航项，自绘以在 Win7 上获得扁平的选中效果。</summary>
    internal sealed class NavItem : Control
    {
        public int Index { get; private set; }
        public bool Selected { get; set; }

        private bool _hover;

        public event EventHandler Activate;

        public NavItem(int index, string text)
        {
            Index = index;
            Text = text;
            Height = 44;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Selected ? Theme.PrimarySoft : (_hover ? Color.FromArgb(247, 249, 252) : Color.White);
            using (var b = new SolidBrush(bg)) g.FillRectangle(b, ClientRectangle);

            if (Selected)
            {
                using (var b = new SolidBrush(Theme.Primary))
                    g.FillRectangle(b, 0, 8, 3, Height - 16);
            }

            var boxRect = new Rectangle(16, (Height - 24) / 2, 24, 24);
            using (GraphicsPath path = Round(boxRect, 6))
            {
                using (var b = new SolidBrush(Selected ? Theme.Primary : Color.FromArgb(236, 240, 246)))
                    g.FillPath(b, path);
            }
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var b = new SolidBrush(Selected ? Color.White : Theme.TextMuted))
            {
                g.DrawString((Index + 1).ToString(), Theme.FB(9F), b, boxRect, sf);
            }

            using (var b = new SolidBrush(Selected ? Theme.Primary : Theme.TextMain))
            {
                g.DrawString(Text, Selected ? Theme.FB(10F) : Theme.F(10F), b,
                    new RectangleF(50, 0, Width - 58, Height),
                    new StringFormat { LineAlignment = StringAlignment.Center });
            }

            using (var p = new Pen(Color.FromArgb(240, 242, 246)))
                g.DrawLine(p, Width - 1, 8, Width - 1, Height - 8);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var h = Activate;
            if (h != null) h(this, EventArgs.Empty);
        }
    }
}

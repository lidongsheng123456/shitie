using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Shitie
{
    internal sealed class MotionButton : Button
    {
        private readonly Timer motion = new Timer { Interval = 16 };
        private float hover, target;
        private bool pressed;
        public MotionButton()
        {
            DoubleBuffered = true;
            motion.Tick += delegate { hover += (target - hover) * .3F; if (Math.Abs(target - hover) < .02F) { hover = target; motion.Stop(); } Invalidate(); };
        }
        protected override void OnMouseEnter(EventArgs e) { target = 1; motion.Start(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { target = 0; pressed = false; motion.Start(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent == null ? BackColor : Parent.BackColor);
            Rectangle rect = new Rectangle(pressed ? 1 : 0, pressed ? 1 : 0, Width - (pressed ? 3 : 1), Height - (pressed ? 3 : 1));
            using (GraphicsPath path = Rounded(rect, 9))
            {
                using (Brush fill = new SolidBrush(Enabled ? BackColor : Color.FromArgb(241, 243, 242))) e.Graphics.FillPath(fill, path);
                using (Brush tint = new SolidBrush(Color.FromArgb((int)(hover * 22), 10, 65, 45))) e.Graphics.FillPath(tint, path);
                if (Focused) using (Pen outline = new Pen(MainForm.Accent)) e.Graphics.DrawPath(outline, path);
            }
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            flags |= TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
            Rectangle text = Rectangle.FromLTRB(Padding.Left + 5, 0, Width - 5, Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, text, Enabled ? ForeColor : Color.FromArgb(155, 165, 160), flags);
        }
        internal static GraphicsPath Rounded(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath(); int d = radius * 2;
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90); path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90); path.CloseFigure(); return path;
        }
        protected override void Dispose(bool disposing) { if (disposing) motion.Dispose(); base.Dispose(disposing); }
    }
}

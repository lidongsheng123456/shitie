using System;
using System.Drawing;
using System.Windows.Forms;

namespace Shitie
{
    internal sealed class FeedbackToast : Control
    {
        private readonly Timer motion = new Timer { Interval = 16 };
        private DateTime started;
        private bool error;
        private float amount;
        public FeedbackToast() { DoubleBuffered = true; Height = 35; motion.Tick += Tick; }
        public void Notify(string text, bool isError)
        {
            Text = text; error = isError; amount = 0; started = DateTime.UtcNow; Visible = true; motion.Start(); Invalidate();
        }
        private void Tick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - started).TotalMilliseconds;
            amount = (float)Math.Min(1, elapsed / 160);
            if (elapsed >= 160) motion.Stop();
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent == null ? BackColor : Parent.BackColor);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color target = error ? Color.FromArgb(143, 67, 47) : MainForm.Accent;
            Color color = error ? Color.FromArgb(252, 238, 232) : Color.FromArgb(235, 245, 239);
            using (var path = MotionButton.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 12))
            using (Brush brush = new SolidBrush(color)) e.Graphics.FillPath(brush, path);
            using (Brush dot = new SolidBrush(Color.FromArgb((int)(110 + amount * 145), target))) e.Graphics.FillEllipse(dot, 12, (Height - 7) / 2, 7, 7);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(28, 0, Width - 40, Height), target, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        protected override void Dispose(bool disposing) { if (disposing) motion.Dispose(); base.Dispose(disposing); }
    }
}

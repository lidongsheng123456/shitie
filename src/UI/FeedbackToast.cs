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
        public FeedbackToast() { DoubleBuffered = true; Visible = false; Height = 52; motion.Tick += Tick; }
        public void Notify(string text, bool isError)
        {
            Text = text; error = isError; amount = 0; started = DateTime.UtcNow; Visible = true; BringToFront(); motion.Start(); Reposition();
        }
        private void Reposition()
        {
            Width = Math.Min(640, Math.Max(240, Parent.ClientSize.Width - 60));
            Location = new Point((Parent.ClientSize.Width - Width) / 2, Parent.ClientSize.Height - Height - 110 + (int)((1 - amount) * 14));
        }
        private void Tick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - started).TotalMilliseconds;
            amount = (float)Math.Min(1, elapsed / 160);
            if (elapsed > 2400) amount = Math.Max(0, (float)(1 - (elapsed - 2400) / 180));
            if (elapsed > 2580) { motion.Stop(); Visible = false; return; }
            Reposition(); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent.BackColor);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color target = error ? Color.FromArgb(143, 67, 47) : MainForm.Accent;
            Color bg = Parent.BackColor;
            Color color = Color.FromArgb((int)(bg.R + (target.R - bg.R) * amount), (int)(bg.G + (target.G - bg.G) * amount), (int)(bg.B + (target.B - bg.B) * amount));
            using (var path = MotionButton.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 12))
            using (Brush brush = new SolidBrush(color)) e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(15, 0, Width - 30, Height), Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing) { if (disposing) motion.Dispose(); base.Dispose(disposing); }
    }
}

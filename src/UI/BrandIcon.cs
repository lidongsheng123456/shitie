using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Shitie
{
    internal static class BrandIcon
    {
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
        internal static Icon Create()
        {
            using (Bitmap bitmap = new Bitmap(48, 48))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Brush fill = new SolidBrush(MainForm.Accent)) graphics.FillEllipse(fill, 1, 1, 46, 46);
                using (Pen pen = new Pen(Color.White, 2.7F))
                {
                    pen.LineJoin = LineJoin.Round;
                    graphics.DrawRectangle(pen, 15, 14, 19, 24);
                    graphics.DrawLine(pen, 19, 23, 29, 23); graphics.DrawLine(pen, 19, 29, 27, 29);
                }
                graphics.FillRectangle(Brushes.White, 20, 10, 9, 7);
                IntPtr handle = bitmap.GetHicon();
                try { return (Icon)Icon.FromHandle(handle).Clone(); }
                finally { DestroyIcon(handle); }
            }
        }
    }
}

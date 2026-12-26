using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Shitie
{
    internal static partial class IntegrationTests
    {
        private static void TestUiResponsiveness(MainForm form, HistoryStore store)
        {
            Size initial = form.Size;
            foreach (Size size in new[] { new Size(900, 600), new Size(1150, 760), new Size(1600, 1000) })
            {
                form.Size = size; form.PerformLayout(); Application.DoEvents();
                FeedbackToast feedback = Descendants(form).OfType<FeedbackToast>().Single();
                Rectangle message = feedback.RectangleToScreen(feedback.ClientRectangle);
                Button copy = Descendants(form).OfType<Button>().Single(b => b.Text == "复制这条");
                Button delete = Descendants(form).OfType<Button>().Single(b => b.Text == "删除");
                Assert(!message.IntersectsWith(copy.RectangleToScreen(copy.ClientRectangle)) && !message.IntersectsWith(delete.RectangleToScreen(delete.ClientRectangle)), "fixed feedback does not cover actions at " + size.Width + "x" + size.Height);
            }
            form.Size = initial;
            string marker = "ui-heartbeat-" + Guid.NewGuid().ToString("N"); Clipboard.SetText(marker);
            using (ManualResetEvent locked = new ManualResetEvent(false))
            {
                bool acquired = false;
                Thread locker = new Thread(delegate()
                {
                    acquired = Native.OpenWithRetry(IntPtr.Zero); locked.Set();
                    if (acquired) { Thread.Sleep(450); Native.CloseClipboard(); }
                });
                locker.Start(); Assert(locked.WaitOne(1500) && acquired, "simulate clipboard held by another application");
                int ticks = 0;
                using (System.Windows.Forms.Timer heartbeat = new System.Windows.Forms.Timer { Interval = 15 })
                {
                    heartbeat.Tick += delegate { ticks++; }; heartbeat.Start();
                    DateTime deadline = DateTime.UtcNow.AddMilliseconds(450);
                    while (DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(4); }
                    heartbeat.Stop();
                }
                locker.Join(); Assert(ticks >= 6, "UI heartbeat continues while clipboard reader waits (ticks=" + ticks + ")");
            }
            DateTime savedDeadline = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < savedDeadline && !store.Load().Any(e => e.Text == marker)) { Application.DoEvents(); Thread.Sleep(20); }
            Assert(store.Load().Any(e => e.Text == marker), "background reader saves after clipboard lock is released");
        }
    }
}

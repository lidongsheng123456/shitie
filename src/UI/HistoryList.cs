using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace Shitie
{
    internal sealed class HistoryList : ListBox
    {
        private readonly HistoryStore store;
        private readonly Dictionary<string, Bitmap> thumbnails = new Dictionary<string, Bitmap>();
        private readonly HashSet<string> loading = new HashSet<string>();
        private readonly Timer motion = new Timer { Interval = 16 };
        private int hovered = -1;
        private string pulsingId;
        private DateTime pulseStarted;
        public HistoryList(HistoryStore historyStore)
        {
            store = historyStore; DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = 124;
            BorderStyle = BorderStyle.None; BackColor = Color.FromArgb(248, 249, 250); IntegralHeight = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            motion.Tick += delegate { if ((DateTime.UtcNow - pulseStarted).TotalMilliseconds > 950) motion.Stop(); RedrawEntry(pulsingId); };
            MouseMove += delegate(object sender, MouseEventArgs e) { int next = IndexFromPoint(e.Location); if (hovered != next) { int old = hovered; hovered = next; RedrawRow(old); RedrawRow(next); } };
            MouseLeave += delegate { int old = hovered; hovered = -1; RedrawRow(old); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            // 接管原生列表的绘制，让所有卡片在同一个离屏缓冲区合成后显示。
            using (Brush brush = new SolidBrush(BackColor)) e.Graphics.FillRectangle(brush, e.ClipRectangle);
            for (int index = TopIndex; index < Items.Count; index++)
            {
                Rectangle bounds = GetItemRectangle(index);
                if (bounds.Top >= ClientSize.Height) break;
                if (!bounds.IntersectsWith(e.ClipRectangle)) continue;
                OnDrawItem(new DrawItemEventArgs(e.Graphics, Font, bounds, index, index == SelectedIndex ? DrawItemState.Selected : DrawItemState.None));
            }
        }
        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg == 0x115 || message.Msg == 0x20a) Invalidate();
        }
        private void RedrawRow(int index)
        {
            if (index < 0 || index >= Items.Count || !IsHandleCreated) return;
            Rectangle row = GetItemRectangle(index);
            if (row.IntersectsWith(ClientRectangle)) Invalidate(row, false);
        }
        private void RedrawEntry(string id)
        {
            for (int index = 0; index < Items.Count; index++)
                if (((ClipEntry)Items[index]).Id == id) { RedrawRow(index); return; }
        }
        public void Pulse(string id) { pulsingId = id; pulseStarted = DateTime.UtcNow; motion.Start(); RedrawEntry(id); }
        internal bool HasThumbnail(string id) { return thumbnails.ContainsKey(id) && thumbnails[id] != null; }
        private Bitmap Thumbnail(ClipEntry entry)
        {
            if (thumbnails.ContainsKey(entry.Id)) return thumbnails[entry.Id];
            string file = Path.Combine(store.EntryPath(entry), "preview.png");
            if (!File.Exists(file) || !loading.Add(entry.Id)) return null;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                Bitmap result = LoadThumbnail(file);
                try
                {
                    if (IsDisposed || !IsHandleCreated) { if (result != null) result.Dispose(); return; }
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) { if (result != null) result.Dispose(); return; }
                        loading.Remove(entry.Id);
                        if (thumbnails.Count >= 64)
                        {
                            string first = null; foreach (string key in thumbnails.Keys) { first = key; break; }
                            if (thumbnails[first] != null) thumbnails[first].Dispose(); thumbnails.Remove(first);
                        }
                        thumbnails[entry.Id] = result; RedrawEntry(entry.Id);
                    });
                }
                catch (InvalidOperationException) { if (result != null) result.Dispose(); }
            });
            return null;
        }
        private static Bitmap LoadThumbnail(string file)
        {
            try
            {
                using (Image source = Image.FromFile(file))
                {
                    Bitmap result = new Bitmap(104, 82);
                    using (Graphics g = Graphics.FromImage(result))
                    {
                        g.Clear(Color.FromArgb(239, 243, 241)); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        float scale = Math.Min(104F / source.Width, 82F / source.Height);
                        int w = Math.Max(1, (int)(source.Width * scale)), h = Math.Max(1, (int)(source.Height * scale));
                        g.DrawImage(source, (104 - w) / 2, (82 - h) / 2, w, h);
                    }
                    return result;
                }
            }
            catch (Exception) { return null; }
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            ClipEntry entry = (ClipEntry)Items[e.Index]; bool selected = (e.State & DrawItemState.Selected) != 0;
            using (Brush canvas = new SolidBrush(BackColor)) e.Graphics.FillRectangle(canvas, e.Bounds);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle card = new Rectangle(e.Bounds.X + 1, e.Bounds.Y + 5, e.Bounds.Width - 10, e.Bounds.Height - 10);
            Color background = selected ? Color.FromArgb(228, 242, 235) : hovered == e.Index ? Color.FromArgb(239, 245, 242) : Color.White;
            if (entry.Id == pulsingId)
            {
                float t = Math.Min(1F, (float)(DateTime.UtcNow - pulseStarted).TotalMilliseconds / 950);
                background = Color.FromArgb((int)(200 + (background.R - 200) * t), (int)(239 + (background.G - 239) * t), (int)(220 + (background.B - 220) * t));
            }
            using (GraphicsPath path = MotionButton.Rounded(card, 12))
            using (Brush fill = new SolidBrush(background)) e.Graphics.FillPath(fill, path);
            if (selected) using (Pen line = new Pen(MainForm.Accent, 3)) e.Graphics.DrawLine(line, card.Left + 1, card.Top + 20, card.Left + 1, card.Bottom - 20);
            Bitmap thumbnail = Thumbnail(entry);
            int x = card.Left + 16;
            if (thumbnail != null) { e.Graphics.DrawImage(thumbnail, x, card.Top + 16); x += 118; }
            int width = Math.Max(20, card.Right - x - 16);
            string kind = entry.Kind == "数据" ? "其他内容" : entry.Kind;
            string caption = (entry.Pinned ? "★ 已置顶   " : "") + kind + "  ·  " + FriendlyTime(entry.Created);
            using (Font small = new Font(Font.FontFamily, 8.5F)) TextRenderer.DrawText(e.Graphics, caption, small, new Rectangle(x, card.Top + 11, width, 23), MainForm.Accent, TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            string summary = entry.Kind == "图片" ? "图片已保存，点击放大查看" : !String.IsNullOrEmpty(entry.Text) ? entry.Text : entry.Kind == "文件" ? entry.Title : "来自应用的内容，复制后回到原软件粘贴";
            if (summary.Length > 250) summary = summary.Substring(0, 250) + "…";
            TextRenderer.DrawText(e.Graphics, summary.Replace("\r", ""), Font, new Rectangle(x, card.Top + 38, width, 45), MainForm.Ink, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            using (Font small = new Font(Font.FontFamily, 8)) TextRenderer.DrawText(e.Graphics, entry.Kind == "文件" ? entry.Files.Count + " 个文件 / 文件夹 · 已另存副本" : entry.Kind == "文本" ? (entry.Text ?? "").Length + " 个字 · 双击复制" : "双击即可复制", small, new Rectangle(x, card.Bottom - 25, width, 20), Color.FromArgb(125, 137, 130), TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
        internal static string FriendlyTime(DateTime created)
        {
            TimeSpan age = DateTime.Now - created;
            if (age.TotalSeconds < 60) return "刚刚";
            if (age.TotalMinutes < 60) return (int)age.TotalMinutes + " 分钟前";
            if (created.Date == DateTime.Today) return "今天 " + created.ToString("HH:mm");
            return created.ToString("MM-dd HH:mm");
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { motion.Dispose(); foreach (Bitmap bitmap in thumbnails.Values) if (bitmap != null) bitmap.Dispose(); }
            base.Dispose(disposing);
        }
    }
}

using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Shitie
{
    public sealed class PreviewPanel : Panel
    {
        private readonly Label heading, metadata, guidance;
        private readonly RichTextBox content;
        private readonly PictureBox image;
        private readonly Panel stage;
        private readonly LinkLabel details;
        private readonly Timer motion = new Timer { Interval = 16 };
        private DateTime started;
        private ClipEntry current;
        private HistoryStore currentStore;
        private int loadVersion;
        public PreviewPanel()
        {
            BackColor = Color.White; Padding = new Padding(23); DoubleBuffered = true;
            heading = new Label { Text = "点击左侧，看看保存了什么", Dock = DockStyle.Top, Height = 40, Font = new Font("Microsoft YaHei UI", 14, FontStyle.Bold) };
            metadata = new Label { Dock = DockStyle.Top, Height = 42, ForeColor = Color.Gray, Font = new Font("Microsoft YaHei UI", 9), AutoEllipsis = true };
            guidance = new Label { Dock = DockStyle.Bottom, Height = 66, ForeColor = MainForm.Accent, Padding = new Padding(0, 12, 0, 0), Text = "怎么用？\n点击下方「复制这条」，再到目标位置按 Ctrl+V。", Font = new Font("Microsoft YaHei UI", 9) };
            details = new LinkLabel { Text = "查看保存详情", Dock = DockStyle.Bottom, Height = 28, LinkColor = Color.Gray, ActiveLinkColor = MainForm.Accent };
            details.LinkClicked += delegate { ShowDetails(); };
            stage = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
            content = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = MainForm.Ink, ScrollBars = RichTextBoxScrollBars.Vertical, DetectUrls = false, Font = new Font("Microsoft YaHei UI", 11) };
            image = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(247, 248, 247), Visible = false };
            stage.Controls.Add(content); stage.Controls.Add(image);
            Controls.Add(stage); Controls.Add(metadata); Controls.Add(heading); Controls.Add(details); Controls.Add(guidance);
            motion.Tick += delegate
            {
                double progress = Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / 180);
                stage.Padding = new Padding(0, (int)(12 * Math.Pow(1 - progress, 3)), 0, 0);
                if (progress >= 1) motion.Stop();
            };
        }
        public void ShowEntry(ClipEntry entry, HistoryStore store)
        {
            if (entry != null && current != null && entry.Id == current.Id && currentStore == store) return;
            bool changed = current == null || entry == null || current.Id != entry.Id;
            current = entry; currentStore = store; int version = ++loadVersion; DisposePreview();
            image.Visible = false; content.Visible = true;
            if (entry == null)
            {
                ShowEmpty("还没有选中内容", "复制一段文字、一张截图或一个文件，\n它就会出现在左侧。\n\n点击记录查看，双击就能再次复制。"); return;
            }
            details.Visible = true; guidance.Visible = true;
            heading.Text = entry.Kind == "图片" ? "这张图片" : entry.Kind == "文件" ? "这些文件已另存一份" : entry.Kind == "文本" ? "你复制的文字" : "来自应用的内容";
            metadata.Text = HistoryList.FriendlyTime(entry.Created) + "保存  ·  " + (entry.Kind == "文本" ? (entry.Text ?? "").Length + " 个字" : entry.Kind == "文件" ? entry.Files.Count + " 个文件 / 文件夹" : "保存在这台电脑上");
            content.Text = !String.IsNullOrEmpty(entry.Text) ? entry.Text : entry.Kind == "文件" ? FileSummary(entry, store) : "这条内容需要在原来的软件中使用。\n\n点击「复制这条」，回到原软件按 Ctrl+V。";
            if (entry.Notes.Count > 0) metadata.Text += "\n部分内容未完整保存，点击「查看保存详情」了解原因。";
            string preview = Path.Combine(store.EntryPath(entry), "preview.png");
            if (File.Exists(preview))
            {
                content.Text = "正在加载图片预览…";
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    Bitmap loaded = null; string error = null;
                    try { using (Image source = Image.FromFile(preview)) loaded = new Bitmap(source); }
                    catch (Exception ex) { error = ex.Message; }
                    try
                    {
                        if (IsDisposed || !IsHandleCreated) { if (loaded != null) loaded.Dispose(); return; }
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed || version != loadVersion) { if (loaded != null) loaded.Dispose(); return; }
                            if (loaded == null) { content.Text = "图片预览暂时打不开。\n你仍可点击「复制这条」尝试使用。\n\n" + error; return; }
                            image.Image = loaded; image.Visible = true; content.Visible = false;
                            metadata.Text = HistoryList.FriendlyTime(entry.Created) + "保存  ·  " + loaded.Width + " × " + loaded.Height + " 像素";
                            if (entry.Notes.Count > 0) metadata.Text += "\n部分内容未完整保存，可查看保存详情。";
                        });
                    }
                    catch (InvalidOperationException) { if (loaded != null) loaded.Dispose(); }
                });
            }
            if (changed) { started = DateTime.UtcNow; motion.Start(); }
        }
        public void ShowEmpty(string title, string message)
        {
            loadVersion++; DisposePreview(); current = null; heading.Text = title; metadata.Text = "拾贴会在你复制时自动保存";
            content.Text = message; content.Visible = true; image.Visible = false; details.Visible = false; guidance.Visible = false;
        }
        private static string FileSummary(ClipEntry entry, HistoryStore store)
        {
            return "原文件移动或删除后，仍可从这里复制副本。\n\n" + String.Join("\n\n", entry.Files.Select(f =>
            {
                string path = store.SafeFile(entry, f);
                return Path.GetFileName(path) + (Directory.Exists(path) ? "\n文件夹副本" : File.Exists(path) ? "\n" + Math.Max(1, new FileInfo(path).Length / 1024) + " KB · 文件副本" : "\n副本暂时不可用");
            }).ToArray());
        }
        private void ShowDetails()
        {
            if (current == null) return;
            MessageBox.Show("保存时间：" + current.Created.ToString("yyyy-MM-dd HH:mm:ss") + "\n\n" + (current.Notes.Count == 0 ? "内容已保存。" : "保存时遇到的问题：\n" + String.Join("\n", current.Notes.ToArray())) + "\n\n兼容格式（供排查问题）：\n" + String.Join(" / ", current.Formats.Select(f => f.Name).ToArray()) + "\n\n保存位置：\n" + currentStore.EntryPath(current), "保存详情", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        public void DisposePreview() { if (image.Image != null) { image.Image.Dispose(); image.Image = null; } }
        protected override void Dispose(bool disposing) { if (disposing) { DisposePreview(); motion.Dispose(); } base.Dispose(disposing); }
    }
}

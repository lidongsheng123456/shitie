using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Shitie
{
    public partial class MainForm
    {
        internal static readonly Color Accent = Color.FromArgb(25, 113, 95);
        internal static readonly Color Ink = Color.FromArgb(35, 43, 49);
        private void BuildLayout()
        {
            Text = "拾贴 · Clipboard Studio"; Size = new Size(1150, 760); MinimumSize = new Size(900, 600);
            Icon = BrandIcon.Create();
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Microsoft YaHei UI", 10F);
            BackColor = Color.FromArgb(248, 249, 250); ForeColor = Ink; AutoScaleMode = AutoScaleMode.Dpi;
            Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 185, BackColor = Color.FromArgb(238, 242, 240), Padding = new Padding(18, 24, 18, 18) };
            Label brand = new Label { Text = "拾贴", Font = new Font(Font.FontFamily, 24, FontStyle.Bold), Location = new Point(24, 30), AutoSize = true };
            Label tagline = new Label { Text = "留下每一次灵感", ForeColor = Color.FromArgb(110, 120, 115), Location = new Point(26, 81), AutoSize = true };
            sidebar.Controls.Add(brand); sidebar.Controls.Add(tagline);
            int top = 145;
            foreach (string category in new[] { "全部", "置顶", "文本", "图片", "文件", "数据" })
            {
                string value = category;
                Button button = MakeButton(category == "数据" ? "其他内容" : category, null); button.SetBounds(18, top, 149, 43); button.TextAlign = ContentAlignment.MiddleLeft;
                button.Padding = new Padding(15, 0, 0, 0); button.BackColor = value == filter ? Color.White : sidebar.BackColor;
                button.Click += delegate { filter = value; foreach (var item in filters) item.Value.BackColor = item.Key == filter ? Color.White : sidebar.BackColor; RefreshList(); SetStatus("正在查看「" + button.Text + "」 · " + history.Items.Count + " 条"); };
                filters.Add(category, button); sidebar.Controls.Add(button); top += 51;
            }
            Label local = new Label { Text = "仅本机存储\n永久保留 · 手动清理", Dock = DockStyle.Bottom, Height = 60, ForeColor = Color.FromArgb(110, 120, 115), Font = new Font(Font.FontFamily, 9F) };
            sidebar.Controls.Add(local);
            Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 22, 26, 15) };
            Panel header = new Panel { Dock = DockStyle.Top, Height = 108 };
            Label title = new Label { Text = "剪贴板", Font = new Font(Font.FontFamily, 20, FontStyle.Bold), AutoSize = true, Location = new Point(0, 0) };
            count = new Label { Text = "正在加载…", AutoSize = true, Location = new Point(3, 43), ForeColor = Color.Gray, Font = new Font(Font.FontFamily, 9) };
            Panel searchBox = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.White, Padding = new Padding(12, 6, 10, 5) };
            search = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font(Font.FontFamily, 11) };
            search.HandleCreated += delegate { Native.SendMessage(search.Handle, 0x1501, (IntPtr)1, "输入文字或文件名，立即查找…"); };
            search.TextChanged += delegate { RefreshList(); SetStatus(search.Text.Length == 0 ? "已显示全部内容" : "找到 " + history.Items.Count + " 条匹配的内容"); };
            searchBox.Controls.Add(search); header.Controls.Add(title); header.Controls.Add(count); header.Controls.Add(searchBox);
            Label hint = new Label { Text = "Ctrl+Shift+V 呼出  ·  Ctrl+F 搜索", AutoSize = true, ForeColor = Color.Gray, Anchor = AnchorStyles.Right | AnchorStyles.Top };
            header.Controls.Add(hint); header.Resize += delegate { hint.Location = new Point(Math.Max(200, header.Width - hint.Width), 15); };
            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 92, Padding = new Padding(0, 14, 0, 0) };
            FlowLayoutPanel options = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false };
            pause = MakeButton("暂停记录", delegate { TogglePause(); }); options.Controls.Add(pause);
            options.Controls.Add(MakeButton("保存位置", delegate { try { System.Diagnostics.Process.Start("explorer.exe", store.Root); SetStatus("已打开保存文件夹"); } catch (Exception ex) { SetStatus("打开失败：" + ex.Message); } }));
            CheckBox startup = new CheckBox { Text = "登录启动", AutoSize = true, Margin = new Padding(18, 10, 0, 0) };
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) startup.Checked = key != null && key.GetValue("Shitie") != null;
            startup.CheckedChanged += delegate { SetStartup(startup.Checked); }; options.Controls.Add(startup);
            status = new Label { Dock = DockStyle.Bottom, Height = 25, Text = "正在记录 · 永久保留，本机存储", ForeColor = Color.Gray, Font = new Font(Font.FontFamily, 9), AutoEllipsis = true };
            footer.Controls.Add(options); footer.Controls.Add(status);
            SplitContainer split = new SplitContainer { Size = new Size(850, 450), Dock = DockStyle.Fill, BackColor = BackColor, SplitterWidth = 18, FixedPanel = FixedPanel.None, Panel1MinSize = 220, Panel2MinSize = 220 };
            split.Size = new Size(850, 450); split.SplitterDistance = 395;
            history = new HistoryList(store) { Dock = DockStyle.Fill };
            history.SelectedIndexChanged += delegate { SelectionChanged(); };
            history.DoubleClick += delegate { RestoreSelected(false, true); };
            preview = new PreviewPanel { Dock = DockStyle.Fill };
            FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 89, Padding = new Padding(9, 12, 0, 0), BackColor = Color.White };
            restoreButton = MakeButton("复制这条", delegate { RestoreSelected(false); }); restoreButton.BackColor = Accent; restoreButton.ForeColor = Color.White;
            plainButton = MakeButton("只要文字", delegate { RestoreSelected(true); });
            actions.Controls.Add(restoreButton); actions.Controls.Add(plainButton);
            pin = MakeButton("置顶", delegate { PinSelected(); }); actions.Controls.Add(pin);
            deleteButton = MakeButton("删除", delegate { DeleteSelected(); }); actions.Controls.Add(deleteButton);
            split.Panel1.Controls.Add(history); split.Panel2.Controls.Add(preview); split.Panel2.Controls.Add(actions);
            body.Controls.Add(split); body.Controls.Add(header); body.Controls.Add(footer);
            // 停靠顺序决定内容区尺寸，侧栏最后添加以稳定占据左侧。
            Controls.Add(body); Controls.Add(sidebar);
            toast = new FeedbackToast { Font = new Font(Font.FontFamily, 10) }; body.Controls.Add(toast); toast.BringToFront();
        }

        private Button MakeButton(string text, EventHandler action)
        {
            Button button = new MotionButton { Text = text, AutoSize = false, Size = new Size(100, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(237, 241, 239), ForeColor = Ink, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 6) };
            button.FlatAppearance.BorderSize = 0;
            if (action != null) button.Click += action;
            return button;
        }
    }
}

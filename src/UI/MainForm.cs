using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Shitie
{
    public partial class MainForm : Form
    {
        private readonly HistoryStore store;
        private readonly CaptureQueue queue;
        private List<ClipEntry> entries;
        private readonly Timer retry = new Timer { Interval = 90 };
        private NotifyIcon tray;
        private bool paused, exiting, restoring;
        private uint ignoredSequence, lastSequence;
        private int attempts;
        private string filter = "全部";
        private string lastFingerprint;
        private TextBox search;
        private ListBox history;
        private Label status, count;
        private PreviewPanel preview;
        private Button pause, pin, restoreButton, plainButton, deleteButton;
        private FeedbackToast toast;
        private bool refreshing;
        private readonly Timer copyDelay = new Timer { Interval = 330 };
        private System.Threading.Tasks.Task pendingDeletion;
        private string deletingId;
        private readonly Dictionary<string, Button> filters = new Dictionary<string, Button>();

        public MainForm(HistoryStore historyStore)
        {
            store = historyStore; entries = store.Load(); queue = new CaptureQueue(store);
            BuildLayout(); BuildTray();
            queue.Saved += delegate(ClipEntry entry) { Post(delegate
            {
                bool followNewest = history.SelectedIndex <= 0 && search.Text.Length == 0;
                entries.Insert(0, entry); RefreshList();
                if (followNewest && history.Items.Contains(entry)) history.SelectedItem = entry;
                ((HistoryList)history).Pulse(entry.Id);
                SetStatus("✓ 已保存" + (entry.Kind == "文件" ? "文件副本" : entry.Kind == "图片" ? "图片，左侧可直接预览" : "新内容，可随时找回"));
            }); };
            queue.Failed += delegate(string error) { Post(delegate { lastFingerprint = null; SetStatus(error); }); };
            retry.Tick += delegate { CaptureNow(); };
            copyDelay.Tick += delegate { copyDelay.Stop(); Hide(); };
            FormClosing += OnClosing;
            Shown += delegate { RefreshList(); CaptureNow(); if (Environment.GetCommandLineArgs().Contains("--background")) Hide(); };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!Native.AddClipboardFormatListener(Handle)) SetStatus("无法监听剪贴板，请重新启动");
            if (!Native.RegisterHotKey(Handle, 1, 0x4006, (uint)Keys.V)) SetStatus("Ctrl+Shift+V 已被占用，可从托盘打开");
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            Native.RemoveClipboardFormatListener(Handle); Native.UnregisterHotKey(Handle, 1); base.OnHandleDestroyed(e);
        }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x8001) { exiting = true; Close(); return; }
            if (message.Msg == 0x031d && !restoring && !exiting)
            {
                attempts = 0; BeginInvoke((Action)CaptureNow);
            }
            if (message.Msg == 0x0312) Reveal();
            base.WndProc(ref message);
        }

        private void CaptureNow()
        {
            if (paused || exiting || restoring) { retry.Stop(); return; }
            uint sequence = Native.GetClipboardSequenceNumber();
            if (sequence == ignoredSequence || sequence == lastSequence) { retry.Stop(); return; }
            try
            {
                ClipSnapshot snapshot = ClipboardCapture.Read(Handle);
                if (Native.GetClipboardSequenceNumber() != sequence) { retry.Start(); return; }
                lastSequence = sequence; retry.Stop(); attempts = 0;
                if (snapshot == null) return;
                // 文件同路径也可能已修改，不能仅凭路径对文件副本去重。
                if (snapshot.Entry.Kind != "文件" && snapshot.Entry.Fingerprint == lastFingerprint) { SetStatus("这条内容已保存，无需重复保存"); return; }
                if (!queue.Add(snapshot)) { lastFingerprint = null; SetStatus("保存队列已满，本条未保存；请稍后重新复制"); return; }
                lastFingerprint = snapshot.Entry.Fingerprint; SetStatus(snapshot.Entry.Kind == "文件" ? "正在保存文件副本，完成后会出现在左侧…" : "正在保存新复制的内容…");
            }
            catch (Exception ex)
            {
                if (++attempts <= 12) { retry.Start(); if (attempts == 1) SetStatus("剪贴板正忙，正在重新读取…"); }
                else { retry.Stop(); SetStatus("本次读取失败：" + ex.Message); }
            }
        }

        private void RefreshList()
        {
            string selectedId = Selected == null ? null : Selected.Id;
            string query = search.Text.Trim();
            List<ClipEntry> visible = entries.Where(e => (filter == "全部" || filter == "置顶" && e.Pinned || e.Kind == filter) &&
                (query.Length == 0 || ((e.Title ?? "") + "\n" + e.Text + "\n" + String.Join(" ", e.Formats.Select(f => f.Name).ToArray())).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderByDescending(e => e.Pinned).ThenByDescending(e => e.Created).ToList();
            refreshing = true;
            // 增量维护列表，避免每次复制、搜索都清空原生窗口并重新擦背景。
            string topId = history.Items.Count > 0 ? ((ClipEntry)history.Items[history.TopIndex]).Id : null;
            bool sameOrder = visible.Count == history.Items.Count && visible.Select(e => e.Id).SequenceEqual(history.Items.Cast<ClipEntry>().Select(e => e.Id));
            if (!sameOrder)
            {
                history.BeginUpdate();
                for (int index = history.Items.Count - 1; index >= 0; index--)
                    if (!visible.Any(e => e.Id == ((ClipEntry)history.Items[index]).Id)) history.Items.RemoveAt(index);
                for (int index = 0; index < visible.Count; index++)
                {
                    if (index < history.Items.Count && ((ClipEntry)history.Items[index]).Id == visible[index].Id) continue;
                    int previous = history.Items.IndexOf(visible[index]);
                    if (previous >= 0) history.Items.RemoveAt(previous);
                    history.Items.Insert(index, visible[index]);
                }
                history.EndUpdate();
                int topIndex = visible.FindIndex(e => e.Id == topId);
                if (topIndex > 0) history.TopIndex = topIndex;
            }
            else if (history.SelectedIndex >= 0) history.Invalidate(history.GetItemRectangle(history.SelectedIndex));
            int selectedIndex = visible.FindIndex(e => e.Id == selectedId);
            if (visible.Count > 0) history.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
            else preview.ShowEmpty(query.Length > 0 ? "没有找到相关内容" : filter == "置顶" ? "常用内容可以放在这里" : "这里还没有内容", query.Length > 0 ? "换个关键词试试，也可以清空搜索框。" : filter == "置顶" ? "选中一条记录，点击「置顶」，\n以后就能在这里快速找到。" : "复制文字、截图或文件，拾贴就会自动保存。\n\n左侧点击查看，双击再次复制。");
            count.Text = visible.Count + " 条记录 / 共 " + entries.Count + " 条";
            refreshing = false; UpdateActions(); if (Selected != null) preview.ShowEntry(Selected, store);
        }
        private ClipEntry Selected { get { return history.SelectedItem as ClipEntry; } }
        private void SelectionChanged()
        {
            if (refreshing) return;
            preview.ShowEntry(Selected, store); UpdateActions();
            if (Selected != null) SetStatus("已选中" + (Selected.Kind == "数据" ? "应用内容" : Selected.Kind) + " · 点击「复制这条」即可使用");
        }
        private void UpdateActions()
        {
            bool selected = Selected != null && Selected.Id != deletingId;
            restoreButton.Enabled = selected; pin.Enabled = selected; deleteButton.Enabled = selected;
            plainButton.Enabled = selected && !String.IsNullOrEmpty(Selected.Text);
            pin.Text = selected && Selected.Pinned ? "取消置顶" : "置顶";
        }
        private void RestoreSelected(bool plain, bool dismiss = false)
        {
            if (Selected == null) return;
            SetStatus("正在复制，请稍等…"); status.Refresh(); if (toast != null) toast.Refresh();
            restoring = true;
            try
            {
                if (plain)
                {
                    if (String.IsNullOrEmpty(Selected.Text)) { SetStatus("这条记录没有纯文本"); return; }
                    Clipboard.SetText(Selected.Text); ignoredSequence = Native.GetClipboardSequenceNumber();
                }
                else ignoredSequence = ClipboardRestore.Write(store, Selected, Handle);
                SetStatus("✓ 已复制！回到微信、文档等位置，按 Ctrl+V 粘贴");
                if (dismiss) copyDelay.Start();
            }
            catch (Exception ex) { SetStatus(ex.Message); }
            finally { restoring = false; }
        }
        private void PinSelected()
        {
            if (Selected == null) return;
            ClipEntry entry = Selected; bool previous = entry.Pinned; entry.Pinned = !entry.Pinned;
            try { store.Update(entry); RefreshList(); SetStatus(entry.Pinned ? "✓ 已置顶，下次可从「置顶」快速找到" : "已取消置顶，内容仍然保留"); }
            catch (Exception ex) { entry.Pinned = previous; SetStatus(ex.Message); }
        }
        private void DeleteSelected()
        {
            if (deletingId != null) { SetStatus("正在删除上一条内容，完成后可继续删除"); return; }
            ClipEntry entry = Selected; if (entry == null) return;
            if (MessageBox.Show("删除这条历史及保存的文件副本？", "删除记录", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) { SetStatus("已取消删除，内容保留"); return; }
            deletingId = entry.Id; UpdateActions(); SetStatus("正在删除内容和文件副本…");
            pendingDeletion = System.Threading.Tasks.Task.Run(delegate
            {
                string error = null; try { store.Delete(entry); } catch (Exception ex) { error = ex.Message; }
                Post(delegate
                {
                    deletingId = null;
                    if (error == null) { entries.Remove(entry); lastFingerprint = null; RefreshList(); SetStatus("✓ 已删除，其他内容不受影响"); }
                    else { UpdateActions(); SetStatus("删除失败：" + error); }
                });
            });
        }
        private void TogglePause()
        {
            paused = !paused; pause.Text = paused ? "继续记录" : "暂停记录";
            tray.Text = paused ? "拾贴 · 已暂停" : "拾贴 · 正在记录";
            SetStatus(paused ? "已暂停 · 新复制内容不会保存" : "正在记录 · 永久保留，本机存储");
            if (!paused) CaptureNow();
        }
        private void Reveal() { copyDelay.Stop(); Show(); WindowState = FormWindowState.Normal; Activate(); search.Focus(); search.SelectAll(); }
        private void SetStatus(string message)
        {
            if (status != null) { status.Text = message; status.Refresh(); }
            if (toast != null && Visible && !exiting) toast.Notify(message, message.Contains("失败") || message.Contains("无法") || message.Contains("未保存"));
        }
        private void Post(Action action) { if (!IsDisposed && !exiting && IsHandleCreated) BeginInvoke(action); }
        private void BuildTray()
        {
            tray = new NotifyIcon { Icon = Icon, Text = "拾贴 · 正在记录", Visible = true };
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("打开拾贴    Ctrl+Shift+V", null, delegate { Reveal(); });
            menu.Items.Add("暂停 / 继续记录", null, delegate { TogglePause(); });
            menu.Items.Add("打开数据目录", null, delegate { Process.Start("explorer.exe", store.Root); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { exiting = true; Close(); });
            tray.ContextMenuStrip = menu; tray.DoubleClick += delegate { Reveal(); };
        }
        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            exiting = true; retry.Stop(); SetStatus("正在完成待保存内容…");
            queue.Dispose(); if (pendingDeletion != null) pendingDeletion.Wait(); tray.Dispose(); retry.Dispose(); copyDelay.Dispose(); preview.DisposePreview();
        }
        internal void ShutdownForTest() { exiting = true; Close(); }
        private void SetStartup(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    if (enabled) key.SetValue("Shitie", "\"" + Application.ExecutablePath + "\" --background"); else key.DeleteValue("Shitie", false);
                SetStatus(enabled ? "已开启登录启动" : "已关闭登录启动");
            }
            catch (Exception ex) { SetStatus(ex.Message); }
        }
        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            if (keyData == Keys.Escape) { Hide(); return true; }
            if (keyData == (Keys.Control | Keys.F)) { search.Focus(); return true; }
            if (keyData == Keys.Enter && history.Focused) { RestoreSelected(false, true); return true; }
            return base.ProcessCmdKey(ref message, keyData);
        }
    }
}

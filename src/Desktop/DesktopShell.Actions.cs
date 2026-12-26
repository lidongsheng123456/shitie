using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        private void WireActions()
        {
            WireImageViewer();
            Find<Button>("DeleteNo").Click+=delegate{Find<Border>("DeleteConfirm").Visibility=Visibility.Collapsed;Find<Grid>("PreviewActions").Visibility=Visibility.Visible;deleteTarget=null;Feedback("已取消删除",false);};
            Find<Button>("DeleteYes").Click+=delegate{ConfirmDelete();};
            Find<Button>("Copy").Click += delegate { Copy(false, false); };
            Find<Button>("Plain").Click += delegate { Copy(true, false); };
            Find<Button>("Organize").Click += delegate { EditOrganization(); };
            Find<Button>("Pin").Click += delegate
            {
                if (Selected == null) return; ClipEntry entry = Selected.Entry;
                entry.Pinned = !entry.Pinned;
                try { store.Update(entry); Saved(entry); Feedback(entry.Pinned ? "已置顶" : "已取消置顶", false); }
                catch (Exception ex) { entry.Pinned = !entry.Pinned; Feedback(ex.Message, true); }
            };
            Find<Button>("Pause").Click += delegate
            {
                paused = !paused; Find<Button>("Pause").ToolTip = paused ? "继续记录" : "暂停记录";
                Find<System.Windows.Shapes.Path>("PauseGlyph").Data = Geometry.Parse(paused ? "M1,0 L1,14 12,7 Z" : "M3,0 L3,14 M10,0 L10,14");
                Feedback(paused ? "已暂停" : "正在记录", false); if (!paused) ReadClipboard();
            };
            Find<Button>("TogglePreview").Click += delegate
            {
                CloseBubble();
                bool show = Find<Border>("PreviewPane").Visibility != Visibility.Visible;
                Find<Border>("PreviewPane").Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                Find<ColumnDefinition>("PreviewColumn").MinWidth = show ? 280 : 0;
                Find<ColumnDefinition>("PreviewColumn").Width = show ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
                Find<ColumnDefinition>("ListColumn").Width = show ? new GridLength(350) : new GridLength(1, GridUnitType.Star);
            };
            Find<Button>("More").Click += delegate
            {
                ContextMenu menu = StyledMenu();
                MenuItem details = new MenuItem { Header = "保存详情" }; details.Click += delegate { ShowDetails(); };
                MenuItem delete = new MenuItem { Header = "删除这条" }; delete.Click += delegate { Delete(); };
                menu.Items.Add(details); menu.Items.Add(delete); menu.PlacementTarget = Find<Button>("More");Find<Button>("More").ContextMenu=menu; menu.IsOpen = true;
            };
            Find<Button>("Settings").Click += delegate { OpenSettings(); };
        }
        private void RenderSelection()
        {
            ClipCard card=Selected;string id=card==null?null:card.Entry.Id;bool changed=renderedSelectionId!=id;
            if(bubbleKind!=null&&bubbleKind!="organize"){if(changed)CloseBubble();}
            renderedSelectionId=id;
            if(changed){Find<Border>("DeleteConfirm").Visibility=Visibility.Collapsed;Find<Grid>("PreviewActions").Visibility=Visibility.Visible;deleteTarget=null;}
            int version = ++previewVersion;
            Find<Button>("Copy").IsEnabled = card != null&&!copying; Find<Button>("More").IsEnabled = card != null; Find<Button>("Pin").IsEnabled = card != null;
            Find<Button>("Organize").IsEnabled=card!=null; Find<WrapPanel>("PreviewTags").Children.Clear();
            Find<Button>("Plain").IsEnabled = card != null && !copying && !String.IsNullOrEmpty(card.Entry.Text);
            Find<System.Windows.Controls.Image>("PreviewImage").Visibility = Visibility.Collapsed;
            Find<ScrollViewer>("TextScroll").Visibility = Visibility.Visible;
            Find<TextBlock>("Loading").Visibility = Visibility.Collapsed;
            if (card == null) { if(bubbleKind=="organize")CloseBubble(); Find<TextBlock>("PreviewText").Text = "选择左侧内容"; Find<TextBlock>("PreviewTitle").Text = "预览"; Find<TextBlock>("PreviewMeta").Text = ""; return; }
            ClipEntry entry = card.Entry; Find<System.Windows.Shapes.Path>("StarIcon").Fill = entry.Pinned ? Brushes.SeaGreen : Brushes.Transparent;
            Find<Button>("Pin").ToolTip = entry.Pinned ? "取消置顶" : "置顶";
            if(bubbleKind=="organize"){RefreshOrganizationBubble();}
            RenderTags(entry);
            Find<TextBlock>("PreviewTitle").Text = entry.Kind == "图片" ? "图片" : entry.Kind == "文件" ? "文件" : "内容预览";
            Find<TextBlock>("PreviewMeta").Text = entry.Created.ToString("MM-dd HH:mm") + (entry.Kind == "文本" ? "  ·  " + (entry.Text ?? "").Length + " 字" : "");
            if(!String.IsNullOrEmpty(entry.Group)) Find<TextBlock>("PreviewMeta").Text+="  ·  "+entry.Group;
            string text = entry.Text ?? "";
            Find<TextBlock>("PreviewText").Text = text.Length > 50000 ? text.Substring(0,50000) + "\n…" : text;
            if (entry.Kind == "文件") Find<TextBlock>("PreviewText").Text = String.Join("\n\n", entry.Files.Select(Path.GetFileName).ToArray());
            string path = Path.Combine(store.EntryPath(entry), "preview.png");
            if (File.Exists(path))
            {
                Find<ScrollViewer>("TextScroll").Visibility = Visibility.Collapsed; Find<TextBlock>("Loading").Visibility = Visibility.Visible;
                Task.Run(delegate
                {
                    try
                    {
                        var bitmap = ClipCard.LoadImage(path, 1400);
                        Dispatch(delegate { if (version != previewVersion) return; Find<System.Windows.Controls.Image>("PreviewImage").Source = bitmap; Find<System.Windows.Controls.Image>("PreviewImage").Visibility = Visibility.Visible; Find<TextBlock>("Loading").Visibility = Visibility.Collapsed; });
                    }
                    catch (Exception) { Dispatch(delegate { if (version == previewVersion) Find<TextBlock>("Loading").Text = "预览不可用，仍可尝试复制"; }); }
                });
            }
        }
        private void Copy(bool plain, bool hide)
        {
            if (Selected == null) return;if(copying){Feedback("上一条正在复制，请稍后",false);return;}
            ClipEntry entry = Selected.Entry; copying = true; Feedback("正在复制…", false); Find<Button>("Copy").IsEnabled = false;Find<Button>("Plain").IsEnabled=false;
            Thread worker = new Thread(delegate()
            {
                Exception error = null; uint sequence = 0;
                try
                {
                    if (plain) System.Windows.Forms.Clipboard.SetText(entry.Text);
                    else ClipboardRestore.Write(store, entry, handle);
                    sequence = Native.GetClipboardSequenceNumber();
                }
                catch (Exception ex) { error = ex; }
                Dispatch(delegate
                {
                    copying = false; ignoredSequence = sequence; Find<Button>("Copy").IsEnabled = Selected != null;
                    Find<Button>("Plain").IsEnabled=Selected!=null&&!String.IsNullOrEmpty(Selected.Entry.Text);
                    Feedback(error == null ? "已复制 · Ctrl+V 粘贴" : error.Message, error != null);
                    if (hide && error == null)
                    {
                        DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
                        timer.Tick += delegate { timer.Stop(); Window.Hide(); }; timer.Start();
                    }
                });
            });
            worker.IsBackground = true; worker.SetApartmentState(ApartmentState.STA); worker.Start();
        }
        private void Delete()
        {
            if(Selected==null)return;CloseBubble();deleteTarget=Selected.Entry;Find<Grid>("PreviewActions").Visibility=Visibility.Collapsed;Find<Border>("DeleteConfirm").Visibility=Visibility.Visible;
        }
        private string renderedSelectionId;
        private ClipEntry deleteTarget;
        private void ConfirmDelete()
        {
            if(deleteTarget==null)return;ClipEntry entry=deleteTarget;deleteTarget=null;
            Find<Border>("DeleteConfirm").Visibility=Visibility.Collapsed;Find<Grid>("PreviewActions").Visibility=Visibility.Visible;
            ClipCard removed=cards.FirstOrDefault(c=>c.Entry.Id==entry.Id);if(removed!=null)cards.Remove(removed);UpdateCount();Feedback("正在删除…",false);
            Task.Run(delegate
            {
                try { store.Delete(entry); Dispatch(delegate { RefreshGroups();Feedback("已删除", false); }); }
                catch (Exception ex) { Dispatch(delegate { if(removed!=null&&!cards.Contains(removed))cards.Insert(0,removed);UpdateCount();Feedback(ex.Message, true); }); }
            });
        }
        private void BuildTray()
        {
            tray = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.SystemIcons.Application, Text = "拾贴", Visible = true };
            using(Stream stream=typeof(DesktopShell).Assembly.GetManifestResourceStream("Shitie.AppIcon.ico"))
            using(System.Drawing.Icon icon=new System.Drawing.Icon(stream)) tray.Icon=(System.Drawing.Icon)icon.Clone();
            var menu = new System.Windows.Forms.ContextMenuStrip(); menu.Items.Add("打开拾贴",null,delegate { Reveal(); }); menu.Items.Add("退出",null,delegate { Dispose(); }); tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { Reveal(); };
        }
    }
}

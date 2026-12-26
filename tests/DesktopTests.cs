using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Shitie
{
    internal static partial class IntegrationTests
    {
        private static void Pump()
        {
            DispatcherFrame frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate { frame.Continue = false; });
            Dispatcher.PushFrame(frame);
        }
        private static bool WaitDesktop(Func<bool> condition)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(5);
            while (!condition() && DateTime.UtcNow < end) { Pump(); Thread.Sleep(10); }
            return condition();
        }
        private static void Click(DesktopShell shell, string name) { shell.Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(); }
        private static void TestCoalescing(HistoryStore store)
        {
            string text = "合并测试-" + Guid.NewGuid().ToString("N");
            ClipSnapshot plain = TextSnapshot(text), rich = TextSnapshot(text), again = TextSnapshot(text);
            rich.Entry.Formats.Add(new FormatInfo { Id = 0xc001, Name = "HTML Format", File = "1.bin" });
            rich.Payloads.Add(Encoding.UTF8.GetBytes("<b>" + text + "</b>\0"));
            using (CaptureQueue queue = new CaptureQueue(store)) { queue.Add(plain); queue.Add(rich); queue.Add(again); }
            var entries = store.Load().Where(e => e.Text == text).ToList();
            Assert(entries.Count == 1, "plain/rich/plain updates persist as one history entry");
            Assert(entries[0].Formats.Any(f => f.Name == "HTML Format"), "later plain notification preserves rich-text payload");
        }
        private static void TestDesktop(HistoryStore store)
        {
            TestCoalescing(store);
            ClipSnapshot demo = TextSnapshot("会议纪要与待办\n\n整理本周任务，确认设计稿，准备发布。"); store.Save(demo);
            // 构造旧版重复记录，验证界面升级不会继续显示两张相同卡片。
            ClipSnapshot duplicate = TextSnapshot(demo.Entry.Text); store.Save(duplicate);
            using (DesktopShell shell = new DesktopShell(store))
            {
                Click(shell, "Pause"); shell.Window.Show(); Pump();
                var list = shell.Find<System.Windows.Controls.ListBox>("History");
                Assert(shell.Window.IsVisible, "new WPF shell renders");
                Assert(shell.Window.Icon!=null && shell.Find<System.Windows.Controls.Image>("AppLogo").Source!=null,"custom logo is embedded in window and header");
                Assert(list.Items.Cast<ClipCard>().Count(c => c.Entry.Text == demo.Entry.Text) == 1, "old duplicate text appears as one card without deleting stored data");
                var search = shell.Find<System.Windows.Controls.TextBox>("Search"); search.Text = "会议纪要"; Pump();
                Assert(list.Items.Count == 1, "WPF search filters immediately");
                Assert(shell.Find<TextBlock>("PreviewText").Text.Contains("本周任务"), "selection shows readable full content");
                Click(shell,"Copy"); Assert(WaitDesktop(delegate { return System.Windows.Forms.Clipboard.GetText() == demo.Entry.Text; }), "asynchronous copy restores selected text");
                Assert(WaitDesktop(delegate { return shell.Find<TextBlock>("Status").Text.Contains("已复制"); }), "copy produces fixed inline feedback");
                Click(shell,"Pin"); Assert(store.Load().Any(e => e.Text == demo.Entry.Text && e.Pinned), "pin persists from WPF toolbar");
                ClipEntry selected=((ClipCard)list.SelectedItem).Entry;
                shell.SetOrganization(selected,"工作",new[]{"待办","资料","待办"});Pump();
                ClipEntry organized=store.Load().Single(e=>e.Id==selected.Id);
                Assert(organized.Group=="工作"&&organized.Tags.Count==2,"group and multiple unique tags persist");
                Assert(new GroupLibrary(store).Names.Contains("工作"),"group library survives reload");
                search.Text="#待办";Pump();Assert(list.Items.Count==1,"tag search finds assigned record");search.Clear();Pump();
                var groupList=shell.Find<System.Windows.Controls.ListBox>("Groups");
                groupList.SelectedItem=groupList.Items.Cast<object>().First(g=>g.ToString()=="工作");Pump();
                Assert(list.Items.Count==1,"sidebar group filters history");
                foreach(Button filter in shell.Find<StackPanel>("Filters").Children)if(filter.Tag.ToString()=="全部")filter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();
                ClipSnapshot repeated=TextSnapshot(selected.Text);using(CaptureQueue upgrades=new CaptureQueue(store))upgrades.Add(repeated);
                ClipEntry updated=store.Load().Single(e=>e.Id==selected.Id);
                Assert(updated.Group=="工作"&&updated.Tags.Contains("待办"),"format upgrades preserve group and tags");
                search.Text="会议纪要";Pump();
                Click(shell,"TogglePreview"); Assert(shell.Find<Border>("PreviewPane").Visibility == Visibility.Collapsed, "preview can collapse");
                Click(shell,"TogglePreview");
                search.Text = "no-match-" + Guid.NewGuid().ToString("N"); Pump();
                Assert(list.Items.Count == 0 && !shell.Find<Button>("Copy").IsEnabled, "empty search disables unavailable actions");
                search.Clear(); Pump();
                foreach (var size in new[] { new System.Windows.Size(820,540), new System.Windows.Size(1060,700), new System.Windows.Size(1500,900) })
                {
                    shell.Window.Width=size.Width; shell.Window.Height=size.Height; shell.Window.UpdateLayout(); Pump();
                    var copy = shell.Find<Button>("Copy"); var status = shell.Find<TextBlock>("Status");
                    Rect action = new Rect(copy.TranslatePoint(new System.Windows.Point(),shell.Window),copy.RenderSize);
                    Rect message = new Rect(status.TranslatePoint(new System.Windows.Point(),shell.Window),status.RenderSize);
                    Assert(!action.IntersectsWith(message), "WPF feedback never covers action at " + size.Width);
                }
                shell.Window.Width=1060; shell.Window.Height=700; search.Text="会议纪要"; Pump();
                shell.Window.UpdateLayout();
                RenderTargetBitmap render = new RenderTargetBitmap((int)shell.Window.ActualWidth,(int)shell.Window.ActualHeight,96,96,PixelFormats.Pbgra32); render.Render(shell.Window);
                PngBitmapEncoder encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(render));
                using (FileStream output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui-wpf-preview.png"))) encoder.Save(output);
                Click(shell,"Pause"); string marker="desktop-listener-"+Guid.NewGuid().ToString("N"); System.Windows.Forms.Clipboard.SetText(marker);
                Assert(WaitDesktop(delegate { return store.Load().Any(e=>e.Text==marker); }), "WPF shell persists a real clipboard event");
                using (ManualResetEvent locked = new ManualResetEvent(false))
                {
                    bool acquired = false;
                    System.Windows.Forms.Clipboard.SetText("wpf-heartbeat-"+Guid.NewGuid().ToString("N"));
                    Thread locker = new Thread(delegate() { acquired=Native.OpenWithRetry(IntPtr.Zero); locked.Set(); if(acquired){Thread.Sleep(450);Native.CloseClipboard();} });
                    locker.Start(); Assert(locked.WaitOne(1500)&&acquired,"WPF test holds clipboard from another thread");
                    int ticks=0; DispatcherTimer heartbeat=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(15)};
                    heartbeat.Tick+=delegate{ticks++;}; heartbeat.Start(); DateTime until=DateTime.UtcNow.AddMilliseconds(450);
                    while(DateTime.UtcNow<until){Pump();Thread.Sleep(4);} heartbeat.Stop();locker.Join();
                    Assert(ticks>=6,"WPF dispatcher stays responsive during clipboard contention (ticks="+ticks+")");
                }
            }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shitie
{
    internal static partial class IntegrationTests
    {
        private static void ClickRecord(DesktopShell shell,ClipCard target)
        {
            ListBox list=shell.Find<ListBox>("History");list.ScrollIntoView(target);shell.Window.UpdateLayout();Pump();
            ListBoxItem row=list.ItemContainerGenerator.ContainerFromItem(target) as ListBoxItem;
            Assert(row!=null,"visible list row has a real WPF input container");
            row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseDownEvent});Pump();
        }
        private static void TestInteractionPages(DesktopShell shell,HistoryStore store,bool isolated)
        {
            TextBox search=shell.Find<TextBox>("Search");search.Text="界面演示";Pump();ListBox list=shell.Find<ListBox>("History");
            ClipCard[] choices=list.Items.Cast<ClipCard>().Where(c=>c.Entry.Kind=="文本").Take(2).ToArray();
            ClickRecord(shell,choices[0]);Assert(list.SelectedItem==choices[0],"clicking a row switches selection");
            shell.SetOrganization(choices[0].Entry,"素材",new[]{"设计","参考"});Pump();
            Click(shell,"Organize");Assert(shell.Window.IsEnabled&&shell.Window.OwnedWindows.Count==0&&shell.TagInput!=null,"organization editor is inline and does not lock the list");
            Assert(shell.Find<ScrollViewer>("TextScroll").IsVisible && shell.Find<TextBlock>("PreviewText").Text==choices[0].Entry.Text,"bubble retains preview");
            CheckBubble(shell,"Organize");
            CaptureWindow(shell.Window,"ui-organize.png");
            ClickRecord(shell,choices[1]);Assert(list.SelectedItem==choices[1]&&shell.TagInput!=null,"list switches while organization editor remains open");
            string before=isolated?null:System.Windows.Forms.Clipboard.GetText();TextBox input=shell.TagInput;input.Text="交互标签";input.Focus();
            input.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(input),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
            input.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(input),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.KeyDownEvent});Pump();
            Assert(store.Load().Single(e=>e.Id==choices[1].Entry.Id).Tags.Contains("交互标签"),"Enter adds tag to the currently selected record");
            if(!isolated)Assert(System.Windows.Forms.Clipboard.GetText()==before,"tag Enter does not accidentally copy and hide the app");
            Click(shell,"Organize");Click(shell,"Settings");Assert(shell.Find<ContentControl>("Bubble").IsVisible&&shell.Window.IsEnabled,"settings page uses the shared nonmodal side panel");
            CheckBubble(shell,"Settings");
            CaptureWindow(shell.Window,"ui-settings.png");
            ClickRecord(shell,choices[0]);Assert(!shell.Find<ContentControl>("Bubble").IsVisible&&shell.Find<TextBlock>("PreviewText").Text==choices[0].Entry.Text,"row click exits settings and shows the selected content");
            Click(shell,"More");ContextMenu menu=shell.Find<Button>("More").ContextMenu;
            ((MenuItem)menu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));menu.IsOpen=false;Pump();
            Assert(shell.Find<ContentControl>("Bubble").IsVisible&&shell.Window.IsEnabled,"details page is nonmodal");
            ClickRecord(shell,choices[1]);Click(shell,"More");menu=shell.Find<Button>("More").ContextMenu;((MenuItem)menu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));menu.IsOpen=false;Pump();
            Assert(shell.Find<Border>("DeleteConfirm").IsVisible&&shell.Window.IsEnabled,"delete confirmation is inline");Click(shell,"DeleteNo");Assert(store.Load().Any(e=>e.Id==choices[1].Entry.Id),"cancel keeps the original record");
            ClipCard image=list.Items.Cast<ClipCard>().First(c=>c.Entry.Title=="界面演示图片");ClickRecord(shell,image);
            Assert(WaitDesktop(delegate{return shell.Find<Image>("PreviewImage").IsVisible;}),"selected image finishes loading");
            shell.Find<Image>("PreviewImage").RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
            Assert(WaitDesktop(delegate{return shell.imageViewer!=null&&shell.imageViewer.Ready;}),"clicking preview opens a full-resolution image viewer");
            ImageViewer viewer=shell.imageViewer;Assert(shell.Window.IsEnabled,"image viewer does not disable main window");CaptureWindow(viewer,"ui-viewer.png");viewer.SetZoom(2,null);Pump();double zoom=viewer.Zoom;
            viewer.Viewport.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,120){RoutedEvent=Mouse.PreviewMouseWheelEvent});Pump();Assert(viewer.Zoom>zoom,"mouse wheel increases image zoom");
            viewer.PanBy(80,40);Pump();Assert(viewer.Viewport.HorizontalOffset>0,"zoomed image can pan horizontally");string export=Path.Combine(store.Root,"exported-image.png");viewer.ExportTo(export);Assert(File.Exists(export),"viewer exports the original PNG");
            viewer.Close();Pump();Assert(shell.imageViewer==null,"closing viewer releases it");
            ClickRecord(shell,choices[1]);Click(shell,"More");menu=shell.Find<Button>("More").ContextMenu;((MenuItem)menu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));menu.IsOpen=false;Click(shell,"DeleteYes");
            Assert(WaitDesktop(delegate{return !store.Load().Any(e=>e.Id==choices[1].Entry.Id);}),"confirmed inline delete removes exactly the selected record");
            Click(shell,"AddGroup");Assert(shell.Find<Border>("GroupNameEditor").IsVisible&&shell.Window.IsEnabled,"new group input is inline");shell.Find<Border>("GroupNameEditor").Visibility=Visibility.Collapsed;
            ListBox groups=shell.Find<ListBox>("Groups");groups.SelectedItem=groups.Items.Cast<object>().First(g=>g.ToString()=="素材");Pump();
            ((MenuItem)groups.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            TextBox groupName=shell.Find<TextBox>("GroupName");groupName.Text="设计素材";groupName.Focus();groupName.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(groupName),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.KeyDownEvent});
            Assert(WaitDesktop(delegate{return !new GroupLibrary(store).Names.Contains("素材")&&store.Load().Single(e=>e.Id==choices[0].Entry.Id).Group=="设计素材";}),"inline group rename updates its records");
            groups.SelectedItem=groups.Items.Cast<object>().First(g=>g.ToString()=="设计素材");((MenuItem)groups.ContextMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Pump();
            Assert(shell.Window.IsEnabled&&shell.Window.OwnedWindows.Count==0,"group delete confirmation stays in side panel");
            DockPanel page=((Border)shell.Find<ContentControl>("Bubble").Content).Child as DockPanel;StackPanel body=((ScrollViewer)page.Children[1]).Content as StackPanel;
            body.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(WaitDesktop(delegate{return !new GroupLibrary(store).Names.Contains("设计素材");}),"group deletion completes asynchronously");
            Assert(store.Load().Any(e=>e.Id==choices[0].Entry.Id&&String.IsNullOrEmpty(e.Group)),"deleting group keeps its records and moves them to ungrouped");
            foreach(Button filter in shell.Find<StackPanel>("Filters").Children)if(filter.Tag.ToString()=="全部")filter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            search.Text="会议纪要";Pump();
        }
        private static void AddInteractionImage(HistoryStore store)
        {
            using(System.Drawing.Bitmap image=new System.Drawing.Bitmap(1200,800))
            using(System.Drawing.Graphics g=System.Drawing.Graphics.FromImage(image))
            using(MemoryStream png=new MemoryStream())
            {
                g.Clear(System.Drawing.Color.FromArgb(241,246,243));g.FillRectangle(System.Drawing.Brushes.DarkSeaGreen,60,60,320,680);g.FillRectangle(System.Drawing.Brushes.White,420,60,720,315);g.FillRectangle(System.Drawing.Brushes.LightSteelBlue,420,415,720,325);
                using(System.Drawing.Font font=new System.Drawing.Font("Segoe UI",28))g.DrawString("DESIGN NOTES",font,System.Drawing.Brushes.DarkSlateGray,460,100);
                image.Save(png,System.Drawing.Imaging.ImageFormat.Png);ClipSnapshot snapshot=TextSnapshot("界面演示图片");snapshot.Entry.Kind="图片";snapshot.Entry.Title="界面演示图片";snapshot.Entry.Text=null;snapshot.Entry.Formats.Clear();snapshot.Payloads.Clear();byte[] bytes=png.ToArray();snapshot.Preview=bytes;
                snapshot.Entry.Formats.Add(new FormatInfo{Id=Native.RegisterClipboardFormat("PNG"),Name="PNG",File="0.bin"});snapshot.Payloads.Add(bytes);store.Save(snapshot);
            }
            store.Save(TextSnapshot("界面演示 · 项目资料\nhttps://github.com/lidongsheng123456/shitie"));store.Save(TextSnapshot("界面演示 · 发布待办\n检查预览、标签与发布包"));
        }
        private static void CheckBubble(DesktopShell shell,string target)
        {
            var popup=shell.Find<ContentControl>("Bubble");
            shell.Window.UpdateLayout();
            Rect area=new Rect(popup.TranslatePoint(new Point(),shell.Window),popup.RenderSize);
            foreach(string name in new[]{"Copy","Plain","Pin","Organize","More",target})
            {
                var button=shell.Find<Button>(name);
                Assert(!area.IntersectsWith(new Rect(button.TranslatePoint(new Point(),shell.Window),button.RenderSize)),target+" leaves "+name+" accessible");
                if(name!="Copy" && name!="Settings")
                {
                    var path=(System.Windows.Shapes.Path)button.Content;
                    Assert(path.ActualWidth>=20 && path.ActualHeight>=20 && button.ActualWidth>=path.ActualWidth,"icon fits "+name);
                }
            }
        }
        private static void CaptureWindow(Window window,string filename)
        {
            WaitDesktop(delegate{return ((ContentControl)window.FindName("Bubble"))==null || ((ContentControl)window.FindName("Bubble")).Opacity>=.999;});window.UpdateLayout();Pump();FrameworkElement content=window.Content as FrameworkElement;
            RenderTargetBitmap render=new RenderTargetBitmap(Math.Max(1,(int)content.ActualWidth),Math.Max(1,(int)content.ActualHeight),96,96,PixelFormats.Pbgra32);render.Render(content);
            PngBitmapEncoder encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(render));using(FileStream output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,filename)))encoder.Save(output);
        }
    }
}

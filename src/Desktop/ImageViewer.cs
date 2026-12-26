using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Shitie
{
    internal sealed class ImageViewer : Window
    {
        private readonly ScrollViewer scroll;
        private readonly Image image;
        private readonly TextBlock status;
        private readonly TextBlock percentage;
        private readonly string path;
        private BitmapSource bitmap;
        private Point dragStart;
        private double dragX,dragY;
        private bool dragging;
        internal double Zoom {get;private set;}
        internal bool Ready {get{return bitmap!=null;}}
        internal ScrollViewer Viewport {get{return scroll;}}
        internal void PanBy(double x,double y){scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset+x);scroll.ScrollToVerticalOffset(scroll.VerticalOffset+y);}
        internal void ExportTo(string destination){File.Copy(path,destination,true);}
        internal ImageViewer(Window owner,string file)
        {
            Owner=owner;Title="图片查看器 · 拾贴";Icon=owner.Icon;Width=960;Height=720;MinWidth=500;MinHeight=360;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=new SolidColorBrush(Color.FromRgb(24,32,28));FontFamily=owner.FontFamily;Resources.MergedDictionaries.Add(owner.Resources);path=file;
            Grid root=new Grid{Background=Background};root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(48)});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(28)});Content=root;
            DockPanel toolbar=new DockPanel{Background=Brushes.White,LastChildFill=false};root.Children.Add(toolbar);
            AddTool(toolbar,"适应窗口",delegate{Fit();});AddTool(toolbar,"100%",delegate{SetZoom(1,null);});AddTool(toolbar,"−",delegate{SetZoom(Zoom/1.25,null);});AddTool(toolbar,"+",delegate{SetZoom(Zoom*1.25,null);});
            percentage=new TextBlock{Text="加载中",VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.Gray,Margin=new Thickness(15,0,0,0)};toolbar.Children.Add(percentage);AddTool(toolbar,"另存为",Save);
            image=new Image{Stretch=Stretch.Fill,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
            scroll=new ScrollViewer{Content=image,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,Background=Brushes.Transparent,Cursor=Cursors.Hand};Grid.SetRow(scroll,1);root.Children.Add(scroll);
            status=new TextBlock{Text="滚轮缩放 · 拖动平移 · Esc关闭",Foreground=new SolidColorBrush(Color.FromRgb(166,185,172)),FontSize=11,Margin=new Thickness(16,5,0,0)};Grid.SetRow(status,2);root.Children.Add(status);
            scroll.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){SetZoom(Zoom*(e.Delta>0?1.2:1/1.2),e.GetPosition(scroll));e.Handled=true;};
            scroll.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){if(e.ClickCount==2){if(Math.Abs(Zoom-1)<.01)Fit();else SetZoom(1,e.GetPosition(scroll));e.Handled=true;return;}dragging=true;dragStart=e.GetPosition(scroll);dragX=scroll.HorizontalOffset;dragY=scroll.VerticalOffset;scroll.CaptureMouse();e.Handled=true;};
            scroll.PreviewMouseMove+=delegate(object sender,MouseEventArgs e){if(!dragging)return;Point p=e.GetPosition(scroll);scroll.ScrollToHorizontalOffset(dragX+dragStart.X-p.X);scroll.ScrollToVerticalOffset(dragY+dragStart.Y-p.Y);};
            scroll.PreviewMouseLeftButtonUp+=delegate{dragging=false;scroll.ReleaseMouseCapture();};
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape){Close();e.Handled=true;}else if(e.Key==Key.Add||e.Key==Key.OemPlus)SetZoom(Zoom*1.25,null);else if(e.Key==Key.Subtract||e.Key==Key.OemMinus)SetZoom(Zoom/1.25,null);};
            Loaded+=delegate{Task.Run(delegate{try{BitmapSource source=ClipCard.LoadImage(path,0);Dispatcher.BeginInvoke((Action)delegate{if(!IsVisible)return;bitmap=source;image.Source=source;Fit();status.Text=source.PixelWidth+" × "+source.PixelHeight+"  ·  滚轮缩放 · 拖动平移 · Esc关闭";});}catch(Exception ex){Dispatcher.BeginInvoke((Action)delegate{status.Text="无法加载："+ex.Message;});}});};
        }
        private void AddTool(Panel parent,string text,Action action){Button button=new Button{Content=text,Margin=new Thickness(4,6,0,6)};button.Click+=delegate{action();};parent.Children.Add(button);}
        internal void Fit(){if(bitmap==null)return;scroll.UpdateLayout();SetZoom(Math.Min((scroll.ViewportWidth-16)/bitmap.PixelWidth,(scroll.ViewportHeight-16)/bitmap.PixelHeight),null);}
        internal void SetZoom(double next,Point? anchor)
        {
            if(bitmap==null)return;double previous=Zoom;Zoom=Math.Max(.02,Math.Min(16,next));Point p=anchor??new Point(scroll.ViewportWidth/2,scroll.ViewportHeight/2);double x=scroll.HorizontalOffset+p.X,y=scroll.VerticalOffset+p.Y;
            image.Width=bitmap.PixelWidth*Zoom;image.Height=bitmap.PixelHeight*Zoom;scroll.UpdateLayout();if(previous>0){scroll.ScrollToHorizontalOffset(x*Zoom/previous-p.X);scroll.ScrollToVerticalOffset(y*Zoom/previous-p.Y);}percentage.Text=(Zoom*100).ToString("0")+"%";
        }
        private void Save()
        {
            SaveFileDialog dialog=new SaveFileDialog{Filter="PNG 图片|*.png",FileName="拾贴图片.png",AddExtension=true,OverwritePrompt=true};if(dialog.ShowDialog(this)!=true)return;
            Task.Run(delegate{try{ExportTo(dialog.FileName);Dispatcher.BeginInvoke((Action)delegate{status.Text="已保存";});}catch(Exception ex){Dispatcher.BeginInvoke((Action)delegate{status.Text=ex.Message;});}});
        }
    }
}

using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shitie
{
    internal static partial class IntegrationTests
    {
        private static void RenderPromo()
        {
            GifBitmapEncoder encoder=new GifBitmapEncoder();
            string[] names={"ui-wpf-preview.png","ui-organize.png","ui-settings.png","ui-viewer.png","ui-wpf-preview.png"};
            for(int index=0;index<names.Length;index++)
            {
                BitmapSource source=ClipCard.LoadImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,names[index]),0);
                DrawingVisual visual=new DrawingVisual();using(DrawingContext drawing=visual.RenderOpen())
                {
                    drawing.DrawRectangle(new SolidColorBrush(Color.FromRgb(247,248,250)),null,new Rect(0,0,1044,681));
                    double scale=Math.Min(1044.0/source.PixelWidth,681.0/source.PixelHeight);double width=source.PixelWidth*scale,height=source.PixelHeight*scale;
                    drawing.DrawImage(source,new Rect((1044-width)/2,(681-height)/2,width,height));
                }
                RenderTargetBitmap frame=new RenderTargetBitmap(1044,681,96,96,PixelFormats.Pbgra32);frame.Render(visual);
                BitmapMetadata metadata=new BitmapMetadata("gif");metadata.SetQuery("/grctlext/Delay",(ushort)180);
                if(index==0){metadata.SetQuery("/appext/application",Encoding.ASCII.GetBytes("NETSCAPE2.0"));metadata.SetQuery("/appext/data",new byte[]{3,1,0,0,0});}
                encoder.Frames.Add(BitmapFrame.Create(frame,null,metadata,null));
            }
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"interaction-demo.gif");using(FileStream output=File.Create(path))encoder.Save(output);
            // 部分WPF编码器忽略帧级循环元数据，补写标准NETSCAPE循环扩展，不修改画面。
            byte[] data=File.ReadAllBytes(path);int table=(data[10]&128)==0?0:3*(1<<((data[10]&7)+1));int insertion=13+table;
            using(MemoryStream looped=new MemoryStream())
            {
                looped.Write(data,0,insertion);looped.Write(new byte[]{33,255,11},0,3);byte[] application=Encoding.ASCII.GetBytes("NETSCAPE2.0");looped.Write(application,0,application.Length);looped.Write(new byte[]{3,1,0,0,0},0,5);looped.Write(data,insertion,data.Length-insertion);File.WriteAllBytes(path,looped.ToArray());
            }
            Console.WriteLine("Rendered controlled-data UI overview: "+path);
        }
    }
}

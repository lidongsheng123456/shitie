using System;
using System.IO;
using System.Windows.Controls;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        internal ImageViewer imageViewer;
        private void WireImageViewer()
        {
            Find<Image>("PreviewImage").MouseLeftButtonUp+=delegate{OpenImageViewer();};
            Find<Image>("PreviewImage").MouseWheel+=delegate(object sender,System.Windows.Input.MouseWheelEventArgs e){OpenImageViewer();e.Handled=true;};
        }
        internal void OpenImageViewer()
        {
            if(Selected==null)return;string path=Path.Combine(store.EntryPath(Selected.Entry),"preview.png");if(!File.Exists(path))return;
            if(imageViewer!=null)imageViewer.Close();imageViewer=new ImageViewer(Window,path);imageViewer.Closed+=delegate{imageViewer=null;};imageViewer.Show();
        }
    }
}

using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Shitie
{
    internal sealed class ClipCard : INotifyPropertyChanged
    {
        internal ClipEntry Entry {get;private set;}
        public string Title { get; private set; }
        public string Subtitle { get; private set; }
        public string Glyph { get; private set; }
        public bool IsPinned {get{return Entry.Pinned;}}
        public DateTime Created {get{return Entry.Created;}}
        public BitmapSource Thumbnail { get; private set; }
        public event PropertyChangedEventHandler PropertyChanged;
        internal ClipCard(ClipEntry entry, HistoryStore store, Dispatcher dispatcher)
        {
            Update(entry);
            string image = Path.Combine(store.EntryPath(entry), "preview.png");
            if (File.Exists(image)) Task.Run(delegate
            {
                try
                {
                    BitmapSource bitmap = LoadImage(image, 96);
                    dispatcher.BeginInvoke((Action)delegate { Thumbnail = bitmap; if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Thumbnail")); });
                }
                catch (Exception) { }
            });
        }
        internal void Update(ClipEntry entry)
        {
            Entry=entry;
            Title = entry.Kind == "图片" ? "图片" : (entry.Title ?? "应用内容").Replace('\r',' ').Replace('\n',' ');
            Subtitle = (entry.Pinned ? "★  " : "") + entry.Kind + " · " + entry.Created.ToString(entry.Created.Date == DateTime.Today ? "HH:mm" : "MM-dd HH:mm");
            if(entry.Tags!=null && entry.Tags.Count>0) Subtitle += "  #" + String.Join(" #",entry.Tags.ToArray());
            Glyph = entry.Kind == "图片" ? "▧" : entry.Kind == "文件" ? "▱" : "T";
            if(PropertyChanged!=null){foreach(string name in new[]{"Title","Subtitle","IsPinned","Created"})PropertyChanged(this,new PropertyChangedEventArgs(name));}
        }
        internal static BitmapSource LoadImage(string path, int width)
        {
            using (FileStream stream = File.OpenRead(path))
            {
                BitmapImage bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = width; bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); return bitmap;
            }
        }
    }
}

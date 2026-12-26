using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace Shitie
{
    internal sealed partial class DesktopShell : IDisposable
    {
        internal readonly Window Window;
        private readonly HistoryStore store;
        private readonly CaptureQueue queue;
        private readonly ClipboardReader reader = new ClipboardReader();
        private readonly ObservableCollection<ClipCard> cards = new ObservableCollection<ClipCard>();
        private ICollectionView view;
        private IntPtr handle;
        private System.Windows.Forms.NotifyIcon tray;
        private bool exiting, paused, reading, copying;
        private uint lastSequence, ignoredSequence;
        private string category = "全部", lastFingerprint;
        private string activeGroup;
        private readonly GroupLibrary groups;
        private int previewVersion;
        private readonly DispatcherTimer retry = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        private int retries;
        private ListBox History { get { return Find<ListBox>("History"); } }
        internal T Find<T>(string name) where T : class { return Window.FindName(name) as T; }
        private ClipCard Selected { get { return History.SelectedItem as ClipCard; } }
        internal DesktopShell(HistoryStore history)
        {
            store = history; queue = new CaptureQueue(store); groups = new GroupLibrary(store);
            using (Stream xaml = typeof(DesktopShell).Assembly.GetManifestResourceStream("Shitie.Shell.xaml")) Window = (Window)XamlReader.Load(xaml);
            using(Stream icon=typeof(DesktopShell).Assembly.GetManifestResourceStream("Shitie.AppIcon.ico")) Window.Icon=new System.Windows.Media.Imaging.IconBitmapDecoder(icon,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.OrderByDescending(f=>f.PixelWidth).First();
            using(Stream logo=typeof(DesktopShell).Assembly.GetManifestResourceStream("Shitie.Logo.png")) Find<System.Windows.Controls.Image>("AppLogo").Source=System.Windows.Media.Imaging.BitmapFrame.Create(logo,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            foreach (ClipEntry entry in history.Load().OrderByDescending(e => e.Created).GroupBy(TextCoalescer.Key).Select(g => g.First())) cards.Add(new ClipCard(entry, store, Window.Dispatcher));
            view = CollectionViewSource.GetDefaultView(cards);
            view.Filter = Filter; History.ItemsSource = view;
            Find<TextBox>("Search").TextChanged += delegate { view.Refresh(); UpdateCount(); };
            Find<Button>("ClearSearch").Click += delegate { Find<TextBox>("Search").Clear(); Find<TextBox>("Search").Focus(); };
            foreach (Button button in Find<StackPanel>("Filters").Children)
            {
                Button selected = button; button.Click += delegate
                {
                    category = selected.Tag.ToString(); activeGroup=null;
                    Find<ListBox>("Groups").SelectedIndex=-1;
                    foreach (Button item in Find<StackPanel>("Filters").Children) item.Background = item == selected ? new SolidColorBrush(Color.FromRgb(225,235,229)) : Brushes.Transparent;
                    view.Refresh(); UpdateCount();
                };
            }
            History.SelectionChanged += delegate { RenderSelection(); };
            History.MouseDoubleClick += delegate { Copy(false, true); };
            Window.PreviewKeyDown += OnKey;
            Window.SourceInitialized += delegate
            {
                handle = new WindowInteropHelper(Window).Handle;
                HwndSource.FromHwnd(handle).AddHook(Hook);
                Native.AddClipboardFormatListener(handle); Native.RegisterHotKey(handle, 1, 0x4006, 0x56);
            };
            Window.Closing += delegate(object sender, CancelEventArgs e) { if (!exiting) { e.Cancel = true; Window.Hide(); } };
            Window.Loaded += delegate { UpdateCount(); if (History.Items.Count > 0) History.SelectedIndex = 0; Find<TextBox>("Search").Focus(); ReadClipboard(); if (Environment.GetCommandLineArgs().Contains("--background")) Window.Hide(); };
            reader.Completed += delegate(ClipboardReadResult result) { Dispatch(delegate { ReadCompleted(result); }); };
            queue.Saved += delegate(ClipEntry entry) { Dispatch(delegate { Saved(entry); }); };
            queue.Failed += delegate(string error) { Dispatch(delegate { Feedback(error, true); }); };
            retry.Tick += delegate { retry.Stop(); ReadClipboard(); };
            WireActions(); WireOrganization(); BuildTray();
        }
        private bool Filter(object value)
        {
            ClipEntry entry = ((ClipCard)value).Entry;
            if(activeGroup!=null && (entry.Group??"")!=activeGroup) return false;
            if (category == "置顶" ? !entry.Pinned : category != "全部" && category != entry.Kind) return false;
            string text = Find<TextBox>("Search").Text.Trim();
            if(text.StartsWith("#")) return (entry.Tags??new System.Collections.Generic.List<string>()).Any(t=>t.IndexOf(text.Substring(1),StringComparison.OrdinalIgnoreCase)>=0);
            return text.Length == 0 || (entry.Title ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || (entry.Text ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || (entry.Group??"").IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0 || (entry.Tags??new System.Collections.Generic.List<string>()).Any(t=>t.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0);
        }
        private void UpdateCount()
        {
            int count = view.Cast<object>().Count(); Find<TextBlock>("Count").Text = (activeGroup==null?"":(activeGroup.Length==0?"未分组":activeGroup)+" · ")+count + " 条";
            Find<StackPanel>("EmptyState").Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Find<TextBlock>("EmptyTitle").Text = Find<TextBox>("Search").Text.Length > 0 ? "没有匹配内容" : "还没有内容";
            if (History.SelectedItem == null && count > 0) History.SelectedIndex = 0;
            if (count == 0) RenderSelection();
        }
        private void Saved(ClipEntry entry)
        {
            ClipCard old = cards.FirstOrDefault(c => c.Entry.Id == entry.Id || TextCoalescer.Key(c.Entry) == TextCoalescer.Key(entry));
            bool follow = Selected == null || History.SelectedIndex <= 0;
            bool same = Selected == old;
            if (old != null) cards.Remove(old);
            ClipCard card = new ClipCard(entry, store, Window.Dispatcher); cards.Insert(0, card);
            UpdateCount(); RefreshGroups(); if (follow || same) History.SelectedItem = card;
            Feedback("已保存", false);
        }
        private void Feedback(string text, bool error) { Find<TextBlock>("Status").Text = text; Find<System.Windows.Shapes.Ellipse>("StatusDot").Fill = error ? Brushes.IndianRed : new SolidColorBrush(Color.FromRgb(71,149,117)); }
        private void Dispatch(Action action) { if (!exiting && !Window.Dispatcher.HasShutdownStarted) Window.Dispatcher.BeginInvoke(action); }
        private void Reveal() { Window.Show(); Window.WindowState = WindowState.Normal; Window.Activate(); Find<TextBox>("Search").Focus(); }
        private void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { Window.Hide(); e.Handled = true; }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { Find<TextBox>("Search").Focus(); e.Handled = true; }
            else if (e.Key == Key.Down && Find<TextBox>("Search").IsKeyboardFocused) { History.Focus(); e.Handled = true; }
            else if (e.Key == Key.Enter) { Copy(false, true); e.Handled = true; }
        }
        public void Dispose()
        {
            if (exiting) return; exiting = true; retry.Stop();
            Native.RemoveClipboardFormatListener(handle); Native.UnregisterHotKey(handle, 1);
            reader.Dispose(); queue.Dispose(); if (tray != null) tray.Dispose(); Window.Close();
        }
    }
}

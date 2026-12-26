using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Shitie
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\Shitie.ClipboardAssistant", out created))
            {
                if (!created) { MessageBox.Show("拾贴已经运行，按 Ctrl+Shift+V 打开。", "拾贴"); return; }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                try { Application.Run(new MainForm(StorageLocation.Open())); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "拾贴启动失败"); }
            }
        }
    }
}

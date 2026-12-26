using System;
using System.Collections.Specialized;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Shitie
{
    public static class ClipboardRestore
    {
        public static uint Write(HistoryStore store, ClipEntry entry, IntPtr owner)
        {
            if (entry.Kind == "文件")
            {
                StringCollection files = new StringCollection();
                foreach (string relative in entry.Files)
                {
                    string path = store.SafeFile(entry, relative);
                    if (!File.Exists(path) && !Directory.Exists(path)) throw new IOException("文件副本丢失：" + path);
                    files.Add(path);
                }
                if (files.Count == 0) throw new IOException("这条记录没有成功保存的文件副本，请查看详情");
                DataObject data = new DataObject(); data.SetFileDropList(files);
                // 历史始终以复制恢复，避免粘贴后系统移动或删除历史副本。
                data.SetData("Preferred DropEffect", new MemoryStream(new byte[] { 1, 0, 0, 0 }));
                Clipboard.SetDataObject(data, true, 5, 80);
                return Native.GetClipboardSequenceNumber();
            }
            // 先完整读取磁盘，再清空系统剪贴板；损坏文件不会破坏现有内容。
            if (entry.Formats.Count == 0) throw new IOException("源软件仅提供临时句柄，本条没有可恢复的数据，请查看详情");
            byte[][] payloads = new byte[entry.Formats.Count][];
            for (int index = 0; index < payloads.Length; index++) payloads[index] = File.ReadAllBytes(store.SafeFile(entry, entry.Formats[index].File));
            if (!Native.OpenWithRetry(owner)) throw new IOException("剪贴板忙，请稍后再试");
            try
            {
                if (!Native.EmptyClipboard()) throw new IOException("无法清空剪贴板");
                for (int index = 0; index < payloads.Length; index++) WriteFormat(entry.Formats[index], payloads[index]);
                RestoreBitmap(store, entry);
            }
            finally { Native.CloseClipboard(); }
            return Native.GetClipboardSequenceNumber();
        }

        private static void RestoreBitmap(HistoryStore store, ClipEntry entry)
        {
            string preview = Path.Combine(store.EntryPath(entry), "preview.png");
            if (!File.Exists(preview)) return;
            // 明确提供 CF_BITMAP，避免部分应用把带颜色掩码的 DIB 当作普通像素读取。
            // DIB / DIBV5 原始字节同时保留，供支持透明度等信息的应用选择。
            using (System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(preview))
            {
                IntPtr handle = bitmap.GetHbitmap();
                if (Native.SetClipboardData(2, handle) == IntPtr.Zero)
                {
                    Native.DeleteObject(handle); throw new IOException("恢复位图失败");
                }
            }
        }

        private static void WriteFormat(FormatInfo info, byte[] data)
        {
            uint format = info.Id >= 0xc000 ? Native.RegisterClipboardFormat(info.Name) : info.Id;
            IntPtr memory;
            if (info.EnhancedMetafile) memory = Native.SetEnhMetaFileBits((uint)data.Length, data);
            else
            {
                memory = Native.GlobalAlloc(0x42, (UIntPtr)data.Length);
                if (memory == IntPtr.Zero) throw new IOException("分配剪贴板内存失败");
                IntPtr pointer = Native.GlobalLock(memory);
                if (pointer == IntPtr.Zero) { Native.GlobalFree(memory); throw new IOException("锁定剪贴板内存失败"); }
                try { Marshal.Copy(data, 0, pointer, data.Length); }
                finally { Native.GlobalUnlock(memory); }
            }
            if (memory == IntPtr.Zero) throw new IOException("无法恢复 " + info.Name);
            if (Native.SetClipboardData(format, memory) == IntPtr.Zero)
            {
                if (info.EnhancedMetafile) Native.DeleteEnhMetaFile(memory); else Native.GlobalFree(memory);
                throw new IOException("无法恢复 " + info.Name);
            }
            // 成功后句柄归系统所有，应用不能释放。
        }
    }
}

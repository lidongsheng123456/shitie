using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace Shitie
{
    public static class ClipboardCapture
    {
        private const ulong MaxFormatBytes = 128UL * 1024 * 1024;

        public static ClipSnapshot Read(IntPtr owner)
        {
            if (!Native.OpenWithRetry(owner)) throw new IOException("剪贴板正被其他程序使用");
            ClipSnapshot snapshot = new ClipSnapshot();
            try
            {
                for (uint format = Native.EnumClipboardFormats(0); format != 0; format = Native.EnumClipboardFormats(format))
                    ReadFormat(snapshot, format);
            }
            finally { Native.CloseClipboard(); }
            if (snapshot.Payloads.Count == 0 && snapshot.SourceFiles.Count == 0 && snapshot.Entry.Notes.Count == 0) return null;
            // 图片的像素数据保留在原始格式中，PNG 只用于预览。
            try
            {
                using (Image image = Clipboard.GetImage())
                using (MemoryStream stream = new MemoryStream())
                    if (image != null) { image.Save(stream, ImageFormat.Png); snapshot.Preview = stream.ToArray(); }
            }
            catch (Exception ex) { snapshot.Entry.Notes.Add("图片预览：" + ex.Message); }
            Describe(snapshot);
            snapshot.Entry.Fingerprint = Fingerprint(snapshot);
            return snapshot;
        }

        private static void ReadFormat(ClipSnapshot snapshot, uint format)
        {
            string name = Name(format);
            // OLE 的进程间代理不是复制内容，重启后恢复其中的地址会变成无效引用。
            if (name == "DataObject" || name == "Ole Private Data") return;
            // 这些格式使用 GDI 或软件私有句柄，不能当作普通内存读取。
            if (format == 2 || format == 3 || format == 9 || format == 0x80 || (format >= 0x300 && format <= 0x3ff))
            {
                if (format != 2) snapshot.Entry.Notes.Add(name + "：句柄格式，未保存");
                return;
            }
            IntPtr handle = Native.GetClipboardData(format);
            if (handle == IntPtr.Zero) { snapshot.Entry.Notes.Add(name + "：源程序未提供数据"); return; }
            try
            {
                if (format == 15) ReadFiles(snapshot, handle);
                byte[] bytes = format == 14 ? ReadMetafile(handle) : ReadMemory(handle);
                if (bytes == null) { snapshot.Entry.Notes.Add(name + "：无法读取或超过128MiB"); return; }
                long total = bytes.Length;
                foreach (byte[] existing in snapshot.Payloads) total += existing.Length;
                if (total > 256L * 1024 * 1024) { snapshot.Entry.Notes.Add(name + "：单条数据总量超过256MiB"); return; }
                snapshot.Entry.Formats.Add(new FormatInfo { Id = format, Name = name, File = snapshot.Payloads.Count + ".bin", EnhancedMetafile = format == 14 });
                snapshot.Payloads.Add(bytes);
                if (format == 13) snapshot.Entry.Text = Encoding.Unicode.GetString(bytes).TrimEnd('\0');
            }
            catch (Exception ex) { snapshot.Entry.Notes.Add(name + "：" + ex.Message); }
        }

        private static byte[] ReadMemory(IntPtr handle)
        {
            ulong size = Native.GlobalSize(handle).ToUInt64();
            if (size == 0 || size > MaxFormatBytes) return null;
            IntPtr pointer = Native.GlobalLock(handle);
            if (pointer == IntPtr.Zero) return null;
            try { byte[] data = new byte[(int)size]; Marshal.Copy(pointer, data, 0, data.Length); return data; }
            finally { Native.GlobalUnlock(handle); }
        }

        private static byte[] ReadMetafile(IntPtr handle)
        {
            uint size = Native.GetEnhMetaFileBits(handle, 0, null);
            if (size == 0 || size > MaxFormatBytes) return null;
            byte[] bytes = new byte[size];
            if (Native.GetEnhMetaFileBits(handle, size, bytes) != size) return null;
            return bytes;
        }

        private static void ReadFiles(ClipSnapshot snapshot, IntPtr handle)
        {
            uint count = Native.DragQueryFile(handle, UInt32.MaxValue, null, 0);
            for (uint index = 0; index < count; index++)
            {
                uint length = Native.DragQueryFile(handle, index, null, 0);
                StringBuilder name = new StringBuilder((int)length + 1);
                Native.DragQueryFile(handle, index, name, length + 1);
                snapshot.SourceFiles.Add(name.ToString());
            }
        }

        private static void Describe(ClipSnapshot snapshot)
        {
            ClipEntry entry = snapshot.Entry;
            entry.Id = Guid.NewGuid().ToString("N"); entry.Created = DateTime.Now;
            entry.Kind = snapshot.SourceFiles.Count > 0 ? "文件" : snapshot.Preview != null ? "图片" : !String.IsNullOrEmpty(entry.Text) ? "文本" : "数据";
            entry.Title = entry.Kind == "文件" ? String.Join("、", snapshot.SourceFiles.ConvertAll(Path.GetFileName).ToArray()) : entry.Text;
            if (String.IsNullOrWhiteSpace(entry.Title)) entry.Title = entry.Kind + " · " + entry.Formats.Count + " 种格式";
            entry.Title = entry.Title.Replace('\r', ' ').Replace('\n', ' ');
            if (entry.Title.Length > 160) entry.Title = entry.Title.Substring(0, 160);
        }

        public static string Fingerprint(ClipSnapshot snapshot)
        {
            using (SHA256 hash = SHA256.Create())
            {
                for (int index = 0; index < snapshot.Payloads.Count; index++)
                {
                    byte[] name = Encoding.UTF8.GetBytes(snapshot.Entry.Formats[index].Name + "\0");
                    hash.TransformBlock(name, 0, name.Length, name, 0);
                    byte[] bytes = snapshot.Payloads[index]; hash.TransformBlock(bytes, 0, bytes.Length, bytes, 0);
                }
                hash.TransformFinalBlock(new byte[0], 0, 0);
                return Convert.ToBase64String(hash.Hash);
            }
        }

        private static string Name(uint format)
        {
            if (format >= 0xc000) { StringBuilder name = new StringBuilder(256); Native.GetClipboardFormatName(format, name, 256); return name.ToString(); }
            return "CF_" + format;
        }
    }
}

using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Shitie
{
    internal static class Native
    {
        [DllImport("user32.dll",EntryPoint="FindWindowW",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(IntPtr className,string title);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr window,uint message,IntPtr w,IntPtr l);
        internal static bool OpenWithRetry(IntPtr owner)
        {
            // 输入法、同步工具和其他剪贴板管理器可能短暂持有系统锁。
            for (int attempt = 0; attempt < 20; attempt++)
            {
                if (OpenClipboard(owner)) return true;
                System.Threading.Thread.Sleep(25);
            }
            return false;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr parameter, string text);
        [DllImport("user32.dll")] internal static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] internal static extern bool CloseClipboard();
        [DllImport("user32.dll")] internal static extern bool EmptyClipboard();
        [DllImport("user32.dll")] internal static extern uint EnumClipboardFormats(uint previous);
        [DllImport("user32.dll")] internal static extern IntPtr GetClipboardData(uint format);
        [DllImport("user32.dll")] internal static extern IntPtr SetClipboardData(uint format, IntPtr memory);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetClipboardFormatName(uint format, StringBuilder name, int count);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern uint RegisterClipboardFormat(string name);
        [DllImport("user32.dll")] internal static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] internal static extern bool AddClipboardFormatListener(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool RemoveClipboardFormatListener(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("kernel32.dll")] internal static extern UIntPtr GlobalSize(IntPtr memory);
        [DllImport("kernel32.dll")] internal static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] internal static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] internal static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
        [DllImport("kernel32.dll")] internal static extern IntPtr GlobalFree(IntPtr memory);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] internal static extern uint DragQueryFile(IntPtr drop, uint index, StringBuilder name, uint count);
        [DllImport("gdi32.dll")] internal static extern uint GetEnhMetaFileBits(IntPtr metafile, uint size, byte[] buffer);
        [DllImport("gdi32.dll")] internal static extern IntPtr SetEnhMetaFileBits(uint size, byte[] buffer);
        [DllImport("gdi32.dll")] internal static extern bool DeleteEnhMetaFile(IntPtr metafile);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr bitmap);
    }
}

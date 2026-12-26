using System;
using System.Windows.Interop;

namespace Shitie
{
    internal sealed partial class DesktopShell
    {
        private IntPtr Hook(IntPtr hwnd, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message == 0x8001) { handled = true; Dispose(); }
            else if(message==0x8002){Reveal();handled=true;}
            else if (message == 0x0312) { Reveal(); handled = true; }
            else if (message == 0x031d) ReadClipboard();
            return IntPtr.Zero;
        }
        private void ReadClipboard()
        {
            if (paused || copying || exiting || reading || handle == IntPtr.Zero) return;
            uint sequence = Native.GetClipboardSequenceNumber();
            if (sequence == lastSequence || sequence == ignoredSequence) return;
            reading = true; reader.Read(handle);
        }
        private void ReadCompleted(ClipboardReadResult result)
        {
            reading = false; if (exiting || paused || copying) return;
            if (result.Error != null) { if (++retries < 12) retry.Start(); else Feedback(result.Error.Message,true); return; }
            if (result.Changed) { retry.Start(); return; }
            retries = 0; lastSequence = result.Sequence;
            if (result.Snapshot != null && result.Sequence != ignoredSequence)
            {
                if (result.Snapshot.Entry.Kind == "文件" || result.Snapshot.Entry.Fingerprint != lastFingerprint)
                {
                    if (queue.Add(result.Snapshot)) { lastFingerprint = result.Snapshot.Entry.Fingerprint; Feedback("正在保存…",false); }
                    else Feedback("队列已满，请稍后重新复制",true);
                }
            }
            ReadClipboard();
        }
    }
}

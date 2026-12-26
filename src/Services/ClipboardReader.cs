using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Shitie
{
    internal sealed class ClipboardReadResult
    {
        public ClipSnapshot Snapshot;
        public uint Sequence;
        public bool Changed;
        public Exception Error;
    }

    internal sealed class ClipboardReader : IDisposable
    {
        private readonly BlockingCollection<IntPtr> requests = new BlockingCollection<IntPtr>(1);
        private readonly Thread worker;
        public event Action<ClipboardReadResult> Completed;
        public ClipboardReader()
        {
            worker = new Thread(Run) { IsBackground = true, Name = "Shitie clipboard reader" };
            // OLE 剪贴板需要 STA；单独的读取线程避免等待其他软件或编码 PNG 时阻塞界面。
            worker.SetApartmentState(ApartmentState.STA); worker.Start();
        }
        public void Read(IntPtr owner) { requests.TryAdd(owner); }
        private void Run()
        {
            foreach (IntPtr owner in requests.GetConsumingEnumerable())
            {
                ClipboardReadResult result = new ClipboardReadResult();
                try
                {
                    result.Sequence = Native.GetClipboardSequenceNumber();
                    result.Snapshot = ClipboardCapture.Read(owner);
                    result.Changed = result.Sequence != Native.GetClipboardSequenceNumber();
                }
                catch (Exception ex) { result.Error = ex; }
                if (Completed != null) Completed(result);
            }
        }
        public void Dispose()
        {
            requests.CompleteAdding();
            if (worker.Join(1500)) requests.Dispose();
        }
    }
}

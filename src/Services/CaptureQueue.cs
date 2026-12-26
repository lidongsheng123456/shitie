using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Shitie
{
    public sealed class CaptureQueue : IDisposable
    {
        private readonly BlockingCollection<ClipSnapshot> pending = new BlockingCollection<ClipSnapshot>(24);
        private readonly Thread worker;
        private readonly HistoryStore store;
        private readonly object memoryGate = new object();
        private long queuedBytes;
        private readonly TextCoalescer coalescer;
        public event Action<ClipEntry> Saved;
        public event Action<string> Failed;
        public CaptureQueue(HistoryStore historyStore)
        {
            store = historyStore; coalescer = new TextCoalescer(store);
            worker = new Thread(Run); worker.IsBackground = true; worker.Start();
        }
        private static long Size(ClipSnapshot snapshot)
        {
            long bytes = snapshot.Preview == null ? 0 : snapshot.Preview.Length;
            foreach (byte[] payload in snapshot.Payloads) bytes += payload.Length;
            return bytes;
        }
        public bool Add(ClipSnapshot snapshot)
        {
            lock (memoryGate)
            {
                long bytes = Size(snapshot);
                if (queuedBytes + bytes > 512L * 1024 * 1024) return false;
                queuedBytes += bytes;
                if (pending.TryAdd(snapshot)) return true;
                queuedBytes -= bytes; return false;
            }
        }
        private void Run()
        {
            foreach (ClipSnapshot snapshot in pending.GetConsumingEnumerable())
            {
                long originalSize = Size(snapshot);
                try { coalescer.Prepare(snapshot); store.Save(snapshot); coalescer.Committed(snapshot.Entry); if (Saved != null) Saved(snapshot.Entry); }
                catch (Exception ex) { if (Failed != null) Failed("保存失败：" + ex.Message); }
                finally { lock (memoryGate) queuedBytes -= originalSize; }
            }
        }
        public void Dispose() { pending.CompleteAdding(); worker.Join(); pending.Dispose(); }
    }
}

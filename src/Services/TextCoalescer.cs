using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Shitie
{
    internal sealed class TextCoalescer
    {
        private readonly HistoryStore store;
        private readonly Dictionary<string, ClipEntry> known = new Dictionary<string, ClipEntry>();
        internal TextCoalescer(HistoryStore history)
        {
            store = history;
            foreach (ClipEntry entry in history.Load().OrderBy(e => e.Pinned).ThenBy(e => e.Created))
                if (entry.Kind == "文本") known[Key(entry)] = entry;
        }
        internal static string Key(ClipEntry entry)
        {
            if (entry.Kind != "文本") return entry.Id;
            using (SHA256 hash = SHA256.Create()) return "text:" + Convert.ToBase64String(hash.ComputeHash(Encoding.Unicode.GetBytes((entry.Text ?? "").Replace("\r\n", "\n"))));
        }
        internal ClipSnapshot Prepare(ClipSnapshot incoming)
        {
            if (incoming.Entry.Kind != "文本") return incoming;
            string key = Key(incoming.Entry); ClipEntry previous;
            if (known.TryGetValue(key, out previous) && File.Exists(Path.Combine(store.EntryPath(previous), "entry.json")))
            {
                previous = store.ReadExisting(previous) ?? previous;
                incoming.Entry.Id = previous.Id; incoming.Entry.Pinned = previous.Pinned;
                incoming.Entry.Group = previous.Group; incoming.Entry.Tags = new List<string>(previous.Tags ?? new List<string>());
                // 文字先到、富文本后到时更新同一记录；后续纯文字通知也不丢弃已有富文本。
                HashSet<string> names = new HashSet<string>(incoming.Entry.Formats.Select(f => f.Name));
                foreach (FormatInfo format in previous.Formats)
                {
                    if (names.Contains(format.Name)) continue;
                    try
                    {
                        incoming.Payloads.Add(File.ReadAllBytes(store.SafeFile(previous, format.File)));
                        incoming.Entry.Formats.Add(new FormatInfo { Id = format.Id, Name = format.Name, EnhancedMetafile = format.EnhancedMetafile });
                    }
                    catch (IOException) { incoming.Entry.Notes.Add("旧格式暂时不可读：" + format.Name); }
                }
                // 新字节使用新文件名，元数据提交前仍可安全读取旧版本。
                string revision = Guid.NewGuid().ToString("N");
                for (int i = 0; i < incoming.Entry.Formats.Count; i++) incoming.Entry.Formats[i].File = revision + "-" + i + ".bin";
            }
            return incoming;
        }
        internal void Committed(ClipEntry entry) { if (entry.Kind == "文本") known[Key(entry)] = entry; }
    }
}

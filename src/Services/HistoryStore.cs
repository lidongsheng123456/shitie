using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;

namespace Shitie
{
    public class HistoryStore
    {
        public readonly string Root;
        private readonly object metadataGate = new object();
        public HistoryStore(string root) { Root = Path.GetFullPath(root); Directory.CreateDirectory(Root); }
        public string EntryPath(ClipEntry entry)
        {
            Guid id;
            if (!Guid.TryParseExact(entry.Id, "N", out id)) throw new IOException("无效的历史编号");
            string path = Path.Combine(Root, entry.Id);
            // 兼容旧版写完数据却无法重命名的暂存目录，不搬动用户已有内容。
            string pending = path + ".pending";
            return !Directory.Exists(path) && File.Exists(Path.Combine(pending, "entry.json")) ? pending : path;
        }

        public List<ClipEntry> Load()
        {
            List<ClipEntry> result = new List<ClipEntry>();
            foreach (string directory in Directory.GetDirectories(Root))
            {
                string metadata = Path.Combine(directory, "entry.json");
                if (!File.Exists(metadata)) continue;
                try
                {
                    using (FileStream stream = new FileStream(metadata,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                    {
                        ClipEntry entry = (ClipEntry)new DataContractJsonSerializer(typeof(ClipEntry)).ReadObject(stream);
                        if (entry.Tags == null) entry.Tags = new List<string>();
                        if (EntryPath(entry) == directory) result.Add(entry);
                    }
                }
                catch (Exception) { /* 损坏记录保留在磁盘，不阻止其他历史加载。 */ }
            }
            return result.OrderByDescending(e => e.Pinned).ThenByDescending(e => e.Created).ToList();
        }

        public void Save(ClipSnapshot snapshot)
        {
            string stage = EntryPath(snapshot.Entry);
            Directory.CreateDirectory(stage);
            for (int index = 0; index < snapshot.Payloads.Count; index++)
                File.WriteAllBytes(Path.Combine(stage, snapshot.Entry.Formats[index].File), snapshot.Payloads[index]);
            if (snapshot.Preview != null) File.WriteAllBytes(Path.Combine(stage, "preview.png"), snapshot.Preview);
            SaveFiles(snapshot, stage);
            lock (metadataGate)
            {
                ClipEntry previous = ReadExisting(snapshot.Entry);
                if (previous != null) { snapshot.Entry.Pinned = previous.Pinned; snapshot.Entry.Group = previous.Group; snapshot.Entry.Tags = previous.Tags; }
                WriteMetadata(snapshot.Entry, stage);
            }
            // entry.json 是提交标记：它出现前，加载器不会把未写完的目录当成记录。
            // 不依赖目录重命名，兼容当前本机数据目录的访问限制。
        }

        private void SaveFiles(ClipSnapshot snapshot, string stage)
        {
            for (int index = 0; index < snapshot.SourceFiles.Count; index++)
            {
                string source = Path.GetFullPath(snapshot.SourceFiles[index]);
                string relative = Path.Combine("files", index.ToString(), Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar)));
                string destination = Path.Combine(stage, relative);
                try
                {
                    // 防止把历史目录的祖先复制到自身，引发无限递归。
                    string sourcePrefix = source.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (stage.StartsWith(sourcePrefix, StringComparison.OrdinalIgnoreCase)) throw new IOException("源目录包含剪贴板历史目录");
                    CopyPath(source, destination);
                    snapshot.Entry.Files.Add(relative);
                }
                catch (Exception ex) { snapshot.Entry.Notes.Add("文件副本 " + source + "：" + ex.Message); }
            }
        }

        private static void CopyPath(string source, string destination)
        {
            FileAttributes attributes = File.GetAttributes(source);
            // 不跟随链接，避免跨磁盘递归、循环或读到用户没有选择的目录。
            if ((attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("不跟随符号链接或目录联接");
            if ((attributes & FileAttributes.Directory) == 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(source, destination, false); return;
            }
            Directory.CreateDirectory(destination);
            foreach (string child in Directory.GetFileSystemEntries(source)) CopyPath(child, Path.Combine(destination, Path.GetFileName(child)));
        }

        public void Update(ClipEntry entry)
        {
            lock (metadataGate)
            {
                ClipEntry latest = ReadExisting(entry) ?? entry;
                latest.Pinned = entry.Pinned; latest.Group = entry.Group; latest.Tags = entry.Tags ?? new List<string>();
                WriteMetadata(latest, EntryPath(latest));
            }
        }
        internal ClipEntry ReadExisting(ClipEntry entry)
        {
            string path = Path.Combine(EntryPath(entry),"entry.json");
            if (!File.Exists(path)) return null;
            using (FileStream stream = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            {
                ClipEntry latest = (ClipEntry)new DataContractJsonSerializer(typeof(ClipEntry)).ReadObject(stream);
                if(latest.Tags==null) latest.Tags=new List<string>(); return latest;
            }
        }
        private static void WriteMetadata(ClipEntry entry, string directory)
        {
            string path = Path.Combine(directory, "entry.json");
            string temporary = path + ".tmp";
            using (FileStream stream = File.Create(temporary)) new DataContractJsonSerializer(typeof(ClipEntry)).WriteObject(stream, entry);
            if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
        }

        public void Delete(ClipEntry entry) { Directory.Delete(EntryPath(entry), true); }
        public string SafeFile(ClipEntry entry, string relative)
        {
            string root = EntryPath(entry) + Path.DirectorySeparatorChar;
            string file = Path.GetFullPath(Path.Combine(root, relative));
            if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("历史文件路径无效");
            return file;
        }
    }
}

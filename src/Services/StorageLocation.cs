using System;
using System.IO;

namespace Shitie
{
    public static class StorageLocation
    {
        public static string DefaultRoot
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Shitie", "data", "history"); }
        }

        public static HistoryStore Open()
        {
            HistoryStore target = new HistoryStore(DefaultRoot);
            string marker = Path.Combine(target.Root, ".legacy-migration-v1");
            if (File.Exists(marker)) return target;
            string legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shitie", "history");
            if (!Directory.Exists(legacy)) return target;
            Migrate(new HistoryStore(legacy), target);
            File.WriteAllText(marker, DateTime.UtcNow.ToString("O"));
            return target;
        }

        public static void Migrate(HistoryStore source, HistoryStore target)
        {
            foreach (ClipEntry entry in source.Load())
            {
                string destination = target.EntryPath(entry);
                if (File.Exists(Path.Combine(destination, "entry.json"))) continue;
                string origin = source.EntryPath(entry);
                Directory.CreateDirectory(destination);
                // 用内容流写入新目录，不把旧目录的 EFS 属性和权限复制到新位置。
                CopyTree(origin, destination, true);
                string committed = Path.Combine(destination, "entry.json");
                CopyFile(Path.Combine(origin, "entry.json"), committed + ".tmp");
                File.Move(committed + ".tmp", committed);
            }
        }

        private static void CopyTree(string source, string target, bool top)
        {
            foreach (string file in Directory.GetFiles(source))
            {
                if (top && (Path.GetFileName(file) == "entry.json" || Path.GetFileName(file) == "entry.json.tmp")) continue;
                CopyFile(file, Path.Combine(target, Path.GetFileName(file)));
            }
            foreach (string directory in Directory.GetDirectories(source))
            {
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new IOException("迁移时发现目录联接，请检查旧数据目录");
                string child = Path.Combine(target, Path.GetFileName(directory));
                Directory.CreateDirectory(child); CopyTree(directory, child, false);
            }
        }
        private static void CopyFile(string source, string target)
        {
            using (FileStream input = File.OpenRead(source))
            using (FileStream output = File.Create(target)) input.CopyTo(output);
        }
    }
}

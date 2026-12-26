using System;
using System.Collections.Specialized;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Shitie
{
    internal static partial class IntegrationTests
    {
        private static int checks;
        [STAThread]
        private static int Main(string[] args)
        {
            string root = Path.Combine(Path.GetTempPath(), "ShitieTests-" + Guid.NewGuid().ToString("N"));
            HistoryStore store = new HistoryStore(root);
            ClipEntry originalEntry = null;
            try
            {
                if(args.Contains("--render-demo")){RenderPromo();return 0;}
                if(args.Contains("--ui")){TestDesktop(store,true);Console.WriteLine("PASS: "+checks+" UI checks");return 0;}
                if(args.Contains("--clean-probes"))
                {
                    HistoryStore actual=StorageLocation.Open();int removed=0;
                    foreach(ClipEntry entry in actual.Load())if(System.Text.RegularExpressions.Regex.IsMatch(entry.Text??"",@"^(listener-|unrelated-|ui-heartbeat-|desktop-listener-|wpf-heartbeat-|合并测试-|拾贴实际程序自检-)[0-9a-f]{32}$")){actual.Delete(entry);removed++;}
                    Console.WriteLine("Removed generated test probes: "+removed);return 0;
                }
                if (args.Contains("--real-store"))
                {
                    TestRealStore(); Console.WriteLine("PASS: " + checks + " real-store checks"); return 0;
                }
                if (args.Contains("--app-probe"))
                {
                    TestRunningApp(); Console.WriteLine("PASS: " + checks + " installed-app checks"); return 0;
                }
                using (Form owner = new Form())
                {
                    IntPtr handle = owner.Handle;
                    if (args.Contains("--clipboard"))
                    {
                        ClipSnapshot original = ClipboardCapture.Read(handle);
                        if (original != null)
                        {
                            // 原始路径直接往返，不把用户的文件副本改成临时测试路径。
                            original.SourceFiles.Clear(); original.Entry.Kind = "数据";
                            store.Save(original); originalEntry = original.Entry;
                        }
                        try { TestClipboard(store, handle); }
                        finally { if (originalEntry != null) ClipboardRestore.Write(store, originalEntry, handle); else Clipboard.Clear(); }
                    }
                    TestStorage(store);
                }
                Console.WriteLine("PASS: " + checks + " checks"); return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        private static void Assert(bool condition, string description)
        {
            if (!condition) throw new Exception("FAIL: " + description);
            checks++; Console.WriteLine("OK " + description);
        }
        private static void TestRealStore()
        {
            HistoryStore store = StorageLocation.Open();
            string root = store.Root;
            Console.WriteLine("Recoverable entries: " + store.Load().Count);
            ClipSnapshot probe = TextSnapshot("拾贴保存自检，可删除");
            store.Save(probe);
            Assert(new HistoryStore(root).Load().Any(e => e.Id == probe.Entry.Id), "actual application folder saves and reloads");
            probe.Entry.Pinned = true; store.Update(probe.Entry);
            Assert(new HistoryStore(root).Load().Single(e => e.Id == probe.Entry.Id).Pinned, "actual application folder updates pin");
            store.Delete(probe.Entry);
            Assert(!Directory.Exists(store.EntryPath(probe.Entry)), "actual application folder deletes test record");
        }
        private static void TestRunningApp()
        {
            using (Form owner = new Form())
            {
                ClipSnapshot original = ClipboardCapture.Read(owner.Handle);
                string backupRoot = Path.Combine(Path.GetTempPath(), "ShitieProbe-" + Guid.NewGuid().ToString("N"));
                HistoryStore backup = new HistoryStore(backupRoot);
                if (original != null) { original.SourceFiles.Clear(); original.Entry.Kind = "数据"; backup.Save(original); }
                string marker = "拾贴实际程序自检-" + Guid.NewGuid().ToString("N");
                HistoryStore actual = StorageLocation.Open();
                try
                {
                    Clipboard.SetText(marker);
                    DateTime deadline = DateTime.Now.AddSeconds(8);
                    ClipEntry saved = null;
                    while (DateTime.Now < deadline && saved == null)
                    {
                        Thread.Sleep(80); saved = actual.Load().FirstOrDefault(e => e.Text == marker);
                    }
                    Assert(saved != null, "installed running app persists an actual clipboard event");
                    Assert(File.Exists(actual.SafeFile(saved, "0.bin")), "installed app writes original format payload");
                    actual.Delete(saved);
                }
                finally
                {
                    if (original != null) ClipboardRestore.Write(backup, original.Entry, owner.Handle); else Clipboard.Clear();
                    Directory.Delete(backupRoot, true);
                }
            }
        }
        private static ClipSnapshot TextSnapshot(string text)
        {
            ClipSnapshot snapshot = new ClipSnapshot();
            snapshot.Entry.Id = Guid.NewGuid().ToString("N"); snapshot.Entry.Created = DateTime.Now;
            snapshot.Entry.Title = text; snapshot.Entry.Text = text; snapshot.Entry.Kind = "文本";
            snapshot.Entry.Formats.Add(new FormatInfo { Id = 13, Name = "CF_13", File = "0.bin" });
            snapshot.Payloads.Add(Encoding.Unicode.GetBytes(text + "\0"));
            snapshot.Entry.Fingerprint = ClipboardCapture.Fingerprint(snapshot); return snapshot;
        }
        private static void TestStorage(HistoryStore store)
        {
            ClipSnapshot snapshot = TextSnapshot("中文持久化\nline two"); store.Save(snapshot);
            HistoryStore reloaded = new HistoryStore(store.Root);
            ClipEntry entry = reloaded.Load().Single(e => e.Id == snapshot.Entry.Id);
            Assert(entry.Text == snapshot.Entry.Text, "metadata survives new store instance");
            Assert(File.ReadAllBytes(reloaded.SafeFile(entry, "0.bin")).SequenceEqual(snapshot.Payloads[0]), "raw format bytes survive reload");
            entry.Pinned = true; store.Update(entry); Assert(reloaded.Load().First(e => e.Id == entry.Id).Pinned, "pin persists atomically");
            bool refused = false; try { store.SafeFile(entry, "../../outside"); } catch (IOException) { refused = true; }
            Assert(refused, "reject path traversal");
            string source = Path.Combine(store.Root, "source"); Directory.CreateDirectory(source);
            File.WriteAllText(Path.Combine(source, "sample.txt"), "durable file");
            ClipSnapshot files = TextSnapshot("files"); files.Entry.Kind = "文件"; files.SourceFiles.Add(source); store.Save(files);
            File.Delete(Path.Combine(source, "sample.txt"));
            Assert(File.ReadAllText(Path.Combine(store.SafeFile(files.Entry, files.Entry.Files[0]), "sample.txt")) == "durable file", "folder snapshot survives source deletion");
            store.Delete(entry); Assert(!Directory.Exists(store.EntryPath(entry)), "delete removes saved entry");
            CaptureQueue queue = new CaptureQueue(store); int saved = 0;
            queue.Saved += delegate { Interlocked.Increment(ref saved); };
            queue.Add(TextSnapshot("queued record")); queue.Dispose();
            Assert(saved == 1, "queue drains before shutdown");
            TestCoalescing(store);
            ClipSnapshot organized=TextSnapshot("组织信息-"+Guid.NewGuid().ToString("N"));store.Save(organized);
            organized.Entry.Group="项目";organized.Entry.Tags.Add("参考");store.Update(organized.Entry);
            ClipEntry organizedAgain=new HistoryStore(store.Root).Load().Single(e=>e.Id==organized.Entry.Id);
            Assert(organizedAgain.Group=="项目"&&organizedAgain.Tags.Contains("参考"),"group and tags survive storage reload");
            ClipSnapshot recovered = TextSnapshot("legacy pending recovery");
            string legacyId = recovered.Entry.Id;
            store.Save(recovered);
            string legacyDirectory = store.EntryPath(recovered.Entry);
            Directory.Move(legacyDirectory, legacyDirectory + ".pending");
            ClipEntry legacy = new HistoryStore(store.Root).Load().Single(e => e.Id == legacyId);
            Assert(store.EntryPath(legacy).EndsWith(".pending"), "completed legacy pending entry recovers without moving");
            Assert(File.Exists(store.SafeFile(legacy, "0.bin")), "recovered entry resolves its saved payload");
            string incomplete = Path.Combine(store.Root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(incomplete); File.WriteAllText(Path.Combine(incomplete, "0.bin"), "unfinished");
            Assert(!store.Load().Any(e => store.EntryPath(e) == incomplete), "incomplete entry stays hidden until metadata commit");
            HistoryStore migrated = new HistoryStore(Path.Combine(store.Root, "migration-target"));
            StorageLocation.Migrate(store, migrated);
            Assert(migrated.Load().Any(e => e.Id == legacyId), "migration includes legacy completed pending entry");
            Assert(File.ReadAllBytes(migrated.SafeFile(legacy, "0.bin")).SequenceEqual(recovered.Payloads[0]), "migration preserves raw payload bytes");
        }
        private static void TestClipboard(HistoryStore store, IntPtr handle)
        {
            DataObject rich = new DataObject(); rich.SetText("你好 clipboard", TextDataFormat.UnicodeText);
            rich.SetText(@"{\rtf1\ansi hello bold}", TextDataFormat.Rtf);
            rich.SetText("Version:0.9\r\nStartHTML:0000000000\r\nEndHTML:0000000000\r\n<html><b>hello</b></html>", TextDataFormat.Html);
            byte[] custom = new byte[] { 0, 1, 128, 255, 7 };
            rich.SetData("Shitie.Test.Binary", new MemoryStream(custom)); Clipboard.SetDataObject(rich, true);
            Application.DoEvents(); Thread.Sleep(100);
            ClipSnapshot snapshot = ClipboardCapture.Read(handle);
            Assert(snapshot.Entry.Formats.Any(f => f.Name == "HTML Format"), "HTML captured: " + String.Join("; ", snapshot.Entry.Notes.ToArray()));
            store.Save(snapshot);
            Clipboard.SetText("replace"); ClipboardRestore.Write(store, snapshot.Entry, handle);
            Assert(Clipboard.GetText() == "你好 clipboard", "Unicode text round trip");
            Assert(Clipboard.ContainsText(TextDataFormat.Rtf), "RTF format restored alongside text");
            string html = Clipboard.GetText(TextDataFormat.Html);
            Assert(html.Contains("<b>hello</b>"), "HTML payload restored alongside text: " + html);
            ClipSnapshot again = ClipboardCapture.Read(handle);
            int binaryIndex = again.Entry.Formats.FindIndex(f => f.Name == "Shitie.Test.Binary");
            Assert(binaryIndex >= 0 && again.Payloads[binaryIndex].Take(custom.Length).SequenceEqual(custom), "custom binary format round trip");
            using (Bitmap bitmap = new Bitmap(23, 17))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap)) graphics.Clear(Color.White);
                bitmap.SetPixel(5, 5, Color.FromArgb(255, 30, 150, 70)); Clipboard.SetImage(bitmap);
            }
            ClipSnapshot image = ClipboardCapture.Read(handle); store.Save(image); Clipboard.SetText("replace");
            ClipboardRestore.Write(store, image.Entry, handle);
            using (Image restored = Clipboard.GetImage())
            {
                Assert(restored != null && restored.Width == 23 && restored.Height == 17, "image dimensions round trip");
                using (Bitmap pixels = new Bitmap(restored))
                {
                    Assert(pixels.GetPixel(5, 5).G == 150, "image pixels preserved: " + pixels.GetPixel(5, 5));
                }
            }
            Assert(image.Preview != null && image.Preview.Length > 0, "PNG preview generated");
            string source = Path.Combine(store.Root, "clipboard-file.txt"); File.WriteAllText(source, "file payload");
            StringCollection paths = new StringCollection(); paths.Add(source); Clipboard.SetFileDropList(paths);
            ClipSnapshot file = ClipboardCapture.Read(handle); store.Save(file); File.Delete(source);
            ClipboardRestore.Write(store, file.Entry, handle);
            string restoredPath = Clipboard.GetFileDropList()[0];
            Assert(File.ReadAllText(restoredPath) == "file payload", "file clipboard works after original deleted");
            TestDesktop(store);
        }
    }
}

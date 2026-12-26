using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;

namespace Shitie
{
    internal sealed class GroupLibrary
    {
        private readonly string path;
        internal readonly List<string> Names = new List<string>();
        internal GroupLibrary(HistoryStore store)
        {
            path=Path.Combine(store.Root,"groups.json");
            if(File.Exists(path)) using(FileStream stream=File.OpenRead(path)) Names.AddRange((List<string>)new DataContractJsonSerializer(typeof(List<string>)).ReadObject(stream));
            foreach(string group in store.Load().Select(e=>e.Group).Where(g=>!String.IsNullOrWhiteSpace(g)).Distinct()) if(!Names.Contains(group)) Names.Add(group);
        }
        internal void Add(string name)
        {
            name=(name??"").Trim();
            if(name.Length==0||name.Length>32) throw new ArgumentException("分组名称为1至32个字符");
            if(name=="未分组") throw new ArgumentException("未分组是系统默认分组，请使用其他名称");
            if(Names.Any(n=>String.Equals(n,name,StringComparison.OrdinalIgnoreCase))) return;
            Names.Add(name); Save();
        }
        internal void Remove(string name) { Names.Remove(name); Save(); }
        private void Save()
        {
            string temporary=path+".tmp";
            using(FileStream stream=File.Create(temporary)) new DataContractJsonSerializer(typeof(List<string>)).WriteObject(stream,Names);
            if(File.Exists(path)) File.Replace(temporary,path,null);else File.Move(temporary,path);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Shitie
{
    [DataContract]
    public class ClipEntry
    {
        [DataMember] public string Id;
        [DataMember] public DateTime Created;
        [DataMember] public string Title;
        [DataMember] public string Text;
        [DataMember] public string Kind;
        [DataMember] public string Fingerprint;
        [DataMember] public bool Pinned;
        [DataMember] public string Group;
        [DataMember] public List<string> Tags = new List<string>();
        [DataMember] public List<FormatInfo> Formats = new List<FormatInfo>();
        [DataMember] public List<string> Files = new List<string>();
        [DataMember] public List<string> Notes = new List<string>();
        public override string ToString() { return Title; }
    }

    [DataContract]
    public class FormatInfo
    {
        [DataMember] public uint Id;
        [DataMember] public string Name;
        [DataMember] public string File;
        [DataMember] public bool EnhancedMetafile;
    }

    public class ClipSnapshot
    {
        public ClipEntry Entry = new ClipEntry();
        public List<byte[]> Payloads = new List<byte[]>();
        public List<string> SourceFiles = new List<string>();
        public byte[] Preview;
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace PokemonRomTools;

public class Narc {
    public struct FilenameTable {
        public uint Size;
        public List<DirectoryEntry> DirectoryEntries;
        public List<EntryName> EntryNames;
    }

    public struct DirectoryEntry {
        public const uint Size = 8;

        public uint EntryStart;
        public ushort FileId;
        public ushort ParentId;
    }

    public struct EntryName {
        public byte FirstByte;
        public string Name;
        public ushort DirectoryId;
        public readonly bool IsDirectory => (FirstByte & 0x80) == 0x80;
    }

    public struct FileImageBlock {
        public uint Size;
        public List<byte[]> FileImages;
    }
}

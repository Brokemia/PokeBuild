/*
Based on https://github.com/ihaveamac/ninfs/blob/main/ninfs/mount/srl.py (along with the associated parsing code)
License included below


 The MIT License (MIT)

Copyright (c) 2017-2021 Ian Burgwin

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
 */

namespace PokemonRomTools;

public class Rom {
    public class RomHeader {
        public string GameTitle; // 12 bytes
        public string GameCode; // 4 bytes
        public string MakerCode; // 2 bytes
        public byte UnitCode;
        public byte SeedSelect;
        public byte DeviceCapacity;
        public byte DsiFlags;
        public byte NdsRegion;
        public byte RomVersion;
        public byte Autostart;
        public uint Arm9RomOffset;
        public uint Arm9EntryAddress;
        public uint Arm9RamAddress;
        public uint Arm9Size;
        public uint Arm7RomOffset;
        public uint Arm7EntryAddress;
        public uint Arm7RamAddress;
        public uint Arm7Size;
        public uint FntOffset;
        public uint FntSize;
        public uint FatOffset;
        public uint FatSize;
        public uint Arm9OverlayOffset;
        public uint Arm9OverlaySize;
        public uint Arm7OverlayOffset;
        public uint Arm7OverlaySize;
        public uint RomControlNormal;
        public uint RomControlKey1;
        public uint IconOffset;
        public ushort SecureAreaCrc;
        public ushort SecureAreaDelay;
        public uint Arm9AutoLoad;
        public uint Arm7AutoLoad;
        public ulong SecureAreaDisable;
        public uint NtrRomSize;
        public uint HeaderSize;
        public byte[] Logo; // 156 bytes
        public ushort LogoCrc;
        public ushort HeaderCrc;
        // TWL Stuff
        public uint RegionFlags;
        public uint Arm9iRomOffset;
        public uint Arm9iLoadAddress;
        public uint Arm9iSize;
        public uint Arm7iRomOffset;
        public uint Arm7iLoadAddress;
        public uint Arm7iSize;
        public uint NtrTwlRomSize;
        public ulong TitleId;
        public uint PubSavSize;
        public uint PrvSavSize;
    }

    public class FileEntry {
        public ushort Id;
        public string Name;
        public ushort ParentId;
        public bool IsDirectory;
        public ushort DirectoryFirstFileId;
        public uint DirectorySubTableOffset;
        public uint FileStart;
        public uint FileEnd;
    }

    public class RomFileTree {
        public required FileEntry Entry;
        // Files in the directory if this is a directory
        private Dictionary<string, RomFileTree>? SubFiles;
        // Data if this is a file
        public byte[]? FileData;

        public RomFileTree GetChild(string name) {
            if (!Entry.IsDirectory) {
                throw new InvalidOperationException("Can't get children as this is a file and not a directory");
            }
            if (SubFiles?.TryGetValue(name, out var child) ?? false) {
                return child;
            }

            throw new InvalidOperationException($"No such child '{name}' of directory '{Entry.Name}'");
        }

        public void AddChild(RomFileTree childTree) {
            if (!Entry.IsDirectory) {
                throw new InvalidOperationException("Can't add a child file as this is a file and not a directory");
            }
            SubFiles ??= [];
            SubFiles.Add(childTree.Entry.Name, childTree);
        }

        public IEnumerable<RomFileTree> EnumerateFiles() {
            if (!Entry.IsDirectory) {
                yield return this;
                yield break;
            }

            if (SubFiles == null) {
                yield break;
            }

            foreach (var child in SubFiles.Values) {
                foreach (var childChild in child.EnumerateFiles()) {
                    yield return childChild;
                }
            }
        }
    }

    public required RomHeader Header;

    public required RomFileTree FileTree;

    public RomFileTree GetFile(params string[] path) {
        var currentTree = FileTree;
        foreach (var nextPath in path) {
            currentTree = currentTree.GetChild(nextPath);
        }
        return currentTree;
    }
}

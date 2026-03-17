using System.Text;

namespace PokemonRomTools;

public class RomReader {
    private const ushort DirectoryIdOffset = 0xF000;

    public Rom LoadRom(Stream stream) {
        using var reader = new BinaryReader(stream);
        var header = LoadHeader(reader);

        stream.Seek(header.FntOffset, SeekOrigin.Begin);
        var fnt = reader.ReadBytes((int)header.FntSize);
        stream.Seek(header.FatOffset, SeekOrigin.Begin);
        var fat = reader.ReadBytes((int)header.FatSize);
        var fileTree = LoadFiles(fnt, fat);

        foreach (var file in fileTree.EnumerateFiles()) {
            stream.Seek(file.Entry.FileStart, SeekOrigin.Begin);
            file.FileData = reader.ReadBytes((int)(file.Entry.FileEnd - file.Entry.FileStart));
        }

        return new Rom {
            Header = header,
            FileTree = fileTree
        };
    }

    public Rom.RomHeader LoadHeader(BinaryReader reader) {
        var res = new Rom.RomHeader();
        res.GameTitle = new string(reader.ReadChars(12)); // TODO null-terminated?
        res.GameCode = new string(reader.ReadChars(4));
        res.MakerCode = new string(reader.ReadChars(2));
        res.UnitCode = reader.ReadByte();
        res.SeedSelect = reader.ReadByte();
        res.DeviceCapacity = reader.ReadByte();
        reader.ReadBytes(7);
        res.DsiFlags = reader.ReadByte();
        res.NdsRegion = reader.ReadByte();
        res.RomVersion = reader.ReadByte();
        res.Autostart = reader.ReadByte();
        res.Arm9RomOffset = reader.ReadUInt32();
        res.Arm9EntryAddress = reader.ReadUInt32();
        res.Arm9RamAddress = reader.ReadUInt32();
        res.Arm9Size = reader.ReadUInt32();
        res.Arm7RomOffset = reader.ReadUInt32();
        res.Arm7EntryAddress = reader.ReadUInt32();
        res.Arm7RamAddress = reader.ReadUInt32();
        res.Arm7Size = reader.ReadUInt32();
        res.FntOffset = reader.ReadUInt32();
        res.FntSize = reader.ReadUInt32();
        res.FatOffset = reader.ReadUInt32();
        res.FatSize = reader.ReadUInt32();
        res.Arm9OverlayOffset = reader.ReadUInt32();
        res.Arm9OverlaySize = reader.ReadUInt32();
        res.Arm7OverlayOffset = reader.ReadUInt32();
        res.Arm7OverlaySize = reader.ReadUInt32();
        res.RomControlNormal = reader.ReadUInt32();
        res.RomControlKey1 = reader.ReadUInt32();
        res.IconOffset = reader.ReadUInt32();
        res.SecureAreaCrc = reader.ReadUInt16();
        res.SecureAreaDelay = reader.ReadUInt16();
        res.Arm9AutoLoad = reader.ReadUInt32();
        res.Arm7AutoLoad = reader.ReadUInt32();
        res.SecureAreaDisable = reader.ReadUInt64();
        res.NtrRomSize = reader.ReadUInt32();
        res.HeaderSize = reader.ReadUInt32();
        reader.ReadBytes(56);
        res.Logo = reader.ReadBytes(156);
        res.LogoCrc = reader.ReadUInt16();
        res.HeaderCrc = reader.ReadUInt16();
        reader.ReadBytes(32);
        reader.ReadBytes(48);
        res.RegionFlags = reader.ReadUInt32();
        reader.ReadBytes(12);
        res.Arm9iRomOffset = reader.ReadUInt32();
        reader.ReadBytes(4);
        res.Arm9iLoadAddress = reader.ReadUInt32();
        res.Arm9iSize = reader.ReadUInt32();
        res.Arm7iRomOffset = reader.ReadUInt32();
        reader.ReadBytes(4);
        res.Arm7iLoadAddress = reader.ReadUInt32();
        res.Arm7iSize = reader.ReadUInt32();
        reader.ReadBytes(48);
        res.NtrTwlRomSize = reader.ReadUInt32();
        reader.ReadBytes(12);
        reader.ReadBytes(16);
        res.TitleId = reader.ReadUInt64();
        res.PubSavSize = reader.ReadUInt32();
        res.PrvSavSize = reader.ReadUInt32();
        reader.ReadBytes(176);
        reader.ReadBytes(16);
        reader.ReadBytes(3328);

        return res;
    }

    public Rom.RomFileTree LoadFiles(byte[] fntData, byte[] fatData) {
        // The root folder's parentId is actually the entry count
        var mainTableEntryCount = BitConverter.ToUInt16(fntData[6..8]);

        using var fntReader = new BinaryReader(new MemoryStream(fntData));
        var directories = new Dictionary<ushort, Rom.RomFileTree>(mainTableEntryCount);
        var dirTest = new List<ushort>();
        for (ushort i = 0; i < mainTableEntryCount; i++) {
            uint subtableOffset = fntReader.ReadUInt32();
            ushort firstFileId = fntReader.ReadUInt16();
            ushort parentDirectoryId = fntReader.ReadUInt16();
            var directory = new Rom.FileEntry() {
                Id = i,
                IsDirectory = true,
                ParentId = parentDirectoryId,
                DirectorySubTableOffset = subtableOffset,
                DirectoryFirstFileId = firstFileId
            }; dirTest.Add(directory.Id);
            directories[directory.Id] = new() {
                Entry = directory
            };
        }

        var fatSpan = fatData.AsSpan();
        var files = new Dictionary<ushort, Rom.FileEntry>();
        foreach (var dir in directories.Values) {
            var stream = new MemoryStream(fntData);
            stream.Seek(dir.Entry.DirectorySubTableOffset, SeekOrigin.Begin);
            using var subTableReader = new BinaryReader(stream);

            // Read the details of each file and directory within this directory
            var fileId = dir.Entry.DirectoryFirstFileId;
            while (true) {
                byte typeAndLength = subTableReader.ReadByte();
                if (typeAndLength == 0) {
                    break;
                }
                var nameLength = typeAndLength & 0x7F;
                bool isDirectory = (typeAndLength & 0x80) != 0;
                var name = Encoding.GetEncoding("shift_jis")
                    .GetString(subTableReader.ReadBytes(nameLength));
                if (isDirectory) {
                    var dirId = subTableReader.ReadUInt16();
                    if (dirId < DirectoryIdOffset) {
                        throw new InvalidDataException($"Entry in directory sub table is indicated to be a directory, but ID is 0x{dirId:X} which is below 0x{DirectoryIdOffset:X}");
                    }
                    dirId -= DirectoryIdOffset;
                    var childDirectory = directories[dirId];
                    childDirectory.Entry.Name = name;
                    dir.AddChild(childDirectory);
                } else {
                    var fileEntryOffset = fileId * 8;
                    var childFileEntry = new Rom.FileEntry() {
                        Id = fileId,
                        Name = name,
                        ParentId = dir.Entry.Id,
                        FileStart = BitConverter.ToUInt32(fatSpan[fileEntryOffset..(fileEntryOffset + 4)]),
                        FileEnd = BitConverter.ToUInt32(fatSpan[(fileEntryOffset + 4)..(fileEntryOffset + 8)])
                    };
                    files[fileId] = childFileEntry;
                    dir.AddChild(new Rom.RomFileTree { Entry = childFileEntry });
                    fileId++;
                }
            }
        }

        // Return the root directory
        return directories[0];
    }
}

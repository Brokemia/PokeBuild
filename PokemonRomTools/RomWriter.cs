using System.Text;

namespace PokemonRomTools;

public class RomWriter {
    private const ushort DirectoryIdOffset = 0xF000;

    public void WriteRom(Stream stream, Rom rom) {
        using var writer = new BinaryWriter(stream);
        WriteHeader(writer, rom.Header);

        Console.WriteLine(rom.Header.FntOffset + " " + stream.Position);
        /*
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
        };*/
    }

    public void WriteHeader(BinaryWriter writer, Rom.RomHeader header) {
        writer.Write(header.GameTitle.ToCharArray(0, 12));// TODO null-terminated?
        writer.Write(header.GameCode.ToCharArray());
        writer.Write(header.MakerCode.ToCharArray());
        writer.Write(header.UnitCode);
        writer.Write(header.SeedSelect);
        writer.Write(header.DeviceCapacity);
        WriteZeroes(writer, 7);
        writer.Write(header.DsiFlags);
        writer.Write(header.NdsRegion);
        writer.Write(header.RomVersion);
        writer.Write(header.Autostart);
        writer.Write(header.Arm9RomOffset);
        writer.Write(header.Arm9EntryAddress);
        writer.Write(header.Arm9RamAddress);
        writer.Write(header.Arm9Size);
        writer.Write(header.Arm7RomOffset);
        writer.Write(header.Arm7EntryAddress);
        writer.Write(header.Arm7RamAddress);
        writer.Write(header.Arm7Size);
        writer.Write(header.FntOffset);
        writer.Write(header.FntSize);
        writer.Write(header.FatOffset);
        writer.Write(header.FatSize);
        writer.Write(header.Arm9OverlayOffset);
        writer.Write(header.Arm9OverlaySize);
        writer.Write(header.Arm7OverlayOffset);
        writer.Write(header.Arm7OverlaySize);
        writer.Write(header.RomControlNormal);
        writer.Write(header.RomControlKey1);
        writer.Write(header.IconOffset);
        writer.Write(header.SecureAreaCrc);
        writer.Write(header.SecureAreaDelay);
        writer.Write(header.Arm9AutoLoad);
        writer.Write(header.Arm7AutoLoad);
        writer.Write(header.SecureAreaDisable);
        writer.Write(header.NtrRomSize);
        writer.Write(header.HeaderSize);
        WriteZeroes(writer, 56);
        writer.Write(header.Logo);
        writer.Write(header.LogoCrc);
        writer.Write(header.HeaderCrc);
        WriteZeroes(writer, 32);
        WriteZeroes(writer, 48);
        writer.Write(header.RegionFlags);
        WriteZeroes(writer, 12);
        writer.Write(header.Arm9iRomOffset);
        WriteZeroes(writer, 4);
        writer.Write(header.Arm9iLoadAddress);
        writer.Write(header.Arm9iSize);
        writer.Write(header.Arm7iRomOffset);
        WriteZeroes(writer, 4);
        writer.Write(header.Arm7iLoadAddress);
        writer.Write(header.Arm7iSize);
        WriteZeroes(writer, 48);
        writer.Write(header.NtrTwlRomSize);
        WriteZeroes(writer, 12);
        WriteZeroes(writer, 16);
        writer.Write(header.TitleId);
        writer.Write(header.PubSavSize);
        writer.Write(header.PrvSavSize);
        WriteZeroes(writer, 176);
        WriteZeroes(writer, 16);
        WriteZeroes(writer, 3328);
    }

    private void WriteZeroes(BinaryWriter writer, int count) {
        for (int i = 0; i < count; i++) {
            writer.Write(0);
        }
    }

    public void WriteFnt(BinaryWriter writer, Rom.RomFileTree fileTree) {
        // Directories appear to be written in Id order
        
    }

    public Rom.RomFileTree LoadFiles(byte[] fntData, byte[] fatData) {
        var mainTableEntryCount = BitConverter.ToUInt16(fntData[6..8]);

        using var fntReader = new BinaryReader(new MemoryStream(fntData));
        var directories = new Dictionary<ushort, Rom.RomFileTree>(mainTableEntryCount);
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
            };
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

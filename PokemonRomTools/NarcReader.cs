using System;
using System.Collections.Generic;
using System.Text;
using static PokemonRomTools.Narc;
using static PokemonRomTools.NarcReader;

namespace PokemonRomTools;

// Heavily copied from PDSMS NarcIO.java
public class NarcReader {
    private const uint HeaderSignature = 0x4352414E; // NARC
    private const ushort ByteOrderLittleEndian = 0xFFFE;
    private const ushort VersionOne = 0x100;

    private const uint FileAllocationTableSignature = 0x46415442; // BTAF
    private const uint FilenameTableSignature = 0x464E5442; // BTNF
    private const uint FileImageBlockSignature = 0x46494d47; // GMIF

    private ushort ByteOrder;
    private uint FileSize;
    private ushort HeaderSize;
    private ushort DataBlocks;

    private uint FatSize;
    private ushort NumFiles;
    private readonly List<(uint FileTop, uint FileBottom)> FileAllocations = [];

    private uint FilenameTableSize;

    public void Load() {
        using var reader = new BinaryReader(new MemoryStream());
        LoadHeader(reader);
        LoadFileAllocationTable(reader);
        LoadFilenameTable(reader);
        
    }

    private void LoadHeader(BinaryReader reader) {
        
        if (reader.ReadUInt32() != HeaderSignature) {
            throw new InvalidDataException("Bad signature for NARC file");
        }
        ByteOrder = reader.ReadUInt16();
        if (ByteOrder != ByteOrderLittleEndian) {
            throw new NotSupportedException("Only little endian byte order (0xFFFE) is supported");
        }
        if (reader.ReadUInt16() != VersionOne) {
            throw new NotSupportedException("Only vers");
        }

        FileSize = reader.ReadUInt32();
        HeaderSize = reader.ReadUInt16();
        DataBlocks = reader.ReadUInt16();
    }

    private void LoadFileAllocationTable(BinaryReader reader) {
        if (reader.ReadUInt32() != FileAllocationTableSignature) {
            throw new InvalidDataException("Bad signature for file allocation table");
        }

        FatSize = reader.ReadUInt32();
        NumFiles = reader.ReadUInt16();
        reader.ReadUInt16(); // Padding
        FileAllocations.Clear();
        for (ushort i = 0; i < NumFiles; i++) {
            uint fileTop = reader.ReadUInt32();
            uint fileBottom = reader.ReadUInt32();
            FileAllocations.Add((fileTop, fileBottom));
        }
    }

    private FilenameTable LoadFilenameTable(BinaryReader reader) {
        if (reader.ReadUInt32() != FilenameTableSignature) {
            throw new InvalidDataException("Bad signature for filename table");
        }
        var res = new FilenameTable();
        res.Size = reader.ReadUInt32();
        var root = LoadDirectoryEntry(reader);
        var numDirectories = root.ParentId;
        res.DirectoryEntries = new(numDirectories) {
            root
        };
        for (ushort i = 1; i < numDirectories; i++) {
            res.DirectoryEntries.Add(LoadDirectoryEntry(reader));
        }

        // + 8 for the signature and size fields
        var bytesRead = numDirectories * DirectoryEntry.Size + 8;
        if (bytesRead >= res.Size) {
            // No file names defined
            return res;
        }

        res.EntryNames = LoadEntryNameTable(reader, res.Size - bytesRead);

        return res;
    }

    private DirectoryEntry LoadDirectoryEntry(BinaryReader reader) {
        return new() {
            EntryStart = reader.ReadUInt32(),
            FileId = reader.ReadUInt16(),
            ParentId = reader.ReadUInt16()
        };
    }

    private List<EntryName> LoadEntryNameTable(BinaryReader reader, uint bytesToRead) {
        var res = new List<EntryName>();

        uint bytesRead = 0;
        while (bytesRead < bytesToRead) {
            byte firstByte = reader.ReadByte();

            if (firstByte == 0xFF) { // Padding
                bytesRead++;
            } else if (firstByte == 0x0) {
                bytesRead++;
                throw new Exception("TODO: end of directory - when does this happen");
            } else {
                var entry = LoadEntryName(reader, firstByte);
                res.Add(entry);
                bytesRead += (uint)entry.Name.Length + (entry.IsDirectory ? 3u : 1u);
            }
        }

        return res;
    }

    private EntryName LoadEntryName(BinaryReader reader, byte firstByte) {
        // firstByte has already been checked to not be 0 or 255
        var nameLength = firstByte & 0x7f;
        var name = new string(reader.ReadChars(nameLength));
        var res = new EntryName {
            FirstByte = firstByte,
            Name = name
        };
        if (res.IsDirectory) {
            res.DirectoryId = reader.ReadUInt16();
        }
        return res;
    }

    private FileImageBlock LoadFileImageBlock(BinaryReader reader) {
        if (reader.ReadUInt32() != FileImageBlockSignature) {
            throw new InvalidDataException("Bad signature for file image block");
        }

        var res = new FileImageBlock {
            Size = reader.ReadUInt32()
        };
        res.FileImages = new List<byte[]>(FileAllocations.Count);
        // TODO this won't work for large files (size doesn't fit in an int), does this ever happen?
        byte[] allData = reader.ReadBytes((int)res.Size);
        foreach (var allocation in FileAllocations) {
            res.FileImages.Add(allData[(int)allocation.FileTop..(int)allocation.FileBottom]);
        }

        return res;
    }
}

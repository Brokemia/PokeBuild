namespace PokemonRomTools;

// https://wiki.vg-resource.com/Nitro_Files#0.2_Nitro_Standard_File_Header
public class NitroFileHeader {
    private const ushort ByteOrderLittleEndian = 0xFEFF;
    private const ushort VersionOne = 1;
    private const ushort HeaderSize = 16;

    private readonly string FileIdentifier;
    public readonly ushort ByteOrder;
    public ushort BlockCount;
    // Null if no block offsets, for example with a NARC file
    public readonly List<uint>? BlockOffsets;

    // NARC files seem to mostly follow this format but are missing block offsets, not sure if we just need to know this or if there's an indicator
    public NitroFileHeader(BinaryReader reader, string expectedIdentifier, bool hasBlockOffsets) {
        FileIdentifier = new string(reader.ReadChars(4));
        if (FileIdentifier != expectedIdentifier) {
            throw new InvalidDataException($"Expected {expectedIdentifier} file format but got {FileIdentifier}");
        }
        ByteOrder = reader.ReadUInt16();
        if (ByteOrder != ByteOrderLittleEndian) {
            throw new NotSupportedException($"Only little endian byte order ({ByteOrderLittleEndian:X}) is supported");
        }
        if (reader.ReadUInt16() != VersionOne) {
            throw new NotSupportedException("Only version 1 is supported");
        }
        var fileSize = reader.ReadUInt32();
        if (fileSize != reader.BaseStream.Length) {
            throw new InvalidDataException($"File size mismatch between header and actual file size: {fileSize} != {reader.BaseStream.Length}");
        }
        var headerSize = reader.ReadUInt16();
        if (headerSize != HeaderSize) {
            throw new InvalidDataException($"Header size should be {HeaderSize} but was specified as {headerSize}");
        }
        BlockCount = reader.ReadUInt16();
        if (hasBlockOffsets) {
            var blockOffsets = new List<uint>(BlockCount);
            for (int i = 0; i < BlockCount; i++) {
                blockOffsets.Add(reader.ReadUInt32());
            }
            BlockOffsets = blockOffsets;
        }
    }

    public void Write(BinaryWriter writer, uint fileSize) {
        writer.Write(FileIdentifier.ToCharArray());
        writer.Write(ByteOrder);
        writer.Write(VersionOne);
        writer.Write(fileSize);
        writer.Write(HeaderSize);
        writer.Write(BlockCount);
        if (BlockOffsets != null) {
            if (BlockCount != BlockOffsets.Count) {
                throw new Exception("BlockCount should be kept equal to the count of block offsets in the header");
            }

            foreach (var blockOffset in BlockOffsets) {
                writer.Write(blockOffset);
            }
        }
    }
}

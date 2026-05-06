using System.Text;
using static PokemonRomTools.Nsbtx;

namespace PokemonRomTools;

// https://wiki.vg-resource.com/Nitro_Files#2.1_.27TEX0.27_Block
// https://github.com/scurest/apicula/blob/master/src/nitro/tex.rs
public class Nsbtx {
    private const string BlockIdentifier = "TEX0";
    private const ushort TextureInfoEntrySize = 8;
    private const ushort PaletteInfoEntrySize = 4;
    private const int NameLength = 16;

    private readonly NitroFileHeader header;
    private readonly Texture[] textures;
    private readonly Palette[] palettes;

    // These offsets are used as a starting point for writing the different sections, but if we can't fit the data, they'll be shifted
    private ushort TextureInfoOffset;
    private uint TextureDataOffset;
    private uint CompressedTextureData1Offset;
    private uint CompressedTextureData2Offset;
    private uint PaletteInfoOffset;
    private uint PaletteDataOffset;

    // Assorted values that we want to reproduce but don't know the meaning of
    private ushort Unknown1;

    public Nsbtx(Stream stream) {
        var reader = new BinaryReader(stream);
        header = new NitroFileHeader(reader, "BTX0", true);
        if (header.BlockCount != 1 || header.BlockOffsets == null) {
            throw new InvalidDataException($"Expected exactly one block in NSBTX file but got {header.BlockCount}");
        }

        // TEX0 block (the only block)
        var blockOffset = header.BlockOffsets[0];
        reader.BaseStream.Position = blockOffset;
        var fileIdentifier = new string(reader.ReadChars(4));
        if (fileIdentifier != BlockIdentifier) {
            throw new InvalidDataException($"Expected TEX0 block but got {fileIdentifier}");
        }
        var blockSize = reader.ReadUInt32();

        reader.ReadUInt32(); // Padding
        var textureDataSize = reader.ReadUInt16() << 3;
        TextureInfoOffset = reader.ReadUInt16(); // Typically right after the general texture header, so 0x3C
        reader.ReadUInt32(); // Padding
        TextureDataOffset = reader.ReadUInt32();
        reader.ReadUInt32(); // Padding
        var compressedTextureDataSize = reader.ReadUInt16() << 3;
        var compressedTextureInfoOffset = reader.ReadUInt16(); // Typically 0x3C, not yet supported to be different from the regular textureInfoOffset
        reader.ReadUInt32(); // Padding
        CompressedTextureData1Offset = reader.ReadUInt32();
        CompressedTextureData2Offset = reader.ReadUInt32(); // Half as long as data 1
        reader.ReadUInt32(); // Padding
        var paletteDataSize = reader.ReadUInt16() << 3;
        Unknown1 = reader.ReadUInt16();
        PaletteInfoOffset = reader.ReadUInt32();
        PaletteDataOffset = reader.ReadUInt32();

        if (TextureInfoOffset != compressedTextureInfoOffset) {
            throw new NotSupportedException("Texture info has a different offset from compressed texture info, unsure how to handle this");
        }

        reader.BaseStream.Position = blockOffset + TextureInfoOffset;
        // Texture info header
        var textureInfoBlocks = ReadInfoBlock(
            reader,
            r => (Offset: r.ReadUInt16() << 3, Params: r.ReadUInt16(), UnknownValue: r.ReadUInt32()),
            TextureInfoEntrySize);
        textures = new Texture[textureInfoBlocks.Length];
        for (int i = 0; i < textureInfoBlocks.Length; i++) {
            var (UnknownSubheaderValue, Info, Name) = textureInfoBlocks[i];
            var texParams = Info.Params;
            var texOffset = Info.Offset;
            textures[i] = new Texture(Info.Offset, Info.Params, Info.UnknownValue, UnknownSubheaderValue, Name, reader, blockOffset + TextureDataOffset,
                compressedTextureDataSize != 0, blockOffset + CompressedTextureData1Offset, blockOffset + CompressedTextureData2Offset);
        }

        // Grab the palette data to pass to each palette
        reader.BaseStream.Position = blockOffset + PaletteDataOffset;
        var paletteBlock = reader.ReadBytes(paletteDataSize);

        reader.BaseStream.Position = blockOffset + PaletteInfoOffset;
        // Palette info header
        var paletteInfoBlocks = ReadInfoBlock(
            reader,
            r => (Offset: r.ReadUInt16() << 3, UnknownValue: r.ReadUInt16()),
            PaletteInfoEntrySize);
        palettes = new Palette[paletteInfoBlocks.Length];
        for (int i = 0; i < paletteInfoBlocks.Length; i++) {
            var (UnknownSubheaderValue, Info, Name) = paletteInfoBlocks[i];
            var offset = Info.Offset;
            palettes[i] = new Palette {
                PaletteOffset = offset,
                UnknownValue = Info.UnknownValue,
                Name = Name,
                UnknownSubheaderValue = UnknownSubheaderValue,
                PaletteData = paletteBlock
            };
        }
    }

    private class FileSection(Func<uint> getOffset, Action<uint> setOffset, Action<BinaryWriter> write) {
        public uint Offset {
            get => getOffset(); set => setOffset(value);
        }

        public Action<BinaryWriter> Write => write;
    }

    public void WriteTileset(Stream stream) {
        var writer = new BinaryWriter(stream);
        var blockOffset = header.BlockOffsets![0];

        // Update texture offsets to reflect the possible changed sizes of data
        int textureDataSize = 0;
        int compressedTextureDataSize = 0;
        foreach (var texture in textures.OrderBy(t => t.TextureOffset)) { // TODO there may be a problem here, not sure?
            var nextTextureOffset = ToNext8(texture.IsCompressed ? Math.Max(texture.TextureOffset, compressedTextureDataSize) : Math.Max(texture.TextureOffset, textureDataSize));
            texture.TextureOffset = nextTextureOffset;
            if (texture.IsCompressed) {
                compressedTextureDataSize = nextTextureOffset + texture.Data.Length;
            } else {
                textureDataSize = nextTextureOffset + texture.Data.Length;
            }
        }
        // We make sure to pass these adjusted sizes to the actual writing methods later, so that they advance the writer by the correct amount
        textureDataSize = ToNext8(textureDataSize);
        compressedTextureDataSize = ToNext8(compressedTextureDataSize);

        var paletteDataSize = ToNext8(RecombinePaletteBlocks());

        // Note that different texture info and compressed texture info sections are not yet supported, so they are assumed to be the same section
        List<FileSection> Sections = [
            new FileSection(() => TextureInfoOffset, v => TextureInfoOffset = (ushort)v, writer => WriteInfoBlock(writer, textures, TextureInfoEntrySize)),
            new FileSection(() => TextureDataOffset, v => TextureDataOffset = v, w => WriteTextureData(w, textureDataSize)),
            new FileSection(() => CompressedTextureData1Offset, v => CompressedTextureData1Offset = v, w => WriteCompressedTextureData1(w, compressedTextureDataSize)),
            new FileSection(() => CompressedTextureData2Offset, v => CompressedTextureData2Offset = v, w => WriteCompressedTextureData2(w, compressedTextureDataSize)),
            new FileSection(() => PaletteInfoOffset, v => PaletteInfoOffset = v, writer => WriteInfoBlock(writer, palettes, PaletteInfoEntrySize)),
            new FileSection(() => PaletteDataOffset, v => PaletteDataOffset = v, writer => {
                var paletteData = palettes.First().PaletteData.Span;
                writer.Write(paletteData);
                writer.BaseStream.Position += paletteDataSize - paletteData.Length;
            })
        ];
        Sections.Sort((a, b) => a.Offset.CompareTo(b.Offset));

        foreach (var section in Sections) {
            // TODO decide if I want to shrink gaps between sections if a section gets smaller
            writer.BaseStream.Position = Math.Max(blockOffset + section.Offset, writer.BaseStream.Position);
            section.Write(writer);
        }
        var totalSize = writer.BaseStream.Position;

        writer.BaseStream.Position = 0;
        header.Write(writer, (uint)totalSize);

        writer.BaseStream.Position = blockOffset;
        writer.Write(BlockIdentifier.ToCharArray());
        writer.Write((uint)(totalSize - blockOffset));
        writer.Write(0); // Padding
        writer.Write((ushort)(textureDataSize >> 3));
        writer.Write(TextureInfoOffset);
        writer.Write(0); // Padding
        writer.Write(TextureDataOffset);
        writer.Write(0); // Padding
        writer.Write((ushort)(compressedTextureDataSize >> 3));
        writer.Write(TextureInfoOffset); // TODO assumes texture info and compressed texture info are at same offset
        writer.Write(0); // Padding
        writer.Write(CompressedTextureData1Offset);
        writer.Write(CompressedTextureData2Offset);
        writer.Write(0); // Padding
        writer.Write((ushort)(paletteDataSize >> 3));
        writer.Write(Unknown1);
        writer.Write(PaletteInfoOffset);
        writer.Write(PaletteDataOffset);
    }

    // Round to next multiple of 8, needed for cases where a value is stored without the lowest 3 bits
    private static int ToNext8(int value) {
        var threeLowestBits = value & 0b111;
        if (threeLowestBits != 0) {
            // Zero out those bits and round up
            value ^= threeLowestBits;
            value += 0b1000;
        }
        return value;
    }

    private int RecombinePaletteBlocks() {
        // Build the palette data block
        // We don't know palette sizes, so we make some assumptions here regarding replaced palettes
        var originalPaletteBlock = palettes.FirstOrDefault(p => !p.Replaced)?.PaletteData
            ?? throw new NotImplementedException("Haven't gotten around to handling the case where all palettes got replaced, go yell at the programmer");
        // Note that replaced palettes are trimmed to only contain the palette data for that palette
        byte[] newPaletteBlock = new byte[originalPaletteBlock.Length];
        int paletteDataShiftedBy = 0;
        int lastNonReplacedPalette = -1;
        var orderedPalettes = palettes.OrderBy(p => p.PaletteOffset).ToArray();
        for (int i = 0; i < orderedPalettes.Length; i++) {
            var palette = orderedPalettes[i];
            palette.PaletteOffset += paletteDataShiftedBy;
            if (palette.Replaced) {
                // Copy all the previous non-replaced palettes into the array in one block
                if (lastNonReplacedPalette >= 0) {
                    var fromPalette = orderedPalettes[lastNonReplacedPalette];
                    CopyToWithResize(
                        src: originalPaletteBlock[(fromPalette.PaletteOffset - paletteDataShiftedBy)..(palette.PaletteOffset - paletteDataShiftedBy)],
                        dest: ref newPaletteBlock,
                        destOffset: fromPalette.PaletteOffset
                    );
                    lastNonReplacedPalette = -1;
                }

                // Copy this palette in
                // We don't want to assume anything about this replace PaletteOffset, so just ensure it's 8-aligned
                palette.PaletteOffset = ToNext8(palette.PaletteOffset);
                CopyToWithResize(
                    src: palette.PaletteData,
                    dest: ref newPaletteBlock,
                    destOffset: palette.PaletteOffset
                );

                // If there's a next palette and we overshoot it, add to paletteDataShiftedBy
                var nextOffset = (i != orderedPalettes.Length - 1 ? orderedPalettes[i + 1].PaletteOffset : originalPaletteBlock.Length) + paletteDataShiftedBy;
                var neededEndPoint = ToNext8(palette.PaletteOffset + palette.PaletteData.Length);
                if (neededEndPoint > nextOffset) {
                    paletteDataShiftedBy += neededEndPoint - nextOffset;
                }
            } else if (lastNonReplacedPalette < 0) {
                lastNonReplacedPalette = i;
            }
        }
        // We might have some non-replaced palettes not yet copied in, do those now
        if (lastNonReplacedPalette >= 0) {
            var fromPalette = orderedPalettes[lastNonReplacedPalette];
            CopyToWithResize(
                src: originalPaletteBlock[(fromPalette.PaletteOffset - paletteDataShiftedBy)..],
                dest: ref newPaletteBlock,
                destOffset: fromPalette.PaletteOffset
            );
        }
        // While resizing we may have allocated too much space, so make sure not to include that
        var newPaletteBlockMem = newPaletteBlock.AsMemory(..(originalPaletteBlock.Length + paletteDataShiftedBy));
        foreach (var palette in palettes) {
            palette.Replaced = false;
            palette.PaletteData = newPaletteBlockMem;
        }

        return newPaletteBlockMem.Length;
    }

    private void CopyToWithResize(Memory<byte> src, ref byte[] dest, int destOffset) {
        var neededSpace = destOffset + src.Length;
        if (neededSpace > dest.Length) {
            Array.Resize(ref dest, Math.Max(dest.Length * 2, neededSpace));
        }
        src.CopyTo(dest.AsMemory(destOffset));
    }

    private void WriteInfoBlock(BinaryWriter writer, IInfoBlockEntry[] data, ushort entrySize) {
        // +4 for the info entry size and the info section size
        ushort infoSectionSize = (ushort)((entrySize * data.Length) + 4);

        writer.Write((byte)0);
        if (data.Length > byte.MaxValue) {
            throw new Exception($"Too much data to write to nsbtx info block: {data.Length}");
        }
        writer.Write((byte)data.Length);
        var sizeUpToInfoSection = 12 + 4 * data.Length;
        writer.Write((ushort)(sizeUpToInfoSection + infoSectionSize + 16 * data.Length)); // infoHeaderSize - size of the whole info block, names and all

        // Unknown subheader
        writer.Write((ushort)8);
        writer.Write((ushort)sizeUpToInfoSection);
        writer.Write(383);
        for (int i = 0; i < data.Length; i++) {
            writer.Write(data[i].UnknownSubheaderValue);
        }
        // End of unknown subheader
        // Size of info entry
        writer.Write(entrySize);
        writer.Write(infoSectionSize); // Size of data starting at entrySize and going to the end of the info blocks

        foreach (var dataItem in data) {
            dataItem.WriteInfo(writer);
        }
        foreach (var dataItem in data) {
            var name = dataItem.Name;
            if (name.Length > NameLength) {
                throw new Exception($"Name too long to serialize to nsbtx: {name}");
            }
            writer.Write(name.PadRight(NameLength, '\0').ToCharArray());
        }
    }

    private static (uint UnknownSubheaderValue, TInfo Info, string Name)[] ReadInfoBlock<TInfo>(BinaryReader reader, Func<BinaryReader, TInfo> readInfo, ushort entrySize) {
        if (reader.ReadByte() != 0) {
            throw new InvalidDataException("Expected dummy byte at start of info block, but was not 0");
        }
        var entryCount = reader.ReadByte();
        var infoHeaderSize = reader.ReadUInt16();

        // Subheader labeled as unknown
        var unknownSubheaderValue = reader.ReadUInt16();
        if (unknownSubheaderValue != 8) {
            throw new InvalidDataException("Unknown subheader value with a value that's not 8, requires further research");
        }
        // Offset of the info section from start of info block
        // Alternatively interpreted as a size of this unknown subheader, including the header bytes before it?
        var actualInfoOffset = reader.ReadUInt16();
        // As far as I know this is always 383
        var unknownConstant = reader.ReadUInt32();
        if (unknownConstant != 383) {
            throw new InvalidDataException("Unknown constant with a value that's not 383, requires further research");
        }
        var unknownEntries = new uint[entryCount];
        for (int i = 0; i < entryCount; i++) {
            unknownEntries[i] = reader.ReadUInt32();
        }
        // End of that subheader

        var infoEntrySize = reader.ReadUInt16();
        if (infoEntrySize != entrySize) {
            throw new InvalidDataException($"Info entries are expected to be {entrySize} bytes, but header says they are {infoEntrySize}");
        }
        var sectionSize = reader.ReadUInt16();
        var infos = new TInfo[entryCount];
        for (int i = 0; i < entryCount; i++) {
            infos[i] = readInfo(reader);
        }
        // Now come names, 16 bytes each and padded with null bytes
        var result = new (uint UnknownSubheaderValue, TInfo, string)[entryCount];
        for (int i = 0; i < entryCount; i++) {
            result[i] = (unknownEntries[i], infos[i], InterpretName(reader.ReadBytes(NameLength)));
        }

        return result;
    }

    private void WriteTextureData(BinaryWriter writer, int textureDataSize) {
        var startPos = writer.BaseStream.Position;
        foreach (var texture in textures) {
            if (texture.IsCompressed) continue;
            writer.BaseStream.Position = startPos + texture.TextureOffset;
            writer.Write(texture.Data);
        }
        writer.BaseStream.Position = startPos + textureDataSize;
    }

    private void WriteCompressedTextureData1(BinaryWriter writer, int compressedTextureDataSize) {
        var startPos = writer.BaseStream.Position;
        foreach (var texture in textures) {
            if (!texture.IsCompressed) continue;
            writer.BaseStream.Position = startPos + texture.TextureOffset;
            writer.Write(texture.Data);
        }
        writer.BaseStream.Position = startPos + compressedTextureDataSize;
    }

    private void WriteCompressedTextureData2(BinaryWriter writer, int compressedTextureDataSize) {
        var startPos = writer.BaseStream.Position;
        foreach (var texture in textures) {
            if (!texture.IsCompressed) continue;
            if (texture.CompressedData2 == null) {
                throw new Exception("Second block of compressed data should not be null for texture with compressed format");
            }
            writer.BaseStream.Position = startPos + texture.TextureOffset / 2;
            writer.Write(texture.CompressedData2);
        }
        writer.BaseStream.Position = startPos + compressedTextureDataSize / 2;
    }

    private static string InterpretName(byte[] nameBytes) {
        return Encoding.ASCII.GetString(nameBytes).TrimEnd('\0');
    }

    public Texture GetTexture(int index) {
        return textures[index];
    }

    public Texture? GetTexture(string name) {
        var index = Array.FindIndex(textures, t => t.Name == name);
        return index < 0 ? null : textures[index];
    }

    public void ReplaceTexture(string name, Texture newTexture) {
        var index = Array.FindIndex(textures, t => t.Name == name);
        if (index < 0) {
            throw new ArgumentException($"Texture \"{name}\" was not present in the nsbtx to replace");
        }

        newTexture = newTexture.Copy();
        // Try to put it in the same spot as it's replacing
        newTexture.TextureOffset = textures[index].TextureOffset;
        // TODO figure out what these are, instead of never changing them
        // When I tried overwriting with the new one's value it broke a bunch of textures in-game
        newTexture.UnknownSubheaderValue = textures[index].UnknownSubheaderValue;
        textures[index] = newTexture;
    }

    public Palette? GetPalette(string name) {
        var index = Array.FindIndex(palettes, t => t.Name == name);
        return index < 0 ? null : palettes[index];
    }

    // TODO it should be considered (or an option to consider) whether the texture even references all the colors in this palette
    // because otherwise we could just let the unused end of the palette contain the start of another palette's data (which it seems the existing files from the game are already doing)
    public void ReplacePalette(string name, Palette newPalette, byte textureFormat) {
        var index = Array.FindIndex(palettes, t => t.Name == name);
        if (index < 0) {
            throw new ArgumentException($"Palette \"{name}\" was not present in the nsbtx to replace");
        }

        var oldPalette = palettes[index];

        var paletteCopy = new Palette {
            // Might not fit here anymore, but we can try it anyway
            PaletteOffset = oldPalette.PaletteOffset,
            UnknownValue = newPalette.UnknownValue,
            Name = name,
            // TODO figure out what these are, instead of never changing them
            // When I tried overwriting with the new one's value it broke a bunch of textures in-game
            UnknownSubheaderValue = oldPalette.UnknownSubheaderValue,
            PaletteData = newPalette.PaletteData.Slice(newPalette.PaletteOffset, Palette.PaletteDataSize(textureFormat)),
            Replaced = true
        };

        palettes[index] = paletteCopy;
    }

    public class Texture : IInfoBlockEntry {
        private static readonly byte[] BitDepthsByFormat = [0, 8, 2, 4, 8, 2, 8, 16];
        // Mostly from PDSMS for consistency
        public static IReadOnlyDictionary<string, byte> FormatNameLookup = new Dictionary<string, byte> {
            { "A3I5", 1 },
            { "Palette 4", 2 },
            { "Palette 16", 3 },
            { "Palette 256", 4 },
            { "A5I3", 6 },
            { "Direct Color", 7 }
        };

        // After the initial reading, this is mostly a hint for the serializer that it might ignore
        public int TextureOffset;
        public ushort TextureParams;
        public uint UnknownValue;
        public string Name { get; set; }
        public uint UnknownSubheaderValue { get; set; }

        public byte[] Data;
        // If compressed there is a second data block of half the length
        public byte[]? CompressedData2;

        // No guarantees are made as to the position of dataReader when this returns
        public Texture(int textureOffset, ushort textureParams, uint unknownValue, uint unknownSubheaderValue, string name, BinaryReader dataReader, uint textureDataPos, bool compressedTextureDataAvailable, uint compressedTextureData1Pos, uint compressedTextureData2Pos) {
            TextureOffset = textureOffset;
            TextureParams = textureParams;
            UnknownValue = unknownValue;
            Name = name;
            UnknownSubheaderValue = unknownSubheaderValue;

            if (IsCompressed) {
                if (!compressedTextureDataAvailable) {
                    throw new InvalidDataException("Compressed texture found, but compressed texture data size is 0");
                }
                dataReader.BaseStream.Position = compressedTextureData1Pos + textureOffset;
                Data = dataReader.ReadBytes(DataSize);
                dataReader.BaseStream.Position = compressedTextureData2Pos + textureOffset / 2;
                CompressedData2 = dataReader.ReadBytes(DataSize / 2);
            } else {
                dataReader.BaseStream.Position = textureDataPos + textureOffset;
                Data = dataReader.ReadBytes(DataSize);
            }
        }

        private Texture() { }

        public bool RepeatS => (TextureParams & 1) != 0;
        public bool RepeatT => (TextureParams & (1 << 1)) != 0;
        public bool MirrorS => (TextureParams & (1 << 2)) != 0;
        public bool MirrorT => (TextureParams & (1 << 3)) != 0;
        public ushort Width => (ushort)(8 << ((TextureParams >> 4) & 0b111));
        public ushort Height => (ushort)(8 << ((TextureParams >> 7) & 0b111));
        public byte Format => (byte)((TextureParams >> 10) & 0b111);
        public bool IsColor0Transparent => (TextureParams & (1 << 13)) != 0;
        public byte TexCoordTransformMode => (byte)(TextureParams >>> 14);
        public bool IsCompressed => Format == 5; // TODO constant for this

        public int DataSize => Width * Height * BitDepthsByFormat[Format] / 8;

        public void WriteInfo(BinaryWriter writer) {
            writer.Write((ushort)(TextureOffset >> 3));
            writer.Write(TextureParams);
            writer.Write(UnknownValue);
        }

        public Texture Copy() {
            return new Texture {
                TextureOffset = TextureOffset,
                TextureParams = TextureParams,
                UnknownValue = UnknownValue,
                Name = Name,
                UnknownSubheaderValue = UnknownSubheaderValue,
                Data = Data.ToArray(),
                CompressedData2 = CompressedData2?.ToArray()
            };
        }
    }

    public class Palette : IInfoBlockEntry {
        public required int PaletteOffset;
        public required ushort UnknownValue { get; set; }
        public required string Name { get; set; }
        public required uint UnknownSubheaderValue { get; set; }
        // The entire palette data block, not specifically the portion for this palette
        public required Memory<byte> PaletteData;
        // If this palette has been swapped out from the others in this texture, be aware the PaletteData will be shortened to only the amount for this palette
        internal bool Replaced = false;

        internal static int PaletteDataSize(byte textureFormat) {
            // All textures have 16 bits for the color in the palette
            return 2 * textureFormat switch {
                1 => 1 << 5, // 5 bit selector + 3 bit alpha
                2 => 1 << 2, // 2 bit selector (with 0 being transparency if flag set)
                3 => 1 << 4, // 4 bit selector (with 0 being transparency if flag set)
                4 => 1 << 8, // 8 bit selector (with 0 being transparency if flag set)
                5 => throw new NotImplementedException("Compressed textures (format 5) are not yet implemented for getting palette data size"),
                6 => 1 << 3, // 3 bit selector + 5 bit alpha
                7 => 0, // No palette, holds 16 bit colors directly in texture
                _ => throw new ArgumentException($"Texture format {textureFormat} is not a real texture format")
            };
        }

        public void WriteInfo(BinaryWriter writer) {
            writer.Write((ushort)(PaletteOffset >> 3));
            writer.Write(UnknownValue);
        }
    }
}

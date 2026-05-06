#include "std/ptr.pat"
#include "std/io.pat"

struct NitroFileHeader {
    u8 FileIdentifer[4];
    u16 ByteOrder;
    u16 Version;
    u32 FileSize;
    u16 HeaderSize;
    u16 BlockCount;
    u32 BlockOffsets[BlockCount];
};

fn bitshift3(u16 val) {
    return val << 3;
};

struct TextureInfo {
    u16 Offset [[transform("bitshift3")]];
    u16 Params;
    u32 _unknown;
    u8 TextureDataStart @ TextureDataBlock + Offset;
};

struct PaletteInfo {
    u16 Offset [[transform("bitshift3")]];
    u16 _unknown;
};

struct Name {
 char Name[16];
};

struct InfoBlock<TInfoEntry> {
    u8 _zeroBute;
    u8 EntryCount;
    u16 InfoHeaderSize;
    u16 _unknown1;
    u16 _unknown2; // Theorized to be offset (from start of info block) of the info section
    u32 _unknown3;
    u32 _unknownEntries[EntryCount];
    u16 InfoEntrySize;
    u16 SectionSize;
    TInfoEntry Info[EntryCount];
    Name Names[EntryCount];
};

u32 TextureDataBlock;
struct Tex0Section {
    u8 BlockIdentifier[4];
    u32 BlockSize;
    u32 _padding1;
    u16 TextureDataSize [[transform("bitshift3")]];
    u16 TextureInfoOffset;
    u32 _padding2;
    u32 TextureDataOffset;
    TextureDataBlock = addressof(BlockIdentifier) + TextureDataOffset;
    u32 _padding3;
    u16 CompressedTextureDataSize [[transform("bitshift3")]];
    u16 CompressedTextureInfoOffset;
    u32 _padding4;
    u32 CompressedTextureData1Offset;
    u32 CompressedTextureData2Offset;
    u32 _padding5;
    u16 PaletteDataSize [[transform("bitshift3")]];
    u16 _padding6;
    u32 PaletteInfoOffset;
    u32 PaletteDataOffset;
    
    InfoBlock<TextureInfo> TextureInfoBlocks
        @ addressof(BlockIdentifier) + TextureInfoOffset;
        
    InfoBlock<PaletteInfo> PaletteInfoBlocks
        @ addressof(BlockIdentifier) + PaletteInfoOffset;

    u8 PaletteDataBlock[PaletteDataSize]
        @ addressof(BlockIdentifier) + PaletteDataOffset;
};

struct Nsbtx {
    NitroFileHeader Header;
    Tex0Section Tex0 @ Header.BlockOffsets[0];
};

Nsbtx Nsbtx @ 0x0000;
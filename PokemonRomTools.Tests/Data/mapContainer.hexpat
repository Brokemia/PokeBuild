struct MapContainer {
    char Type[2];
    u16 BlockCount;
    u32 ModelOffset;
    if (Type != "NG") {
        u32 Permission1Offset;
    }
    if (Type == "GC") {
        u32 Permission2Offset;
    }
    u32 BuildingsOffset;
    u32 FileSize;
    
    // Just in case the Model doesn't start right after the header
    padding[ModelOffset - (8 + BlockCount * 4)];
    
    u8 Model[(Type == "NG" ? BuildingsOffset : Permission1Offset) - ModelOffset];
    if (Type != "NG") {
        u8 Permission1[(Type == "GC" ? Permission2Offset : BuildingsOffset) - Permission1Offset];
    }
    if (Type == "GC") {
        u8 Permission2[BuildingsOffset - Permission2Offset];
    }
    u8 Buildings[FileSize - BuildingsOffset];
};

MapContainer mapContainer @ 0x0000;
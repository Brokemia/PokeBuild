bitfield AreaHeader {
    u16 Buildings;
    u16 AreaId;
    u8 SrtAnimations;
    u8 PatternAnimations;
    u8 ExteriorFlag;
    u8 Lights;
    u8 Outlines;
    u8 ActorMaterials;
};

AreaHeader Areas[409] @ 0x0000;
bitfield ZoneHeader {
    u8 MapType;
    u8 NpcInfoCache;
    u16 Area;
    u16 Matrix;
    u16 Scripts;
    u16 LevelScripts;
    u16 Text;
    u16 SpringMusic;
    u16 SummerMusic;
    u16 AutumnMusic;
    u16 WinterMusic;
    signed Encounters : 13;
    unknown : 3; // Unknown 1 in CTRMap
    u16 Entities;
    u16 ParentZoneId;
    //
    LocationNameId : 10;
    DisplayType: 6;
    //
    Weather : 6;
    // 0 is Z += 0.075
    // 1 is Z += 0.121
    ObjectProjMatrix : 1;
    unknown2 : 1;
    //
    unknown3 : 1;
    Camera : 7;
    //
    MapTransition : 5;
    BattleBg : 5;
    bool AllowBiking : 1;
    bool AllowRunning : 1;
    bool AllowEscapeRope : 1;
    bool AllowFlying : 1;
    bool AllowCyclingSurfingBgm : 1;
    bool AllowEntralinkWarp : 1;
    //
    u16 CamBoundaries;
    //
    NameIcon : 13;
    DifficultyLevel : 3;
    //
    u32 FlyLandingPointX;
    u32 FlyLandingPointY;
    u32 FlyLandingPointZ;
};

ZoneHeader Zones[615] @ 0x0000;
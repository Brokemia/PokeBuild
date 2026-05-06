namespace PokemonRomTools;

public class ZoneData {
    public const byte DataSize = 48;

    public byte MapType;
    public byte NpcInfoCache;
    public ushort Area;
    public ushort Matrix;
    public ushort Scripts;
    public ushort LevelScripts;
    public ushort Text;
    public ushort SpringMusic;
    public ushort SummerMusic;
    public ushort AutumnMusic;
    public ushort WinterMusic;
    public short Encounters; // 13 bits
    public byte Unknown1; // 3 bits
    public ushort Entities;
    public ushort ParentZoneId;
    public ushort LocationNameId; // 10 bits
    public byte DisplayType; // 6 bits
    public byte Weather; // 6 bits
    public byte ObjectProjMatrix; // 1 bit?
    public byte Unknown2; // 1 bit?
    public byte Unknown3; // 1 bit?
    public byte Camera; // 7 bits
    public byte MapTransition; // 5 bits
    public byte BattleBg; // 5 bits
    public bool AllowBiking;
    public bool AllowRunning;
    public bool AllowEscapeRope;
    public bool AllowFlying;
    public bool AllowCyclingSurfingBgm;
    public bool AllowEntralinkWarp;
    public ushort CamBounderies;
    public ushort NameIcon; // 13 bits
    public byte DifficultyLevel; // 3 bits
    public uint FlyLandingPointX;
    public uint FlyLandingPointY;
    public uint FlyLandingPointZ;

    public ZoneData() { }
    public ZoneData(BinaryReader reader) {
        MapType = reader.ReadByte();
        NpcInfoCache = reader.ReadByte();
        Area = reader.ReadUInt16();
        Matrix = reader.ReadUInt16();
        Scripts = reader.ReadUInt16();
        LevelScripts = reader.ReadUInt16();
        Text = reader.ReadUInt16();
        SpringMusic = reader.ReadUInt16();
        SummerMusic = reader.ReadUInt16();
        AutumnMusic = reader.ReadUInt16();
        WinterMusic = reader.ReadUInt16();

        var encountersAndUnknown1 = reader.ReadInt16();
        Encounters = (short)((short)(encountersAndUnknown1 << 3) >> 3);
        Unknown1 = (byte)(encountersAndUnknown1 >>> 13);

        Entities = reader.ReadUInt16();
        ParentZoneId = reader.ReadUInt16();

        var locationNameIdAndDisplayType = reader.ReadUInt16();
        LocationNameId = (ushort)(locationNameIdAndDisplayType & 0x3FF);
        DisplayType = (byte)(locationNameIdAndDisplayType >>> 10);

        var weatherAndOther = reader.ReadByte();
        Weather = (byte)(weatherAndOther & 0x3F);
        ObjectProjMatrix = (byte)((weatherAndOther >> 6) & 1);
        Unknown2 = (byte)((weatherAndOther >> 7) & 1);

        var unknown3AndCamera = reader.ReadByte();
        Unknown3 = (byte)(unknown3AndCamera & 1);
        Camera = (byte)(unknown3AndCamera >>> 1);

        var transitionAndBgAndFlags = reader.ReadUInt16();
        MapTransition = (byte)(transitionAndBgAndFlags & 0x1F);
        BattleBg = (byte)((transitionAndBgAndFlags >> 5) & 0x1F);
        AllowBiking = ((transitionAndBgAndFlags >> 10) & 1) == 1;
        AllowRunning = ((transitionAndBgAndFlags >> 11) & 1) == 1;
        AllowEscapeRope = ((transitionAndBgAndFlags >> 12) & 1) == 1;
        AllowFlying = ((transitionAndBgAndFlags >> 13) & 1) == 1;
        AllowCyclingSurfingBgm = ((transitionAndBgAndFlags >> 14) & 1) == 1;
        AllowEntralinkWarp = ((transitionAndBgAndFlags >> 15) & 1) == 1;

        CamBounderies = reader.ReadUInt16();

        var nameIconAndDifficultyLevel = reader.ReadUInt16();
        NameIcon = (ushort)(nameIconAndDifficultyLevel & 0x1FFF);
        DifficultyLevel = (byte)(nameIconAndDifficultyLevel >>> 13);

        FlyLandingPointX = reader.ReadUInt32();
        FlyLandingPointY = reader.ReadUInt32();
        FlyLandingPointZ = reader.ReadUInt32();
    }

    public void WriteData(BinaryWriter writer) {
        writer.Write(MapType);
        writer.Write(NpcInfoCache);
        writer.Write(Area);
        writer.Write(Matrix);
        writer.Write(Scripts);
        writer.Write(LevelScripts);
        writer.Write(Text);
        writer.Write(SpringMusic);
        writer.Write(SummerMusic);
        writer.Write(AutumnMusic);
        writer.Write(WinterMusic);
        writer.Write((ushort)((Encounters & 0x1FFF) | (Unknown1 << 13)));
        writer.Write(Entities);
        writer.Write(ParentZoneId);
        writer.Write((ushort)((LocationNameId & 0x3FF) | (DisplayType << 10)));
        writer.Write((byte)((Weather & 0x3F) | ((ObjectProjMatrix & 1) << 6) | ((Unknown2 & 1) << 7)));
        writer.Write((byte)((Camera << 1) | (Unknown3 & 1)));
        writer.Write((ushort)((MapTransition & 0x1F)
            | ((BattleBg & 0x1F) << 5)
            | (AllowBiking ? 1 << 10 : 0)
            | (AllowRunning ? 1 << 11 : 0)
            | (AllowEscapeRope ? 1 << 12 : 0)
            | (AllowFlying ? 1 << 13 : 0)
            | (AllowCyclingSurfingBgm ? 1 << 14 : 0)
            | (AllowEntralinkWarp ? 1 << 15 : 0)));
        writer.Write(CamBounderies);
        writer.Write((ushort)((NameIcon & 0x1FFF) | (DifficultyLevel << 13)));
        writer.Write(FlyLandingPointX);
        writer.Write(FlyLandingPointY);
        writer.Write(FlyLandingPointZ);
    }
}

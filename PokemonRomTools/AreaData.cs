namespace PokemonRomTools;

public class AreaData {
    public const byte DataSize = 10;

    public ushort Buildings;
    public ushort Textures;
    public byte SrtAnimations;
    public byte PatternAnimations;
    public byte ExteriorFlag;
    public byte Lights;
    public byte Outlines;
    public byte ActorMaterials;

    public AreaData() { }

    public AreaData(BinaryReader reader) {
        Buildings = reader.ReadUInt16();
        Textures = reader.ReadUInt16();
        SrtAnimations = reader.ReadByte();
        PatternAnimations = reader.ReadByte();
        ExteriorFlag = reader.ReadByte();
        Lights = reader.ReadByte();
        Outlines = reader.ReadByte();
        ActorMaterials = reader.ReadByte();
    }

    public void WriteData(BinaryWriter writer) {
        writer.Write(Buildings);
        writer.Write(Textures);
        writer.Write(SrtAnimations);
        writer.Write(PatternAnimations);
        writer.Write(ExteriorFlag);
        writer.Write(Lights);
        writer.Write(Outlines);
        writer.Write(ActorMaterials);
    }
}

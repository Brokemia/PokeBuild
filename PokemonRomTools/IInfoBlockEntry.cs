namespace PokemonRomTools;

internal interface IInfoBlockEntry {
    string Name { get; }
    uint UnknownSubheaderValue { get; }

    void WriteInfo(BinaryWriter writer);
}

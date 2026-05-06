using Tommy;

namespace PokeBuild.Export;

internal class ExportManager {
    private readonly Dictionary<string, IBuildExporter> exportOptions = new() {
        { "rom", new RomExporter() },
        { "ctrmap", new CtrMapProjectExporter() }
    };

    public void Export(TomlTable exportTable, BuildState state) {
        state.TilesetManager.WriteChangesToRom(state);
        state.MapManager.WriteChangesToRom(state);

        foreach (var key in exportTable.Keys) {
            if (!exportOptions.TryGetValue(key, out var exporter)) {
                throw new InvalidDataException($"Export method \"{key}\" does not exist");
            }
            exporter.Export(exportTable[key].AsTable, state.Rom);
        }
    }
}

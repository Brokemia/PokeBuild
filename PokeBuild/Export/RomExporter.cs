using Tommy;

namespace PokeBuild.Export;

internal class RomExporter : IBuildExporter {
    public void Export(TomlTable config, LoadedRom rom) {
        // TODO Rom exporting doesn't work super well
        rom.Serialize(config["path"]);
    }
}

using Tommy;

namespace PokeBuild.Export;

internal interface IBuildExporter {
    void Export(TomlTable config, LoadedRom rom);
}

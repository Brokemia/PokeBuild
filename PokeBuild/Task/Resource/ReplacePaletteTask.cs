using PokemonRomTools;
using Tommy;

namespace PokeBuild.Task.Resource;

internal class ReplacePaletteTask : IBuildResourceTask<Nsbtx> {
    public Nsbtx ExecuteTaskOnResource(TomlTable configTable, BuildState state, Nsbtx resource) {
        var sourceNsbtx = new Nsbtx(new MemoryStream(state.Workspace.ReadFile(configTable["from_nsbtx"])));
        var sourcePalName = configTable["source_name"].ToString() ?? "";
        var sourcePal = sourceNsbtx.GetPalette(configTable["source_name"].ToString() ?? "");
        if (sourcePal == null) {
            throw new Exception($"Source palette \"{sourcePalName}\" was not found in the nsbtx file");
        }
        var imageFormatName = configTable.TryGetNode("texture_format", out var formatName) ? formatName : null;
        byte imageFormat;
        if (imageFormatName != null) {
            imageFormat = Nsbtx.Texture.FormatNameLookup.TryGetValue(imageFormatName, out imageFormat)
                ? imageFormat
                : throw new Exception($"Texture format \"{imageFormatName}\" is unknown");
        } else {
            imageFormat = resource.GetTexture(configTable["for_dest_texture"].ToString() ?? "")?.Format
                ?? throw new Exception("Value of \"for_dest_texture\" must correspond to a texture in the destination nsbtx");
        }
        resource.ReplacePalette(configTable["dest_name"], sourcePal, imageFormat);
        return resource;
    }
}

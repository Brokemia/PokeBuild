using PokemonRomTools;
using Tommy;

namespace PokeBuild.Task.Resource;

internal class ReplaceTextureTask : IBuildResourceTask<Nsbtx> {
    public Nsbtx ExecuteTaskOnResource(TomlTable configTable, BuildState state, Nsbtx resource) {
        var sourceNsbtx = new Nsbtx(new MemoryStream(state.Workspace.ReadFile(configTable["from_nsbtx"])));
        var sourceTexName = configTable["source_name"].ToString() ?? "";
        var sourceTex = sourceNsbtx.GetTexture(configTable["source_name"].ToString() ?? "");
        if (sourceTex == null) {
            throw new Exception($"Source texture \"{sourceTexName}\" was not found in the nsbtx file");
        }
        resource.ReplaceTexture(configTable["dest_name"], sourceTex);
        return resource;
    }
}

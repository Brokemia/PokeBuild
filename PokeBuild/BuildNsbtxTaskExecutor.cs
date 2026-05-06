using PokeBuild.Task.Resource;
using PokemonRomTools;

namespace PokeBuild;

internal class BuildNsbtxTaskExecutor : BuildResourceTaskExecutor<Nsbtx> {
    private readonly Dictionary<string, IBuildResourceTask<Nsbtx>> tasks = new() {
        { "replace_texture", new ReplaceTextureTask() },
        { "replace_palette", new ReplacePaletteTask() }
    };
    protected override Dictionary<string, IBuildResourceTask<Nsbtx>> GetTasks() => tasks;
}

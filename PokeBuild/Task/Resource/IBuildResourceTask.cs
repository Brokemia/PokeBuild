using Tommy;

namespace PokeBuild.Task.Resource;

public interface IBuildResourceTask<TResource> {
    public TResource ExecuteTaskOnResource(TomlTable configTable, BuildState state, TResource resource);
}

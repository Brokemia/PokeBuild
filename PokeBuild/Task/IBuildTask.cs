using Tommy;

namespace PokeBuild.Task;

public interface IBuildTask {
    public void ExecuteTask(TomlTable configTable, BuildState state);
}

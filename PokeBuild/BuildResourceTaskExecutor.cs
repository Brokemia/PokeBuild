using PokeBuild.Task.Resource;
using Tommy;

namespace PokeBuild;

internal abstract class BuildResourceTaskExecutor<TResource> {
    protected abstract Dictionary<string, IBuildResourceTask<TResource>> GetTasks();

    public TResource ExecuteTaskList(TomlArray taskConfigs, BuildState state, TResource resource) {
        var tasks = GetTasks();
        foreach (TomlNode task in taskConfigs) {
            resource = tasks[task["operation"]].ExecuteTaskOnResource(task.AsTable, state, resource);
        }
        return resource;
    }
}

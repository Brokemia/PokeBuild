using PokeBuild.Task;
using Tommy;

namespace PokeBuild;

internal class BuildTaskExecutor {
    public static Dictionary<string, IBuildTask> tasks = new() {
        { "extract_from_narc", new ExtractFromNarcTask() },
        { "print_unused_areas", new PrintUnusedAreasTask() }
    };

    public void ExecuteTaskList(TomlArray taskConfigs, BuildState state) {
        foreach (TomlNode task in taskConfigs) {
            tasks[task["operation"]].ExecuteTask(task.AsTable, state);
        }
    }
}

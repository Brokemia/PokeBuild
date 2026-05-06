using NitroSharp.Formats.NARC;
using Tommy;

namespace PokeBuild.Task;

public class ExtractFromNarcTask : IBuildTask {
    public void ExecuteTask(TomlTable configTable, BuildState state) {
        string narcPath = configTable["narc_path"];
        var narc = new NARC(state.Rom.GetRomFileData(narcPath.Split('/')).ToArray());
        var fileData = narc.FAT.Entries[configTable["file_index"]].Buffer;

        state.Workspace.WriteFile(configTable["save_as"], fileData);
    }
}

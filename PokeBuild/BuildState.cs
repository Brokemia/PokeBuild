namespace PokeBuild;

public class BuildState(string pdsmsBuildPath, string pdsmsProjectPath) {
    public required LoadedRom Rom;

    public required IWorkspace Workspace;

    public required TilesetManager TilesetManager;

    public required MapManager MapManager;

    public ReadOnlyDirectory PdsmsBuild = new(pdsmsBuildPath);
    public ReadOnlyDirectory PdsmsProject = new(pdsmsProjectPath);
}

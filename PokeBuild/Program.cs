using NitroSharp.IO;
using PokeBuild;
using PokeBuild.Export;
using Tommy;

//const string RomPath = @"<path>";
//Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

//var romReader = new RomReader();

//using var stream = new FileStream(RomPath, FileMode.Open);
//var rom = romReader.LoadRom(stream);
//stream.Dispose();

//var romWriter = new RomWriter();
//romWriter.WriteRom(new MemoryStream(), rom);

//Console.WriteLine(rom.Header.GameTitle);


//rom.Serialize(RomPath + ".2");

if (args.Length != 1) {
    Console.Error.WriteLine("Expected exactly one argument but got " + args.Length);
    return;
}

var BuildFilePath = args[0];
using var buildFileReader = File.OpenText(BuildFilePath);
var buildFile = TOML.Parse(buildFileReader);

// Paths in the build file are relative to the file itself
Directory.SetCurrentDirectory(Path.GetDirectoryName(BuildFilePath));
var romPath = buildFile["rom_path"];
var rom = new SRL(romPath);

var buildState = new BuildState(buildFile["pdsms_build_path"], buildFile["pdsms_project_path"]) {
    Rom = new LoadedRom(rom),
    Workspace = new InMemoryWorkspace(),
    TilesetManager = new TilesetManager(),
    MapManager = new MapManager()
};

var taskExecutor = new BuildTaskExecutor();
taskExecutor.ExecuteTaskList(buildFile["prebuild"].AsArray, buildState);

buildState.TilesetManager.LoadTilesets(buildFile["tilesets"].AsTable, buildState);

buildState.MapManager.LoadMaps(buildFile["maps"].AsTable, buildState);
buildState.MapManager.LoadAreas(buildFile["areas"].AsTable, buildState);
buildState.MapManager.LoadZones(buildFile["zones"].AsTable, buildState);

var exportManager = new ExportManager();
exportManager.Export(buildFile["export"].AsTable, buildState);

Console.WriteLine("Finished building!");

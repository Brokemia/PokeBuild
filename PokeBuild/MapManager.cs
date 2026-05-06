using NitroSharp.Formats.NARC;
using PokemonRomTools;
using System.Text.RegularExpressions;
using Tommy;

namespace PokeBuild;

public partial class MapManager {
    private const string FieldCopyById = "copy_by_id";
    public static readonly string[] ZoneDataPath = ["a", "0", "1", "2"];
    public static readonly string[] AreaDataPath = ["a", "0", "1", "3"];
    private static readonly string[] MapContainerPath = ["a", "0", "0", "8"];
    private static readonly string[] MatrixPath = ["a", "0", "0", "9"];

    [GeneratedRegex(@"_(\d\d)_(\d\d).nsbmd", RegexOptions.IgnoreCase)]
    private static partial Regex GetMapModelCoordsRegex();

    private readonly Dictionary<string, StagedZoneData> zones = [];
    private readonly Dictionary<string, StagedAreaData> areas = [];
    private readonly Dictionary<string, MapData> maps = [];

    private readonly Dictionary<string, ushort> areaIdLookup = [];
    private readonly Dictionary<string, ushort> mapIdLookup = [];
    private readonly Dictionary<string, ushort> zoneIdLookup = [];

    public void LoadMaps(TomlTable mapConfigs, BuildState state) {
        maps.Clear();
        var coordsRegex = GetMapModelCoordsRegex();

        foreach (var mapName in mapConfigs.Keys) {
            var config = mapConfigs[mapName];
            string nsbmdName = config["nsbmd_name"];
            int width = 0;
            int height = 0;
            List<(int, int, MapContainer)> containerCoords = [];
            foreach (var fileName in state.PdsmsBuild.GetFiles()) {
                if (!fileName.StartsWith(nsbmdName)) {
                    continue;
                }
                var coordsMatch = coordsRegex.Match(fileName[nsbmdName.Length..]);
                if (!coordsMatch.Success) {
                    continue;
                }
                var x = coordsMatch.Groups[1].ValueSpan;
                var y = coordsMatch.Groups[2].ValueSpan;

                byte[] nsbmdData = state.PdsmsBuild.ReadAllBytes(fileName);
                byte[]? perData = ReadDataIfPresent(state.PdsmsProject, $"{config["per_name"]}_{x}_{y}.per");
                byte[]? per2Data = ReadDataIfPresent(state.PdsmsProject, $"{config["per2_name"]}_{x}_{y}.per");
                byte[]? bldData = ReadDataIfPresent(state.PdsmsProject, $"{config["bld_name"]}_{x}_{y}.bld");

                var mapContainer = new MapContainer {
                    Model = nsbmdData,
                    Permissions1 = perData,
                    Permissions2 = per2Data,
                    Buildings = bldData
                };
                var xInt = int.Parse(x);
                var yInt = int.Parse(y);

                if (xInt >= width) {
                    width = xInt + 1;
                }
                if (yInt >= height) {
                    height = yInt + 1;
                }

                containerCoords.Add((xInt, yInt, mapContainer));
            }

            var mapContainers = new MapContainer[height, width];
            foreach (var (x, y, map) in containerCoords) {
                mapContainers[y, x] = map;
            }

            maps[mapName] = new MapData {
                MapContainers = mapContainers
            };
        }
    }

    private byte[]? ReadDataIfPresent(ReadOnlyDirectory dir, string fileName) {
        if (dir.HasFile(fileName)) {
            return dir.ReadAllBytes(fileName);
        }
        return null;
    }

    public void LoadAreas(TomlTable areaConfigs, BuildState state) {
        areas.Clear();
        var areaDataStream = new MemoryStream(state.Rom.GetRomFileData(AreaDataPath).ToArray(), false);
        var areaDataReader = new BinaryReader(areaDataStream);

        foreach (var areaName in areaConfigs.Keys) {
            var config = areaConfigs[areaName];

            StagedAreaData? areaData;
            if (config.TryGetNode(FieldCopyById, out var fromVanillaNode)) {
                var fromVanillaId = fromVanillaNode.AsInteger.Value;

                areaDataReader.BaseStream.Position = fromVanillaId * AreaData.DataSize;
                areaData = new StagedAreaData(new AreaData(areaDataReader));
            } else {
                areaData = new StagedAreaData(new AreaData());
            }

            if (config.TryGetNode("textures", out var texturesNode)) {
                areaData.TextureName = texturesNode.AsString;
            }

            if (config.TryGetNode("replace", out var replaceNode)) {
                areaData.ReplaceArea = (ushort)replaceNode.AsInteger.Value;
            }

            areas[areaName] = areaData;
        }
    }

    public void LoadZones(TomlTable zoneConfigs, BuildState state) {
        zones.Clear();
        var zoneDataNarc = new NARC(state.Rom.GetRomFileData(ZoneDataPath).ToArray());
        // Contains only a single file
        var zoneDataStream = new MemoryStream(zoneDataNarc.FAT.Entries[0].Buffer, false);
        var zoneDataReader = new BinaryReader(zoneDataStream);

        foreach (var zoneName in zoneConfigs.Keys) {
            var config = zoneConfigs[zoneName];

            StagedZoneData? zoneData;
            if (config.TryGetNode(FieldCopyById, out var fromVanillaNode)) {
                var fromVanillaId = fromVanillaNode.AsInteger.Value;

                zoneDataReader.BaseStream.Position = fromVanillaId * ZoneData.DataSize;
                zoneData = new StagedZoneData(new ZoneData(zoneDataReader));
            } else {
                zoneData = new StagedZoneData(new ZoneData());
            }

            if (config.TryGetNode("area", out var areaNode)) {
                zoneData.AreaName = areaNode.AsString;
            }

            if (config.TryGetNode("map", out var mapNode)) {
                zoneData.MapName = mapNode.AsString;
            }

            zones[zoneName] = zoneData;
        }
    }

    public void WriteChangesToRom(BuildState state) {
        WriteAreasToRom(state);
        WriteMapsToRom(state);
        WriteZonesToRom(state);
    }

    // TODO generalize these as some kind of "IDable resource"
    private void WriteAreasToRom(BuildState state) {
        if (areas.Count == 0) return;

        var originalData = state.Rom.GetRomFileData(AreaDataPath);

        var areasToAdd = areas.Where(a => a.Value.ReplaceArea == null).ToList();
        var areasToReplace = areas.Where(a => a.Value.ReplaceArea != null).ToList();

        var newData = new byte[originalData.Length + AreaData.DataSize * areasToAdd.Count];
        originalData.CopyTo(newData);

        var fileStream = new MemoryStream(newData);
        var writer = new BinaryWriter(fileStream);
        

        if (originalData.Length % AreaData.DataSize != 0) {
            throw new InvalidDataException("Length of area data file was not a multiple of the size of the area data. The file may be corrupted or invalid.");
        }
        ushort nextId = (ushort)(originalData.Length / AreaData.DataSize);

        foreach (var areaKvp in areasToReplace) {
            var replaceArea = areaKvp.Value.ReplaceArea!.Value;
            if (replaceArea < 0 || replaceArea >= nextId) {
                throw new InvalidDataException($"Area \"{areaKvp.Key}\" is trying to replace area {replaceArea}, which is outside the range of existing areas");
            }
            fileStream.Seek(replaceArea * AreaData.DataSize, SeekOrigin.Begin);
            areaKvp.Value.WriteData(writer, state);
            areaIdLookup[areaKvp.Key] = replaceArea;
        }

        fileStream.Seek(originalData.Length, SeekOrigin.Begin);
        foreach (var areaKvp in areasToAdd) {
            areaKvp.Value.WriteData(writer, state);
            areaIdLookup[areaKvp.Key] = nextId;
        }

        state.Rom.UpdateRomFileData(AreaDataPath, newData);
        areas.Clear();
    }

    private void WriteMapsToRom(BuildState state) {
        if (maps.Count == 0) return;

        var mapContainerNarc = new NARC(state.Rom.GetRomFileData(MapContainerPath).ToArray());
        var mapMatrixNarc = new NARC(state.Rom.GetRomFileData(MatrixPath).ToArray());

        uint nextMapContainerId = (uint)mapContainerNarc.FAT.Entries.Count;
        ushort nextMapMatrixId = (ushort)mapMatrixNarc.FAT.Entries.Count;
        foreach (var mapKvp in maps) {
            var mapContainers = mapKvp.Value.MapContainers;
            // Put each map container in the rom and construct a matrix with their IDs
            var width = mapContainers.GetLength(0);
            var height = mapContainers.GetLength(1);
            var matrix = new MapMatrix(width, height);
            MemoryStream memoryStream;
            for (int x = 0; x < width; x++) {
                for (int y = 0; y < height; y++) {
                    memoryStream = new MemoryStream();
                    mapContainers[x, y].Serialize(memoryStream);
                    mapContainerNarc.FAT.Entries.Add(new FATBEntry(memoryStream.ToArray()));
                    matrix.MapContainerMatrix[x, y] = nextMapContainerId;
                    nextMapContainerId++;
                }
            }

            // Now write the filled in matrix to the ROM as well
            memoryStream = new MemoryStream();
            matrix.Write(memoryStream);
            mapMatrixNarc.FAT.Entries.Add(new FATBEntry(memoryStream.ToArray()));
            mapIdLookup[mapKvp.Key] = nextMapMatrixId;
            nextMapMatrixId++;
        }

        state.Rom.UpdateRomFileData(MapContainerPath, mapContainerNarc.Serialize());
        state.Rom.UpdateRomFileData(MatrixPath, mapMatrixNarc.Serialize());
        maps.Clear();
    }

    private void WriteZonesToRom(BuildState state) {
        if (zones.Count == 0) return;

        var zoneNarc = new NARC(state.Rom.GetRomFileData(ZoneDataPath).ToArray());
        if (zoneNarc.FAT.Entries.Count != 1) {
            throw new InvalidDataException($"Expected zone data NARC to only have one file in it but there are {zoneNarc.FAT.Entries.Count}");
        }
        var originalData = zoneNarc.FAT.Entries[0].Buffer;
        var newData = new byte[originalData.Length + ZoneData.DataSize * zones.Count];
        originalData.CopyTo(newData);

        var fileStream = new MemoryStream(newData);
        var writer = new BinaryWriter(fileStream);
        fileStream.Seek(originalData.Length, SeekOrigin.Begin);

        if (originalData.Length % ZoneData.DataSize != 0) {
            throw new InvalidDataException("Length of zone data file was not a multiple of the size of the zone data. The file may be corrupted or invalid.");
        }
        ushort nextId = (ushort)(originalData.Length / ZoneData.DataSize);
        foreach (var zoneKvp in zones) {
            zoneKvp.Value.WriteData(writer, state);
            zoneIdLookup[zoneKvp.Key] = nextId;
        }

        zoneNarc.FAT.Entries[0].Buffer = newData;
        state.Rom.UpdateRomFileData(ZoneDataPath, zoneNarc.Serialize());
        zones.Clear();
    }

    public ushort GetAreaId(string areaName) {
        if (areaIdLookup.TryGetValue(areaName, out var areaId)) {
            return areaId;
        }
        // Error handling follows
        if (areas.ContainsKey(areaName)) {
            throw new InvalidOperationException($"The area data \"{areaName}\" exists but has not yet been written to the ROM. Make sure you've called {nameof(WriteChangesToRom)} first.");
        }
        throw new ArgumentException("Area not found: " + areaName);
    }

    public ushort GetMapId(string mapName) {
        if (mapIdLookup.TryGetValue(mapName, out var mapId)) {
            return mapId;
        }
        // Error handling follows
        if (maps.ContainsKey(mapName)) {
            throw new InvalidOperationException($"The map \"{mapName}\" exists but has not yet been written to the ROM. Make sure you've called {nameof(WriteChangesToRom)} first.");
        }
        throw new ArgumentException("Map not found: " + mapName);
    }

    private class MapData {
        public required MapContainer[,] MapContainers { get; set; }
    }

    private class StagedAreaData {
        public AreaData BaseAreaData { get; set; }

        public ushort? ReplaceArea { get; set; }

        public string? TextureName { get; set; }

        public StagedAreaData(AreaData baseAreaData) {
            BaseAreaData = baseAreaData;
        }

        public void WriteData(BinaryWriter writer, BuildState state) {
            if (TextureName != null) {
                BaseAreaData.Textures = state.TilesetManager.GetTilesetId(TextureName);
            }
            BaseAreaData.WriteData(writer);
        }
    }

    private class StagedZoneData {
        public ZoneData BaseZoneData { get; set; }

        public string? AreaName { get; set; }
        public string? MapName { get; set; }

        public StagedZoneData(ZoneData baseZoneData) {
            BaseZoneData = baseZoneData;
        }

        public void WriteData(BinaryWriter writer, BuildState state) {
            if (AreaName != null) {
                BaseZoneData.Area = state.MapManager.GetAreaId(AreaName);
            }
            if (MapName != null) {
                BaseZoneData.Matrix = state.MapManager.GetMapId(MapName);
            }
            BaseZoneData.WriteData(writer);
        }
    }
}

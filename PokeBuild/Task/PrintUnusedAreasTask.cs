using NitroSharp.Formats.NARC;
using PokemonRomTools;
using Tommy;

namespace PokeBuild.Task;

internal class PrintUnusedAreasTask : IBuildTask {
    // TODO doesn't account for seasons using different area datas
    public void ExecuteTask(TomlTable configTable, BuildState state) {
        var zoneNarc = new NARC(state.Rom.GetRomFileData(MapManager.ZoneDataPath).ToArray());
        if (zoneNarc.FAT.Entries.Count != 1) {
            throw new InvalidDataException($"Expected zone data NARC to only have one file in it but there are {zoneNarc.FAT.Entries.Count}");
        }
        var zoneData = zoneNarc.FAT.Entries[0].Buffer;

        var fileStream = new MemoryStream(zoneData);
        var reader = new BinaryReader(fileStream);

        var zoneCount = zoneData.Length / ZoneData.DataSize;
        var areaCount = (ushort)(state.Rom.GetRomFileData(MapManager.AreaDataPath).Length / AreaData.DataSize);

        var unusedAreas = new HashSet<ushort>(Enumerable.Range(0, areaCount).Select(i => (ushort)i));
        for(int i = 0; i < zoneCount; i++) {
            var zone = new ZoneData(reader);
            unusedAreas.Remove(zone.Area);
        }
        Console.WriteLine($"The following area data entries are unused: {string.Join(", ", unusedAreas.Order())}");
    }
}

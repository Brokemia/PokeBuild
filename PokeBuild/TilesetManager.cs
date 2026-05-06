using NitroSharp.Formats.NARC;
using PokemonRomTools;
using Tommy;

namespace PokeBuild;

public class TilesetManager {
    private static readonly string[] TilesetNarcPath = ["a", "0", "1", "4"];

    private readonly Dictionary<string, Nsbtx> tilesets = [];

    private readonly Dictionary<string, ushort> tilesetIdLookup = [];

    public void LoadTilesets(TomlTable tilesetConfigs, BuildState buildState) {
        tilesets.Clear();
        var tweakExecutor = new BuildNsbtxTaskExecutor();
        foreach (var tilesetName in tilesetConfigs.Keys) {
            var tilesetConfig = tilesetConfigs[tilesetName];
            using var nsbtxStream = buildState.PdsmsBuild.OpenFile(tilesetConfig["nsbtx_name"] + ".nsbtx");
            var nsbtx = new Nsbtx(nsbtxStream);
            if (tilesetConfig.TryGetNode("tweaks", out var tweaksNode)) {
                nsbtx = tweakExecutor.ExecuteTaskList(tweaksNode.AsArray, buildState, nsbtx);
            }
            tilesets[tilesetName] = nsbtx;
        }
    }

    public void WriteChangesToRom(BuildState state) {
        if (tilesets.Count == 0) return;

        var narc = new NARC(state.Rom.GetRomFileData(TilesetNarcPath).ToArray());
        ushort nextId = (ushort)narc.FAT.Entries.Count;
        
        foreach (var tilesetKvp in tilesets) {
            var nsbtxOutputStream = new MemoryStream();
            tilesetKvp.Value.WriteTileset(nsbtxOutputStream);
            narc.FAT.Entries.Add(new FATBEntry(nsbtxOutputStream.ToArray()));

            tilesetIdLookup[tilesetKvp.Key] = nextId;
            nextId++;
        }

        state.Rom.UpdateRomFileData(TilesetNarcPath, narc.Serialize());
        tilesets.Clear();
    }

    public ushort GetTilesetId(string tilesetName) {
        if (tilesetIdLookup.TryGetValue(tilesetName, out var tilesetId)) {
            return tilesetId;
        }
        // Error handling follows
        if (tilesets.ContainsKey(tilesetName)) {
            throw new InvalidOperationException($"The tileset \"{tilesetName}\" exists but has not yet been written to the ROM. Make sure you've called {nameof(WriteChangesToRom)} first.");
        }
        throw new ArgumentException("Tileset not found: " + tilesetName);
    }
}

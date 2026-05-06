using NitroSharp.IO;
using System.Collections;

namespace PokeBuild;

public class LoadedRom(SRL rom) {
    // TODO test that this actually works
    private static readonly IEqualityComparer<string[]> pathComparer = EqualityComparer<string[]>.Create(
        (a, b) => a.SequenceEqual(b),
        a => StructuralComparisons.StructuralEqualityComparer.GetHashCode(a));

    private HashSet<string[]> dirtyFiles = new(pathComparer);
    private Dictionary<string[], byte[]> originalFileData = new(pathComparer);

    // TODO The handling of this ReadOnlyMemory<byte> is very inelegant on the recieving end, look into fixing
    public ReadOnlyMemory<byte> GetRomFileData(string[] path) {
        return rom.Root.GetFileByPath(path).FileData;
    }

    public void UpdateRomFileData(string[] path, ReadOnlySpan<byte> data) {
        // I'm putting too much effort into worrying about the path being mutable
        var pathCopy = path.ToArray();
        var fileToUpdate = rom.Root.GetFileByPath(pathCopy);

        originalFileData[pathCopy] = fileToUpdate.FileData;
        dirtyFiles.Add(pathCopy);
        fileToUpdate.FileData = data.ToArray();
    }

    public List<ReadOnlyMemory<string>> GetDirtyFiles() {
        return [.. dirtyFiles];
    }

    public ReadOnlyMemory<byte> GetOriginalRomFileData(string[] path) {
        if (originalFileData.TryGetValue(path, out var data)) {
            return data;
        }
        throw new InvalidOperationException($"The rom file \"{string.Join('/', path)}\" has not been changed and so there is no original data available");
    }

    public void Serialize(string path) {
        rom.Serialize(path);
    }
}

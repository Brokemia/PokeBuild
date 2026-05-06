using NitroSharp.Formats.ROM.NTR;

namespace PokeBuild;

public static class NitroSharpExtensions {
    public static NitroFile GetFileByPath(this NitroDirectory directory, params string[] path) {
        var currentDir = directory;
        for (int i = 0; i < path.Length - 1; i++) {
            currentDir = currentDir.Subdirectories.First(d => d.Name == path[i]);
            if (currentDir == null) {
                throw new Exception($"Subdirectory not found: {string.Join('/', path[0..i])}");
            }
        }

        var file = currentDir.Files.First(f => f.name == path[^1]);
        return file ?? throw new Exception($"No file in subdirectory: {string.Join('/', path)}");
    }
}

using NitroSharp.Formats.NARC;
using PokemonRomTools;
using Tommy;

namespace PokeBuild.Export;

internal class CtrMapProjectExporter : IBuildExporter {
    public void Export(TomlTable config, LoadedRom rom) {
        string? basePath = config["project_path"];
        if (!basePath.EndsWith(".cmproj") || !File.Exists(basePath)) {
            throw new InvalidDataException($"CTRMap Export: project_path must point to the .cmproj of an existing CTRMap project");
        }
        basePath = Path.GetDirectoryName(Path.GetFullPath(basePath)) ?? throw new InvalidDataException("Unable to get CTRMap project directory");
        basePath = Path.Combine(basePath, "vfs", "data");

        // Get all changed files
        var changedFiles = rom.GetDirtyFiles();
        
        foreach (var file in changedFiles) {
            var filePath = Path.Combine(basePath, string.Join(Path.DirectorySeparatorChar, file.Span));

            var newFileData = rom.GetRomFileData(file.ToArray());
            if (newFileData.Length < 4 || NarcReader.HeaderSignature != BitConverter.ToUInt32(newFileData[..4].Span)) {
                // Not a narc, just write to output
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllBytes(filePath, newFileData.Span);
            } else {
                // Is a narc, we need to extract and compare with old narc to see what changed
                var newNarcFiles = new NARC(newFileData.ToArray()).FAT.Entries;
                var oldNarcFiles = new NARC(rom.GetOriginalRomFileData(file.ToArray()).ToArray()).FAT.Entries;

                Directory.CreateDirectory(filePath);
                int i = 0;
                for (; i < newNarcFiles.Count; i++) {
                    // Use spans for fast-ish equality check
                    var newNarcFileData = newNarcFiles[i].Buffer.AsSpan();
                    if (i >= oldNarcFiles.Count || !newNarcFileData.SequenceEqual(oldNarcFiles[i].Buffer)) {
                        // Either this is a new file, or it's been changed. Either way, write it out
                        File.WriteAllBytes(Path.Combine(filePath, i.ToString()), newNarcFileData);
                    }
                }
                // Delete any files at the end that are no longer present
                for (; i < oldNarcFiles.Count; i++) {
                    File.Delete(Path.Combine(filePath, i.ToString()));
                }
            }
        }
    }
}

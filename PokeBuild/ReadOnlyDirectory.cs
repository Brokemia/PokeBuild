namespace PokeBuild;

public class ReadOnlyDirectory(string directoryPath) {
    public FileStream OpenFile(string path) {
        return File.OpenRead(Path.Combine(directoryPath, path));
    }

    public byte[] ReadAllBytes(string path) {
        return File.ReadAllBytes(Path.Combine(directoryPath, path));
    }

    public bool HasFile(string path) {
        return File.Exists(Path.Combine(directoryPath, path));
    }

    public List<string> GetFiles() {
        return Directory.GetFiles(directoryPath)
            .Select(f => Path.GetRelativePath(directoryPath, f))
            .ToList();
    }
}

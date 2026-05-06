namespace PokeBuild;

public class InMemoryWorkspace : IWorkspace {
    private Dictionary<string, byte[]> files = [];

    public byte[] ReadFile(string path) {
        return files[path];
    }

    public void WriteFile(string path, byte[] data) {
        files[path] = data;
    }
}

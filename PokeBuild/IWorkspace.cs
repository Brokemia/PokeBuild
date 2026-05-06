namespace PokeBuild;

public interface IWorkspace {
    void WriteFile(string path, byte[] data);
    byte[] ReadFile(string path);
}

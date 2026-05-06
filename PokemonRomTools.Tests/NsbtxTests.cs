using NeoSmart.StreamCompare;

namespace PokemonRomTools.Tests;

public class NsbtxTests {
    private readonly string TestFileFolder = Path.Combine("Data", "Nsbtx");
    // TODO actual tests
    [Fact]
    public async Task Test1() {
        var streamCompare = new StreamCompare();
        // Read and write all test files to ensure they're identical
        foreach (var testFile in Directory.GetFiles(TestFileFolder)) {
            if (!testFile.EndsWith(".nsbtx")) {
                continue;
            }
            using var fileStream = File.OpenRead(testFile);
            var nsbtx = new Nsbtx(fileStream);
            using var resultStream = new MemoryStream();
            nsbtx.WriteTileset(resultStream);
            fileStream.Position = 0;
            resultStream.Position = 0;
            Assert.True(await streamCompare.AreEqualAsync(fileStream, resultStream, forceLengthCompare: true));
        }
    }
}

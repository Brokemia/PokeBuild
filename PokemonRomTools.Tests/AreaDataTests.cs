namespace PokemonRomTools.Tests;

public class AreaDataTests {
    [Fact]
    public void TestConsistency() {
        var random = new Random();
        var input = new byte[AreaData.DataSize];
        var inputStream = new MemoryStream(input);
        var output = new byte[AreaData.DataSize];
        var outputStream = new MemoryStream(output);
        // Read and write 40 random area headers to confirm nothing gets lost
        for (int tries = 0; tries < 40; tries++) {
            random.NextBytes(input);
            var area = new AreaData(new BinaryReader(inputStream));
            area.WriteData(new BinaryWriter(outputStream));
            Assert.Equal(input, output);
            inputStream.Position = 0;
            outputStream.Position = 0;
        }
    }

    [Fact]
    public void TestReadsAndWritesRightAmount() {
        var random = new Random();
        var input = new byte[AreaData.DataSize];
        random.NextBytes(input);
        var inputStream = new MemoryStream(input);

        var area = new AreaData(new BinaryReader(inputStream));
        Assert.Equal(AreaData.DataSize, inputStream.Position);

        var output = new byte[AreaData.DataSize];
        var outputStream = new MemoryStream(output);
        area.WriteData(new BinaryWriter(outputStream));
        Assert.Equal(AreaData.DataSize, outputStream.Position);
    }
}

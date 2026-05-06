namespace PokemonRomTools.Tests;

public class ZoneDataTests {
    [Fact]
    public void TestConsistency() {
        var random = new Random();
        var input = new byte[ZoneData.DataSize];
        var inputStream = new MemoryStream(input);
        var output = new byte[ZoneData.DataSize];
        var outputStream = new MemoryStream(output);
        // Read and write 40 random zone headers to confirm nothing gets lost
        for (int tries = 0; tries < 40; tries++) {
            random.NextBytes(input);
            var zone = new ZoneData(new BinaryReader(inputStream));
            zone.WriteData(new BinaryWriter(outputStream));
            Assert.Equal(input, output);
            inputStream.Position = 0;
            outputStream.Position = 0;
        }
    }

    [Fact]
    public void TestReadsAndWritesRightAmount() {
        var random = new Random();
        var input = new byte[ZoneData.DataSize];
        random.NextBytes(input);
        var inputStream = new MemoryStream(input);

        var zone = new ZoneData(new BinaryReader(inputStream));
        Assert.Equal(ZoneData.DataSize, inputStream.Position);

        var output = new byte[ZoneData.DataSize];
        var outputStream = new MemoryStream(output);
        zone.WriteData(new BinaryWriter(outputStream));
        Assert.Equal(ZoneData.DataSize, outputStream.Position);
    }
}

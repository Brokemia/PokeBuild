namespace PokemonRomTools;

public class MapMatrix {
    public readonly uint[,] MapContainerMatrix;
    public readonly uint[,]? ZoneHeaderMatrix;

    public MapMatrix(Stream stream) {
        var reader = new BinaryReader(stream);
        var matrixType = reader.ReadUInt32();
        if (matrixType != 0 && matrixType != 1) {
            throw new NotImplementedException("Only matrix type 0 and 1 are supported");
        }
        var width = reader.ReadUInt16();
        var height = reader.ReadUInt16();
        MapContainerMatrix = new uint[height, width];
        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                MapContainerMatrix[y, x] = reader.ReadUInt32();
            }
        }

        // Matrix type 1 is used for the overworld and also defines zone headers for each spot, rather than just the map file
        if (matrixType != 1) {
            return;
        }
        ZoneHeaderMatrix = new uint[height, width];
        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                ZoneHeaderMatrix[y, x] = reader.ReadUInt32();
            }
        }
    }

    public MapMatrix(int width, int height, bool hasZoneHeaders = false) {
        MapContainerMatrix = new uint[width, height];
        if (hasZoneHeaders) {
            ZoneHeaderMatrix = new uint[width, height];
        }
    }

    public void Write(Stream stream) {
        // Check validity
        ushort width = (ushort)MapContainerMatrix.GetLength(0);
        ushort height = (ushort)MapContainerMatrix.GetLength(1);
        if (ZoneHeaderMatrix != null
            && (ZoneHeaderMatrix.GetLength(0) != width || ZoneHeaderMatrix.GetLength(1) != height)) {
            throw new InvalidOperationException("MapContainerMatrix and ZoneHeaderMatrix must have the same dimensions to be valid");
        }

        var writer = new BinaryWriter(stream);
        int matrixType = ZoneHeaderMatrix == null ? 0 : 1;
        writer.Write(matrixType);
        writer.Write(width);
        writer.Write(height);
        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                writer.Write(MapContainerMatrix[y, x]);
            }
        }
        if (ZoneHeaderMatrix != null) {
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    writer.Write(ZoneHeaderMatrix[y, x]);
                }
            }
        }
    }
}

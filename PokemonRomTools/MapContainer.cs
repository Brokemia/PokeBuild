namespace PokemonRomTools;

public class MapContainer {
    private const string ContainerTypeNoGrid = "NG";
    private const string ContainerTypeOnePerm = "WB";
    // TODO RD container type
    private const string ContainerTypeTwoPerms = "GC";

    private static readonly byte[] NoBuildings = [0, 0, 0, 0];

    public required byte[] Model;
    public required byte[]? Permissions1;
    public required byte[]? Permissions2;
    public required byte[]? Buildings;

    public void Serialize(Stream stream) {
        var writer = new BinaryWriter(stream);

        var permissionCount = (Permissions1 == null ? 0 : 1) + (Permissions2 == null ? 0 : 1);
        var buildings = Buildings ?? NoBuildings;

        writer.Write((permissionCount switch {
            0 => ContainerTypeNoGrid,
            1 => ContainerTypeOnePerm,
            2 => ContainerTypeTwoPerms,
            _ => throw new NotSupportedException("A number of permissions outside 0-2 should be impossible")
        }).ToCharArray());

        writer.Write((ushort)(2 + permissionCount));

        // Start after header
        uint nextOffset = 16u + 4u * (uint)permissionCount;
        writer.Write(nextOffset);
        nextOffset += (uint)Model.Length;
        writer.Write(nextOffset);
        if (Permissions1 != null) {
            nextOffset += (uint)Permissions1.Length;
            writer.Write(nextOffset);
        }
        if (Permissions2 != null) {
            nextOffset += (uint)Permissions2.Length;
            writer.Write(nextOffset);
        }
        // File size
        writer.Write(nextOffset + (uint)buildings.Length);

        writer.Write(Model);
        if (Permissions1 != null) {
            writer.Write(Permissions1);
        }
        if (Permissions2 != null) {
            writer.Write(Permissions2);
        }
        writer.Write(buildings);
    }
}

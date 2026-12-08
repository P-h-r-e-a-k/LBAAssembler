using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's walls' bodies (1-39): FarmRoom's cavern walls' dressing, the door to the tunnels, the sections' partitions.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> WallBodies => Array.Empty<(int, string, Func<byte[], Body>)>();
    private static short[]? WallBox(int generic) => null;
}

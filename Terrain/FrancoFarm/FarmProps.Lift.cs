using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift's bodies (30-39; FarmRoom.Lift.cs places them).
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> LiftBodies => Array.Empty<(int, string, Func<byte[], Body>)>();
    private static short[]? LiftBox(int generic) => null;
}

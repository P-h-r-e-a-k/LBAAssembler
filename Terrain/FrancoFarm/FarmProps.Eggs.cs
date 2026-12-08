using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The egg-laying house's bodies (120-159), its mechanical eggs among them. The clockwork hens themselves: FarmAnimals.Hen; their places:
// FarmRoom.Hens.cs.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> EggBodies => Array.Empty<(int, string, Func<byte[], Body>)>();
    private static short[]? EggBox(int generic) => null;
}

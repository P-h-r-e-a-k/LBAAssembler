using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The milking parlour's bodies (40-79). The dairy ants themselves: FarmAnimals.Ant; their places: FarmRoom.Parlour.cs.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> ParlourBodies => Array.Empty<(int, string, Func<byte[], Body>)>();
    private static short[]? ParlourBox(int generic) => null;
}

using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow room's bodies (80-119): crops under artificial lights. Their places: FarmRoom.Crops.cs.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> CropBodies => Array.Empty<(int, string, Func<byte[], Body>)>();
    private static short[]? CropBox(int generic) => null;
}

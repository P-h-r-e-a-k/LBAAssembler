using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farmyard's bodies (160-199): bales, carts, tools, the farm's sign.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> DressingBodies => Array.Empty<(int, string, Func<byte[], Body>)>();
    private static short[]? DressingBox(int generic) => null;
}

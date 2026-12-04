using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's prizes: bodies 150-199 of the arcade's own entity (ArcadeProps).
internal static partial class ArcadeProps
{
    public const int PrizeFirst = 150, PrizeLast = 199;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> PrizeBodies => Array.Empty<(int, string, Func<byte[], Body>)>();

    // Each body's box (null: none of this file's)
    public static short[]? PrizeBox(int generic) => null;
}

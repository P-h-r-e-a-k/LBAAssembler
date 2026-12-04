using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's games: bodies 100-149 of the arcade's own entity (ArcadeProps).
internal static partial class ArcadeProps
{
    public const int GameFirst = 100, GameLast = 149;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GameBodies => Array.Empty<(int, string, Func<byte[], Body>)>();

    // Each body's box (null: none of this file's)
    public static short[]? GameBox(int generic) => null;
}

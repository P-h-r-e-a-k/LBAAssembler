using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's cabinets: bodies 40-99 of the arcade's own entity (ArcadeProps).
internal static partial class ArcadeProps
{
    public const int CabinetFirst = 40, CabinetLast = 99;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> CabinetBodies => Array.Empty<(int, string, Func<byte[], Body>)>();

    // Each body's box (null: none of this file's)
    public static short[]? CabinetBox(int generic) => null;
}

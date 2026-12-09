using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's way in (BallroomDoor), in the Dark Monk's temple (scene 93):
//   - TempleStone: the stone that fills the cut-away passage in the temple's north wall, two cells across, OpeningLayers high, its front
//     on the wall's face -- the temple's grey-green granite, carved in relief with two dancers, one of each world, hand in hand; it sinks
//     into the floor when pushed. Its origin at its bottom middle, its front +z, TempleStoneDepth deep (centred on its origin's z);
//   - TemplePassage: the passage behind it, the first steps down into the dark (north, -z), lamp-lit, its back on z 0 the wall's cell's
//     back edge, its front at z 512 (the wall's face).
internal static partial class BallroomProps
{
    public const int TempleStone = 1, TemplePassage = 2;
    public const int TempleStoneDepth = 240;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> TempleBodies => new (int, string, Func<byte[], Body>)[]
    {
        (TempleStone, "the temple's sinking stone", BuildTempleStone),
        (TemplePassage, "the passage down to the ballroom", BuildTemplePassage),
    };

    private static short[]? TempleBox(int generic) => generic switch
    {
        TempleStone => new short[] { -512, 0, -TempleStoneDepth / 2, 512, BallroomDoor.OpeningLayers * 256, TempleStoneDepth / 2 },
        // (the passage: look only, out of reach -- nobody stands on it)
        TemplePassage => new short[] { -512, -32000, -512, 512, -31990, 0 },
        _ => null,
    };

    // (the temple's granite: the interiors' palette's slate greys, ramp 11)
    private static readonly Finish Granite = new(11 * 16 + 7, 1f), GraniteDark = new(11 * 16 + 4, 1f), GraniteLight = new(11 * 16 + 9, 1f);

    // A placeholder (the props' modeller's to make): a slab of granite with a raised frame
    private static Body BuildTempleStone(byte[] header)
    {
        var m = new CarMesh("the temple's sinking stone", new[] { -1 }) { Limit = 1100 };
        const float w = 1000, h = BallroomDoor.OpeningLayers * 256, d = TempleStoneDepth;
        HotelKit.BevelBox(m, new Vector3(0, h / 2, 0), new Vector3(w, h, d), 30, Granite);
        HotelKit.BevelBox(m, new Vector3(0, h / 2, d / 2 + 10), new Vector3(w - 160, h - 200, 20), 8, GraniteLight);
        return m.ToBody(header);
    }

    // A placeholder: three steps down northwards, dark
    private static Body BuildTemplePassage(byte[] header)
    {
        var m = new CarMesh("the passage down to the ballroom", new[] { -1 }) { Limit = 1100 };
        for (var k = 0; k < 3; k++)
            HotelKit.HardBox(m, new Vector3(0, -80 - k * 160, 512 - 120 - k * 170), new Vector3(1000, 60, 170), GraniteDark);
        return m.ToBody(header);
    }
}

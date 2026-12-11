using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The furniture round the floor (120-179), under the guests' seats (BallroomRoom.GuestSpots):
//   - the settees along the north wall (under its west window and pier glass) and the west wall (under its window, and its pier glass
//     south of the bandstand): a gilt frame carved in a serpentine line on six cabriole legs, its back's crest a gilt shell, padded arms,
//     a deep crimson velvet seat and back;
//   - along the open east and south sides, low: a gilt chair at each guest's place (a medallion back padded in crimson, cabriole legs)
//     with a little round table beside it under a white cloth -- a posy of roses and a candle in a crystal stick on it;
//   - the refreshment table along the north wall east of the doors, in two halves (BallroomProps.Furniture.Refreshments.cs).
// Boxes: a settee's low over its full depth (so it's drawn before whoever sits in it); a chair's on its back's side, the camera's (so it's
// drawn after its sitter, its back before them), tall: nobody walks into either.
internal static partial class BallroomProps
{
    public const int SetteeNorth = 120, SetteeWest = 121, ChairEast = 122, ChairSouth = 123;

    // (a settee's length, its depth from the wall, its seat's middle out from its back -- where its sitters' places are)
    private const int SetteeHalf = 900, SetteeDepth = 640, SetteeSit = 340, SetteeOff = 90;

    // (the settees' middles along their walls)
    internal static readonly int[] NorthSettees = { 6144, 9216 }, WestSettees = { WestWindowZ, WestMirrorZ };

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> FurnitureBodies => new (int, string, Func<byte[], Body>)[]
    {
        (SetteeNorth, "a gilt settee on the north wall", h => BuildSettee(h, 0)),
        (SetteeWest, "a gilt settee on the west wall", h => BuildSettee(h, 1024)),
        (ChairEast, "a gilt chair and its table, east of the floor", h => BuildChairGroup(h, 3072)),
        (ChairSouth, "a gilt chair and its table, south of the floor", h => BuildChairGroup(h, 2048)),
    }.Concat(RefreshmentBodies);

    private static short[]? FurnitureBox(int generic) => generic switch
    {
        // (a settee's origin at its back's middle against the wall: low, over its whole depth)
        SetteeNorth => new short[] { -SetteeHalf, 0, 0, SetteeHalf, 300, SetteeDepth },
        SetteeWest => new short[] { 0, 0, -SetteeHalf, SetteeDepth, 300, SetteeHalf },
        // (a chair's origin under its sitter: the box over the chair and its table, to the back's side as before, tall -- the camera's side
        // for these, so it's still drawn after its sitter: the south chairs' out east past the sitter's own box for that (the user,
        // 2026-12-10: "There's also an issue where a lot of items don't have colission"; zvcheck had him 547 into the table, the box
        // having been on the back's side only)
        ChairEast => new short[] { -384, 0, -260, 480, 1000, 810 },
        ChairSouth => new short[] { -810, 0, -384, 480, 1000, 480 },
        _ => RefreshmentBox(generic),
    };

    internal static IEnumerable<Placement> FurniturePlacements()
    {
        foreach (var x in NorthSettees) yield return new(Kind.Prop, SetteeNorth, x, FloorY, NorthFace + SetteeOff);
        foreach (var z in WestSettees) yield return new(Kind.Prop, SetteeWest, WestFace + SetteeOff, FloorY, z);
        foreach (var s in GuestSpots.Where(s => s.Sitting && s.Name.StartsWith("east chair"))) yield return new(Kind.Prop, ChairEast, s.X, FloorY, s.Z);
        foreach (var s in GuestSpots.Where(s => s.Sitting && s.Name.StartsWith("south chair"))) yield return new(Kind.Prop, ChairSouth, s.X, FloorY, s.Z);
        foreach (var p in RefreshmentPlacements()) yield return p;
    }

    // ---- a settee, built facing +z (its back on z 0) and turned to its wall's way
    private static Body BuildSettee(byte[] header, int beta)
    {
        var m = Mesh(beta == 0 ? "a gilt settee on the north wall" : "a gilt settee on the west wall");
        Placed(m, Vector3.Zero, beta, () => Settee(m));
        return Done(m, header);
    }

    private static void Settee(CarMesh m)
    {
        const float W = SetteeHalf, D = SetteeDepth, Seat = SeatTop, Rail = Seat - 110;
        // the seat rail: a gilt moulding serpentine along the front, straight round the ends (walked west to east along the front, so its
        // out is away from the seat)
        var front = Enumerable.Range(0, 7).Select(i => { var t = i / 6f; var x = W - 2 * W * t; return new Vector3(x, Rail, D - 30 + 30 * MathF.Cos(t * MathF.Tau * 1.5f)); }).ToArray();
        var rail = new[] { new Vector3(W, Rail, 60) }.Concat(front).Append(new Vector3(-W, Rail, 60)).Reverse().ToArray();
        Sweep(m, rail, Y, new (float O, float H)[] { (0, 0), (0, 0), (30, 20), (34, 60), (18, 90), (0, 100), (0, 100), (-30, 100) },
            k => k is 2 or 3 ? Gilt : k == 4 ? GiltPale : GiltDeep, sharp: 40);
        // six cabriole legs, knees out
        foreach (var (x, z) in new[] { (-W + 70, D - 60), (0f, D - 10), (W - 70, D - 60), (-W + 70, 80f), (0f, 80f), (W - 70, 80f) })
        {
            var outward = Vector3.Normalize(new Vector3(x == 0 ? 0 : MathF.Sign(x) * 0.6f, 0, z > D / 2 ? 1 : -0.4f));
            Cabriole(m, new Vector3(x, Rail, z), outward, Rail, 34, Gilt, 4);
        }
        // the seat: one deep velvet cushion; the back: a padded panel under a serpentine gilt crest with a shell
        HotelKit.Cushion(m, new Vector3(0, Seat - 60, SetteeSit), new Vector3(W - 70, 60, D - SetteeSit - 50), 4, Velvet, 12, 3);
        HotelKit.Cushion(m, new Vector3(0, Seat + 270, 90), new Vector3(W - 110, 250, 50), 4, Velvet, 12, 3);
        var crest = Curve(new[]
        {
            new Vector3(-W + 40, Seat + 40, 50), new Vector3(-W + 60, Seat + 470, 40), new Vector3(-W * 0.5f, Seat + 560, 34), new Vector3(0, Seat + 680, 30),
            new Vector3(W * 0.5f, Seat + 560, 34), new Vector3(W - 60, Seat + 470, 40), new Vector3(W - 40, Seat + 40, 50),
        }, 2);
        Tube(m, crest, i => 30, 4, Gilt);
        Shell(m, new Vector3(0, Seat + 650, 52), 120, 5, GiltPale, down: false);
        // the arms: a gilt scroll from the seat rail's front corner up and back to the back, a padded velvet top
        foreach (var s in new[] { -1f, 1f })
        {
            var arm = Curve(new[] { new Vector3(s * (W - 40), Rail + 40, D - 90), new Vector3(s * (W - 20), Seat + 200, D - 120), new Vector3(s * (W - 30), Seat + 260, D - 260), new Vector3(s * (W - 40), Seat + 280, 110) }, 2);
            Tube(m, arm, i => 26, 4, Gilt);
            HotelKit.Cushion(m, new Vector3(s * (W - 36), Seat + 296, D / 2 - 40), new Vector3(42, 24, D / 2 - 150), 3, Velvet, 6, 3);
        }
    }

    // ---- a gilt chair under its guest (its origin), facing `beta`, a little round table beside it (to its left): a white cloth, a posy,
    // a candle in a glass
    private static Body BuildChairGroup(byte[] header, int beta)
    {
        var m = Mesh(beta == 3072 ? "a gilt chair and its table, east of the floor" : "a gilt chair and its table, south of the floor");
        Placed(m, Vector3.Zero, beta, () => GiltChair(m));
        Placed(m, Forward(beta) * 120 + LeftOf(beta) * 560, beta, () => SideTable(m));
        return Done(m, header);
    }

    // A gilt chair, its seat's middle under its sitter (the origin), facing +z: cabriole legs, a padded seat, an oval medallion back framed
    // in gilt with a bow at its top
    private static void GiltChair(CarMesh m)
    {
        const float W = 220, Front = 215, Back = -215, Seat = SeatTop;
        foreach (var (x, z) in new[] { (-W + 34, Front - 34), (W - 34, Front - 34), (-W + 40, Back + 40), (W - 40, Back + 40) })
            Cabriole(m, new Vector3(x, Seat - 70, z), Vector3.Normalize(new Vector3(MathF.Sign(x) * 0.5f, 0, z > 0 ? 1 : -1)), Seat - 70, 22, Gilt, 4);
        HotelKit.BevelBox(m, new Vector3(0, Seat - 90, (Front + Back) / 2), new Vector3(2 * W, 50, Front - Back), 12, Gilt);
        HotelKit.Cushion(m, new Vector3(0, Seat - 40, (Front + Back) / 2), new Vector3(W - 14, 40, (Front - Back) / 2 - 6), 4, Velvet, 8, 3);
        // the back: two posts up into the medallion's gilt oval, its velvet pad, a bow of gilt ribbon on top
        var c = new Vector3(0, Seat + 330, Back - 30);
        foreach (var s in new[] { -1f, 1f })
            Tube(m, new[] { new Vector3(s * (W - 40), Seat - 70, Back + 30), new Vector3(s * (W - 60), Seat + 120, Back - 10), c + new Vector3(s * 150, -120, 0) }, 16, 4, Gilt);
        var oval = Enumerable.Range(0, 10).Select(k => { var a = k * MathF.Tau / 10; return c + new Vector3(MathF.Cos(a) * 170, MathF.Sin(a) * 230, 0); }).ToArray();
        Tube(m, oval.Append(oval[0]).ToArray(), 20, 4, Gilt, false, false);
        HotelKit.Cushion(m, c - Z * 6, new Vector3(146, 206, 24), 2.4f, Velvet, 8, 3);
        foreach (var s in new[] { -1f, 1f })
            Tube(m, Curve(new[] { c + new Vector3(0, 236, 8), c + new Vector3(s * 60, 290, 10), c + new Vector3(s * 90, 250, 10), c + new Vector3(s * 30, 240, 10) }, 1), 14, 3, GiltPale);
    }

    // A little round table at its foot (its origin): a turned gilt stem on three feet, a white cloth hanging in folds to half its height,
    // a posy of roses in a silver bowl, a candle in a crystal stick
    private static void SideTable(CarMesh m)
    {
        const float Top = 640, R = 230;
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.4f;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            Tube(m, Curve(new[] { Y * 200, d * 120 + Y * 110, d * 200 + Y * 20 }, 1), i => 18 - i * 3, 3, Gilt);
        }
        HotelKit.Turned(m, Y * 150, new[] { (40f, 0f), (26f, 80f), (34f, 200f), (22f, 300f) }, 5, Gilt);
        // the cloth: its top, its skirt in eight folds
        HotelKit.Lathe(m, Y * Top, -Y, X, Z, new[] { (0f, -4f), (R, -4f), (R + 14, 20f), (R + 24, 260f), (R + 30, 300f) }, 10, _ => Linen, 0.5f);
        // the posy: a silver bowl, roses in it; the candle in its glass
        HotelKit.Turned(m, new Vector3(-60, Top, 40), new[] { (40f, 0f), (60f, 40f), (70f, 70f), (0f, 64f) }, 6, Silver);
        Rose(m, new Vector3(-60, Top + 90, 40), Y, 40, Velvet);
        Rose(m, new Vector3(-10, Top + 80, 80), Vector3.Normalize(new Vector3(1, 1, 1)), 34, new Finish(5 * 16 + 9, 0.6f));
        Rose(m, new Vector3(-110, Top + 80, 10), Vector3.Normalize(new Vector3(-1, 1, 0.5f)), 34, new Finish(2 * 16 + 11, 0.45f));
        HotelKit.Turned(m, new Vector3(80, Top, -50), new[] { (46f, 0f), (40f, 20f), (16f, 40f), (46f, 70f), (40f, 84f), (0f, 80f) }, 5, CrystalPale);
        Candle(m, new Vector3(80, Top + 80, -50), 170, 17, 4);
    }
}

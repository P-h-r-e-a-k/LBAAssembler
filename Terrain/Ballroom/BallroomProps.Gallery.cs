using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The musicians' gallery over the doors (BallroomRoom.Gallery.cs: its floor's height, its two horn players' places): a balcony out from the
// north wall across the doorcase's bay, 2,540 wide and 900 deep, its floor GalleryFloorY over the room's -- out of everyone's reach, the
// doors open under it -- carried on four gilt modillions, the outer two on the doorcase's columns (BallroomProps.Walls.Doors.cs), the inner
// two over the doors' architrave. Its origin is the doors' middle on the wall's face at the floor, as the walls' pieces' are. It is built in
// three bodies, split by what the iso camera sees in front of what:
//   - its back on the wall behind the players (GalleryBack, built into the doorcase's top body, a backdrop): crimson velvet hung in folds
//     from a gilt pelmet under the cornice, a valance of swags drawn up into an arch over the players, the curtains gathered back at the
//     ends with their cords and tassels, a candle sconce either side;
//   - its floor (GalleryFloor, a backdrop: nobody in the room is ever behind it, and the players stand over it): the carpet, the moulded
//     fascia round its front and ends, the modillions under it, the ballroom's lyre in its laurel wreath hanging under its middle, gilt
//     garlands and rosettes along the fascia; and the balustrade's west return, which the west player stands in front of as the camera
//     sees him;
//   - its front (GalleryRail, a prop whose box is out in front of the players', so it is drawn after them and they are seen from the waist
//     up): the balustrade along the front and down the east side -- a cream marble plinth, gilt vase balusters, a walnut handrail on a gilt
//     bead, panelled newels at the corners and the middle crowned with gilt urns and their flames -- crimson velvet swagged over the rail
//     with its tails and tassels, and a music stand before each player.
// From the camera the gallery hides only the top of the doors' opening: a ray from the opening climbs 0.8 for each 1 it comes out, so it
// meets the fascia's foot (GallerySoffit, FasciaOut out) only from about 2,040 up, of the opening's 2,304.
internal static partial class BallroomProps
{
    public const int GalleryFloor = 130, GalleryRail = 131;

    // ---- its measures, from its origin: over the room's floor, out from the wall's face, along the wall from the doors' middle
    // (the gallery floor's top; the soffit under it, the modillions' tops; the fascia's line along the front and at the ends)
    private const float GalleryTop = GalleryFloorY - FloorY, GallerySoffit = 2740, FasciaOut = 872, FasciaHalf = 1270;
    // (the balustrade: its axis along the front and its returns', its plinth's half width and height, its handrail's top over the floor)
    private const float RailOut = 820, ReturnX = 1190, PlinthHalf = 80, PlinthHigh = 98, RailHigh = 702;
    // (the newels' half width; where the returns end, out from the wall's face)
    private const float NewelHalf = 110, ReturnBack = 80;
    // (the modillions: their depth at the wall -- the doorcase's columns' tops under the outer two, DoorEntablature -- and at the front)
    private const float ModillionDeep = GallerySoffit - DoorEntablature, ModillionShallow = 150, ModillionFlat = 400;
    private static float[] ModillionXs => new[] { -DoorColX, -330f, 330f, DoorColX };

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GalleryBodies => new (int, string, Func<byte[], Body>)[]
    {
        (GalleryFloor, "the musicians' gallery, its floor, fascia and modillions", BuildGalleryFloor),
        (GalleryRail, "the musicians' gallery's balustrade, drapery and music stands", BuildGalleryRail),
    };

    // Their boxes:
    //   - the floor's as the walls' pieces' (WallsBox, the same origin): behind the wall at the floor, so on the frames the background is
    //     baked it is drawn before anyone in the room -- whoever was drawn before a backdrop inside its outline would be baked with it, a
    //     ghost -- and after the doorcase and the gallery's back, the actors placed before it;
    //   - the front's out in front of the players' (their boxes up to some 650 either side of their places), the length of the gallery and
    //     up over the newels' flames, and out east as far as the east return's foot shows on the screen (a box wholly off the screen isn't
    //     drawn): its outline on the screen holds the body's
    private static short[]? GalleryBox(int generic) => generic switch
    {
        GalleryFloor => new short[] { -700, 0, -700, -600, 40, -600 },
        GalleryRail => new short[] { -1300, (short)GalleryTop, 1150, 2400, (short)(GalleryTop + 1260), 1210 },
        _ => null,
    };

    // The gallery placed: its floor after the doorcase's bodies (it covers their tops), its front; both at the doors' middle on the wall
    internal static IEnumerable<Placement> GalleryPlacements()
    {
        yield return new(Kind.Backdrop, GalleryFloor, DoorX, FloorY, NorthFace);
        yield return new(Kind.Prop, GalleryRail, DoorX, FloorY, NorthFace);
    }

    // ---- the floor, its fascia and its modillions; the lyre; the west return
    private static Body BuildGalleryFloor(byte[] header)
    {
        var m = Mesh("the musicians' gallery, its floor, fascia and modillions");
        const float T = GalleryTop, S = GallerySoffit;
        // the floor: a crimson carpet from the wall to the fascia's cornice, whose cream top is its edge
        HotelKit.Face(m, Velvet, Y, new(-FasciaHalf + 40, T, 0), new(FasciaHalf - 40, T, 0), new(FasciaHalf - 40, T, FasciaOut - 40), new(-FasciaHalf + 40, T, FasciaOut - 40));
        // the fascia round the front and the ends, from the wall to the wall (out: away from the gallery): a gilt bead at its foot, the
        // walnut frieze (dark under the cream marble balustrade, the gilt on it standing out), a gilt ovolo, the gilt bed mould and the ivory
        // corona of its cornice, the cornice's top the floor's edge
        Sweep(m, new[] { new Vector3(-FasciaHalf, S, 0), new Vector3(-FasciaHalf, S, FasciaOut), new Vector3(FasciaHalf, S, FasciaOut), new Vector3(FasciaHalf, S, 0) },
            Y, FasciaProfile, k => FasciaFinish[Math.Min(k, FasciaFinish.Length - 1)]);
        // the modillions under it, a gilt boss on the frieze over each, gilt garlands swagged along the frieze between them
        foreach (var x in ModillionXs)
        {
            Modillion(m, x, S, ModillionDeep, ModillionShallow, FasciaOut - 8, ModillionFlat);
            Bead(m, new Vector3(x, S + FriezeMid, FasciaOut + 14), 30, GiltPale, sparkle: true);
        }
        var xs = ModillionXs;
        for (var k = 0; k + 1 < xs.Length; k++)
        {
            if (k == 1) continue;   // (the middle's the lyre's)
            float a = xs[k] + 50, b = xs[k + 1] - 50, mid = (a + b) / 2;
            Tube(m, Curve(new[] { new Vector3(a, S + FriezeMid + 34, FasciaOut + 10), new Vector3(mid, S + FriezeMid - 40, FasciaOut + 16), new Vector3(b, S + FriezeMid + 34, FasciaOut + 10) }, 3),
                i => 17 - MathF.Abs(i - 3) * 2f, 4, Gilt);
        }
        // the lyre in its wreath hanging under the middle, on a gilt ribbon from the fascia's foot
        HungLyre(m, new Vector3(0, S - 230, FasciaOut - 30), 175);
        // the balustrade's west return (the front and the east return are GalleryRail's): the west player stands in front of it
        BalustradeRun(m, new Vector3(-ReturnX, T, ReturnBack), new Vector3(-ReturnX, T, RailOut + PlinthHalf), ReturnBack + 20, RailOut - NewelHalf - 20, inner: true);
        return Done(m, header);
    }

    // the fascia's profile (O out from its line, H up from the soffit) and each band's finish
    private static readonly (float O, float H)[] FasciaProfile =
    {
        (0, 0), (12, 6), (16, 18), (8, 30), (6, 34), (6, 150), (14, 156), (22, 166), (40, 176), (50, 182), (50, 196), (44, 204), (-40, 204),
    };
    private static Finish[] FasciaFinish => new[] { GiltDeep, Gilt, GiltPale, GiltDeep, Walnut, Gilt, GiltPale, GiltDeep, Gilt, Ivory, IvoryShade, CreamMarble };
    // (the frieze's middle, up from the soffit: the garlands and bosses on it)
    private const float FriezeMid = 92;

    // A modillion under the soffit (`top`) at x: a horizontal console of gilt carving from the wall (z 0) out to `len`, `deep` at the wall --
    // its underside flat there as far as `flat`, over the doorcase's column's abacus -- then sweeping up in an ogee to `shallow` at its front,
    // which rolls into a volute; a boss on its side low by the wall, a gilt bead on its front. Built as the camera sees it (from the
    // south-east, above: never its underside or its west side): its east side, bulging a little, lofted along it -- its points shared
    // along, so it shades smoothly along its curve -- and its front
    private static void Modillion(CarMesh m, float x, float top, float deep, float shallow, float len, float flat)
    {
        const float W = 80;
        const int N = 9;
        float Under(float z)
        {
            if (z <= flat) return top - deep;
            var t = (z - flat) / (len - flat);
            return top - deep + (deep - shallow) * t * t * (3 - 2 * t);
        }
        m.Light = Gilt.Light;
        var rings = new int[N + 1][];
        for (var k = 0; k <= N; k++)
        {
            var z = len * k / N;
            var yb = Under(z);
            var h = top - yb;
            // (down its east side: its top edge, the bulge, its foot, the arris turning under)
            rings[k] = new[]
            {
                m.P(0, new Vector3(x + W, top, z)), m.P(0, new Vector3(x + W + 12, yb + h * 0.6f, z)), m.P(0, new Vector3(x + W + 6, yb + 22, z)),
                m.P(0, new Vector3(x + W - 22, yb, z)),
            };
        }
        for (var k = 0; k < N; k++)
            for (var j = 0; j < 3; j++)
            {
                var zm = len * (k + 0.5f) / N;
                var inside = new Vector3(x - W, (top + Under(zm)) / 2, zm);
                m.Out(new[] { rings[k][j], rings[k + 1][j], rings[k + 1][j + 1], rings[k][j + 1] }, j == 2 ? GiltDeep.Colour : Gilt.Colour, inside);
            }
        // its front, and the bead on it
        var foot = Under(len);
        // (in two: a polygon is a triangle or a quad)
        HotelKit.Face(m, Gilt, Z, new(x - W, top, len), new(x + W, top, len), new(x + W + 6, foot + 22, len), new(x + W - 22, foot, len));
        HotelKit.Face(m, Gilt, Z, new(x - W, top, len), new(x + W - 22, foot, len), new(x - W, foot, len));
        Bead(m, new Vector3(x, (top + foot) / 2 + 10, len + 16), 24, GiltPale, sparkle: true);
        // the volute: a gilt band rolled in on itself on its east side, from its foot up round its front; the boss low by the wall
        var vc = new Vector3(x + W + 14, foot + shallow * 0.44f, len - shallow * 0.46f);
        var vr = shallow * 0.42f;
        var spiral = Enumerable.Range(0, 10).Select(i =>
        {
            var t = i / 9f;
            var a = -MathF.PI * 0.5f + t * MathF.PI * 2.4f;
            var r = vr * (1 - 0.62f * t);
            return vc + new Vector3(0, MathF.Sin(a) * r, MathF.Cos(a) * r);
        }).ToArray();
        Tube(m, spiral, i => 16 - i * 1.1f, 4, GiltPale);
        var bc = new Vector3(x + W + 10, top - deep * 0.66f, deep * 0.36f);
        HotelKit.Lathe(m, bc, X, Z, Y, new[] { (deep * 0.26f, 0f), (deep * 0.24f, 14f), (deep * 0.13f, 22f), (deep * 0.09f, 18f), (0f, 28f) }, 6, k => k == 1 ? GiltPale : Gilt);
    }

    // The ballroom's lyre in its laurel wreath (as on the bandstand's curtain, its emblem), hung from the fascia's foot on a gilt ribbon:
    // `c` its middle, `r` the wreath's radius, its face +z -- the wreath's front half a rounded gilt ring with laurel leaves in pairs round
    // it, the lyre's two horns curving up and out, the yoke across their tips, the sound box at their foot, the strings glinting
    private static void HungLyre(CarMesh m, Vector3 c, float r)
    {
        var t = r * 0.09f;
        HotelKit.Lathe(m, c, Z, X, Y, new[] { (r + t, 0f), (r + t * 0.7f, t * 0.7f), (r, t), (r - t * 0.7f, t * 0.7f), (r - t, 0f) }, 10, k => k == 1 ? GiltPale : Gilt);
        for (var k = 0; k < 8; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / 8;
            var at = c + new Vector3(MathF.Cos(a) * r, MathF.Sin(a) * r, t);
            var along = new Vector3(-MathF.Sin(a), MathF.Cos(a), 0);
            var outward = new Vector3(MathF.Cos(a), MathF.Sin(a), 0);
            foreach (var side in new[] { -1f, 1f })
                HotelKit.Face(m, side > 0 ? GiltPale : Gilt, Vector3.Normalize(Z + outward * side * 0.5f), at, at + along * r * 0.34f + outward * side * r * 0.24f + Z * 10, at + along * r * 0.12f + outward * side * r * 0.08f + Z * 18);
        }
        foreach (var s in new[] { -1f, 1f })
            Tube(m, new[] { c + new Vector3(s * r * 0.1f, -r * 0.58f, 12), c + new Vector3(s * r * 0.46f, -r * 0.36f, 18), c + new Vector3(s * r * 0.38f, r * 0.14f, 22), c + new Vector3(s * r * 0.5f, r * 0.5f, 18), c + new Vector3(s * r * 0.66f, r * 0.58f, 14) },
                i => r * 0.075f - i * r * 0.008f, 4, Gilt);
        HotelKit.Rod(m, c + new Vector3(-r * 0.54f, r * 0.44f, 22), c + new Vector3(r * 0.54f, r * 0.44f, 22), r * 0.05f, GiltPale, 4);
        HotelKit.Lathe(m, c + new Vector3(0, -r * 0.6f, 8), Z, X * 1.4f, Y * 0.6f, new[] { (r * 0.22f, 0f), (r * 0.16f, r * 0.12f), (0f, r * 0.15f) }, 6, _ => Gilt);
        for (var k = -1; k <= 1; k++)
            HotelKit.Unlit(m, k == 0 ? Glint : 6 * 16 + 9, Z, c + new Vector3(k * r * 0.14f - 4, -r * 0.5f, 26), c + new Vector3(k * r * 0.14f + 4, -r * 0.5f, 26),
                c + new Vector3(k * r * 0.14f + 4, r * 0.4f, 26), c + new Vector3(k * r * 0.14f - 4, r * 0.4f, 26));
        // (the ribbon it hangs by: two gilt tails from a bow at the fascia's foot down to the wreath's top)
        var bow = new Vector3(c.X, GallerySoffit - 10, c.Z + 10);
        foreach (var s in new[] { -1f, 1f })
            Tube(m, new[] { bow, bow + new Vector3(s * r * 0.2f, -r * 0.3f, 4), c + new Vector3(s * r * 0.16f, r + t, 6) }, 9, 3, Gilt);
        Bead(m, bow, 22, GiltPale, sparkle: true);
    }

    // ---- the front: the balustrade along the front and down the east side, its newels, the drapery over the rail, the music stands
    private static Body BuildGalleryRail(byte[] header)
    {
        var m = Mesh("the musicians' gallery's balustrade, drapery and music stands");
        const float T = GalleryTop;
        // the runs: along the front between the corner newels, down the east return from its corner newel to the wall
        BalustradeRun(m, new Vector3(-ReturnX - PlinthHalf, T, RailOut), new Vector3(ReturnX + PlinthHalf, T, RailOut), -ReturnX + NewelHalf + 20, ReturnX - NewelHalf - 20, skipAround: 0);
        BalustradeRun(m, new Vector3(ReturnX, T, RailOut + PlinthHalf), new Vector3(ReturnX, T, ReturnBack), RailOut - NewelHalf - 20, ReturnBack + 20);
        // the newels: at the front corners and the front's middle
        foreach (var x in new[] { -ReturnX, 0, ReturnX }) Newel(m, new Vector3(x, T, RailOut));
        // the drapery over the rail: crimson velvet in two swags either side of the middle newel, its gold fringe, a tassel where they meet,
        // a tail hanging down by each corner newel with its tassel
        var top = T + RailHigh;
        const float Hang = RailOut + 76;
        foreach (var s in new[] { -1f, 1f })
        {
            float inner = s * (NewelHalf + 10), outer = s * (ReturnX - NewelHalf - 10);
            Swags(m, new Vector3(Math.Min(inner, outer), top - 4, Hang), new Vector3(Math.Max(inner, outer), top - 4, Hang), 250, 2, 70, Z, Velvet, Gilt, 3);
            Tassel(m, new Vector3((inner + outer) / 2, top - 4 - 250 * 0.62f, Hang + 40), 170, 34, Gilt, 4);
            Tail(m, new Vector3(outer, top, Hang + 6), new Vector3(outer - s * 230, top, Hang + 6), 560, 2, 50, Z, VelvetDeep);
            Tassel(m, new Vector3(outer, top - 560, Hang + 40), 190, 36, Gilt, 4);
        }
        // the music stands: before each player and well to his right (west) -- the camera, from the south-east, then sees the desk beside
        // him rather than across his chest and his horn -- each turned partway back towards him
        foreach (var seat in GallerySeats)
            Placed(m, new Vector3(seat.X - DoorX + StandAside, T, seat.Z - NorthFace + StandOut), (seat.Beta + 2048 - StandTurn + 4096) % 4096,
                () => GalleryStand(m, StandHigh, 360, (int)seat.What + seat.X));
        return Done(m, header);
    }
    // (a stand's place from its player's, how far it's turned from facing him square, and its desk's height over the gallery's floor)
    private const float StandAside = -260, StandOut = 130, StandHigh = 900;
    private const int StandTurn = 128;

    // A music stand on the gallery, its foot at the origin, its desk facing +z: a turned gilt foot (the balustrade hides where a tripod's
    // legs would spread), the column, the orchestra's desk (BallroomProps.Band.cs) and round its back -- the side the room sees -- a gilt
    // rim, a boss in its middle
    private static void GalleryStand(CarMesh m, float height, float width, int seed)
    {
        HotelKit.Turned(m, Vector3.Zero, new[] { (80f, 0f), (62f, 26f), (16f, 64f) }, 4, GiltDeep);
        Tube(m, new[] { Y * 50, Y * (height - 150) }, 11, 4, GiltDeep);
        Desk(m, Y * height, width, 330, StandTilt, seed);
        var up = new Vector3(0, MathF.Cos(StandTilt), -MathF.Sin(StandTilt));
        var face = new Vector3(0, MathF.Sin(StandTilt), MathF.Cos(StandTilt));
        Vector3 Back(float x, float y) => Y * height + X * x + up * y - face * 14;
        float hw = width / 2 - 8, hh = 330 / 2f - 8;
        Tube(m, new[] { Back(-hw, -hh), Back(hw, -hh), Back(hw, hh), Back(-hw, hh), Back(-hw, -hh) }, 10, 3, GiltPale, closeA: false, closeB: false);
        Bead(m, Back(0, 10) - face * 8, 34, GiltPale);
    }
    // (the desk's tilt back from upright, as the orchestra's)
    private const float StandTilt = 0.36f;

    // A run of the balustrade from a to b (on the gallery's floor; its outward side to the walk's right, as Sweep's out): the cream marble
    // plinth, the walnut handrail on its gilt bead, gilt vase balusters about 215 apart between `from` and `to` (the room's x along the
    // front, its z along a return), leaving a newel's room round `skipAround`. `inner`: its inner side is seen too (the west return, looked
    // into from the room)
    private static void BalustradeRun(CarMesh m, Vector3 a, Vector3 b, float from, float to, float? skipAround = null, bool inner = false)
    {
        Sweep(m, new[] { a, b }, Y, inner ? PlinthBoth : PlinthOut, CreamMarble);
        var gilt = inner ? new[] { 0, 1, 2, 10, 11, 12 } : new[] { 0, 1, 2 };
        Sweep(m, new[] { a, b }, Y, inner ? HandrailBoth : HandrailOut, k => gilt.Contains(k) ? GiltPale : Walnut);
        // the balusters
        var way = Vector3.Normalize(b - a);
        float AlongOf(float v) => Math.Abs(way.X) > 0.5f ? (v - a.X) * way.X : (v - a.Z) * way.Z;
        (from, to) = (AlongOf(from), AlongOf(to));
        var spans = new List<(float, float)>();
        if (skipAround is { } skip) { var mid = AlongOf(skip); spans.Add((from, mid - NewelHalf)); spans.Add((mid + NewelHalf, to)); }
        else spans.Add((from, to));
        foreach (var (s0, s1) in spans)
        {
            var n = Math.Max(1, (int)MathF.Round((s1 - s0) / 215));
            for (var k = 0; k < n; k++)
            {
                var at = a + way * (s0 + (s1 - s0) * (k + 0.5f) / n);
                HotelKit.Turned(m, new Vector3(at.X, a.Y + PlinthHigh, at.Z), Baluster, 4, Gilt, 0.5f);
            }
        }
    }
    // (the plinth's profile: O out from the run's line, H up from the gallery's floor -- up its outer face, its top's bevel, across its top;
    // and down its inner face where that's seen)
    private static readonly (float O, float H)[] PlinthOut = { (PlinthHalf, 0), (PlinthHalf, 76), (PlinthHalf - 14, PlinthHigh), (-PlinthHalf + 14, PlinthHigh) };
    private static readonly (float O, float H)[] PlinthBoth = { (PlinthHalf, 0), (PlinthHalf, 76), (PlinthHalf - 14, PlinthHigh), (-PlinthHalf + 14, PlinthHigh), (-PlinthHalf, 76), (-PlinthHalf, 0) };
    // (the handrail's: the gilt bead under it, its outer face, rounded over its top -- and its inner face and bead)
    private static readonly (float O, float H)[] HandrailOut = { (36, 560), (44, 570), (44, 580), (36, 588), (70, 600), (74, 650), (56, 690), (0, RailHigh), (-56, 690), (-74, 650) };
    private static readonly (float O, float H)[] HandrailBoth =
    {
        (36, 560), (44, 570), (44, 580), (36, 588), (70, 600), (74, 650), (56, 690), (0, RailHigh), (-56, 690), (-74, 650), (-70, 600), (-36, 588), (-44, 580), (-44, 570), (-36, 560),
    };
    // (a baluster's turning: a square foot, a vase swelling low, a long neck, its head under the rail's bead)
    private static readonly (float R, float Y)[] Baluster = { (40, 0), (40, 30), (28, 56), (50, 160), (24, 360), (36, 468) };

    // A newel at its foot on the gallery's floor: a panelled cream marble pedestal over the handrail's height, a gilt panel on its front and
    // its east side, a gilt cap, a gilt urn on it with a flame of gilt leaves
    private static void Newel(CarMesh m, Vector3 c)
    {
        const float H = RailHigh + 60;
        HotelKit.BevelBox(m, c + Y * (H / 2), new Vector3(2 * NewelHalf, H, 2 * NewelHalf), 18, CreamMarble);
        HotelKit.Face(m, Gilt, Z, c + new Vector3(-66, 150, NewelHalf + 1), c + new Vector3(66, 150, NewelHalf + 1), c + new Vector3(66, H - 130, NewelHalf + 1), c + new Vector3(-66, H - 130, NewelHalf + 1));
        HotelKit.Face(m, Gilt, X, c + new Vector3(NewelHalf + 1, 150, -66), c + new Vector3(NewelHalf + 1, 150, 66), c + new Vector3(NewelHalf + 1, H - 130, 66), c + new Vector3(NewelHalf + 1, H - 130, -66));
        HotelKit.BevelBox(m, c + Y * (H + 26), new Vector3(2 * NewelHalf + 40, 52, 2 * NewelHalf + 40), 12, Gilt);
        HotelKit.Turned(m, c + Y * (H + 52), new[] { (46f, 0f), (36f, 28f), (80f, 104f), (74f, 160f), (40f, 188f), (50f, 206f), (0f, 222f) }, 6, Gilt);
        Flame(m, c + Y * (H + 274), 110, 32);
    }

    // ---- the gallery's back, on the wall behind the players (built into the doorcase's top body, a backdrop -- BallroomProps.Walls.Doors.cs
    // DoorcaseUpper): crimson velvet hung in rounded folds from a gilt pelmet under the cornice down to the floor, the length of the
    // gallery; over the players a valance of three swags drawn up into an arch -- the outer two deeper -- their fringe gold, a gilt rosette
    // over each join; the curtains gathered back at the ends to the balustrade's returns, a cord and a tassel round each; a candle sconce
    // either side between the players and the curtains
    internal static void GalleryBack(CarMesh m)
    {
        const float T = GalleryTop, PelmetFoot = BallroomRoom.WallHeight - 300, Half = ReturnX + 60;
        // the hanging, wall to wall of the gallery
        HotelKit.Drape(m, new Vector3(-Half, PelmetFoot, 30), new Vector3(Half, PelmetFoot, 30), PelmetFoot - T, 13, 70, Z, VelvetDeep, new[] { 1f, 1f }, 0, 4);
        // the pelmet over it, a rosette on its middle
        Rail(m, -Half - 30, Half + 30, PelmetFoot, 0, GalleryPelmet, k => k is 3 or 4 ? GiltPale : Gilt);
        Rosette(m, new Vector3(0, PelmetFoot + 70, 168), Vector3.Normalize(new Vector3(0, 0.25f, 1)), 54, GiltPale);
        // the valance: three swags, the middle one shallow, drawn up into an arch over the players
        var y = PelmetFoot + 6;
        var joins = new[] { -Half + 20, -Half / 3, Half / 3, Half - 20 };
        for (var k = 0; k < 3; k++)
            Swags(m, new Vector3(joins[k], y, 150), new Vector3(joins[k + 1], y, 150), k == 1 ? 190 : 330, 1, 100, Z, Velvet, Gilt, 6);
        foreach (var x in new[] { joins[1], joins[2] }) Rosette(m, new Vector3(x, y - 10, 236), Z, 44, Gilt);
        // the curtains gathered back at the ends, their cords and tassels
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Drape(m, new Vector3(s * Half, y - 20, 100), new Vector3(s * (Half - 420), y - 20, 100), y - 20 - T, 3, 80, Z, Velvet, new[] { 1f, 0.7f, 0.4f, 0.55f }, 0, 4);
            var tie = y - 20 - (y - 20 - T) * 2 / 3;
            Tube(m, new[] { new Vector3(s * (Half + 10), tie + 40, 90), new Vector3(s * (Half - 120), tie - 10, 230), new Vector3(s * (Half - 250), tie + 30, 170) }, 12, 4, Gilt);
            Tassel(m, new Vector3(s * (Half - 130), tie - 20, 232), 200, 40, Gilt, 5);
            GallerySconce(m, new Vector3(s * 930, T + 470, 110), s);
        }
    }
    // (the gallery's pelmet: a fascia under a moulded cornice, a bead at its foot -- smaller than the windows')
    private static readonly (float O, float H)[] GalleryPelmet =
    {
        (150, 0), (150, 120), (150, 120), (134, 160), (112, 166), (96, 156), (96, 156), (86, 152), (14, 152), (0, 144), (0, 144), (0, 0),
    };

    // A candle sconce on the gallery's back at `at` (its foot on the hanging): a gilt cartouche, one arm curving out and up from it to a
    // dish, the candle burning in it, a crystal drop under the dish; `side` which way the arm leans (outwards)
    private static void GallerySconce(CarMesh m, Vector3 at, float side)
    {
        HotelKit.Lathe(m, at, Z, X * 0.75f, Y * 1.2f, new[] { (54f, 0f), (54f, 12f), (38f, 26f), (12f, 34f), (0f, 36f) }, 6, _ => Gilt);
        var arm = Curve(new[] { at + new Vector3(0, -30, 30), at + new Vector3(side * 50, -80, 120), at + new Vector3(side * 90, -20, 190), at + new Vector3(side * 100, 70, 200) }, 1);
        Tube(m, arm, i => 15 - i * 2f, 4, Gilt, closeA: false);
        var cup = at + new Vector3(side * 100, 80, 200);
        HotelKit.Turned(m, cup, new[] { (0f, 0f), (20f, 0f), (58f, 16f), (22f, 24f), (0f, 24f) }, 5, Gilt);
        Candle(m, cup + Y * 24, 200, 20, 5);
        Drop(m, cup - Y * 8, 100, 20, side > 0 ? 1 : 2);
    }
}

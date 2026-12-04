using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's walls (bodies 0-39 of the arcade's own entity): the north and west walls the camera looks at, each a run of bodies
// standing against the room's invisible wall cells (ArcadeRoom), drawn into the background. Each segment, from the floor up:
//   - a black skirting board;
//   - the wainscot: raised panels in dark violet, a steel chair rail over them with a cyan neon tube under its lip;
//   - the upper wall in deep navy, its bays framed by thin mouldings and painted with an arcade mural in blacklight colours (stars,
//     triangles, zigzags, rings, dots), and the games' posters in bevelled frames over the machines' heads;
//   - the frieze: a black band with a pink neon tube and a cyan one along it, under a steel cap;
//   - a pilaster at its joint with the next, black with a violet tube inset up it.
// Modelled facing +z, its face on z 0 (the wall's own cells behind it); the west wall's are the same turned to face +x. A segment at the
// end of a wall has a pier: the wall's thickness, seen from the open side.
internal static partial class ArcadeProps
{
    public const int WallFirst = 0, WallLast = 39;
    public const float WallTall = 3072, WallDado = 1000, WallFriezeFoot = 2700, WallThick = 512;

    // (the walls' finishes: lit, their bases low in their ramps)
    private static readonly Finish WallBlack = new(3 * 16 + 1, 0.45f), WallViolet = new(13 * 16 + 4, 0.55f), WallVioletRaised = new(13 * 16 + 5, 0.6f),
        WallNavy = new(12 * 16 + 4, 0.4f), WallMould = new(13 * 16 + 7, 0.6f), WallSteel = new(3 * 16 + 5, 0.9f), WallPosterGold = new(6 * 16 + 5, 1f);
    // (glowing: the neon tubes, the mural's blacklight paint)
    private const int TubePink = 4 * 16 + 15, TubePinkEdge = 4 * 16 + 12, TubeCyan = 10 * 16 + 15, TubeCyanEdge = 10 * 16 + 12,
        TubeViolet = 1, TubeVioletEdge = 13 * 16 + 9;
    private static readonly int[] MuralPaint = { 4 * 16 + 13, 10 * 16 + 4, 15 * 16 + 4, 8 * 16 + 4, 15 * 16 + 2, 1 };

    // The walls: each segment's length, its posters (their middles along it, their pictures), a pilaster at its start or end, a pier at
    // its end (the wall's last). The north wall runs west to east with the lift's doorway (16,256-17,536) between its 4th and 5th; the
    // west wall north to south.
    public sealed record WallSegment(int Generic, string Name, float Length, (float At, Poster Art)[] Posters, bool PilasterStart, bool PilasterEnd, bool Pier, bool West, int Seed);
    public enum Poster { SaucerAttack, RabbibunnyRun, TwinsunTilt, BuBeat, GrabAGrobo, DinoflySkies, CloverQuest, MagicBall, Holomap, GrandPrix, SpheroRoll, MosquibeeSwarm }

    // (north: the segments' west ends 8,192, 10,240, 12,288, 14,336 | the doorway | 17,536, 19,008; west: from 8,192 south, 2,048 each; the
    // posters either side of the doorway clear of the ARCADE neon over it, 2,400 wide)
    public static readonly WallSegment[] WallSegments =
    {
        new(0, "the arcade's north wall, its west end", 2048, new[] { (-500f, Poster.TwinsunTilt), (520f, Poster.SaucerAttack) }, true, true, false, false, 11),
        new(1, "the arcade's north wall, over the cabinets", 2048, new[] { (-480f, Poster.RabbibunnyRun), (480f, Poster.MosquibeeSwarm) }, false, true, false, false, 12),
        new(2, "the arcade's north wall, over the cabinets (2)", 2048, new[] { (-480f, Poster.CloverQuest), (480f, Poster.MagicBall) }, false, true, false, false, 13),
        new(3, "the arcade's north wall, over the cranes", 1920, new[] { (-560f, Poster.GrabAGrobo), (100f, Poster.DinoflySkies) }, false, false, false, false, 14),
        new(4, "the arcade's north wall, over the lanes", 1472, new[] { (360f, Poster.SpheroRoll) }, false, true, false, false, 15),
        new(5, "the arcade's north wall, its east end", 1472, new[] { (-60f, Poster.GrandPrix) }, false, false, true, false, 16),
        new(10, "the arcade's west wall, its north end", 2048, new[] { (-480f, Poster.Holomap), (480f, Poster.TwinsunTilt) }, true, true, false, true, 21),
        new(11, "the arcade's west wall, over the pinballs", 2048, new[] { (-480f, Poster.BuBeat), (480f, Poster.SaucerAttack) }, false, true, false, true, 22),
        new(12, "the arcade's west wall, by the vending machine", 2048, new[] { (-480f, Poster.GrandPrix), (520f, Poster.MagicBall) }, false, true, false, true, 23),
        new(13, "the arcade's west wall, over the prizes", 2048, Array.Empty<(float, Poster)>(), false, true, false, true, 24),
        new(14, "the arcade's west wall, its south end", 2048, Array.Empty<(float, Poster)>(), false, false, true, true, 25),
    };
    // the lift's lintel: the wall over its doors (their header reaches 2,048), the frieze run on over it
    public const int WallLintel = 6, LiftCar = 7;
    public const float LintelWide = 1280;

    // The posters: a body each for each picture on each wall it hangs on (16-), placed with the wall
    public const int PosterFirst = 16;
    public static readonly (Poster Art, bool West)[] PosterBodies =
        WallSegments.SelectMany(w => w.Posters.Select(p => (p.Art, w.West))).Distinct().ToArray();
    public static int PosterGeneric(Poster art, bool west) => PosterFirst + Array.IndexOf(PosterBodies, (art, west));

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> WallBodies =>
        WallSegments.Select(s => (s.Generic, s.Name, (Func<byte[], Body>)(h => BuildWall(h, s))))
            .Concat(PosterBodies.Select(p => (PosterGeneric(p.Art, p.West), $"the arcade's poster of {p.Art}{(p.West ? " (west wall)" : "")}", (Func<byte[], Body>)(h => BuildPoster(h, p.Art, p.West)))))
            .Append((WallLintel, "the arcade's north wall over the lift", h => BuildLintel(h)))
            .Append((LiftCar, "the arcade lift's car", h => BuildLiftCar(h)));

    // The walls are drawn into the background and stood against solid cells: a thin box on the face is enough to sort them behind
    // everything in the room
    public static short[]? WallBox(int generic)
    {
        if (generic == LiftCar) return new short[] { -512, 0, 0, 512, 2048, 40 };
        if (generic == WallLintel) return new short[] { -(short)(LintelWide / 2), 2048, -40, (short)(LintelWide / 2), (short)WallTall, 10 };
        if (generic >= PosterFirst && generic < PosterFirst + PosterBodies.Length)
        {
            short hw = (short)(PosterHalfWide + 60), y0 = (short)(PosterMidY - PosterHalfTall - 60), y1 = (short)(PosterMidY + PosterHalfTall + 60);
            return PosterBodies[generic - PosterFirst].West ? new short[] { -10, y0, (short)-hw, 40, y1, hw } : new short[] { (short)-hw, y0, -10, hw, y1, 40 };
        }
        if (WallSegments.FirstOrDefault(s => s.Generic == generic) is not { } w) return null;
        short half = (short)(w.Length / 2);
        return w.West ? new short[] { -40, 0, (short)-half, 10, (short)WallTall, half } : new short[] { (short)-half, 0, -40, half, (short)WallTall, 10 };
    }

    private static Body BuildWall(byte[] header, WallSegment s)
    {
        var m = new CarMesh(s.Name, new[] { -1 }) { Limit = 1100 };
        float half = s.Length / 2;
        // (a west segment is turned a quarter round onto the west wall, its -x end to the south: built with its ends swapped, its start
        // (the corner's end) is the north one and its end the south, and a poster's At is along +z)
        var w = s.West ? -1 : 1;
        WallBands(m, -half, half, 0, s.Seed, s.Posters.Select(p => p.At * w).ToArray());
        if (s.PilasterStart) WallPilaster(m, -half * w + 50 * w);
        if (s.PilasterEnd) WallPilaster(m, half * w - 50 * w);
        if (s.Pier) WallPier(m, half * w, w);
        if (s.West) m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X));
        return m.ToBody(header);
    }

    // The bands of a stretch of wall from x0 to x1, starting at height y0 (the lintel's from its doors' header)
    private static void WallBands(CarMesh m, float x0, float x1, float y0, int seed, float[] posterAt)
    {
        float len = x1 - x0, mid = (x0 + x1) / 2;
        if (y0 <= 0)
        {
            // the skirting, the wainscot's ground, its raised panels, the chair rail with its tube
            HotelKit.BevelBox(m, new Vector3(mid, 70, 14), new Vector3(len, 140, 28), 8, WallBlack);
            HotelKit.Face(m, WallViolet, Vector3.UnitZ, new Vector3(x0, 140, 0), new Vector3(x1, 140, 0), new Vector3(x1, WallDado, 0), new Vector3(x0, WallDado, 0));
            var panels = Math.Max(1, (int)MathF.Round(len / 680));
            var pw = len / panels;
            for (var i = 0; i < panels; i++)
            {
                var cx = x0 + pw * (i + 0.5f);
                Citadel.CitadelProps.ClubFrame(m, new Vector3(cx, 570, 0), pw / 2 - 90, 330, new[] { (0f, 22f), (34f, 0f) }, WallVioletRaised, WallVioletRaised);
                // (a thin moulding round each panel, a step proud of the ground)
                Citadel.CitadelProps.ClubFrame(m, new Vector3(cx, 570, 0), pw / 2 - 56, 364, new[] { (0f, 0f), (6f, 10f), (16f, 10f), (22f, 0f) }, WallMould);
            }
            HotelKit.BevelBox(m, new Vector3(mid, WallDado + 30, 22), new Vector3(len, 60, 44), 14, WallSteel);
            WallTube(m, new Vector3(x0, WallDado - 22, 18), new Vector3(x1, WallDado - 22, 18), 12, TubeCyan, TubeCyanEdge);
        }
        // the upper wall and its bays' mouldings
        float upper = Math.Max(y0, WallDado + 60);
        HotelKit.Face(m, WallNavy, Vector3.UnitZ, new Vector3(x0, upper, 0), new Vector3(x1, upper, 0), new Vector3(x1, WallFriezeFoot, 0), new Vector3(x0, WallFriezeFoot, 0));
        if (y0 <= 0)
        {
            var bays = Math.Max(1, (int)MathF.Round(len / 1024));
            var bw = len / bays;
            for (var i = 0; i < bays; i++)
                Citadel.CitadelProps.ClubFrame(m, new Vector3(x0 + bw * (i + 0.5f), (upper + WallFriezeFoot) / 2, 0), bw / 2 - 70, (WallFriezeFoot - upper) / 2 - 70,
                    new[] { (0f, 0f), (8f, 12f), (20f, 12f), (26f, 0f) }, WallMould);
            WallMural(m, x0 + 90, x1 - 90, upper + 90, WallFriezeFoot - 90, seed, posterAt);
        }
        // the frieze: its black band, the two tubes along it, the steel cap over it
        HotelKit.BevelBox(m, new Vector3(mid, (WallFriezeFoot + WallTall - 40) / 2, 25), new Vector3(len, WallTall - 40 - WallFriezeFoot, 50), 10, WallBlack);
        WallTube(m, new Vector3(x0, WallFriezeFoot + 100, 58), new Vector3(x1, WallFriezeFoot + 100, 58), 16, TubePink, TubePinkEdge);
        WallTube(m, new Vector3(x0, WallFriezeFoot + 250, 58), new Vector3(x1, WallFriezeFoot + 250, 58), 12, TubeCyan, TubeCyanEdge);
        HotelKit.BevelBox(m, new Vector3(mid, WallTall - 20, 36), new Vector3(len, 40, 72), 10, WallSteel);
    }

    // A neon tube from a to b: its face towards the room in the bright colour, its top and bottom facets in the edge colour -- round
    // enough to read as a tube
    private static void WallTube(CarMesh m, Vector3 a, Vector3 b, float r, int bright, int edge, Vector3? facing = null)
    {
        var along = Vector3.Normalize(b - a);
        var up = MathF.Abs(along.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var side = Vector3.Normalize(Vector3.Cross(up, along));
        if (facing is { } f ? Vector3.Dot(side, f) < 0 : side.Z < 0) side = -side;
        up = Vector3.Normalize(Vector3.Cross(along, side));
        const int n = 6;
        Vector3 Ring(Vector3 c, int k) { var t = MathF.PI * k / (n - 1) - MathF.PI / 2; return c + (side * MathF.Cos(t) + up * MathF.Sin(t)) * r; }
        var ra = Enumerable.Range(0, n).Select(k => m.P(0, Ring(a, k))).ToArray();
        var rb = Enumerable.Range(0, n).Select(k => m.P(0, Ring(b, k))).ToArray();
        var mid = (a + b) / 2;
        for (var k = 0; k + 1 < n; k++)
        {
            var colour = k == 0 || k == n - 2 ? edge : bright;
            var quad = new[] { ra[k], rb[k], rb[k + 1], ra[k + 1] };
            var centre = quad.Aggregate(Vector3.Zero, (acc, h) => acc + m.At(h)) / 4;
            m.In(quad, colour, centre + (centre - mid - along * Vector3.Dot(centre - mid, along)) * 100, unlit: true);
        }
    }

    // The mural over the upper wall: blacklight paint in arcade shapes, scattered so none crowds another, kept off the posters
    private static void WallMural(CarMesh m, float x0, float x1, float y0, float y1, int seed, float[] posterAt)
    {
        var rnd = new Random(seed * 7919);
        var placed = new List<Vector2>();
        // (bold: a shape under about 40 units a stroke reads as speckle at the game's scale -- 2026-12-04's first look)
        var count = (int)((x1 - x0) / 430);
        const float grow = 1.9f;
        const float z = 1.5f;
        for (var tries = 0; tries < 600 && placed.Count < count; tries++)
        {
            var p = new Vector2(x0 + (float)rnd.NextDouble() * (x1 - x0), y0 + (float)rnd.NextDouble() * (y1 - y0));
            if (posterAt.Any(px => MathF.Abs(p.X - px) < 450 && p.Y > 1800)) continue;
            if (placed.Any(q => Vector2.DistanceSquared(p, q) < 420 * 420)) continue;
            if (p.Y < y0 + 120 || p.Y > y1 - 120) continue;
            placed.Add(p);
            var colour = MuralPaint[rnd.Next(MuralPaint.Length)];
            var turn = (float)(rnd.NextDouble() * MathF.Tau);
            Vector3 At(float dx, float dy) { dx *= grow; dy *= grow; return new(p.X + dx * MathF.Cos(turn) - dy * MathF.Sin(turn), p.Y + dx * MathF.Sin(turn) + dy * MathF.Cos(turn), z); }
            switch (rnd.Next(6))
            {
                case 0: // a four-point star
                    {
                        float r = 50 + rnd.Next(30), w = r * 0.28f;
                        HotelKit.Unlit(m, colour, Vector3.UnitZ, At(0, r), At(-w, 0), At(0, -r), At(w, 0));
                        HotelKit.Unlit(m, colour, Vector3.UnitZ, At(r, 0), At(0, w), At(-r, 0), At(0, -w));
                        break;
                    }
                case 1: // a triangle's outline
                    {
                        float r = 60 + rnd.Next(30), t = 14;
                        for (var k = 0; k < 3; k++)
                        {
                            float a0 = MathF.Tau * k / 3, a1 = MathF.Tau * (k + 1) / 3;
                            HotelKit.Unlit(m, colour, Vector3.UnitZ, At(r * MathF.Cos(a0), r * MathF.Sin(a0)), At(r * MathF.Cos(a1), r * MathF.Sin(a1)),
                                At((r - t) * MathF.Cos(a1), (r - t) * MathF.Sin(a1)), At((r - t) * MathF.Cos(a0), (r - t) * MathF.Sin(a0)));
                        }
                        break;
                    }
                case 2: // a zigzag
                    {
                        const float w = 13;
                        for (var k = 0; k < 4; k++)
                        {
                            float xa = -75 + k * 38, xb = xa + 38, ya = k % 2 == 0 ? -22 : 22, yb = -ya;
                            HotelKit.Unlit(m, colour, Vector3.UnitZ, At(xa, ya - w), At(xb, yb - w), At(xb, yb + w), At(xa, ya + w));
                        }
                        break;
                    }
                case 3: // a ring
                    WallRing(m, colour, (dx, dy) => At(dx, dy), 0, 0, 40 + rnd.Next(20), 12, 10);
                    break;
                case 4: // a squiggle: three half-rings, each the other way up
                    for (var arc = 0; arc < 3; arc++) WallRing(m, colour, (dx, dy) => At(dx, dy), -52 + arc * 52, 0, 26, 11, 4, MathF.PI, arc % 2 == 0 ? 1 : -1);
                    break;
                default: // a cluster of dots
                    for (var k = 0; k < 4; k++)
                    {
                        float dx = -40 + rnd.Next(80), dy = -40 + rnd.Next(80), s = 10 + rnd.Next(6);
                        HotelKit.Unlit(m, colour, Vector3.UnitZ, At(dx - s, dy - s), At(dx + s, dy - s), At(dx + s, dy + s), At(dx - s, dy + s));
                    }
                    break;
            }
        }
    }


    // A glowing disc (an ellipse, turned by `turn`) as a fan round one middle point, and a ring as a strip: points shared, so few
    private static void WallFan(CarMesh m, int colour, Func<float, float, Vector3> at, float cx, float cy, float rx, float ry, int n)
    {
        var c = m.P(0, at(cx, cy));
        var rim = Enumerable.Range(0, n).Select(k => m.P(0, at(cx + rx * MathF.Cos(MathF.Tau * k / n), cy + ry * MathF.Sin(MathF.Tau * k / n)))).ToArray();
        for (var k = 0; k < n; k++) m.In(new[] { c, rim[k], rim[(k + 1) % n] }, colour, m.At(c) + Vector3.UnitZ * 1000, unlit: true);
    }
    private static void WallRing(CarMesh m, int colour, Func<float, float, Vector3> at, float cx, float cy, float r, float t, int n, float arc = MathF.Tau, float flip = 1)
    {
        var closed = arc >= MathF.Tau - 0.001f;
        var count = closed ? n : n + 1;
        Vector3 On(float rr, int k) { var a = arc * k / n; return at(cx + rr * MathF.Cos(a), cy + flip * rr * MathF.Sin(a)); }
        var outer = Enumerable.Range(0, count).Select(k => m.P(0, On(r, k))).ToArray();
        var inner = Enumerable.Range(0, count).Select(k => m.P(0, On(r - t, k))).ToArray();
        for (var k = 0; k < n; k++)
        {
            int k1 = closed ? (k + 1) % n : k + 1;
            m.In(new[] { outer[k], outer[k1], inner[k1], inner[k] }, colour, m.At(outer[k]) + Vector3.UnitZ * 1000, unlit: true);
        }
    }

    // A pilaster at x: black, bevelled, standing proud of the wall the whole height, a violet tube inset up its face
    private static void WallPilaster(CarMesh m, float x)
    {
        HotelKit.BevelBox(m, new Vector3(x, WallTall / 2, 36), new Vector3(100, WallTall, 72), 14, WallBlack);
        WallTube(m, new Vector3(x, 160, 74), new Vector3(x, WallFriezeFoot - 40, 74), 12, TubeViolet, TubeVioletEdge);
    }

    // The wall's end seen from the open side: a pier the wall's thickness deep, its cap and its skirting turned round it
    // (at x, its end face towards `out`: +1 the wall's +x end, -1 its -x end)
    private static void WallPier(CarMesh m, float x, int end = 1)
    {
        HotelKit.BevelBox(m, new Vector3(x - 60 * end, WallTall / 2, (60 - WallThick) / 2), new Vector3(120, WallTall, WallThick + 60), 16, WallBlack);
        var face = new Vector3(end, 0, 0);
        WallTube(m, new Vector3(x + 2 * end, 160, -WallThick + 60), new Vector3(x + 2 * end, 160, 40), 12, TubeCyan, TubeCyanEdge, face);
        WallTube(m, new Vector3(x + 2 * end, WallFriezeFoot + 100, -WallThick + 60), new Vector3(x + 2 * end, WallFriezeFoot + 100, 40), 14, TubePink, TubePinkEdge, face);
    }

    // ---- the posters: a bevelled gold frame, the picture in it, the game's name across its foot
    public const float PosterHalfWide = 230, PosterHalfTall = 310, PosterMidY = 2340;

    private static Body BuildPoster(byte[] header, Poster art, bool west)
    {
        var m = new CarMesh($"the arcade's poster of {art}", new[] { -1 }) { Limit = 1100 };
        WallPoster(m, 0, art);
        if (west) m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X));
        return m.ToBody(header);
    }

    private static void WallPoster(CarMesh m, float at, Poster art)
    {
        var from = m.Count;
        float hw = PosterHalfWide, hh = PosterHalfTall, y = PosterMidY;
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, y, 0), hw, hh, new[] { (0f, 6f), (10f, 26f), (34f, 30f), (46f, 14f), (52f, 0f) }, WallPosterGold);
        var p = new PosterCanvas(m, y, 7);
        switch (art)
        {
            case Poster.SaucerAttack:
                p.Rect(3 * 16 + 0, -hw, hw, -hh, hh);
                foreach (var (sx, sy) in new[] { (-170f, 250f), (-60f, 200f), (120f, 260f), (180f, 120f), (-190f, 60f), (40f, 60f), (-120f, -40f), (150f, -20f) }) p.Star(3 * 16 + 15, sx, sy, 10);
                p.Ellipse(8 * 16 + 4, 0, 120, 150, 40, 12);
                p.Ellipse(10 * 16 + 14, 0, 150, 70, 45, 10);
                p.Tri(15 * 16 + 4, (-20, 80), (20, 80), (0, -120));
                p.Rect(4 * 16 + 13, -150, 150, -170, -150);
                p.Title("SUP SAUCER", "ATTACK", 15 * 16 + 5);
                break;
            case Poster.RabbibunnyRun:
                p.Rect(15 * 16 + 2, -hw, hw, -hh, hh);
                p.Ellipse(3 * 16 + 15, 0, 60, 90, 80, 12);
                p.Ellipse(3 * 16 + 15, -45, 200, 28, 90, 8);
                p.Ellipse(3 * 16 + 15, 45, 200, 28, 90, 8);
                p.Ellipse(4 * 16 + 13, -45, 200, 14, 70, 8);
                p.Ellipse(4 * 16 + 13, 45, 200, 14, 70, 8);
                p.Ellipse(3 * 16 + 0, -30, 75, 10, 12, 6);
                p.Ellipse(3 * 16 + 0, 30, 75, 10, 12, 6);
                foreach (var xx in new[] { -180f, -100f, 100f, 180f }) p.Rect(12 * 16 + 4, xx - 8, xx + 8, -150, 20);
                p.Rect(12 * 16 + 4, -180, 180, -158, -142);
                p.Title("RABBIBUNNY", "RUN", 3 * 16 + 15);
                break;
            case Poster.TwinsunTilt:
                p.Rect(12 * 16 + 5, -hw, hw, -hh, hh);
                p.Ellipse(15 * 16 + 5, -60, 170, 70, 70, 12);
                p.Ellipse(15 * 16 + 2, 70, 140, 55, 55, 12);
                p.Tri(3 * 16 + 14, (-160, -60), (-20, -110), (-160, -100));
                p.Tri(3 * 16 + 14, (160, -60), (20, -110), (160, -100));
                p.Ellipse(3 * 16 + 13, 0, -20, 26, 26, 10);
                p.Title("TWINSUN", "TILT", 15 * 16 + 5);
                break;
            case Poster.BuBeat:
                p.Rect(3 * 16 + 0, -hw, hw, -hh, hh);
                p.Arrow(4 * 16 + 15, -90, 160, 0); p.Arrow(10 * 16 + 15, 90, 160, 2); p.Arrow(15 * 16 + 5, -90, 0, 1); p.Arrow(8 * 16 + 6, 90, 0, 3);
                p.Title("BU BEAT", null, 1);
                break;
            case Poster.GrabAGrobo:
                p.Rect(10 * 16 + 8, -hw, hw, -hh, hh);
                p.Ellipse(12 * 16 + 9, 0, 40, 100, 90, 12);
                p.Ellipse(12 * 16 + 7, -110, 60, 50, 70, 8);
                p.Ellipse(12 * 16 + 7, 110, 60, 50, 70, 8);
                p.Rect(12 * 16 + 9, -14, 14, -80, 0);
                p.Rect(3 * 16 + 12, -6, 6, 140, 300);
                p.Tri(3 * 16 + 12, (-60, 140), (0, 160), (-40, 110));
                p.Tri(3 * 16 + 12, (60, 140), (0, 160), (40, 110));
                p.Title("GRAB-A", "GROBO", 4 * 16 + 15);
                break;
            case Poster.DinoflySkies:
                p.Rect(12 * 16 + 10, -hw, hw, -hh, hh);
                p.Ellipse(3 * 16 + 15, -120, 220, 70, 30, 8);
                p.Ellipse(3 * 16 + 15, 110, 250, 60, 26, 8);
                p.Ellipse(8 * 16 + 6, 0, 90, 60, 40, 10);
                p.Tri(8 * 16 + 9, (-40, 100), (-200, 200), (-150, 60));
                p.Tri(8 * 16 + 9, (40, 100), (200, 200), (150, 60));
                p.Ellipse(8 * 16 + 6, 70, 130, 30, 24, 8);
                p.Title("DINOFLY", "SKIES", 15 * 16 + 5);
                break;
            case Poster.CloverQuest:
                p.Rect(8 * 16 + 1, -hw, hw, -hh, hh);
                foreach (var (dx, dy) in new[] { (-55f, 55f), (55f, 55f), (-55f, -55f), (55f, -55f) }) p.Ellipse(8 * 16 + 8, dx, 110 + dy, 62, 62, 10);
                p.Rect(8 * 16 + 4, -10, 10, -100, 60);
                p.Title("CLOVER", "QUEST", 15 * 16 + 5);
                break;
            case Poster.MagicBall:
                p.Rect(13 * 16 + 2, -hw, hw, -hh, hh);
                p.Ellipse(15 * 16 + 3, 0, 100, 130, 130, 14);
                p.Ellipse(15 * 16 + 5, -40, 140, 40, 40, 10);
                p.Ellipse(4 * 16 + 13, 50, 60, 30, 30, 8);
                p.Title("MAGIC BALL", "MANIA", 10 * 16 + 15);
                break;
            case Poster.Holomap:
                p.Rect(3 * 16 + 0, -hw, hw, -hh, hh);
                p.Ellipse(10 * 16 + 6, 0, 100, 150, 150, 14);
                foreach (var dy in new[] { -90f, -30f, 30f, 90f }) p.Rect(10 * 16 + 14, -140 + MathF.Abs(dy) / 2, 140 - MathF.Abs(dy) / 2, 100 + dy - 4, 100 + dy + 4);
                p.Rect(10 * 16 + 14, -4, 4, -50, 250);
                p.Title("HOLOMAP", null, 10 * 16 + 15);
                break;
            case Poster.GrandPrix:
                p.Rect(4 * 16 + 3, -hw, hw, -hh, hh);
                for (var i = 0; i < 6; i++) for (var j = 0; j < 4; j++) if ((i + j) % 2 == 0) p.Rect(3 * 16 + 15, -150 + i * 50, -100 + i * 50, 140 + j * 40, 180 + j * 40);
                p.Rect(15 * 16 + 4, -160, 160, -10, 50);
                p.Tri(15 * 16 + 4, (-60, 50), (40, 50), (0, 100));
                p.Ellipse(3 * 16 + 1, -100, -20, 40, 40, 8);
                p.Ellipse(3 * 16 + 1, 100, -20, 40, 40, 8);
                p.Title("TWINSUN", "GRAND PRIX", 3 * 16 + 15);
                break;
            case Poster.SpheroRoll:
                p.Rect(6 * 16 + 4, -hw, hw, -hh, hh);
                foreach (var (r, c) in new[] { (170f, 4 * 16 + 13), (120f, 3 * 16 + 15), (75f, 10 * 16 + 14), (34f, 15 * 16 + 5) }) p.Ellipse(c, 0, 110, r, r, 14);
                p.Title("SPHERO", "ROLL", 3 * 16 + 15);
                break;
            case Poster.MosquibeeSwarm:
                p.Rect(8 * 16 + 2, -hw, hw, -hh, hh);
                foreach (var (bx, by) in new[] { (-100f, 200f), (90f, 230f), (0f, 90f), (-140f, 40f), (140f, 60f) })
                {
                    p.Ellipse(15 * 16 + 4, bx, by, 34, 22, 8);
                    p.Rect(3 * 16 + 0, bx - 5, bx + 5, by - 22, by + 22);
                    p.Ellipse(3 * 16 + 15, bx - 14, by + 30, 20, 12, 6);
                    p.Ellipse(3 * 16 + 15, bx + 14, by + 30, 20, 12, 6);
                }
                p.Title("MOSQUIBEE", "SWARM", 15 * 16 + 5);
                break;
        }
        m.MoveFrom(from, v => v + new Vector3(at, 0, 0));
    }

    // A poster's picture, drawn on a plane facing +z centred on x 0 and the poster's middle; each shape a layer proud of the last
    private sealed class PosterCanvas(CarMesh m, float midY, float z0)
    {
        private float z = z0;
        private Vector3 P(float x, float y) => new(x, midY + y, z);
        private void Next() => z += 0.6f;
        public void Rect(int c, float x0, float x1, float y0, float y1) { HotelKit.Unlit(m, c, Vector3.UnitZ, P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1)); Next(); }
        public void Tri(int c, (float X, float Y) a, (float X, float Y) b, (float X, float Y) d) { HotelKit.Unlit(m, c, Vector3.UnitZ, P(a.X, a.Y), P(b.X, b.Y), P(d.X, d.Y)); Next(); }
        public void Ellipse(int c, float cx, float cy, float rx, float ry, int n) { WallFan(m, c, P, cx, cy, rx, ry, Math.Min(n, 10)); Next(); }
        public void Star(int c, float cx, float cy, float r) { Tri(c, (cx, cy + r), (cx - r * 0.3f, cy), (cx + r * 0.3f, cy)); Tri(c, (cx, cy - r), (cx + r * 0.3f, cy), (cx - r * 0.3f, cy)); }
        // an arrow in a box: 0 up, 1 left, 2 right, 3 down
        public void Arrow(int c, float cx, float cy, int dir)
        {
            Rect(3 * 16 + 2, cx - 70, cx + 70, cy - 70, cy + 70);
            (float X, float Y) R((float X, float Y) p) => dir switch { 0 => p, 1 => (-p.Y, p.X), 2 => (p.Y, -p.X), _ => (p.X, -p.Y) };
            var tip = R((0, 50)); var l = R((-45, 0)); var r = R((45, 0));
            Tri(c, (cx + tip.X, cy + tip.Y), (cx + l.X, cy + l.Y), (cx + r.X, cy + r.Y));
            var a = R((-18, 0)); var b = R((18, 0)); var d = R((18, -50)); var e = R((-18, -50));
            HotelKit.Unlit(m, c, Vector3.UnitZ, P(cx + a.X, cy + a.Y), P(cx + b.X, cy + b.Y), P(cx + d.X, cy + d.Y), P(cx + e.X, cy + e.Y)); Next();
        }
        // the name's band across the poster's foot: black, the title a bold bar in its colour with a thinner one under it -- at the game's
        // scale (a unit about 0.047 of a pixel) letters a poster's width could hold read as speckle (the first try, 2026-12-04); the names
        // are kept for the cabinets' and the people's words
        public void Title(string top, string? bottom, int colour)
        {
            _ = top; _ = bottom;
            const float band = 150;
            Rect(3 * 16 + 0, -PosterHalfWide, PosterHalfWide, -PosterHalfTall, -PosterHalfTall + band);
            Rect(colour, -PosterHalfWide + 50, PosterHalfWide - 50, -PosterHalfTall + 70, -PosterHalfTall + 125);
            Rect(colour, -PosterHalfWide + 110, PosterHalfWide - 110, -PosterHalfTall + 25, -PosterHalfTall + 50);
        }
    }

    // ---- the wall over the lift: its doors' header reaches 2,048; the upper wall and the frieze run on over it
    private static Body BuildLintel(byte[] header)
    {
        var m = new CarMesh("the arcade's north wall over the lift", new[] { -1 }) { Limit = 1100 };
        WallBands(m, -LintelWide / 2, LintelWide / 2, 2048, 0, Array.Empty<float>());
        return m.ToBody(header);
    }

    // ---- the lift's car: the doorway's depth (its back on z 0, 512 behind the doors), its walls ribbed steel, a brass handrail across
    // the back on its standoffs, the floor buttons' panel on the right, a strip light under the lintel
    private static Body BuildLiftCar(byte[] header)
    {
        var m = new CarMesh("the arcade lift's car", new[] { -1 }) { Limit = 1100 };
        const float half = 512, depth = 512, tall = 2048;
        // the back wall and the sides: steel panels, ribbed
        HotelKit.HardBox(m, new Vector3(0, tall / 2, 10), new Vector3(2 * half, tall, 20), Steel);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.HardBox(m, new Vector3(s * (half - 10), tall / 2, depth / 2), new Vector3(20, tall, depth), SteelDark);
        for (var x = -half + 90; x < half - 40; x += 110)
            HotelKit.BevelBox(m, new Vector3(x, tall / 2, 28), new Vector3(40, tall - 240, 16), 6, Rib);
        // the handrail on its standoffs
        HotelKit.Rod(m, new Vector3(-half + 80, 900, 80), new Vector3(half - 80, 900, 80), 22, Brass, 6);
        foreach (var x in new[] { -half + 120, 0f, half - 120 }) HotelKit.Rod(m, new Vector3(x, 900, 20), new Vector3(x, 900, 80), 12, Brass, 5);
        // the buttons' panel on the right side, facing the car's middle
        HotelKit.BevelBox(m, new Vector3(half - 32, 1250, 300), new Vector3(24, 300, 140), 6, SteelDark);
        foreach (var (y, c) in new[] { (1330f, LampAmber), (1250f, LampGreen), (1170f, ButtonRed) })
            HotelKit.Unlit(m, c, -Vector3.UnitX, new Vector3(half - 46, y - 18, 280), new Vector3(half - 46, y - 18, 320), new Vector3(half - 46, y + 18, 320), new Vector3(half - 46, y + 18, 280));
        // the strip light under the top
        HotelKit.Unlit(m, StripLight, -Vector3.UnitY, new Vector3(-half + 60, tall - 30, 60), new Vector3(half - 60, tall - 30, 60), new Vector3(half - 60, tall - 30, depth - 60), new Vector3(-half + 60, tall - 30, depth - 60));
        HotelKit.HardBox(m, new Vector3(0, tall - 10, depth / 2), new Vector3(2 * half, 20, depth), SteelDark);
        return m.ToBody(header);
    }
}

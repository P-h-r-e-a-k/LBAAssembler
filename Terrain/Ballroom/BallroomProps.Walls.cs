using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's walls' dressing (10-59), every piece against the north wall's face or the west wall's (BallroomRoom: the walls painted with
// skirting, a panelled dado, silk, a frieze and a cornice; these stand in front of them), drawn into the background as the bricks are:
//   - the pilasters at a rhythm of a bay (3,072) -- a walnut plinth, a gilt base, an ivory shaft fluted in gilt fillets, a gilded Corinthian
//     capital under the frieze; candle sconces on them, two lights each, a crystal drop under each;
//   - the bays between: tall arched windows onto a night sky with its stars (a gilt architrave round the arch, a keystone, the sill, the
//     glazing bars round the panes, a fanlight), each dressed in crimson velvet -- the curtains drawn back to their tie-backs and tassels,
//     the swags of a valance under a gilt pelmet, a tail at each end; and between the windows, tall pier glasses in carved gilt frames, a
//     crest on each;
//   - the grand doorcase round the doors' gap: two columns on pedestals and an architrave, the musicians' gallery's back on the wall over
//     them (the gallery itself BallroomProps.Gallery.cs); a door leaf swung back against the gap's jamb, the dark passage beyond with a
//     lamp glowing on its wall;
//   - behind the orchestra, the bandstand's crimson curtain under a long valance, the ballroom's gilt lyre in a laurel wreath on it.
// Each wall's bodies are made of pieces at their places along the wall (WallBodies): a body holds as many as its 1,100 points allow, and is
// placed once with its origin on the wall's face at the floor. Their boxes are behind the wall: nobody walks into a wall piece, and it is
// always drawn behind whoever stands before it.
internal static partial class BallroomProps
{
    public const int Doorcase = 10, DoorcaseTop = 20;
    public const int NorthWindowA = 11, NorthWindowB = 12, NorthWindowC = 13, NorthWindowD = 14, NorthMirrors = 15;
    public const int NorthPilastersA = 16, NorthPilastersB = 17, NorthPilastersC = 18, NorthSconces = 19;
    public const int WestWindow = 22, WestMirror = 23, BandCurtain = 24, WestPilasters = 25, WestPilastersB = 26;

    // ---- the walls' heights over the floor: the frieze's foot (the walls' painted frieze and cornice above it), the dado rail's top (its
    // painted rail), a window's sill and the spring of its arch, the curtains' pelmet
    private const float WallTop = 3328, DadoTop = 1024, SillY = 1010, SpringY = 2200, WindowR = 520, PelmetY = 3120;
    // the pilasters' half width and how far they stand out; a bay's half width between them
    private const float PilasterHalf = 190, PilasterOut = 80, BayHalf = 1536;

    // A wall's body: its generic, its name, which wall (west, else north), where its origin is along the wall (the room's x on the north
    // wall, z on the west), its pieces (what, the room's x or z each is at)
    private enum Part { Pilaster, Sconce, Window, Mirror, Doorcase, DoorcaseTop, BandCurtain }
    private sealed record WallBody(int Generic, string Name, bool West, int At, (Part What, int At)[] Parts, int Seed = 0);

    // the north wall's bays either side of the doors (BallroomRoom.DoorX, 15,360): pilasters every bay, the doorcase's bay between two
    internal static readonly int[] NorthPilasterXs = { 4608, 7680, 10752, 13824, 16896, 19968, 23040, 26112 };
    // the west wall's: one bay north of the bandstand (its window), the bandstand's curtain between pilasters just clear of its ends, one
    // bay south (its mirror)
    internal static readonly int[] WestPilasterZs = { 6656, 9528, 19144, 22016 };
    public const int WestWindowZ = 8092, WestMirrorZ = 20580, BandCurtainZ = 14336, BandCurtainFrom = 9748, BandCurtainTo = 18924;

    private static IEnumerable<WallBody> WallBodies => new WallBody[]
    {
        new(Doorcase, "the ballroom's doorcase, its columns, its doors open", false, BallroomRoom.DoorX, new[] { (Part.Doorcase, BallroomRoom.DoorX) }),
        new(DoorcaseTop, "the ballroom's musicians' gallery's back, the passage beyond the doors", false, BallroomRoom.DoorX, new[] { (Part.DoorcaseTop, BallroomRoom.DoorX) }),
        new(NorthWindowA, "a window of the ballroom's, its drapes", false, 6144, new[] { (Part.Window, 6144) }, 1),
        new(NorthWindowB, "a window of the ballroom's, its drapes", false, 12288, new[] { (Part.Window, 12288) }, 2),
        new(NorthWindowC, "a window of the ballroom's, its drapes", false, 18432, new[] { (Part.Window, 18432) }, 3),
        new(NorthWindowD, "a window of the ballroom's, its drapes", false, 24576, new[] { (Part.Window, 24576) }, 4),
        new(NorthMirrors, "the ballroom's pier glasses on its north wall", false, 9216, new[] { (Part.Mirror, 9216), (Part.Mirror, 21504) }),
        new(NorthPilastersA, "the ballroom's north wall's pilasters", false, 4608, new[] { (Part.Pilaster, 4608), (Part.Pilaster, 7680), (Part.Pilaster, 10752) }),
        new(NorthPilastersB, "the ballroom's north wall's pilasters", false, 13824, new[] { (Part.Pilaster, 13824), (Part.Pilaster, 16896), (Part.Pilaster, 19968) }),
        new(NorthPilastersC, "the ballroom's north wall's pilasters", false, 23040, new[] { (Part.Pilaster, 23040), (Part.Pilaster, 26112), (Part.Sconce, 23040), (Part.Sconce, 26112) }),
        new(NorthSconces, "the ballroom's north wall's sconces", false, 4608, NorthPilasterXs.Take(6).Select(x => (Part.Sconce, x)).ToArray()),
        new(WestWindow, "the ballroom's west window, its drapes", true, WestWindowZ, new[] { (Part.Window, WestWindowZ) }, 5),
        new(WestMirror, "the ballroom's west pier glass", true, WestMirrorZ, new[] { (Part.Mirror, WestMirrorZ) }),
        new(BandCurtain, "the bandstand's curtain, its valance and the lyre", true, BandCurtainZ, new[] { (Part.BandCurtain, BandCurtainZ) }),
        new(WestPilasters, "the ballroom's west wall's pilasters", true, 6656, new[] { (Part.Pilaster, 6656), (Part.Pilaster, 9528), (Part.Sconce, 6656), (Part.Sconce, 9528) }),
        new(WestPilastersB, "the ballroom's west wall's pilasters", true, 19144, new[] { (Part.Pilaster, 19144), (Part.Pilaster, 22016), (Part.Sconce, 19144), (Part.Sconce, 22016) }),
    };

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> WallsBodies =>
        WallBodies.Select(w => (w.Generic, w.Name, (Func<byte[], Body>)(h => BuildWall(h, w))));

    // (the walls' pieces' boxes: behind the wall's face, on the floor -- nobody touches them, and they sort behind anyone in the room; the
    // same either wall, as placed: 600 to 700 behind its face and along it)
    private static short[]? WallsBox(int generic) => WallBodies.Any(w => w.Generic == generic) ? new short[] { -700, 0, -700, -600, 40, -600 } : null;

    // The walls' pieces placed: each body once, its origin on its wall's face at the floor, the west wall's turned to face east
    internal static IEnumerable<BallroomRoom.Placement> WallPlacements() => WallBodies.Select(w => w.West
        ? new BallroomRoom.Placement(BallroomRoom.Kind.Backdrop, w.Generic, BallroomRoom.WestFace, BallroomRoom.FloorY, w.At, 1024)
        : new BallroomRoom.Placement(BallroomRoom.Kind.Backdrop, w.Generic, w.At, BallroomRoom.FloorY, BallroomRoom.NorthFace, 0));

    private static Body BuildWall(byte[] header, WallBody w)
    {
        var m = Mesh(w.Name);
        foreach (var (what, at) in w.Parts)
        {
            // (along the wall from the body's origin: the north wall's x as it is; the west wall's z turned -- its own x runs north)
            float x = w.West ? w.At - at : at - w.At;
            switch (what)
            {
                case Part.Pilaster: Pilaster(m, x); break;
                case Part.Sconce: Sconce(m, x, 1880, PilasterOut); break;
                case Part.Window: Window(m, x, w.Seed); Drapes(m, x, BayHalf - PilasterHalf - 30); break;
                case Part.Mirror: PierGlass(m, x); break;
                case Part.Doorcase: DoorcaseColumns(m); break;
                case Part.DoorcaseTop: DoorcaseUpper(m); break;
                case Part.BandCurtain: BandCurtainBody(m, w.At - BandCurtainTo, w.At - BandCurtainFrom); break;
            }
        }
        return Done(m, header, w.West ? 1024 : 0);
    }

    // ---- a pilaster at x: a walnut plinth, a gilt base round its three faces, the shaft fluted (five ivory flutes between gilt fillets,
    // its arrises sharp), the capital: a gilt astragal, the bell with its acanthus, the volutes at its corners, the abacus and its fleuron
    private static void Pilaster(CarMesh m, float x)
    {
        HotelKit.BevelBox(m, new Vector3(x, 120, 66), new Vector3(2 * PilasterHalf + 84, 240, 132), 16, Walnut);
        Sweep(m, Around(x, PilasterHalf, PilasterOut, 240), Y, new[] { (40f, 0f), (44f, 26f), (34f, 48f), (12f, 56f), (18f, 74f), (14f, 92f), (0f, 98f) }, GiltDeep);
        const float ShaftFoot = 338, ShaftTop = 2930;
        var profile = new List<(float O, float H)> { (PilasterHalf, 0), (PilasterHalf, PilasterOut - 12), (PilasterHalf, PilasterOut - 12), (PilasterHalf - 12, PilasterOut), (PilasterHalf - 12, PilasterOut) };
        var bands = new List<Finish> { Ivory, Ivory, Ivory, Ivory };
        // (the flutes: five, 50 across with fillets of 18 between, each a hollow of three points -- shared, so it shades round)
        float a = PilasterHalf - 29;
        profile.Add((a, PilasterOut)); bands.Add(Gilt);
        for (var k = 0; k < 5; k++)
        {
            profile.Add((a - 13, PilasterOut - 14)); bands.Add(Ivory);
            profile.Add((a - 37, PilasterOut - 14)); bands.Add(Ivory);
            profile.Add((a - 50, PilasterOut)); bands.Add(Ivory);
            a -= 50;
            if (k < 4) { profile.Add((a - 18, PilasterOut)); bands.Add(Gilt); a -= 18; }
        }
        profile.Add((-PilasterHalf + 12, PilasterOut)); bands.Add(Gilt);
        profile.Add((-PilasterHalf + 12, PilasterOut)); bands.Add(Ivory);
        profile.Add((-PilasterHalf, PilasterOut - 12)); bands.Add(Ivory);
        profile.Add((-PilasterHalf, PilasterOut - 12)); bands.Add(Ivory);
        profile.Add((-PilasterHalf, 0)); bands.Add(Ivory);
        Sweep(m, new[] { new Vector3(x, ShaftFoot, 0), new Vector3(x, ShaftTop, 0) }, Z, profile.ToArray(), k => bands[Math.Min(k, bands.Count - 1)]);

        // the capital
        var y0 = ShaftTop;
        Sweep(m, Around(x, PilasterHalf, PilasterOut, y0), Y, new[] { (0f, 0f), (14f, 10f), (14f, 22f), (0f, 32f) }, Gilt);
        HotelKit.BevelBox(m, new Vector3(x, y0 + 32 + 145, PilasterOut / 2), new Vector3(2 * PilasterHalf - 24, 290, PilasterOut), 10, GiltDeep);
        foreach (var lx in new[] { -120f, 0f, 120f }) Acanthus(m, new Vector3(x + lx, y0 + 40, PilasterOut), 116, 170, Gilt);
        foreach (var lx in new[] { -62f, 62f }) Acanthus(m, new Vector3(x + lx, y0 + 140, PilasterOut), 104, 180, GiltPale);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Lathe(m, new Vector3(x + s * (PilasterHalf - 34), y0 + 300, PilasterOut), Z, X, Y, new[] { (40f, 0f), (42f, 20f), (20f, 36f), (8f, 30f), (0f, 36f) }, 6, _ => Gilt);
        var ab = WallTop - (y0 + 322);
        HotelKit.BevelBox(m, new Vector3(x, y0 + 322 + ab / 2, (PilasterOut + 44) / 2), new Vector3(2 * PilasterHalf + 64, ab, PilasterOut + 44), 12, Gilt);
        Bead(m, new Vector3(x, y0 + 322 + ab / 2, PilasterOut + 50), 30, GiltPale, sparkle: true);
    }

    // a path round a block standing out from the wall at x (half width hw, out d) at height y: from the wall up its west side, across its
    // front and back to the wall (out: away from the block)
    private static Vector3[] Around(float x, float hw, float d, float y) =>
        new[] { new Vector3(x - hw, y, 0), new Vector3(x - hw, y, d), new Vector3(x + hw, y, d), new Vector3(x + hw, y, 0) };

    // An acanthus leaf on a face (z its back): `w` across, `h` up from `foot`, its rib standing out, its tip curling out and over -- ten
    // points, lit smoothly
    private static void Acanthus(CarMesh m, Vector3 foot, float w, float h, Finish f)
    {
        m.Light = f.Light;
        var rows = new (float Up, float Out, float Half)[] { (0, 4, 0.42f), (0.42f, 26, 0.5f), (0.78f, 44, 0.36f) };
        var g = rows.Select(r => new[] { -1f, 0f, 1f }.Select(s => m.P(0, foot + new Vector3(s * r.Half * w, r.Up * h, r.Out * (s == 0 ? 1.3f : 0.55f)))).ToArray()).ToArray();
        var tip = m.P(0, foot + new Vector3(0, h * 0.86f, 70));
        for (var r = 0; r + 1 < rows.Length; r++)
            for (var c = 0; c < 2; c++)
            {
                var hs = new[] { g[r][c], g[r][c + 1], g[r + 1][c + 1], g[r + 1][c] };
                m.In(hs, f.Colour, hs.Aggregate(Vector3.Zero, (t, k) => t + m.At(k)) / 4 + Z * 1000);
            }
        m.In(new[] { g[2][0], g[2][1], tip }, f.Colour, m.At(tip) + new Vector3(-300, 600, 1000));
        m.In(new[] { g[2][1], g[2][2], tip }, f.Colour, m.At(tip) + new Vector3(300, 600, 1000));
    }

    // ---- a candle sconce on a pilaster's face (`z` its face) at x, `y` up: a gilt cartouche, two S-curved arms, each a dish, a candle and
    // its flame, a crystal drop under each dish and one under the cartouche
    private static void Sconce(CarMesh m, float x, float y, float z)
    {
        HotelKit.Lathe(m, new Vector3(x, y, z), Z, X * 0.8f, Y * 1.25f, new[] { (66f, 0f), (66f, 14f), (48f, 30f), (16f, 40f), (0f, 44f) }, 6, _ => Gilt);
        foreach (var s in new[] { -1f, 1f })
        {
            var arm = Curve(new[]
            {
                new Vector3(x + s * 20, y - 40, z + 34), new Vector3(x + s * 120, y - 90, z + 150), new Vector3(x + s * 250, y - 40, z + 210),
                new Vector3(x + s * 290, y + 70, z + 200),
            }, 1);
            Tube(m, arm, i => 17 - i * 2f, 4, Gilt, closeA: false);
            var cup = new Vector3(x + s * 290, y + 80, z + 200);
            HotelKit.Turned(m, cup, new[] { (0f, 0f), (22f, 0f), (66f, 18f), (26f, 26f), (0f, 26f) }, 5, Gilt);
            Candle(m, cup + Y * 26, 230, 22, 5);
            Drop(m, cup - Y * 10, 120, 22, s > 0 ? 1 : 2);
        }
        Drop(m, new Vector3(x, y - 70, z + 30), 150, 26, 3);
    }

    // ---- a tall arched window at x: the gilt architrave round its opening and arch, the keystone, the sill on its brackets; the glazing --
    // bars round four rows of two panes, a fanlight of five in the arch -- and through it the night sky, its stars (by `seed`) and now and
    // then the moon
    private static void Window(CarMesh m, float x, int seed)
    {
        const float R = WindowR, Glass = 26, Bars = 52;
        // the architrave, anticlockwise from the right foot: up, round the arch, down the left
        var path = new List<Vector3> { new(x + R, SillY, 0) };
        for (var k = 0; k <= 8; k++) { var a = MathF.PI * k / 8; path.Add(new Vector3(x + R * MathF.Cos(a), SpringY + R * MathF.Sin(a), 0)); }
        path.Add(new Vector3(x - R, SillY, 0));
        var profile = new (float O, float H)[] { (176, 0), (176, 40), (176, 40), (150, 66), (126, 70), (104, 100), (66, 126), (28, 136), (0, 136), (0, 136), (0, Glass) };
        var finishes = new[] { GiltDeep, GiltDeep, GiltDeep, Gilt, Gilt, GiltPale, Gilt, Gilt, Ivory, Ivory, Ivory };
        Sweep(m, path.ToArray(), Z, profile, k => finishes[k]);
        // the keystone over the arch, the sill and its two brackets
        HotelKit.BevelBox(m, new Vector3(x, SpringY + R + 70, 100), new Vector3(170, 230, 200), 16, GiltPale);
        Bead(m, new Vector3(x, SpringY + R + 70, 206), 34, Gilt, sparkle: true);
        HotelKit.BevelBox(m, new Vector3(x, SillY - 45, 110), new Vector3(2 * R + 460, 90, 220), 20, IvoryShade, Ivory);
        foreach (var s in new[] { -1f, 1f }) HotelKit.BevelBox(m, new Vector3(x + s * (R + 90), SillY - 170, 70), new Vector3(90, 160, 140), 14, Gilt);

        // the glazing: two panes across, four rows up to the spring; the bars 44 wide, their fronts at Bars, the panes back at Glass
        const float BarHalf = 22;
        float[] xs = { x - R, x - BarHalf, x + BarHalf, x + R };
        var rowsUp = 3;
        var ys = new List<float> { SillY };
        for (var r = 1; r < rowsUp; r++) { var yb = SillY + (SpringY - SillY) * r / rowsUp; ys.Add(yb - BarHalf); ys.Add(yb + BarHalf); }
        ys.Add(SpringY - BarHalf);
        ys.Add(SpringY + BarHalf);
        var front = new int[xs.Length, ys.Count];
        m.Light = Ivory.Light;
        for (var i = 0; i < xs.Length; i++)
            for (var j = 0; j < ys.Count; j++) front[i, j] = m.P(0, new Vector3(xs[i], ys[j], Bars));
        for (var i = 0; i + 1 < xs.Length; i++)
            for (var j = 0; j + 1 < ys.Count; j++)
            {
                var pane = i % 2 == 0 && j % 2 == 0 && j + 2 < ys.Count;
                var hs = new[] { front[i, j], front[i + 1, j], front[i + 1, j + 1], front[i, j + 1] };
                if (!pane) { m.In(hs, Ivory.Colour, new Vector3(xs[i], ys[j], 2000)); continue; }
                // (the pane set back, the bars' sides round it; the sky deepest at the top, a glow low down)
                var back = new[] { (xs[i], ys[j]), (xs[i + 1], ys[j]), (xs[i + 1], ys[j + 1]), (xs[i], ys[j + 1]) }.Select(p => m.P(0, new Vector3(p.Item1, p.Item2, Glass))).ToArray();
                for (var e = 0; e < 4; e++)
                {
                    var q = new[] { hs[e], hs[(e + 1) % 4], back[(e + 1) % 4], back[e] };
                    var mid = (m.At(hs[e]) + m.At(hs[(e + 1) % 4])) / 2;
                    var centre = new Vector3((xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2, Bars);
                    m.In(q, Ivory.Colour, mid + Vector3.Normalize(centre - mid) * 1000 + Z * 300);
                }
                var row = j / 2;
                var sky = row == 0 ? SkyLow : SkyMid;
                m.In(back, sky, new Vector3(xs[i], ys[j], 2000), unlit: true);
                if (row == 0) HotelKit.Unlit(m, SkyGlow, Z, new(xs[i], ys[j], Glass + 1), new(xs[i + 1], ys[j], Glass + 1), new(xs[i + 1], ys[j] + 90, Glass + 1), new(xs[i], ys[j] + 90, Glass + 1));
            }
        // the fanlight: five panes between radial bars, a gilt boss at their hub
        const float Hub = 120;
        m.Light = Ivory.Light;
        var hubAt = m.P(0, new Vector3(x, SpringY + BarHalf, Glass - 4));
        var rim = Enumerable.Range(0, 7).Select(k => { var a = MathF.PI * k / 6; return m.P(0, new Vector3(x + R * MathF.Cos(a), SpringY + BarHalf + R * MathF.Sin(a), Glass - 4)); }).ToArray();
        for (var k = 0; k < 6; k++) m.In(new[] { hubAt, rim[k], rim[k + 1] }, IvoryShade.Colour, new Vector3(x, SpringY, 2000));
        for (var k = 0; k < 5; k++)
        {
            float a0 = MathF.PI * k / 5, a1 = MathF.PI * (k + 1) / 5;
            const float Inner = 0.16f, Outer = 0.035f;
            Vector3 P(float a, float r) => new(x + r * MathF.Cos(a), SpringY + BarHalf + r * MathF.Sin(a), Glass);
            var pts = new[] { P(a0 + Inner, Hub), P(a1 - Inner, Hub), P(a1 - Outer, R - 10), P((a0 + a1) / 2, R - 10), P(a0 + Outer, R - 10) };
            HotelKit.Unlit(m, SkyDeep, Z, pts[0], pts[1], pts[2], pts[3]);
            HotelKit.Unlit(m, SkyDeep, Z, pts[0], pts[3], pts[4]);
        }
        HotelKit.Lathe(m, new Vector3(x, SpringY + BarHalf, Glass), Z, X, Y, new[] { (Hub + 10, 0f), (Hub, 30f), (Hub * 0.6f, 48f), (0f, 56f) }, 8, _ => Gilt);

        // the stars: small four-pointed glints on the panes, the moon (a crescent) in every other window
        var rng = new Random(seed * 7919 + 17);
        for (var s = 0; s < 16; s++)
        {
            var px = x + (float)(rng.NextDouble() * 2 - 1) * (R - 70);
            var py = SillY + 160 + (float)rng.NextDouble() * (SpringY + R * 0.7f - SillY - 160);
            if (MathF.Abs(px - x) < BarHalf + 30) px += 90 * MathF.Sign(px - x + 0.1f);
            if (py > SpringY && MathF.Sqrt((px - x) * (px - x) + (py - SpringY) * (py - SpringY)) > R - 80) continue;
            var r = 9 + (float)rng.NextDouble() * 16;
            var c = rng.Next(4) == 0 ? StarGold : Star;
            HotelKit.Unlit(m, c, Z, new(px, py - r * 1.6f, Glass + 3), new(px + r, py, Glass + 3), new(px, py + r * 1.6f, Glass + 3), new(px - r, py, Glass + 3));
        }
        if (seed % 2 == 1)
        {
            // (a crescent: the moon's disc less an offset one, as a fan of thin quads between the two arcs)
            var mc = new Vector2(x + (seed % 4 == 1 ? -250 : 250), SpringY - 260);
            const float Mr = 92;
            var outer = Enumerable.Range(0, 7).Select(k => { var a = MathF.PI * (0.5f + k / 6f); return new Vector3(mc.X + Mr * MathF.Cos(a), mc.Y + Mr * MathF.Sin(a), Glass + 3); }).ToArray();
            var inner = Enumerable.Range(0, 7).Select(k => { var a = MathF.PI * (0.5f + k / 6f); return new Vector3(mc.X + 30 + Mr * 0.86f * MathF.Cos(a) * 0.62f, mc.Y + Mr * MathF.Sin(a) * 0.98f, Glass + 3); }).ToArray();
            for (var k = 0; k < 6; k++) HotelKit.Unlit(m, Moon, Z, outer[k], outer[k + 1], inner[k + 1], inner[k]);
        }
    }

    // ---- a window's drapes, the bay `half` either side of x: a gilt pelmet, a valance of three swags with its fringe, a tail at each end
    // with its tassel; the crimson velvet curtains from under the pelmet to the floor, drawn back to their tie-backs a third of the way up,
    // a cord and a tassel round each
    private static void Drapes(CarMesh m, float x, float half)
    {
        Rail(m, x - half - 30, x + half + 30, PelmetY, 0, Pelmet, Gilt);
        Rosette(m, new Vector3(x, PelmetY + 96, 210), Vector3.Normalize(new Vector3(0, 0.25f, 1)), 70, GiltPale);
        Swags(m, new Vector3(x - half + 20, PelmetY + 10, 140), new Vector3(x + half - 20, PelmetY + 10, 140), 330, 2, 110, Z, Velvet, Gilt);
        Tassel(m, new Vector3(x, PelmetY - 180, 236), 220, 44, Gilt, 5);
        foreach (var s in new[] { -1f, 1f })
        {
            Tail(m, new Vector3(x + s * (half + 10), PelmetY + 20, 150), new Vector3(x + s * (half - 300), PelmetY + 20, 150), 1100, 2, 70, Z, VelvetDeep);
            Tassel(m, new Vector3(x + s * (half + 10), PelmetY - 1090, 180), 230, 46, Gilt, 5);
            // the curtain: from the pelmet down to the floor, its folds rounded, drawn back towards the bay's edge
            HotelKit.Drape(m, new Vector3(x + s * half, PelmetY - 20, 64), new Vector3(x + s * (WindowR + 40), PelmetY - 20, 64), PelmetY - 20, 4, 96, Z, Velvet,
                new[] { 1f, 0.86f, 0.6f, 0.33f, 0.44f, 0.66f }, 0, 4);
            // (its tie-back cord round it and the tassel hanging from it)
            var tie = PelmetY - 20 - (PelmetY - 20) * 0.6f;
            var w = (half - WindowR - 40) * 0.33f;
            Tube(m, new[] { new Vector3(x + s * (half + 40), tie + 40, 30), new Vector3(x + s * (half - w * 0.5f), tie - 10, 220), new Vector3(x + s * (half - w - 50), tie + 20, 140) }, 14, 4, Gilt);
            Tassel(m, new Vector3(x + s * (half - w * 0.5f), tie - 20, 222), 250, 48, Gilt, 5);
        }
    }

    // ---- a tall pier glass at x: from the dado rail to near the frieze, its glass streaked with the room's light (cool silver, a warm
    // glint of candlelight here and there), its carved gilt frame round it, an arched top, a crest of scrolls round a cartouche, an apron
    // under it
    private static void PierGlass(CarMesh m, float x)
    {
        const float W = 520, Foot = DadoTop + 60, Shoulder = 2700, Crown = 2930;
        // the frame's path, anticlockwise from the foot's left: along the foot, up the right, the arched top, down the left
        var path = new List<Vector3> { new(x - W, Foot, 0), new(x + W, Foot, 0), new(x + W, Shoulder, 0) };
        for (var k = 1; k < 6; k++)
        {
            var t = k / 6f;
            path.Add(new Vector3(x + W - 2 * W * t, Shoulder + (Crown - Shoulder) * MathF.Sin(MathF.PI * t), 0));
        }
        path.Add(new Vector3(x - W, Shoulder, 0));
        var profile = new (float O, float H)[] { (150, 0), (150, 34), (150, 34), (128, 64), (96, 70), (70, 100), (40, 106), (14, 88), (0, 70), (0, 70), (0, 30) };
        var finishes = new[] { GiltDeep, GiltDeep, GiltDeep, Gilt, GiltPale, Gilt, Gilt, GiltDeep, GiltDeep, GiltDeep, GiltDeep };
        Sweep(m, path.ToArray(), Z, profile, k => finishes[k], closed: true);
        // the glass: a grid of triangles streaked along its diagonals, under its arch
        Glass(m, x - W, x + W, Foot, Shoulder, Crown, 30);
        // the crest: a gilt scallop shell over the arch's top, C-scrolls curling down either side of it, a plume of three leaves over it
        var top = new Vector3(x, Crown + 60, 60);
        Shell(m, top, 250, 6, Gilt);
        foreach (var s in new[] { -1f, 1f })
        {
            Tube(m, Scroll(top + new Vector3(s * 220, -40, 30), s, 150, -1), i => 30 - i * 2.2f, 4, Gilt);
            Placed(m, top + new Vector3(s * 60, 240, 40), s > 0 ? 400 : -400, () => Acanthus(m, Vector3.Zero, 80, 200, GiltPale));
        }
        Acanthus(m, top + new Vector3(0, 250, 40), 100, 260, GiltPale);
        // the apron under the foot: a shell hanging, a scroll either side
        var apron = new Vector3(x, Foot - 40, 50);
        Shell(m, apron, 170, 5, Gilt, down: true);
        foreach (var s in new[] { -1f, 1f }) Tube(m, Scroll(apron + new Vector3(s * 160, -10, 20), s, 100, 1), i => 24 - i * 2f, 4, Gilt);
    }

    // A scallop shell on its hinge (its face +z): `rays` ribs fanning from the hinge up (or down) to its scalloped rim, each rib standing
    // out and the furrows between lying back, its points shared so it shades round each rib
    private static void Shell(CarMesh m, Vector3 hinge, float r, int rays, Finish f, bool down = false)
    {
        m.Light = f.Light;
        var hub = m.P(0, hinge + Z * 24);
        var n = rays * 2 + 1;
        var mid = new int[n];
        var rim = new int[n];
        for (var k = 0; k < n; k++)
        {
            var a = MathF.PI / 2 + MathF.PI * 0.86f * ((float)k / (n - 1) - 0.5f);
            var dir = new Vector3(MathF.Cos(a), MathF.Sin(a) * (down ? -1 : 1), 0);
            var rib = k % 2 == 1;
            mid[k] = m.P(0, hinge + dir * r * 0.52f + Z * (rib ? 70 : 34));
            rim[k] = m.P(0, hinge + dir * r * (rib ? 1.05f : 0.9f) + Z * (rib ? 40 : 12));
        }
        for (var k = 0; k + 1 < n; k++)
        {
            var towards = hinge + Z * 1000;
            m.In(new[] { hub, mid[k], mid[k + 1] }, f.Colour, towards);
            m.In(new[] { mid[k], mid[k + 1], rim[k + 1], rim[k] }, f.Colour, towards);
        }
    }

    // A C-scroll's path from `start`: out to the side `side`, curling round `r` and in on itself (`up` +1 curling up, -1 down)
    private static Vector3[] Scroll(Vector3 start, float side, float r, float up)
    {
        var pts = new List<Vector3>();
        var c = start + new Vector3(side * r, up * -r * 0.2f, 0);
        for (var k = 0; k <= 8; k++)
        {
            var t = k / 8f;
            var a = MathF.PI + t * MathF.PI * 1.5f;
            var rr = r * (1 - 0.55f * t);
            pts.Add(c + new Vector3(-side * MathF.Cos(a) * rr * -1, up * MathF.Sin(a) * rr, 8 * t));
        }
        return pts.ToArray();
    }

    // the pelmets' profile (O up the wall from its foot, H out of it): a deep fascia under a moulded cornice, a bead at its foot
    private static readonly (float O, float H)[] Pelmet =
    {
        (176, 0), (176, 160), (176, 160), (156, 206), (130, 214), (112, 200), (112, 200), (100, 196), (16, 196), (0, 186), (0, 186), (0, 0),
    };

    // A mirror's glass (x0-x1, from y0 up to `shoulder`, arched to `crown`), at depth z facing +z: a grid of triangles streaked along its
    // diagonals in the silvers and blue-greys of the game's own mirrors, a warm glint of the candles now and then, drawn as they are
    private static void Glass(CarMesh m, float x0, float x1, float y0, float shoulder, float crown, float z, int nx = 4, int ny = 7)
    {
        int[] streaks = { 11 * 16 + 11, 11 * 16 + 12, 11 * 16 + 12, 13 * 16 + 12, 11 * 16 + 13, 11 * 16 + 12, 3 * 16 + 12, 11 * 16 + 11, 11 * 16 + 12, 13 * 16 + 11 };
        var g = new int[nx + 1, ny + 1];
        for (var i = 0; i <= nx; i++)
            for (var j = 0; j <= ny; j++)
            {
                var t = (float)i / nx;
                var top = shoulder + (crown - shoulder) * MathF.Sin(MathF.PI * t);
                g[i, j] = m.P(0, new Vector3(x0 + (x1 - x0) * t, y0 + (top - y0) * j / ny, z));
            }
        int Streak(int s) => streaks[((s % streaks.Length) + streaks.Length) % streaks.Length];
        // (the room's candles caught in it: three small glints, warm)
        foreach (var (u, v) in new[] { (0.3f, 0.62f), (0.72f, 0.5f), (0.55f, 0.83f) })
        {
            var p = new Vector3(x0 + (x1 - x0) * u, y0 + (shoulder - y0) * v, z + 3);
            HotelKit.Unlit(m, FlameYellow, Z, p - Y * 30, p + X * 12, p + Y * 30, p - X * 12);
        }
        for (var i = 0; i < nx; i++)
            for (var j = 0; j < ny; j++)
            {
                var towards = m.At(g[i, j]) + Z * 1000;
                m.In(new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1] }, Streak(i - j + 3), towards, unlit: true);
                m.In(new[] { g[i, j], g[i + 1, j + 1], g[i, j + 1] }, Streak(i - j + 2), towards, unlit: true);
            }
    }
}

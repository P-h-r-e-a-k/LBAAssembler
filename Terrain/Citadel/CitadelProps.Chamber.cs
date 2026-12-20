using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The secret chamber's furnishings (the user, 2026-11-08/09: "the hole in the wall has a sendell seal filling it ... let's restore this";
// "some hanging tapestries around the place"; "a rack with different paddles and whips hanging on it"; "soften it slightly with some
// pictures hanging on the wall"; "one of the chairs from the bedroom down there for Zoe to sit on"). Props of the static prop entity as
// the others (CitadelProps); the wall pieces built flat in the x-y plane, their faces to +z (an actor's beta turns them to face out of
// its wall), their backs against it.
internal static partial class CitadelProps
{
    // (19 and 20 the old plain rugs, gone: the picture rugs, CitadelProps.Rugs, in their place)
    public const int Seal = 11, TapestryRed = 12, TapestryBlue = 13, Picture = 14, Rack = 15, Chair = 16,
        Boulder = 17, Boulder2 = 18, CurtainLeft = 21, CurtainRight = 22;
    // (the palette: the gold ramp, a deep blue, a teal for the chair's cushion, the dark flat, the rock's slate)
    private const int Gold = 106, Blue = 197, Teal = 150, Dark = 49, Sky = 200, Leather = 50, Slate = 180;

    // A flat quad in the x-y plane at depth z, its face to +z (or both sides)
    private static void Panel(CarMesh m, float x0, float y0, float x1, float y1, float z, int colour, bool both = false, bool flat = false)
    {
        var q = new[] { m.P(0, new Vector3(x0, y0, z)), m.P(0, new Vector3(x1, y0, z)), m.P(0, new Vector3(x1, y1, z)), m.P(0, new Vector3(x0, y1, z)) };
        if (both) { m.Both(q, colour, flat ? 0 : -1); return; }
        m.Out(q, colour, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, z - 10), flat);
    }

    // The Sendell seal over the hole in the hall's wall: a round bronze medallion turned about its middle -- a moulded rim, a dished
    // field a shade darker -- and Sendell's sign on it in relief: an arc over a ball, as LBA1's seal has it
    public static Body BuildSeal(byte[] header)
    {
        var m = new CarMesh("the Sendell seal", new[] { -1 });
        const int N = 20;
        const float R = 540, Inner = 410, Rim = 50, Field = 30;
        Finish bronze = new(98, 0.9f), field = new(97, 0.75f), sign = new(100, 1f);
        // (from its back edge on the wall in over its rim to its middle: the bands face out of the wall)
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[]
        {
            (R, 0f), (R, Rim - 22), (R - 14, Rim - 6), (R - 44, Rim), (R - 78, Rim - 4), (Inner + 22, Rim - 16), (Inner, Field), (Inner, Field),
            (Inner - 70, Field - 6), (0f, Field - 8),
        }, N, k => k >= 7 ? field : bronze);
        // Sendell's sign: an arc over a ball, both raised off the field, their edges sloping to it
        const int Arc = 10;
        m.Light = sign.Light;
        var strip = Enumerable.Range(0, Arc + 1).Select(k =>
        {
            var a = MathF.PI * (0.15f + 0.7f * k / Arc);
            Vector3 P(float r, float z) => new(r * MathF.Cos(a), 60 + r * MathF.Sin(a), Field - 8 + z);
            return new[] { m.P(0, P(312, 0)), m.P(0, P(290, 20)), m.P(0, P(236, 20)), m.P(0, P(214, 0)) };
        }).ToArray();
        for (var k = 0; k < Arc; k++)
            for (var b = 0; b < 3; b++)
            {
                var hs = new[] { strip[k][b], strip[k + 1][b], strip[k + 1][b + 1], strip[k][b + 1] };
                var mid = hs.Aggregate(Vector3.Zero, (a, h) => a + m.At(h)) / 4;
                m.In(hs, sign.Colour, mid + new Vector3(mid.X, mid.Y - 60, 0) * (b == 0 ? 3 : b == 2 ? -3 : 0) + Vector3.UnitZ * 1000);
            }
        foreach (var end in new[] { strip[0], strip[^1] }) m.In(end, sign.Colour, m.At(end[1]) + Vector3.UnitZ * 1000 + (m.At(end[1]) - new Vector3(0, 60, 0)));
        HotelKit.Lathe(m, new Vector3(0, -60, Field - 8), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (112f, 0f), (100f, 16f), (64f, 28f), (0f, 34f) }, 10, _ => sign);
        FitInto(m, z: (0, 50));
        return m.ToBody(header);
    }

    // A hanging tapestry: a cloth in its colour, rippling a little more towards its hem, with a gold border woven round it and a gold
    // lozenge raised in its middle, a fringe of gold tassels along the hem; hung by cloth tabs from a wooden rod with gilt ball ends.
    // Its top at 0, its face to +z
    private static Body Tapestry(byte[] header, Finish cloth, string name)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float W = 340, H = 1100, B = 40;
        // (the cloth's wave: how far off the wall at (x, y))
        float Off(float x, float y) => 12 + 9 * MathF.Sin(x / W * 4.2f) * (0.25f + 0.75f * (-y / H));
        var xs = new[] { -W, -W + B }.Concat(Enumerable.Range(1, 7).Select(k => -W + B + (2 * W - 2 * B) * k / 8f)).Concat(new[] { W - B, W }).ToArray();
        var ys = new[] { 0f, -B }.Concat(Enumerable.Range(1, 5).Select(k => -B - (H - 2 * B) * k / 6f)).Concat(new[] { -H + B, -H }).ToArray();
        m.Light = cloth.Light;
        var g = new int[xs.Length, ys.Length];
        for (var i = 0; i < xs.Length; i++)
            for (var j = 0; j < ys.Length; j++)
                g[i, j] = m.P(0, new Vector3(xs[i], ys[j], Off(xs[i], ys[j])));
        for (var i = 0; i + 1 < xs.Length; i++)
            for (var j = 0; j + 1 < ys.Length; j++)
            {
                var border = i == 0 || j == 0 || i == xs.Length - 2 || j == ys.Length - 2;
                var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                m.In(hs, border ? GiltF.Colour : cloth.Colour, m.At(hs[0]) + Vector3.UnitZ * 1000);
            }
        // (the lozenge: a shallow gilt pyramid, each of its four facets lit its own way; a smaller one of the cloth's colour set in it)
        foreach (var (size, proud, f) in new[] { (1f, 14f, GiltF), (0.45f, 22f, cloth) })
        {
            var c = new Vector3(0, -H / 2, Off(0, -H / 2));
            Vector3[] rim = { c + new Vector3(0, 220 * size, 3), c + new Vector3(160 * size, 0, 3), c + new Vector3(0, -220 * size, 3), c + new Vector3(-160 * size, 0, 3) };
            for (var k = 0; k < 4; k++)
            {
                var mid = (rim[k] + rim[(k + 1) % 4]) / 2 - c;
                HotelKit.Face(m, f, Vector3.Normalize(new Vector3(mid.X, mid.Y, 0)) * 0.25f + Vector3.UnitZ, c + Vector3.UnitZ * proud, rim[k], rim[(k + 1) % 4]);
            }
        }
        // (the fringe: tassels hanging from the hem)
        const int Tassels = 11;
        for (var k = 0; k < Tassels; k++)
        {
            var x = -W + 2 * W * (k + 0.5f) / Tassels;
            var z = Off(x, -H);
            HotelKit.Turned(m, new Vector3(x, -H - 62, z), new[] { (0f, 0f), (13f, 6f), (9f, 34f), (13f, 44f), (5f, 62f) }, 5, GiltF);
        }
        // the rod, its ball ends, the tabs over it
        HotelKit.Rod(m, new Vector3(-W - 62, 12, 14), new Vector3(W + 62, 12, 14), 12, OakF, 6);
        foreach (var sx in new[] { -1, 1 })
        {
            HotelKit.Orb(m, new Vector3(sx * (W + 62), 12, 14), 20, GiltF, 7, 4);
            TurnedAlong(m, new Vector3(sx * (W + 40), 12, 14), new Vector3(sx, 0, 0), new[] { (0f, 0f), (17f, 0f), (17f, 8f), (0f, 8f) }, 7, _ => GiltF);
        }
        for (var k = 0; k < 5; k++)
        {
            var x = -W + 60 + (2 * W - 120) * k / 4f;
            Tube(m, new[] { new Vector3(x, 0, Off(x, 0)), new Vector3(x, 22, 24), new Vector3(x, 28, 12), new Vector3(x, 18, 0), new Vector3(x, 0, 2) }, 1, cloth, 4, caps: false, radius: _ => 26);
        }
        // (the old hanging was 836 wide and 36 deep; this one, with its rod and its ripples, a little narrower and deeper -- the two together the same)
        FitInto(m, x: (-409, 409), y: (-1100, 28), z: (-14, 40));
        return m.ToBody(header);
    }
    public static Body BuildTapestryRed(byte[] header) => Tapestry(header, RedClothF, "a red tapestry");
    public static Body BuildTapestryBlue(byte[] header) => Tapestry(header, BlueClothF, "a blue tapestry");

    // A framed picture: a moulded gilt frame round a little landscape painted on its canvas -- a sky paling to the horizon, far blue
    // hills and green ones nearer, a sun; its middle at 0
    public static Body BuildPicture(byte[] header)
    {
        var m = new CarMesh("a picture", new[] { -1 });
        const float W = 300, H = 220, F = 36;
        float w = W - F, h = H - F;
        ClubFrame(m, Vector3.Zero, w, h, new[] { (0f, 6f), (6f, 16f), (14f, 20f), (24f, 14f), (30f, 18f), (F, 0f) }, GiltF);
        // (the canvas, unlit: a painting is its own colours)
        const float Z = 6;
        Vector3 V(float x, float y) => new(x, y, Z);
        HotelKit.Unlit(m, 12 * 16 + 9, Vector3.UnitZ, V(-w, 70), V(w, 70), V(w, h), V(-w, h));
        HotelKit.Unlit(m, 12 * 16 + 11, Vector3.UnitZ, V(-w, 10), V(w, 10), V(w, 70), V(-w, 70));
        HotelKit.Unlit(m, 12 * 16 + 13, Vector3.UnitZ, V(-w, -30), V(w, -30), V(w, 10), V(-w, 10));
        HotelKit.Unlit(m, 8 * 16 + 5, Vector3.UnitZ, V(-w, -h), V(w, -h), V(w, -30), V(-w, -30));
        Vector3 U(float x, float y) => new(x, y, Z + 1);
        // far hills, then nearer ones over them
        HotelKit.Unlit(m, 12 * 16 + 6, Vector3.UnitZ, U(-w, -30), U(-150, 40), U(-40, -30));
        HotelKit.Unlit(m, 12 * 16 + 5, Vector3.UnitZ, U(-90, -30), U(40, 62), U(190, -30));
        HotelKit.Unlit(m, 8 * 16 + 8, Vector3.UnitZ, U(-w, -h + 40), U(-w, -40), U(-120, -10), U(60, -h + 60));
        HotelKit.Unlit(m, 8 * 16 + 6, Vector3.UnitZ, U(-20, -h + 30), U(140, -20), U(w, -60), U(w, -h + 10));
        var sun = m.Loop(0, new Vector3(120, 110, Z + 1), new Vector3(38, 0, 0), new Vector3(0, 38, 0), 10);
        m.Cap(sun, m.P(0, new Vector3(120, 110, Z + 2)), FlameCore, new Vector3(120, 110, 0), unlit: true);
        return m.ToBody(header);
    }

    // The rack of paddles and whips, free-standing (the user, 2026-11-09: "Let's make the stand with the spanking implements on it free
    // standing so they can be near the chair"): two turned posts on bevelled feet running front to back, a rail low between them, a
    // board across their heads with four brass pegs; hanging from the pegs a wooden paddle and a black leather one with brass studs, a
    // whip -- its plaited handle, its lash in a long loop -- and a riding crop with its leather flap. Its foot at 0, its front +z
    public static Body BuildRack(byte[] header)
    {
        var m = new CarMesh("a stand of paddles and whips", new[] { -1 }) { Limit = 1100 };
        const float W = 520, Lift = 1250;
        Finish leather = new(49, 0.6f), hide = new(17, 0.8f);
        foreach (var s in new[] { -1, 1 })
        {
            HotelKit.BevelBox(m, new Vector3(s * (W + 36), 25, 20), new Vector3(70, 50, 420), 14, OakF, OakWarmF);
            HotelKit.Post(m, new Vector3(s * (W + 36), 50, 20), Lift + 333, 15, 1, OakF, 6);
        }
        HotelKit.Rod(m, new Vector3(-W - 30, 160, 20), new Vector3(W + 30, 160, 20), 17, OakWarmF, 6);
        // the board (its face to the front) and its pegs
        Placed(m, new Vector3(0, Lift + 300, 0), Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitY, () =>
            HotelKit.BevelBox(m, new Vector3(0, 20, 0), new Vector3(2 * W + 40, 40, 96), 10, OakF, OakWarmF));
        var pegs = new[] { -390f, -130f, 130f, 390f };
        foreach (var x in pegs)
            TurnedAlong(m, new Vector3(x, Lift + 300, 40), Vector3.UnitZ, new[] { (15f, 0f), (9f, 6f), (9f, 46f), (15f, 52f), (15f, 60f), (0f, 64f) }, 6, _ => BrassF);
        // a paddle: a loop over the peg, its handle, its broad rounded blade
        void Paddle(float x, Finish f, bool studs)
        {
            Tube(m, new[] { new Vector3(x, Lift + 300, 62), new Vector3(x - 16, Lift + 280, 62), new Vector3(x, Lift + 258, 62), new Vector3(x + 16, Lift + 280, 62) }, 5, hide, 4, loop: true);
            HotelKit.Cushion(m, new Vector3(x, Lift + 170, 62), new Vector3(21, 100, 11), 3, f, 8, 4);
            HotelKit.Cushion(m, new Vector3(x, Lift - 60, 62), new Vector3(78, 145, 12), 3.2f, f, 12, 5);
            if (studs)
                foreach (var (dx, dy) in new[] { (-40f, 80f), (40f, 80f), (-40f, 0f), (40f, 0f), (-40f, -80f), (40f, -80f) })
                    HotelKit.Orb(m, new Vector3(x + dx, Lift - 60 + dy, 73), 8, BrassF, 5, 2, 0.6f);
        }
        Paddle(pegs[0], OakPaleF, false);
        Paddle(pegs[1], leather, true);
        // a whip: its plaited handle on a loop, its lash hanging in a long loop, thinner to its end
        Tube(m, new[] { new Vector3(pegs[2], Lift + 300, 62), new Vector3(pegs[2] - 14, Lift + 286, 62), new Vector3(pegs[2], Lift + 272, 62), new Vector3(pegs[2] + 14, Lift + 286, 62) }, 5, hide, 4, loop: true);
        HotelKit.Turned(m, new Vector3(pegs[2], Lift + 50, 62), new[]
        {
            (0f, 0f), (12f, 4f), (14f, 40f), (19f, 52f), (15f, 64f), (17f, 110f), (15f, 150f), (17f, 190f), (22f, 204f), (22f, 218f), (12f, 228f), (0f, 232f),
        }, 6, leather);
        var lash = Enumerable.Range(0, 12).Select(k =>
        {
            var a = k / 11f * MathF.PI;
            return new Vector3(pegs[2] + 96 * MathF.Sin(a), Lift + 54 - 430 * MathF.Sin(a / 2), 62 + 10 * MathF.Sin(a));
        }).ToArray();
        Tube(m, lash, 9, leather, 5, radius: i => 10 - 6f * i / 11);
        // a riding crop: its grip and its knob, its thin shaft, the leather flap at its end
        HotelKit.Turned(m, new Vector3(pegs[3], Lift + 130, 62), new[] { (0f, 0f), (9f, 4f), (12f, 70f), (10f, 130f), (16f, 142f), (16f, 156f), (0f, 162f) }, 6, leather);
        Tube(m, new[] { new Vector3(pegs[3], Lift + 134, 62), new Vector3(pegs[3], Lift - 210, 62) }, 6, hide, 5);
        HotelKit.Cushion(m, new Vector3(pegs[3], Lift - 245, 62), new Vector3(30, 40, 7), 3, leather, 8, 4);
        return m.ToBody(header);
    }

    // The bedroom's chair (the house's own, as LBA2 draws it in Twinsen's bedroom -- the user, 2026-11-09: "The chair prop looks nothing like
    // the one I asked you to copy"): a ladder-back of mid-brown wood -- square legs, a deep apron round the seat, a thick teal cushion
    // over the whole seat, two square back posts leaning a little back with three broad slats across them and a top rail -- its seat's
    // top at CitadelSpanking.StoolTop (Zoe sits on it) and its seat's middle ChairAhead in front of its own place (+z): the actor stands
    // back behind it, so its box -- the engine's sort -- keeps it behind Zoe, who sits on it
    public const int ChairAhead = 500;
    public static Body BuildChair(byte[] header) => ChairBody(header, "the bedroom's chair", CitadelSpanking.StoolTop);
    // (its seat's top `Top` over the floor -- the kitchen's chairs were this one a seat taller till 2026-12-20, the opening film's now:
    // CitadelProps.HouseRooms BuildKitchenChair)
    private static Body ChairBody(byte[] header, string name, float Top)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.7f;
        const float Half = 200, Cushion = 70, Apron = 80, Leg = 46, Z = ChairAhead, Proud = 3;
        float SeatUnder = Top - Cushion, FrameLow = SeatUnder - Apron;
        // The seat: one solid block -- the apron's wood round its lower part, the teal cushion over it, its top a shade lighter -- with no
        // faces inside it, its top and its sides in short pieces. A body's faces are drawn far to near by each one's farthest corner: the
        // cushion as one top reached the seat's far corner and went first, and every face nearer than that was drawn over it -- the
        // apron's tops under the cushion and the legs' insides where they ran up through its corners (the user, 2026-11-17, "the chair leg
        // is visible through the chair seat", and 2026-11-18, the kitchen's: "their legs are coming through the seats"). In pieces, each
        // piece goes by its own corner: what is under the seat's back goes before the back's pieces, under its front before the front's.
        const int Pieces = 4;
        var levels = new[] { FrameLow, SeatUnder, Top };
        var nodes = new Dictionary<(int, int, int), int>();
        int G(int i, int j, int level)
        {
            if (!nodes.TryGetValue((i, j, level), out var h))
                nodes[(i, j, level)] = h = m.P(0, new Vector3(-Half + 2 * Half * i / Pieces, levels[level], Z - Half + 2 * Half * j / Pieces));
            return h;
        }
        var middle = new Vector3(0, (FrameLow + Top) / 2, Z);
        for (var i = 0; i < Pieces; i++)
            for (var j = 0; j < Pieces; j++)
                m.Up(new[] { G(i, j, 2), G(i + 1, j, 2), G(i + 1, j + 1, 2), G(i, j + 1, 2) }, Teal + 1);
        // (the sides: round the edge's nodes, the apron's band and the cushion's over it)
        var edge = new List<(int, int)>();
        for (var k = 0; k < Pieces; k++) edge.Add((k, 0));
        for (var k = 0; k < Pieces; k++) edge.Add((Pieces, k));
        for (var k = Pieces; k > 0; k--) edge.Add((k, Pieces));
        for (var k = Pieces; k > 0; k--) edge.Add((0, k));
        for (var k = 0; k < edge.Count; k++)
        {
            var (ai, aj) = edge[k];
            var (bi, bj) = edge[(k + 1) % edge.Count];
            m.Out(new[] { G(ai, aj, 0), G(bi, bj, 0), G(bi, bj, 1), G(ai, aj, 1) }, Wood, middle);
            m.Out(new[] { G(ai, aj, 1), G(bi, bj, 1), G(bi, bj, 2), G(ai, aj, 2) }, Teal, middle);
        }
        // the legs, from the floor up under the seat -- each a hair proud of its corner, so a leg goes before the seat's piece over it --
        // and the low stretchers between all four
        float LegX = Half - Leg / 2 + Proud, LegZ = Half - Leg / 2 + Proud;
        foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Strut(0, new Vector3(sx * LegX, 0, Z + sz * LegZ), new Vector3(sx * LegX, FrameLow, Z + sz * LegZ), Leg, Wood);
        foreach (var s in new[] { -1, 1 })
            m.Box(0, new Vector3(s * (Half - Leg / 2), 70, Z), new Vector3(20, 22, 2 * Half - Leg), Wood);
        m.Box(0, new Vector3(0, 90, Z + Half - Leg / 2), new Vector3(2 * Half - Leg, 22, 20), Wood);
        // the back: its posts up from the seat's back corners (the back legs under it), leaning back as they rise; the slats and the top rail
        float PostTop = Top + 560; const float Lean = 90;
        float Back(float y) => Z - Half + Leg / 2 - Lean * MathF.Max(0, y - SeatUnder) / (PostTop - SeatUnder);
        foreach (var s in new[] { -1, 1 })
        {
            var x = s * (Half - Leg / 2);
            m.Strut(0, new Vector3(x, Top, Back(Top)), new Vector3(x, PostTop, Back(PostTop)), Leg, Wood);
        }
        foreach (var y in new[] { Top + 150, Top + 290, Top + 430 })
            m.Box(0, new Vector3(0, y, Back(y)), new Vector3(2 * Half - Leg, 70, 22), Wood);
        m.Box(0, new Vector3(0, PostTop - 30, Back(PostTop - 30)), new Vector3(2 * Half + 10, 60, 34), Wood);
        return m.ToBody(header);
    }

    // A bicycle, parked on its stand and leaning a little onto it: two wheels -- black tyres, a hub and its spokes -- a diamond frame in
    // `colour`, the saddle, the handlebars and their grips, the pedals; with a basket on the front for Zoe's. Along z (its front +z), its
    // wheels on the floor at 0
    public const int BikeTwinsen = 32, BikeZoe = 33;
    private static Body BuildBike(byte[] header, string name, int colour, bool basket)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.75f;
        const float R = 270, Base = 520, Tilt = 0.12f;
        // (the lean: x moves over as it rises)
        Vector3 L(float x, float y, float z) => new(x - y * Tilt, y, z);
        int P(float x, float y, float z) => m.P(0, L(x, y, z));
        void Bar(Vector3 a, Vector3 b, float t, int c) => m.Strut(0, L(a.X, a.Y, a.Z), L(b.X, b.Y, b.Z), t, c);
        foreach (var hz in new[] { -Base, Base })
        {
            // the tyre: a ring of short dark lengths round the hub, the spokes as lines
            const int N = 14;
            for (var k = 0; k < N; k++)
            {
                float a0 = k * MathF.Tau / N, a1 = (k + 1) * MathF.Tau / N;
                Bar(new Vector3(0, R + R * MathF.Sin(a0), hz + R * MathF.Cos(a0)), new Vector3(0, R + R * MathF.Sin(a1), hz + R * MathF.Cos(a1)), 34, Dark);
            }
            var hub = P(0, R, hz);
            for (var k = 0; k < 8; k++) m.Line(hub, P(0, R + (R - 20) * MathF.Sin(k * MathF.Tau / 8), hz + (R - 20) * MathF.Cos(k * MathF.Tau / 8)), Steel);
        }
        Vector3 bracket = new(0, R + 10, -30), seat = new(0, 760, -170), head = new(0, 770, 400), headLow = new(0, 640, 420);
        Vector3 rear = new(0, R, -Base), front = new(0, R, Base);
        Bar(bracket, seat, 34, colour);
        Bar(seat, head, 32, colour);
        Bar(bracket, headLow, 36, colour);
        Bar(bracket, rear, 24, colour);
        Bar(seat, rear, 22, colour);
        Bar(headLow, front, 26, colour);
        Bar(head, headLow, 34, colour);
        // the saddle, the stem and the handlebars with their grips
        Bar(seat, seat + new Vector3(0, 70, 0), 22, Steel);
        m.Box(0, L(0, 845, -175), new Vector3(110, 40, 230), Dark);
        Bar(head, head + new Vector3(0, 110, -30), 22, Steel);
        Bar(new Vector3(-230, 880, 370), new Vector3(230, 880, 370), 22, Steel);
        foreach (var s in new[] { -1, 1 }) Bar(new Vector3(s * 230, 880, 370), new Vector3(s * 290, 880, 370), 30, Dark);
        // the pedals, the stand
        Bar(new Vector3(-90, R - 60, -30), new Vector3(90, R + 80, -30), 20, Steel);
        foreach (var (x, y) in new[] { (-100f, R - 60f), (100f, R + 80f) }) m.Box(0, L(x, y, -30), new Vector3(70, 18, 90), Dark);
        m.Strut(0, L(-20, R, -120), new Vector3(-160, 0, -200), 18, Steel);
        if (basket)
        {
            // a wicker basket on the front, over the wheel
            foreach (var (x, z) in new[] { (-140f, 470f), (140f, 470f), (-140f, 700f), (140f, 700f) }) Bar(new Vector3(x, 620, z), new Vector3(x, 820, z), 16, Wood);
            m.Box(0, L(0, 620, 585), new Vector3(300, 20, 250), Wood);
            Bar(new Vector3(-140, 820, 470), new Vector3(140, 820, 470), 16, Wood);
            Bar(new Vector3(-140, 820, 700), new Vector3(140, 820, 700), 16, Wood);
            Bar(new Vector3(-140, 820, 470), new Vector3(-140, 820, 700), 16, Wood);
            Bar(new Vector3(140, 820, 470), new Vector3(140, 820, 700), 16, Wood);
        }
        return m.ToBody(header);
    }
    public static Body BuildBikeTwinsen(byte[] header) => BuildBike(header, "Twinsen's bike", Blue, false);
    public static Body BuildBikeZoe(byte[] header) => BuildBike(header, "Zoe's bike", Red, true);

    // ---- round 2 (the user, 2026-11-09): "let's add the stairs back, but add in some giant bolders to show it's not useable"; "let's add
    // some rugs on the floors, some curtains around the edges ... it's now part of Twinsen's home so it needs to feel homely"

    // A boulder, its flat underside at 0: a lump of rings of points, each pushed in or out (a seeded roll, the same every build), then
    // split: planes cut across it where the rock broke -- broad flat faces, a ledge under a shoulder -- and every face a triangle with
    // corners of its own, lit as the one plane it is, so each facet has its own shade as the game's own rocks in its bricks have; the
    // facets turned up paler, a few darker; dark cracks run down it where facets meet. As big as the boulder it replaces, to the unit:
    // its box -- its body's own extent -- holds Twinsen off it as before.
    private static Body BuildRock(byte[] header, string name, float radius, int seed)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        var (lo, hi) = OldRockExtent(radius, seed);
        var roll = new Random(seed * 7 + 3);
        float Roll() => (float)roll.NextDouble();
        const int Around = 10;
        (float H, float R)[] shape = { (0f, 0.86f), (0.1f, 1f), (0.28f, 1.02f), (0.48f, 0.94f), (0.68f, 0.78f), (0.86f, 0.48f) };
        var pts = new Vector3[shape.Length][];
        for (var k = 0; k < shape.Length; k++)
        {
            pts[k] = new Vector3[Around];
            for (var i = 0; i < Around; i++)
            {
                var a = (i + 0.5f * (k % 2) + 0.3f * (Roll() - 0.5f)) / Around * MathF.Tau;
                var r = radius * shape[k].R * (0.86f + 0.26f * Roll());
                var y = k == 0 ? 0 : radius * 1.6f * shape[k].H + radius * 0.1f * (Roll() - 0.5f);
                pts[k][i] = new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a));
            }
        }
        var crown = new Vector3(radius * 0.2f * (Roll() - 0.5f), radius * 1.6f, radius * 0.2f * (Roll() - 0.5f));
        // the breaks: what is past a plane is laid onto it
        var heart = new Vector3(0, radius * 0.75f, 0);
        for (var c = 0; c < 7; c++)
        {
            float turn = Roll() * MathF.Tau, tilt = c == 0 ? 0.92f : 0.1f + 0.6f * Roll();
            var n = Vector3.Normalize(new Vector3(MathF.Cos(turn) * MathF.Sqrt(1 - tilt * tilt), tilt, MathF.Sin(turn) * MathF.Sqrt(1 - tilt * tilt)));
            var d = radius * (c == 0 ? 0.62f : 0.7f + 0.2f * Roll());
            Vector3 Cut(Vector3 v, bool onFloor)
            {
                var past = Vector3.Dot(v - heart, n) - d;
                if (past <= 0) return v;
                v -= n * past;
                return onFloor ? v with { Y = 0 } : v;
            }
            for (var k = 0; k < shape.Length; k++)
                for (var i = 0; i < Around; i++)
                    pts[k][i] = Cut(pts[k][i], k == 0);
            crown = Cut(crown, false);
        }
        // (into the old boulder's extent)
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (var v in pts.SelectMany(r => r).Append(crown)) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }
        Vector3 Fit(Vector3 v) => new(lo.X + (v.X - min.X) / (max.X - min.X) * (hi.X - lo.X), v.Y / max.Y * hi.Y, lo.Z + (v.Z - min.Z) / (max.Z - min.Z) * (hi.Z - lo.Z));
        for (var k = 0; k < shape.Length; k++)
            for (var i = 0; i < Around; i++)
                pts[k][i] = Fit(pts[k][i]);
        crown = Fit(crown);
        heart = new Vector3((lo.X + hi.X) / 2, hi.Y * 0.45f, (lo.Z + hi.Z) / 2);
        // the facets: each triangle its own, in the rock's slate -- paler turned up, a shade darker here and there
        var facet = 0;
        void Facet(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1) return;
            n = Vector3.Normalize(n);
            if (Vector3.Dot(n, (a + b + c) / 3 - heart) < 0) n = -n;
            var shade = Scatter(facet++, seed, 5);
            var tone = n.Y > 0.55f ? 179 : shade < 0.22f ? 177 : shade > 0.8f ? 179 : 178;
            HotelKit.Face(m, new Finish(tone, 1f), n, a, b, c);
        }
        for (var k = 0; k + 1 < shape.Length; k++)
            for (var i = 0; i < Around; i++)
            {
                // (the rings are staggered: each ring's point i stands between the next ring's i and i + 1, or i - 1 and i)
                int j = (i + 1) % Around, up = k % 2 == 0 ? i : j, up2 = k % 2 == 0 ? (i + Around - 1) % Around : i;
                Facet(pts[k][i], pts[k][j], pts[k + 1][up]);
                Facet(pts[k][i], pts[k + 1][up], pts[k + 1][up2]);
            }
        for (var i = 0; i < Around; i++) Facet(pts[^1][i], pts[^1][(i + 1) % Around], crown);
        // the cracks: dark slivers along the facets' edges, down the rock from its shoulder
        var crack = new Finish(176, 0.3f);
        foreach (var column in new[] { 1, 4, 8 })
        {
            var i = column;
            for (var k = 4; k >= 1; k--)
            {
                // (down to the ring below: its point this side or that of this one, by the stagger and the roll)
                var down = (k - 1) % 2 == 0 ? (Roll() < 0.5f ? i : (i + 1) % Around) : (Roll() < 0.5f ? i : (i + Around - 1) % Around);
                Vector3 a = pts[k][i], b = pts[k - 1][down];
                var away = Vector3.Normalize((a + b) / 2 - heart);
                var across = Vector3.Normalize(Vector3.Cross(b - a, away));
                float wide = radius * 0.02f * (k / 4f + 0.4f), lift = radius * 0.012f + 2;
                Vector3 OnFloor(Vector3 v) => v with { Y = MathF.Max(0, v.Y) };
                HotelKit.Face(m, crack, away, OnFloor(a + away * lift - across * wide), OnFloor(a + away * lift + across * wide), OnFloor(b + away * lift + across * wide * 0.7f), OnFloor(b + away * lift - across * wide * 0.7f));
                i = down;
            }
        }
        // the rubble: a few broken stones at its foot, in the corners of its extent the round of it leaves empty
        foreach (var (sx, sz, size) in new[] { (1f, 1f, 0.26f), (-1f, 1f, 0.2f), (1f, -1f, 0.17f), (-1f, -1f, 0.22f) })
        {
            var r = radius * size;
            var at = new Vector3(sx > 0 ? hi.X - r * 1.05f : lo.X + r * 1.05f, 0, sz > 0 ? hi.Z - r * 1.05f : lo.Z + r * 1.05f);
            // (in a little from the corner, towards the rock)
            at += new Vector3(-sx, 0, -sz) * radius * 0.1f;
            var ring = Enumerable.Range(0, 5).Select(k =>
            {
                var a = (k + Roll()) / 5 * MathF.Tau;
                return at + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r * (0.7f + 0.3f * Roll());
            }).ToArray();
            var mid = ring.Select(v => at + (v - at) * (0.55f + 0.3f * Roll()) + Vector3.UnitY * r * (0.5f + 0.4f * Roll())).ToArray();
            var top = at + new Vector3(r * 0.2f * (Roll() - 0.5f), r * (0.95f + 0.3f * Roll()), r * 0.2f * (Roll() - 0.5f));
            heart = at + Vector3.UnitY * r * 0.3f;
            for (var k = 0; k < 5; k++)
            {
                var j = (k + 1) % 5;
                Facet(ring[k], ring[j], mid[k]);
                Facet(ring[j], mid[j], mid[k]);
                Facet(mid[k], mid[j], top);
            }
        }
        FitInto(m, x: (lo.X, hi.X), y: (lo.Y, hi.Y), z: (lo.Z, hi.Z));
        return m.ToBody(header);
    }
    // (the extent of the boulder as it was first made: its rings' rolls, in their order)
    private static (Vector3 Lo, Vector3 Hi) OldRockExtent(float radius, int seed)
    {
        var roll = new Random(seed);
        const int Around = 9, Rings = 5;
        Vector3 lo = new(0, 0, 0), hi = new(radius * 0.1f, radius * 1.65f, -radius * 0.05f);
        lo = Vector3.Min(lo, hi); hi = Vector3.Max(hi, new Vector3(0, 0, 0));
        for (var k = 0; k < Rings; k++)
        {
            var t = (k + 1f) / (Rings + 1) * MathF.PI;
            var r = radius * (k == 0 ? 0.75f : MathF.Sin(t));
            var y = k == 0 ? 0 : radius * 0.85f * (1 - MathF.Cos(t));
            for (var i = 0; i < Around; i++)
            {
                var a = (i + 0.5f * (k % 2)) / Around * 2 * MathF.PI;
                var s = 0.8f + 0.4f * (float)roll.NextDouble();
                var lift = k == 0 ? 0 : radius * 0.12f * ((float)roll.NextDouble() - 0.5f);
                var v = new Vector3(r * s * MathF.Cos(a), y + lift, r * s * MathF.Sin(a));
                lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v);
            }
        }
        return (lo, hi);
    }
    public static Body BuildBoulder(byte[] header) => BuildRock(header, "a boulder", 640, 1996);
    public static Body BuildBoulder2(byte[] header) => BuildRock(header, "a smaller boulder", 480, 1997);

    // A small boulder, for the scatter round the blocked way out (the user, 2026-11-09: "add some more small boulders by the blocked exit")
    public const int SmallBoulder = 61;
    public static Body BuildSmallBoulder(byte[] header) => BuildRock(header, "a small boulder", 260, 1998);

    // The lift (the user, 2026-11-09: "we also need to add in the elevator for Zoe and Twinsen to leave the basement area"): a platform of
    // dark planks in an iron frame, LiftSize square, its top LiftTop over its foot -- no chains ("the other in-game elevators don't have
    // chains so we just accept an elevator can just go up and down") -- and its rail on three sides, each side a body of its own with a box
    // of its own (CitadelProps.BoxOf), so the rail stops Twinsen as the platform carries him ("they have no colission, so we need to add
    // this"). All of them carriers riding the same track (RaceTrackStory.SecretChamber.LiftRig).
    public const int LiftPlatform = 62, LiftRailBack = 100, LiftRailLeft = 101, LiftRailRight = 102, LiftSize = 1024, LiftTop = 40, RailHigh = 460;
    // (since 2026-11-17 the chamber's plate is the house's four squares in the house's daytime tiles -- its floor's terracotta, the
    // storeroom's darker squares (27) and the grout's brown (23) -- with no rail: the user, "let's redesign the elevator so it loses the
    // guard rail and resembles the tiles from the house". The rail's bodies are left unused)
    public const int DayTile = 27, DayGrout = 23;
    public static Body BuildLiftPlatform(byte[] header) => SquaresPlate(header, "the chamber's lift", DayTile, DayGrout);
    // The harbour's sewer lift (RaceTrackStory.Chapters: the thief's way down from the quay), the game's own lifts' look -- the user, 2026-11-16,
    // "needs to be the same colour as the retail elevators": the harbour's lift down to the sewers in scene 48 (entity 104) is a grating of
    // dark teal bars, not planks. The chamber's plate's size and top (its box, its ride the same), a grating of bars both ways over a dark
    // floor, in a dark steel frame
    public const int QuayLift = 20;
    public static Body BuildQuayLift(byte[] header)
    {
        var m = new CarMesh("the harbour's sewer lift", new[] { -1 }) { Limit = 1100 };
        const float H = LiftSize / 2f, Rim = 40;
        // (the dark grey grating the quay shows -- the game's own grate decor rides its plate there: the user, 2026-11-19, "We've changed the
        // colour of the elevator at the quay, but it's still it's old blue colour when viewed in the sewers": the bars teal before, 10 * 16 + 6)
        // (each bar and each side of the frame a box of faces of their own, 2026-12-09: its top catches the light, its sides their own
        // shades -- a grating, not a grey sheet)
        Finish floor = new(3 * 16 + 0, 0.6f), bar = new(3 * 16 + 1, 0.6f), barTop = new(3 * 16 + 3, 0.6f), frame = new(3 * 16 + 2, 0.6f), frameTop = new(3 * 16 + 4, 0.6f);
        HotelKit.Face(m, floor, Vector3.UnitY, new Vector3(-H + Rim, LiftTop - 20, -H + Rim), new Vector3(H - Rim, LiftTop - 20, -H + Rim), new Vector3(H - Rim, LiftTop - 20, H - Rim), new Vector3(-H + Rim, LiftTop - 20, H - Rim));
        const int Bars = 9;
        for (var k = 0; k < Bars; k++)
        {
            var at = -H + Rim + (k + 0.5f) * (LiftSize - 2 * Rim) / Bars;
            HotelKit.HardBox(m, new Vector3(at, LiftTop - 12, 0), new Vector3(26, 24, LiftSize - 2 * Rim), bar, barTop);
            HotelKit.HardBox(m, new Vector3(0, LiftTop - 10, at), new Vector3(LiftSize - 2 * Rim, 20, 26), bar, barTop);
        }
        foreach (var s in new[] { -1, 1 })
        {
            HotelKit.BevelBox(m, new Vector3(s * (H - Rim / 2), LiftTop - 20, 0), new Vector3(Rim, 44, LiftSize), 8, frame, frameTop);
            HotelKit.BevelBox(m, new Vector3(0, LiftTop - 20, s * (H - Rim / 2)), new Vector3(LiftSize, 44, Rim), 8, frame, frameTop);
        }
        return m.ToBody(header);
    }

    // a side of the rail: turned steel posts at its ends and middle -- a flange at the foot, a collar under the head, a ball on top -- a
    // round rail through their heads and a slimmer one half way up: the back (-z), the left (-x) or the right (+x)
    private static Body BuildLiftRail(byte[] header, int side)
    {
        var m = new CarMesh("the lift's rail", new[] { -1 });
        const float H = LiftSize / 2f - 20, Top = LiftTop + RailHigh;
        Vector3 At(float along, float y) => side == 0 ? new Vector3(along, y, -H) : new Vector3(side * H, y, along);
        foreach (var along in new[] { -H, 0, H })
            HotelKit.Turned(m, At(along, LiftTop), new[]
            {
                (0f, 0f), (15f, 0f), (15f, 8f), (11f, 16f), (11f, RailHigh / 2f - 16), (15f, RailHigh / 2f), (11f, RailHigh / 2f + 16), (11f, RailHigh - 34),
                (15f, RailHigh - 24), (11f, RailHigh - 14), (15f, RailHigh - 4), (15f, RailHigh + 8), (0f, RailHigh + 15),
            }, 6, SteelF);
        HotelKit.Rod(m, At(-H, Top - 8), At(H, Top - 8), 12, SteelF, 6);
        HotelKit.Rod(m, At(-H, LiftTop + RailHigh / 2f), At(H, LiftTop + RailHigh / 2f), 8, SteelF, 5);
        return m.ToBody(header);
    }
    // The house's platform: the storeroom's four darker squares, so the lift looks there as it does by day (the user, 2026-11-09 evening:
    // "Leave the 4 dark squares, the lift still exists even if Twinsen can't activate it"). Four tiles in the night house's floor's
    // colours a shade darker (its floor is 209-210 by night), near-black grout between them and round its sides, unlit as the bricks are.
    public const int HouseLiftPlatform = 103, SquareTile = 208, SquareGrout = 224;
    public static Body BuildHouseLiftPlatform(byte[] header) => SquaresPlate(header, "the house's lift", SquareTile, SquareGrout);
    // (2026-12-09: each square a tile of its own, its top the floor's own colour as it is -- unlit, as the bricks' are, so it matches
    // them -- a chamfer round it lit in the tile's own ramp, the grout sunk between the tiles; the plate's sides lit, a darker foot
    // along them. Its top LiftTop, where the lift stands Twinsen)
    private static Body SquaresPlate(byte[] header, string name, int SquareTile, int SquareGrout)
    {
        var m = new CarMesh(name, new[] { -1 });
        const float H = LiftSize / 2f, G = 10, Y = LiftTop, Sunk = 6, Chamfer = 14;
        static int Lower(int colour, int by) => colour - Math.Min(by, colour % 16);
        Finish edge = new(Lower(SquareTile, 2), 0.45f), side = new(Lower(SquareGrout, 2), 0.5f), foot = new(Lower(SquareGrout, 4), 0.4f);
        // the grout: one sheet under the tiles, seen between them
        HotelKit.Unlit(m, SquareGrout, Vector3.UnitY, new Vector3(-H, Y - Sunk, -H), new Vector3(H, Y - Sunk, -H), new Vector3(H, Y - Sunk, H), new Vector3(-H, Y - Sunk, H));
        foreach (var (x0, x1) in new[] { (-H, -G), (G, H) })
            foreach (var (z0, z1) in new[] { (-H, -G), (G, H) })
            {
                Vector3 Low(float x, float z) => new(x, Y - Sunk, z);
                Vector3 Top(float x, float z) => new(x, Y, z);
                float a0 = x0 + Chamfer, a1 = x1 - Chamfer, b0 = z0 + Chamfer, b1 = z1 - Chamfer;
                HotelKit.Unlit(m, SquareTile, Vector3.UnitY, Top(a0, b0), Top(a1, b0), Top(a1, b1), Top(a0, b1));
                HotelKit.Face(m, edge, new Vector3(-1, 2, 0), Low(x0, z0), Low(x0, z1), Top(a0, b1), Top(a0, b0));
                HotelKit.Face(m, edge, new Vector3(1, 2, 0), Low(x1, z0), Low(x1, z1), Top(a1, b1), Top(a1, b0));
                HotelKit.Face(m, edge, new Vector3(0, 2, -1), Low(x0, z0), Low(x1, z0), Top(a1, b0), Top(a0, b0));
                HotelKit.Face(m, edge, new Vector3(0, 2, 1), Low(x0, z1), Low(x1, z1), Top(a1, b1), Top(a0, b1));
            }
        // the sides: a darker foot, the stone over it
        foreach (var (n, a, b) in new[] { (-Vector3.UnitX, new Vector3(-H, 0, -H), new Vector3(-H, 0, H)), (Vector3.UnitX, new Vector3(H, 0, -H), new Vector3(H, 0, H)),
                                          (-Vector3.UnitZ, new Vector3(-H, 0, -H), new Vector3(H, 0, -H)), (Vector3.UnitZ, new Vector3(-H, 0, H), new Vector3(H, 0, H)) })
        {
            Vector3 Up(Vector3 v, float y) => v with { Y = y };
            HotelKit.Face(m, foot, n, a, b, Up(b, 12), Up(a, 12));
            HotelKit.Face(m, side, n, Up(a, 12), Up(b, 12), Up(b, Y - Sunk), Up(a, Y - Sunk));
        }
        return m.ToBody(header);
    }
    // The Emerald Moon's hidden lift (Stella Entities, Baldino's old cell -- the user, 2026-11-11: "I'd like him on an elevator that only
    // activates when he uses action"): a steel plate over the shaft cut in the cell's floor, flush with it, LiftSize square, ribbed, a dark
    // rim round it and its sides down to its foot -- and the same plate, on rails, at the shaft's foot under the club (StellaEntities).
    public const int MoonLiftPlatform = 106, MoonPlate = Steel, MoonRib = Rubber, MoonRim = Rubber;
    public static Body BuildMoonLiftPlatform(byte[] header)
    {
        // (2026-12-09: a deck plate in a frame -- the frame a dark steel section mitred at the corners, its top at LiftTop, its outer edge
        // chamfered, a lip down to the plate; the plate pale steel a little under it; across it six rubber treads, each a low ridge with
        // sloping sides. Nothing over LiftTop: the lift stands Twinsen there)
        var m = new CarMesh("the moon's lift", new[] { -1 });
        const float H = LiftSize / 2f, R = 36, Y = LiftTop, Sunk = 5;
        // (the plate a mid steel and its treads dark rubber: at MoonPlate - 2 lit by 0.9 the plate's top, which takes the light whole, came
        // out near white under the club's lift -- a white sheet with stripes beside the club's dark carpet, seen in the game 2026-12-10)
        Finish plate = new(MoonPlate - 4, 0.6f), tread = new(MoonRib, 0.35f), treadTop = new(MoonRib + 1, 0.35f), rim = new(MoonRim + 1, 0.8f), rimTop = new(MoonRim + 3, 0.85f);
        // the frame: its section -- (how far in from the plate's edge, how high) -- round the four sides, each band a face of its own
        (float In, float Y)[] section = { (0, 0), (0, Y - 12), (10, Y), (R - 7, Y), (R, Y - Sunk) };
        var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
        for (var s = 0; s < 4; s++)
        {
            Vector2 c0 = corners[s], c1 = corners[(s + 1) % 4];
            var outward = (c0 + c1) / 2;
            Vector3 At(Vector2 c, int k) => new(c.X * (H - section[k].In), section[k].Y, c.Y * (H - section[k].In));
            for (var k = 0; k + 1 < section.Length; k++)
            {
                float rise = section[k + 1].Y - section[k].Y, run = section[k + 1].In - section[k].In;
                // (a band's normal: out where it rises, up where it runs in)
                var n = new Vector3(outward.X * rise, MathF.Abs(run) + (k == 3 ? 0 : 0), outward.Y * rise);
                if (k == 3) n = new Vector3(-outward.X * Sunk, R, -outward.Y * Sunk);
                HotelKit.Face(m, k is 2 ? rimTop : rim, n, At(c0, k), At(c1, k), At(c1, k + 1), At(c0, k + 1));
            }
        }
        HotelKit.Face(m, plate, Vector3.UnitY, new Vector3(-H + R, Y - Sunk, -H + R), new Vector3(H - R, Y - Sunk, -H + R), new Vector3(H - R, Y - Sunk, H - R), new Vector3(-H + R, Y - Sunk, H - R));
        // the treads across it
        for (var k = 1; k < 7; k++)
        {
            var z = -H + R + k * (LiftSize - 2 * R) / 7f;
            float x0 = -H + R + 34, x1 = H - R - 34;
            Vector3 P(float x, float dz, float y) => new(x, y, z + dz);
            HotelKit.Face(m, treadTop, Vector3.UnitY, P(x0 + 6, -8, Y), P(x1 - 6, -8, Y), P(x1 - 6, 8, Y), P(x0 + 6, 8, Y));
            HotelKit.Face(m, tread, new Vector3(0, 1, -1), P(x0, -16, Y - Sunk), P(x1, -16, Y - Sunk), P(x1 - 6, -8, Y), P(x0 + 6, -8, Y));
            HotelKit.Face(m, tread, new Vector3(0, 1, 1), P(x0, 16, Y - Sunk), P(x1, 16, Y - Sunk), P(x1 - 6, 8, Y), P(x0 + 6, 8, Y));
            HotelKit.Face(m, tread, new Vector3(-1, 1, 0), P(x0, -16, Y - Sunk), P(x0, 16, Y - Sunk), P(x0 + 6, 8, Y), P(x0 + 6, -8, Y));
            HotelKit.Face(m, tread, new Vector3(1, 1, 0), P(x1, -16, Y - Sunk), P(x1, 16, Y - Sunk), P(x1 - 6, 8, Y), P(x1 - 6, -8, Y));
        }
        return m.ToBody(header);
    }
    // The lighthouse's telescope (the user, 2026-11-08: "it's sticking out too far, we could probably mount it on the side of the lighthouse
    // instead of it having its own post"): a small brass-banded spyglass on a bracket clamped to the balcony's west railing, its tube out
    // west over the sea, tilted a little up, its eyepiece back over the balcony towards whoever stands to use it. Its foot (0) the
    // railing's top; -x out to sea.
    // The thief's footprints in the sewers' wet paint (the user, 2026-11-10: "the story outline mentions Twinsen following the thief's paint
    // footsteps through the sewers, but these don't exist"): a pair of shoe prints flat on the floor, white paint (cream until the user, 2026-11-12: "change the colour of the paint to white"), unlit, the left a
    // stride behind the right, toes to +z (RaceTrackStory.Chapters.cs ThiefTrail lays them, turned the way he ran)
    public const int Footprints = 105;
    private const int PaintWhite = 62;
    public static Body BuildFootprints(byte[] header)
    {
        var m = new CarMesh("the thief's painted footprints", new[] { -1 });
        foreach (var (x, z) in new[] { (-110f, -270f), (110f, 270f) })
        {
            // a sole (an eight-sided outline, broader at the toe) and a heel, a hair over the floor
            const int N = 8;
            var sole = new int[N];
            for (var k = 0; k < N; k++)
            {
                var a = 2 * MathF.PI * k / N;
                var w = MathF.Cos(a) > 0 ? 84f : 68f;
                sole[k] = m.P(0, new Vector3(x + w * MathF.Sin(a), 6, z + 48 + 112 * MathF.Cos(a)));
            }
            m.Cap(sole, m.P(0, new Vector3(x, 6, z + 48)), PaintWhite, new Vector3(x, -50, z), unlit: true);
            var heel = new int[N];
            for (var k = 0; k < N; k++)
            {
                var a = 2 * MathF.PI * k / N;
                heel[k] = m.P(0, new Vector3(x + 58 * MathF.Sin(a), 6, z - 131 + 48 * MathF.Cos(a)));
            }
            m.Cap(heel, m.P(0, new Vector3(x, 6, z - 131)), PaintWhite, new Vector3(x, -50, z), unlit: true);
        }
        return m.ToBody(header);
    }

    public const int RailScope = 104;
    public static Body BuildRailScope(byte[] header)
    {
        var m = new CarMesh("the lighthouse's telescope", new[] { -1 });
        m.Light = 0.7f;
        // (the clamp over the railing's top, a short post, the swivel)
        // (2026-12-09: the clamp bevelled, the post turned, the swivel a ball of polygons -- an engine's sphere shows through the tube)
        HotelKit.BevelBox(m, new Vector3(0, 20, 0), new Vector3(150, 40, 170), 10, new Finish(Steel - 3, 0.7f));
        HotelKit.Turned(m, new Vector3(0, 40, 0), new[] { (0f, 0f), (30f, 0f), (30f, 8f), (17f, 20f), (17f, 118f), (24f, 130f), (0f, 134f) }, 6, new Finish(Steel - 3, 0.7f));
        HotelKit.Orb(m, new Vector3(0, 195, 0), 34, new Finish(Steel - 3, 0.7f), 8, 4);
        // (the tube, along x: eyepiece +x, objective -x, rising 0.12 a unit out)
        var stations = new (float X, float R)[] { (300, 26), (230, 30), (200, 40), (-280, 52), (-330, 60), (-400, 60) };
        float Y(float x) => 230 - x * 0.12f;
        var rings = stations.Select(s => m.Loop(0, new Vector3(s.X, Y(s.X), 0), new Vector3(0, s.R, 0), new Vector3(0, 0, s.R), 10)).ToArray();
        for (var j = 0; j + 1 < rings.Length; j++)
        {
            var mid = (stations[j].X + stations[j + 1].X) / 2;
            var band = j == 1 || j == 3;
            m.Skin(rings[j], rings[j + 1], _ => band ? Rust : Steel, new Vector3(mid, Y(mid), 0));
        }
        m.Cap(rings[0], m.P(0, new Vector3(310, Y(310), 0)), Steel, new Vector3(250, Y(250), 0));
        m.Cap(rings[^1], m.P(0, new Vector3(-404, Y(-404), 0)), Glass, new Vector3(-350, Y(-350), 0));
        return m.ToBody(header);
    }
    public static Body BuildLiftRailBack(byte[] header) => BuildLiftRail(header, 0);
    public static Body BuildLiftRailLeft(byte[] header) => BuildLiftRail(header, -1);
    public static Body BuildLiftRailRight(byte[] header) => BuildLiftRail(header, 1);
    // (the rail's sides' boxes: thin, as high as the rail)
    public static short[]? LiftBox(int generic) => generic switch
    {
        LiftPlatform or HouseLiftPlatform or MoonLiftPlatform or QuayLift => new short[] { -512, 0, -512, 511, LiftTop, 511 },
        LiftRailBack => new short[] { -512, 0, -512, 511, LiftTop + RailHigh + 20, -460 },
        LiftRailLeft => new short[] { -512, 0, -512, -460, LiftTop + RailHigh + 20, 511 },
        LiftRailRight => new short[] { 460, 0, -512, 511, LiftTop + RailHigh + 20, 511 },
        _ => null,
    };

    // A curtain hung on a wall, gathered to one side by a gold tie-back (`side` -1 its left, +1 its right): pleats of red cloth from its
    // pelmet (its top at 0) to the floor CurtainDrop under it, drawn in to the tie-back's side two-thirds of the way down. Built facing
    // +z, as the other wall pieces.
    public const int CurtainDrop = 2000;
    // (2026-12-09: the cloth in rounded folds, its points shared -- lit softly, each fold its light and its shade -- gathered in to the
    // tie-back and falling fuller again to the hem; a padded pelmet, bevelled, a gilt rod under it and a swagged valance hung from it,
    // fringed; the tie-back a gilt rope round the gather, a tassel hanging from it)
    private static Body BuildCurtain(byte[] header, int side, string name)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float W = 300;
        // (the cloth's rows from under the pelmet to the hem, each its share of the full width -- from the tie-back's side: at the
        // tie-back, 0.6 of the way down, 160 of 600 wide; at the hem 380)
        var gather = new[] { 1f, 0.9f, 0.62f, 0.27f, 0.44f, 0.63f };
        Vector3 from = new(side < 0 ? -W : W, -90, 14), to = new(side < 0 ? W : -W, -90, 14);
        HotelKit.Drape(m, from, to, CurtainDrop - 90, 6, 56, Vector3.UnitZ, RedClothF, gather, perPleat: 4);
        // the pelmet over it, its gilt rod, the valance
        HotelKit.BevelBox(m, new Vector3(0, -45, 50), new Vector3(2 * W + 80, 110, 70), 16, RedDeepF, RedClothF);
        HotelKit.Rod(m, new Vector3(-W - 40, -98, 88), new Vector3(W + 40, -98, 88), 9, GiltF, 5);
        ClubValance(m, new Vector3(-W - 34, -104, 80), new Vector3(W + 34, -104, 80), 190, 3, 14, Vector3.UnitZ, fringe: 101);
        // the tie-back: a rope round the gathered cloth, a knot and a tassel at its front
        float tie = -90 - (CurtainDrop - 90) * 0.6f, tx = side < 0 ? -W + 80 : W - 80;
        Tube(m, new[] { new Vector3(tx - 96, tie + 8, 10), new Vector3(tx - 60, tie, 78), new Vector3(tx, tie - 8, 92), new Vector3(tx + 60, tie, 78), new Vector3(tx + 96, tie + 8, 10) }, 13, GiltF, 6);
        HotelKit.Orb(m, new Vector3(tx, tie - 10, 94), 20, GiltF, 6, 4);
        HotelKit.Turned(m, new Vector3(tx, tie - 124, 94), new[] { (0f, 0f), (22f, 8f), (15f, 60f), (20f, 76f), (8f, 100f), (0f, 104f) }, 6, GiltF);
        FitInto(m, z: (5, 95));
        return m.ToBody(header);
    }
    public static Body BuildCurtainLeft(byte[] header) => BuildCurtain(header, -1, "a curtain tied to its left");
    public static Body BuildCurtainRight(byte[] header) => BuildCurtain(header, 1, "a curtain tied to its right");
}

using System.Numerics;

namespace LBAAssembler.Terrain.Citadel;

// The bowling alley's remodel (the quality sweep, 2026-12-09 -- the user: "make sure everything is modelled to the same standard or
// higher than the retail game"): its props were made before the modelling kit (HotelKit) and stood as plain boxes of a few polygons,
// their eight shared corners lit alike. Here the alley's own kit over HotelKit's: its finishes, chamfered timbers, bolt heads, tubes
// bent along a path, glowing glass, a board's moulded frame.
//
// An interior draws a body's polygons with no depth test, each whole, in the order of its farthest corner from the camera, the
// farthest first (LIB386 AFF_OBJ.CPP's sorted list; the depth buffer is the islands' alone). So these are built for that order: long
// faces cut into bays, each with its own farthest corner near it; a part standing before another kept inside the other's outline or
// clear of it; nothing left standing behind a face that should hide it. `bowlpreview` (ScriptRoundTrip) draws a body both ways and
// counts the pixels where the order and the depth disagree.
internal static partial class CitadelProps
{
    // The finishes (HotelKit.Finish: a colour low on its ramp, the light's share up it: colour % 16 + light * 9 <= 15). The alley is a
    // dive: dark oak, worn brass, cast iron, red lacquer gone dull, green baize and green enamel.
    private static readonly Finish AlleyOakF = new(1 * 16 + 2, 1f), AlleyOakDarkF = new(1 * 16 + 1, 0.85f), AlleyOakWarmF = new(1 * 16 + 4, 1f),
        AlleyPineF = new(1 * 16 + 6, 1f), AlleyPineDarkF = new(1 * 16 + 4, 0.9f), AlleyEndGrainF = new(6 * 16 + 5, 0.9f),
        AlleyBrassF = new(6 * 16 + 5, 1f), AlleyBrassDarkF = new(6 * 16 + 3, 1f), AlleyIronF = new(3 * 16 + 2, 0.8f), AlleyIronDarkF = new(3 * 16 + 1, 0.6f),
        AlleySteelF = new(3 * 16 + 4, 1f), AlleyChromeF = new(3 * 16 + 6, 1f), AlleyBlackF = new(3 * 16 + 0, 0.45f),
        AlleyRedF = new(4 * 16 + 3, 1f), AlleyRedDeepF = new(4 * 16 + 1, 0.9f), AlleyRedBrightF = new(4 * 16 + 5, 1f),
        AlleyFeltF = new(8 * 16 + 4, 0.8f), AlleyFeltDarkF = new(8 * 16 + 2, 0.7f), AlleyEnamelF = new(8 * 16 + 2, 1f), AlleyLeatherF = new(1 * 16 + 1, 0.6f),
        AlleyAshF = new(2 * 16 + 5, 1f), AlleyIvoryF = new(2 * 16 + 9, 0.6f), AlleySlateF = new(8 * 16 + 1, 0.35f), AlleyChalkF = new(3 * 16 + 9, 0.6f),
        AlleyGlassGreenF = new(8 * 16 + 5, 1f), AlleyGlassBrownF = new(5 * 16 + 2, 1f), AlleyGlassBlueF = new(12 * 16 + 4, 1f), AlleyGlassClearF = new(11 * 16 + 6, 1f),
        AlleyGoldF = new(6 * 16 + 6, 1f), AlleyCreamF = new(2 * 16 + 7, 0.85f);
    // (glowing, drawn as they are: a bulb, its hot middle)
    private const int AlleyBulb = 15 * 16 + 3, AlleyBulbHot = 15 * 16 + 4;

    private static readonly Vector3 AX = Vector3.UnitX, AY = Vector3.UnitY, AZ = Vector3.UnitZ;

    // HotelKit.Lathe with a finish for each band and each side of it (k along the profile, j round it): a barrel's staves, one a
    // shade darker than the next, the points still shared round, so it is lit as the round thing it is
    private static void AlleyLathe(CarMesh m, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] profile, int n, Func<int, int, Finish> finish, float phase = 0)
    {
        var rings = new int[profile.Length][];
        for (var k = 0; k < profile.Length; k++)
        {
            m.Light = finish(Math.Min(k, profile.Length - 2), 0).Light;
            var (r, y) = profile[k];
            var centre = origin + axis * y;
            rings[k] = r == 0 ? new[] { m.P(0, centre) }
                : Enumerable.Range(0, n).Select(j => { var a = (j + phase) * MathF.Tau / n; return m.P(0, centre + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var k = 0; k + 1 < profile.Length; k++)
        {
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k + 1];
            if ((r0 == r1 && y0 == y1) || (r0 == 0 && r1 == 0)) continue;
            float nr = y1 - y0, ny = -(r1 - r0);
            for (var j = 0; j < n; j++)
            {
                var a = (j + 0.5f + phase) * MathF.Tau / n;
                var radial = Vector3.Normalize(u * MathF.Cos(a) + v * MathF.Sin(a));
                var outward = radial * nr + axis * ny;
                int[] hs = r0 == 0 ? new[] { rings[k][0], rings[k + 1][j], rings[k + 1][(j + 1) % n] }
                    : r1 == 0 ? new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][0] }
                    : new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][(j + 1) % n], rings[k + 1][j] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
                m.In(hs, finish(k, j).Colour, mid + outward * 1000);
            }
        }
    }

    // A timber or a bar from a to b, w across (along `side`, squared to it) and h deep, its four long edges chamfered `c`: eight long
    // faces and its two ends, each with corners of its own, so each catches its own light (`ends`: its end grain's finish;
    // `capA`, `capB`: whether each end is closed -- an end against another part is left open)
    private static void AlleyBeam(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, Finish? ends = null, bool capA = true, bool capB = true)
    {
        var d = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(side - d * Vector3.Dot(side, d));
        var v = Vector3.Cross(d, u);
        float hw = w / 2, hh = h / 2;
        c = MathF.Min(c, MathF.Min(hw, hh) * 0.8f);
        var sec = c > 0
            ? new[] { (hw, -hh + c), (hw, hh - c), (hw - c, hh), (-hw + c, hh), (-hw, hh - c), (-hw, -hh + c), (-hw + c, -hh), (hw - c, -hh) }
            : new[] { (hw, -hh), (hw, hh), (-hw, hh), (-hw, -hh) };
        Vector3 At(Vector3 o, (float U, float V) p) => o + u * p.U + v * p.V;
        for (var k = 0; k < sec.Length; k++)
        {
            var p = sec[k]; var q = sec[(k + 1) % sec.Length];
            var mid = new Vector2((p.Item1 + q.Item1) / 2, (p.Item2 + q.Item2) / 2);
            var edge = new Vector2(q.Item1 - p.Item1, q.Item2 - p.Item2);
            var n2 = Vector2.Normalize(new Vector2(edge.Y, -edge.X));
            if (Vector2.Dot(n2, mid) < 0) n2 = -n2;
            HotelKit.Face(m, f, u * n2.X + v * n2.Y, At(a, p), At(a, q), At(b, q), At(b, p));
        }
        foreach (var (o, n, cap) in new[] { (a, -d, capA), (b, d, capB) })
        {
            if (!cap) continue;
            var pts = sec.Select(p => At(o, p)).ToArray();
            var e = ends ?? f;
            if (pts.Length == 4) HotelKit.Face(m, e, n, pts);
            else { HotelKit.Face(m, e, n, pts[0], pts[1], pts[2], pts[3]); HotelKit.Face(m, e, n, pts[0], pts[3], pts[4], pts[7]); HotelKit.Face(m, e, n, pts[4], pts[5], pts[6], pts[7]); }
        }
    }

    // A domed head standing off a face at `at` along `normal`: a rivet, a bolt, a screw's cup (n sides, its points shared: round)
    private static void AlleyStud(CarMesh m, Vector3 at, Vector3 normal, float r, Finish f, int n = 6)
    {
        var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? AX : AY));
        var v = Vector3.Cross(normal, u);
        HotelKit.Lathe(m, at, normal, u, v, new[] { (r, 0f), (r, r * 0.45f), (r * 0.6f, r * 0.8f), (0f, r * 0.9f) }, n, _ => f, 0.5f);
    }

    // A tube along a path (a cord, a pipe bent round, a rail), its rings' points shared: lit round. `closed`: its ends capped flat;
    // `loop`: the path closes on itself (a ring, a chain's link)
    private static void AlleyTube(CarMesh m, Vector3[] path, float r, Finish f, int n = 6, bool closed = false, bool loop = false)
    {
        m.Light = f.Light;
        var count = path.Length;
        var rings = new int[count][];
        // (one way across for the whole path when it lies in a plane, so a ring's sides run round it unbroken)
        var d0 = Vector3.Normalize(path[1] - path[0]);
        for (var i = 0; i < count; i++)
        {
            var d = loop ? Vector3.Normalize(path[(i + 1) % count] - path[(i - 1 + count) % count])
                         : Vector3.Normalize(path[Math.Min(i + 1, count - 1)] - path[Math.Max(i - 1, 0)]);
            Vector3 u;
            if (loop)
            {
                var plane = Vector3.Normalize(Vector3.Cross(d0, path[count / 2] - path[0]));
                u = plane;
            }
            else u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? AX : AY));
            var v = Vector3.Cross(d, u);
            rings[i] = Enumerable.Range(0, n).Select(j => { var a = MathF.Tau * (j + 0.5f) / n; return m.P(0, path[i] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var i = 0; i + 1 < count + (loop ? 1 : 0); i++)
            for (var j = 0; j < n; j++)
            {
                var k = (j + 1) % n;
                var next = (i + 1) % count;
                m.Out(new[] { rings[i][j], rings[i][k], rings[next][k], rings[next][j] }, f.Colour, (path[i] + path[next]) / 2);
            }
        if (!closed || loop) return;
        foreach (var (i, back) in new[] { (0, 1), (count - 1, count - 2) })
        {
            var tip = m.P(0, path[i]);
            for (var j = 0; j < n; j++) m.Out(new[] { rings[i][j], rings[i][(j + 1) % n], tip }, f.Colour, path[back]);
        }
    }

    // A ball drawn as it is (a lamp's bulb): two rings and its poles, its upper half the hotter colour
    private static void AlleyGlowOrb(CarMesh m, Vector3 c, float r, int colour, int colourHot, int n = 6, float tall = 1.2f)
    {
        var top = m.P(0, c + AY * r * tall);
        var bottom = m.P(0, c - AY * r * tall);
        var rings = new[] { 0.33f, 0.66f }.Select(t =>
        {
            var a = MathF.PI * t;
            return Enumerable.Range(0, n).Select(j => { var b = MathF.Tau * j / n; return m.P(0, c + new Vector3(MathF.Sin(a) * r * MathF.Cos(b), MathF.Cos(a) * r * tall, MathF.Sin(a) * r * MathF.Sin(b))); }).ToArray();
        }).ToArray();
        for (var j = 0; j < n; j++)
        {
            var k = (j + 1) % n;
            m.Out(new[] { rings[0][j], rings[0][k], top }, colourHot, c, unlit: true);
            m.Out(new[] { rings[0][j], rings[0][k], rings[1][k], rings[1][j] }, colourHot, c, unlit: true);
            m.Out(new[] { rings[1][j], rings[1][k], bottom }, colour, c, unlit: true);
        }
    }

    // A neon tube along a path on the plane z = `z` (the sign's face: +z toward the room), `t` thick: glass standing `t` * 0.6 proud, its
    // face the bright colour, the slopes either side of it the dim one -- so a tube reads round, bright along its middle -- drawn as they
    // are: a neon's light is its own. Its corners mitred; `loop`: the path closes on itself.
    private static void AlleyNeon(CarMesh m, float z, float t, int bright, int dim, bool loop, params Vector2[] at)
    {
        var n = at.Length;
        float half = t / 2, proud = t * 0.6f;
        // (each corner's across: the mean of its two runs' normals, lengthened so the tube keeps its width round the bend)
        Vector2 Across(int i)
        {
            Vector2 Run(int a, int b) { var d = Vector2.Normalize(at[b] - at[a]); return new Vector2(-d.Y, d.X); }
            var before = loop || i > 0 ? Run((i - 1 + n) % n, i) : Run(i, i + 1);
            var after = loop || i < n - 1 ? Run(i, (i + 1) % n) : before;
            var mean = Vector2.Normalize(before + after);
            return mean / MathF.Max(0.5f, Vector2.Dot(mean, after));
        }
        var rows = Enumerable.Range(0, n).Select(i =>
        {
            var across = Across(i);
            Vector3 P(float side, float up) => new(at[i].X + across.X * side, at[i].Y + across.Y * side, z + up);
            return new[] { m.P(0, P(-half, 0)), m.P(0, P(-half * 0.45f, proud)), m.P(0, P(half * 0.45f, proud)), m.P(0, P(half, 0)) };
        }).ToArray();
        var runs = loop ? n : n - 1;
        for (var i = 0; i < runs; i++)
        {
            var (a, b) = (rows[i], rows[(i + 1) % n]);
            var mid = new Vector3((at[i] + at[(i + 1) % n]) / 2, z);
            for (var k = 0; k < 3; k++) m.Out(new[] { a[k], a[k + 1], b[k + 1], b[k] }, k == 1 ? bright : dim, mid - AZ * 50, unlit: true);
        }
        if (loop) return;
        foreach (var (row, other) in new[] { (rows[0], at[1]), (rows[^1], at[^2]) })
            m.Out(new[] { row[0], row[1], row[2], row[3] }, dim, new Vector3(other, z), unlit: true);
    }

    // A tube's holder: a short dark post off the board's face at (x, y), from the board (z0) out to the tube (z1)
    private static void AlleyHolder(CarMesh m, float x, float y, float z0, float z1, float r = 14)
        => HotelKit.Lathe(m, new Vector3(x, y, z0), AZ, AX, AY, new[] { (r * 1.5f, 0f), (r, (z1 - z0) * 0.3f), (r, z1 - z0) }, 4, _ => AlleyIronF, 0.5f);

    // A board's frame on a wall, facing +z: a moulding round the rectangle (x0, y0)-(x1, y1), its profile `profile` -- (how far in from
    // the outer edge, z) from the wall outward and over to the panel -- mitred at the corners, every face with corners of its own. A
    // side longer than `bay` is cut into bays, each with its own farthest corner (the engine's order).
    private static void AlleyFrame(CarMesh m, float x0, float y0, float x1, float y1, (float In, float Z)[] profile, Func<int, Finish> finish, float bay = 600)
    {
        // (round it: the bottom, the right, the top, the left -- each run's start and end corners, and the way out from the board)
        var sides = new[]
        {
            (A: new Vector2(x0, y0), B: new Vector2(x1, y0), Out: new Vector2(0, -1)),
            (A: new Vector2(x1, y0), B: new Vector2(x1, y1), Out: new Vector2(1, 0)),
            (A: new Vector2(x1, y1), B: new Vector2(x0, y1), Out: new Vector2(0, 1)),
            (A: new Vector2(x0, y1), B: new Vector2(x0, y0), Out: new Vector2(-1, 0)),
        };
        foreach (var (a, b, outward) in sides)
        {
            var along = Vector2.Normalize(b - a);
            var length = (b - a).Length();
            var bays = Math.Max(1, (int)MathF.Ceiling(length / bay));
            for (var k = 0; k + 1 < profile.Length; k++)
            {
                var (i0, z0) = profile[k];
                var (i1, z1) = profile[k + 1];
                if (i0 == i1 && z0 == z1) continue;
                // (a point of the run at `s` along it, `inset` in from the outer edge: the mitre takes `inset` off each end)
                Vector3 P(float s, float inset, float z)
                {
                    var along2 = inset + (length - 2 * inset) * s;
                    var p = a + along * along2 - outward * inset;
                    return new Vector3(p.X, p.Y, z);
                }
                var normal = new Vector3(outward * (z1 - z0), i1 - i0);
                for (var j = 0; j < bays; j++)
                {
                    float s0 = (float)j / bays, s1 = (float)(j + 1) / bays;
                    HotelKit.Face(m, finish(k), normal, P(s0, i0, z0), P(s1, i0, z0), P(s1, i1, z1), P(s0, i1, z1));
                }
            }
        }
    }

    // A flat panel facing `normal` cut into bays along `along` (its corners a, b the near edge, d, c the far one: a-b-c-d round it),
    // each bay a face of its own: one plane, lit alike, each with its own farthest corner
    private static void AlleyBays(CarMesh m, Finish f, Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int bays)
    {
        for (var j = 0; j < bays; j++)
        {
            float s0 = (float)j / bays, s1 = (float)(j + 1) / bays;
            HotelKit.Face(m, f, normal, Vector3.Lerp(a, b, s0), Vector3.Lerp(a, b, s1), Vector3.Lerp(d, c, s1), Vector3.Lerp(d, c, s0));
        }
    }

    // A square post on `foot`, `half` from its middle to its sides, in lengths between the heights `cuts` (the engine draws a body's
    // faces in the order of their farthest corners: a tall post in one piece is drawn as if it all stood at its foot), its top's edges
    // bevelled `b` and in the finish `cap`
    private static void AlleyPost(CarMesh m, Vector3 foot, float half, float[] cuts, float b, Finish f, Finish cap)
    {
        Vector3 V(float x, float y, float z) => foot + new Vector3(x * half, y, z * half);
        for (var k = 0; k + 1 < cuts.Length; k++)
        {
            float y0 = cuts[k], y1 = cuts[k + 1] - (k + 2 == cuts.Length ? b : 0);
            HotelKit.Face(m, f, AX, V(1, y0, -1), V(1, y1, -1), V(1, y1, 1), V(1, y0, 1));
            HotelKit.Face(m, f, -AX, V(-1, y0, -1), V(-1, y1, -1), V(-1, y1, 1), V(-1, y0, 1));
            HotelKit.Face(m, f, AZ, V(-1, y0, 1), V(1, y0, 1), V(1, y1, 1), V(-1, y1, 1));
            HotelKit.Face(m, f, -AZ, V(-1, y0, -1), V(1, y0, -1), V(1, y1, -1), V(-1, y1, -1));
        }
        float top = cuts[^1], i = 1 - b / half;
        HotelKit.Face(m, cap, AY, V(-i, top, -i), V(i, top, -i), V(i, top, i), V(-i, top, i));
        HotelKit.Face(m, cap, AX + AY, V(1, top - b, -1), V(i, top, -i), V(i, top, i), V(1, top - b, 1));
        HotelKit.Face(m, cap, -AX + AY, V(-1, top - b, -1), V(-i, top, -i), V(-i, top, i), V(-1, top - b, 1));
        HotelKit.Face(m, cap, AZ + AY, V(-1, top - b, 1), V(-i, top, i), V(i, top, i), V(1, top - b, 1));
        HotelKit.Face(m, cap, -AZ + AY, V(-1, top - b, -1), V(-i, top, -i), V(i, top, -i), V(1, top - b, -1));
    }

    // The boxes the alley's props stood in before the remodel: the engine's own for a body with none in the entity table -- a square of
    // a quarter of the body's width and depth together round its origin, its height the body's (FICHE.CPP InitBodyZV) -- written down
    // from the old bodies' extents, so a body modelled further out or in stands, sorts and carries exactly as it did (BarBox's own
    // boxes are as they were)
    private static short[]? AlleyBox(int generic) => generic switch
    {
        PinHelmet => new short[] { -170, 985, -170, 170, 1360, 170 },
        LeverUp => new short[] { -300, 0, -300, 300, 1900, 300 },
        LeverDown => new short[] { -550, 0, -550, 550, 650, 550 },
        PokerTable => new short[] { -780, 0, -780, 780, 900, 780 },
        BarShelf => new short[] { -825, 0, -825, 825, 1700, 825 },
        PoolCue => new short[] { -80, -3, -80, 80, 1402, 80 },
        PoolCueLaid => new short[] { -252, 591, -252, 252, 785, 252 },
        NeonPin => new short[] { -565, -50, -565, 565, 1450, 565 },
        NeonBar => new short[] { -466, -80, -466, 466, 2400, 466 },
        HangingLamp => new short[] { -260, 30, -260, 260, 2600, 260 },
        LaneLamps => new short[] { -3332, 30, -3332, 3332, 2600, 3332 },
        BowlSlot => new short[] { -490, 0, -490, 490, 3120, 490 },
        Scoreboard => new short[] { -395, -320, -395, 395, 2200, 395 },
        Keg => new short[] { -224, 0, -224, 224, 520, 224 },
        Crate => new short[] { -290, 0, -290, 290, 440, 290 },
        BallReturn => new short[] { -452, 0, -452, 452, 240, 452 },
        Dartboard => new short[] { -335, 436, -335, 335, 1684, 335 },
        DartScoreBoard => new short[] { -197, 620, -197, 197, 1520, 197 },
        DartOche => new short[] { -290, 4, -290, 290, 4, 290 },
        _ => null,
    };
}

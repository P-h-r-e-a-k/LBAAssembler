using System.Numerics;

namespace LBAAssembler.Terrain.Citadel;

// The quality sweep's remodel of the prop entity's older bodies (the user, 2026-12-09: "make sure everything is modelled to the same
// standard or higher than the retail game including all actors and objects that we've created"): the house's, the chamber's, the pool's
// and the quays' props made before the modelling kit (HotelKit) were boxes of eight shared corners and bare bars -- every face lit alike,
// flat. Remodelled the kit's way: hard faces with corners of their own and bevels between them, round things turned and lit smoothly,
// each in a finish that keeps its colour inside its ramp (colour % 16 + light * 9 <= 15). Every one keeps its place, its footprint, the
// heights the scripts stand people on and its box. Here the pieces they share.
internal static partial class CitadelProps
{
    // The finishes (HotelKit.Finish: a colour near its ramp's start, the light's share up the ramp): the house's woods, metals, cloth
    private static readonly Finish OakF = new(18, 1f), OakWarmF = new(20, 1f), OakPaleF = new(22, 1f), WalnutF = new(16, 0.9f),
        BrassF = new(99, 1f), GiltF = new(101, 1f), IronF = new(49, 0.75f), SteelF = new(51, 1f), ChromeF = new(53, 1f), PewterF = new(50, 0.9f),
        RedClothF = new(66, 0.95f), RedDeepF = new(65, 0.85f), BlueClothF = new(194, 1f), TealClothF = new(147, 0.95f), TealDeepF = new(145, 0.85f),
        CreamF = new(38, 0.9f), LinenF = new(40, 0.75f), WhiteF = new(54, 1f), InkF = new(48, 0.4f), PinkF = new(72, 0.6f),
        GreenF = new(130, 0.9f), RockF = new(178, 1f), RockDarkF = new(177, 0.8f), StoneF = new(51, 0.9f), StonePaleF = new(53, 0.95f), StoneDarkF = new(49, 0.8f);

    // A part built square -- x across, y up, z out -- then set at `origin` with its x, y and z along ax, ay and az (ax x ay = az: a turn,
    // not a mirror, so each face keeps facing as it was made)
    private static void Placed(CarMesh m, Vector3 origin, Vector3 ax, Vector3 ay, Vector3 az, Action build)
    {
        var from = m.Count;
        build();
        m.MoveFrom(from, v => origin + ax * v.X + ay * v.Y + az * v.Z);
    }

    // (a part built facing +z turned to face +x: its x along -z)
    private static void FacingX(CarMesh m, Vector3 origin, Action build) => Placed(m, origin, -Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, build);

    // A bent tube through `pts`, `r` its radius (`radius(i)` at each point when given), n sides: a ring at each point square to the way
    // the tube runs there, its rings shared -- lit smoothly round it and along its bends -- its ends closed to points (or left open: a
    // tube run into something). A rail, a pipe, a handle, a worm.
    private static void Tube(CarMesh m, Vector3[] pts, float r, Finish f, int n = 6, bool caps = true, Func<int, float>? radius = null, bool loop = false)
    {
        m.Light = f.Light;
        var count = pts.Length;
        var rings = new int[count][];
        var u = Vector3.Zero;
        for (var i = 0; i < count; i++)
        {
            var before = loop ? pts[(i + count - 1) % count] : pts[Math.Max(0, i - 1)];
            var after = loop ? pts[(i + 1) % count] : pts[Math.Min(count - 1, i + 1)];
            var along = Vector3.Normalize(after - before);
            // (the ring's first direction: the one before's, laid into this ring's plane -- no twist along the tube)
            if (i == 0) u = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
            else u = Vector3.Normalize(u - along * Vector3.Dot(u, along));
            var v = Vector3.Cross(along, u);
            var rr = radius?.Invoke(i) ?? r;
            rings[i] = Enumerable.Range(0, n).Select(j => { var a = j * MathF.Tau / n; return m.P(0, pts[i] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * rr); }).ToArray();
        }
        var spans = loop ? count : count - 1;
        for (var i = 0; i < spans; i++)
        {
            int[] a = rings[i], b = rings[(i + 1) % count];
            var inside = (pts[i] + pts[(i + 1) % count]) / 2;
            for (var j = 0; j < n; j++) m.Out(new[] { a[j], a[(j + 1) % n], b[(j + 1) % n], b[j] }, f.Colour, inside);
        }
        if (!caps || loop) return;
        foreach (var (ring, at, away) in new[] { (rings[0], pts[0], pts[0] - pts[1]), (rings[^1], pts[^1], pts[^1] - pts[^2]) })
        {
            var tip = m.P(0, at + Vector3.Normalize(away) * (r * 0.35f));
            for (var j = 0; j < n; j++) m.Out(new[] { ring[j], ring[(j + 1) % n], tip }, f.Colour, at - Vector3.Normalize(away) * r);
        }
    }

    // A round thing turned about any axis: HotelKit.Lathe with the two directions across the axis found for it
    private static void TurnedAlong(CarMesh m, Vector3 origin, Vector3 axis, (float R, float Y)[] profile, int n, Func<int, Finish> finish)
    {
        axis = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
        var v = Vector3.Cross(axis, u);
        HotelKit.Lathe(m, origin, axis, u, v, profile, n, finish);
    }

    // A slab lying flat, its top at `top`: x0..x1 by z0..z1, `thick` deep, its top edges chamfered `b` -- HotelKit.BevelBox by its corners
    private static void Slab(CarMesh m, float x0, float z0, float x1, float z1, float top, float thick, float b, Finish f, Finish? face = null) =>
        HotelKit.BevelBox(m, new Vector3((x0 + x1) / 2, top - thick / 2, (z0 + z1) / 2), new Vector3(x1 - x0, thick, z1 - z0), b, f, face);

    // A moulded section run round a rectangle lying flat, from its top down: `steps` (out from the rectangle hw x hd, height, the finish of
    // the band that ends there, whether that band shares its points with the one before -- a round moulding -- or has its own, a sharp
    // arris), each side its own points, its corners mitred. `top`: the rectangle closed at the first step's height. A tomb, a plinth,
    // a dais with its steps, a cornice.
    private static void Course(CarMesh m, float hw, float hd, Finish? top, params (float O, float Y, Finish F, bool Smooth)[] steps)
    {
        var cs = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
        Vector3 Corner(int i, int k) => new(cs[i].X * (hw + steps[k].O), steps[k].Y, cs[i].Y * (hd + steps[k].O));
        for (var s = 0; s < 4; s++)
        {
            int i = s, j = (s + 1) % 4;
            var mid = (cs[i] + cs[j]) / 2;
            var outward = new Vector3(mid.X, 0, mid.Y);
            (int A, int B)? last = null;
            for (var k = 1; k < steps.Length; k++)
            {
                var f = steps[k].F;
                m.Light = f.Light;
                var (a0, b0) = steps[k].Smooth && last is { } l ? l : (m.P(0, Corner(i, k - 1)), m.P(0, Corner(j, k - 1)));
                int a1 = m.P(0, Corner(i, k)), b1 = m.P(0, Corner(j, k));
                last = (a1, b1);
                float dO = steps[k].O - steps[k - 1].O, dY = steps[k].Y - steps[k - 1].Y;
                var n = outward * -dY + Vector3.UnitY * dO;
                var hs = new[] { a0, b0, b1, a1 };
                var centre = hs.Aggregate(Vector3.Zero, (a, h) => a + m.At(h)) / 4;
                m.In(hs, f.Colour, centre + n * 1000);
            }
        }
        if (top is { } t) HotelKit.Face(m, t, Vector3.UnitY, Corner(0, 0), Corner(1, 0), Corner(2, 0), Corner(3, 0));
    }

    // The body's points moved and scaled along each axis given so that its extent there is exactly `to` (min, max): a remodelled body
    // kept in the old body's extent. Where the entity's table gives a body no box the engine makes one from the body's extent (FICHE.CPP
    // InitBodyZV: a square, half the mean of its x and z sizes, as high as the body) -- so the box stays what it was
    private static void FitInto(CarMesh m, (float Min, float Max)? x = null, (float Min, float Max)? y = null, (float Min, float Max)? z = null)
    {
        var pts = Enumerable.Range(0, m.Count).Select(m.At).ToArray();
        Func<float, float> Map(Func<Vector3, float> of, (float Min, float Max)? to)
        {
            if (to is not { } t) return v => v;
            float lo = pts.Min(of), hi = pts.Max(of);
            if (hi - lo < 0.001f) return v => v;
            return v => v <= lo ? t.Min : v >= hi ? t.Max : t.Min + (v - lo) * (t.Max - t.Min) / (hi - lo);
        }
        var (fx, fy, fz) = (Map(p => p.X, x), Map(p => p.Y, y), Map(p => p.Z, z));
        m.MoveFrom(0, v => new Vector3(fx(v.X), fy(v.Y), fz(v.Z)));
    }

    // a number from a place, the same every build: 0 to 1
    private static float Scatter(int a, int b, int seed = 0)
    {
        var h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(seed * 83492791);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (h & 0xFFFF) / 65535f;
    }
}

using System.Numerics;

namespace LBAAssembler.Terrain;

// More of HotelKit's modelling with normals, for the quality sweep's remodels (2026-12-09, the user: "make sure everything is modelled to
// the same standard or higher than the retail game"): a chamfered bar, a tube along a path, a flat outline pushed out with bevelled
// edges, a lofted skin. The same rule as HotelKit's: a hard face has corners of its own, a round thing shares them.
internal static class ModelKit
{
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;

    // A bar from a to b, w across (along `side`, squared to the bar) and h deep, its four long edges chamfered `c` -- eight long faces
    // and its two ends, each its own corners (the tunnels' timbers', TunnelProps.Beam)
    public static void Beam(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, Finish? ends = null)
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
        foreach (var (o, n) in new[] { (a, -d), (b, d) })
        {
            var pts = sec.Select(p => At(o, p)).ToArray();
            var e = ends ?? f;
            if (pts.Length == 4) HotelKit.Face(m, e, n, pts);
            else { HotelKit.Face(m, e, n, pts[0], pts[1], pts[2], pts[3]); HotelKit.Face(m, e, n, pts[0], pts[3], pts[4], pts[7]); HotelKit.Face(m, e, n, pts[4], pts[5], pts[6], pts[7]); }
        }
    }

    // A tube along `path`, its radius at each point of it `radius` gives, `n` sides, its rings sharing their points: lit smoothly round
    // and along (a bent pipe, a handle, a rope, a limb); its ends closed with a little dome when asked. `across` (two radii: along the
    // frame's first and second direction) makes its section an oval; `first` the frame's first direction at the start (else one squared
    // to the path), carried along the path without twisting. Each band in the finish `finish` gives it (by its index along the path).
    public static void Tube(CarMesh m, IReadOnlyList<Vector3> path, Func<int, float> radius, int n, Func<int, Finish> finish, bool capA = true, bool capB = true,
        Vector3? first = null, Func<int, (float U, float V)>? across = null, int bone = 0)
    {
        var count = path.Count;
        var rings = new int[count][];
        var u = Vector3.Zero;
        for (var i = 0; i < count; i++)
        {
            var t = Vector3.Normalize(path[Math.Min(i + 1, count - 1)] - path[Math.Max(i - 1, 0)]);
            if (i == 0)
            {
                var want = first ?? (MathF.Abs(t.Y) > 0.9f ? X : Y);
                u = Vector3.Normalize(want - t * Vector3.Dot(want, t));
            }
            else u = Vector3.Normalize(u - t * Vector3.Dot(u, t));
            var v = Vector3.Cross(t, u);
            var r = radius(i);
            var (ru, rv) = across?.Invoke(i) ?? (r, r);
            m.Light = finish(Math.Min(i, count - 2)).Light;
            rings[i] = Enumerable.Range(0, n).Select(k => { var a = k * MathF.Tau / n; return m.P(bone, path[i] + u * (MathF.Cos(a) * ru) + v * (MathF.Sin(a) * rv)); }).ToArray();
        }
        for (var i = 0; i + 1 < count; i++)
        {
            var f = finish(i);
            var inside = (path[i] + path[i + 1]) / 2;
            for (var k = 0; k < n; k++) m.Out(new[] { rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k] }, f.Colour, inside);
        }
        if (capA)
        {
            var f = finish(0); m.Light = f.Light;
            var back = Vector3.Normalize(path[0] - path[1]);
            m.Cap(rings[0], m.P(bone, path[0] + back * radius(0) * 0.35f), f.Colour, path[0] - back * radius(0));
        }
        if (capB)
        {
            var f = finish(count - 2); m.Light = f.Light;
            var ahead = Vector3.Normalize(path[^1] - path[^2]);
            m.Cap(rings[^1], m.P(bone, path[^1] + ahead * radius(count - 1) * 0.35f), f.Colour, path[^1] - ahead * radius(count - 1));
        }
    }
    public static void Tube(CarMesh m, IReadOnlyList<Vector3> path, float radius, int n, Finish f, bool capA = true, bool capB = true, int bone = 0) =>
        Tube(m, path, _ => radius, n, _ => f, capA, capB, bone: bone);

    // A flat outline (its corners in the plane through `origin`: x along `u`, y along `v`; going round anticlockwise seen from `w`, u x v)
    // pushed out along `w` from z0 to z1, its front edge (at z1) and -- `backBevel` -- its back edge chamfered `bevel`: the front, the
    // bevel round it, the rim, the back. `smooth`: the rim's and the bevel's corners shared round the outline, lit as a curved edge is (a
    // guitar's body, a paddle); else each its own, lit as the facets they are (a plaque, a cut stone). The outline may be hollowed
    // (not convex): its faces are cut into triangles from its ears.
    public static void Plate(CarMesh m, IReadOnlyList<Vector2> outline, Vector3 origin, Vector3 u, Vector3 v, float z0, float z1, float bevel, Finish face, Finish rim,
        bool smooth = true, bool back = true, bool backBevel = false, Finish? backFace = null, int bone = 0)
    {
        var w = Vector3.Normalize(Vector3.Cross(u, v));
        var n = outline.Count;
        var inset = Inset(outline, bevel);
        Vector3 At(Vector2 p, float z) => origin + u * p.X + v * p.Y + w * z;
        var centre = At(outline.Aggregate(Vector2.Zero, (s, p) => s + p) / n, (z0 + z1) / 2);
        // the front (and the back): one plane, its points its own
        var tris = Ears(inset);
        void Flat(float z, Finish f, bool front, IReadOnlyList<Vector2> ring)
        {
            m.Light = f.Light;
            var hs = ring.Select(p => m.P(bone, At(p, z))).ToArray();
            foreach (var (a, b, c) in tris) m.In(new[] { hs[a], hs[b], hs[c] }, f.Colour, (m.At(hs[a]) + m.At(hs[b]) + m.At(hs[c])) / 3 + w * (front ? 1000 : -1000));
        }
        Flat(z1, face, true, bevel > 0 ? inset : outline);
        if (back) Flat(z0, backFace ?? rim, false, backBevel && bevel > 0 ? inset : outline);
        // the rings from the back to the front: (the back's bevel,) the rim, the front's bevel
        var levels = new List<(IReadOnlyList<Vector2> Ring, float Z)>();
        if (backBevel && bevel > 0) levels.Add((inset, z0));
        levels.Add((outline, backBevel && bevel > 0 ? z0 + bevel : z0));
        if (bevel > 0) { levels.Add((outline, z1 - bevel)); levels.Add((inset, z1)); }
        else levels.Add((outline, z1));
        m.Light = rim.Light;
        if (smooth)
        {
            var rings = levels.Select(l => l.Ring.Select(p => m.P(bone, At(p, l.Z))).ToArray()).ToArray();
            for (var l = 0; l + 1 < rings.Length; l++)
                for (var k = 0; k < n; k++)
                    m.Out(new[] { rings[l][k], rings[l][(k + 1) % n], rings[l + 1][(k + 1) % n], rings[l + 1][k] }, rim.Colour, centre);
        }
        else
            for (var l = 0; l + 1 < levels.Count; l++)
                for (var k = 0; k < n; k++)
                {
                    var k2 = (k + 1) % n;
                    var hs = new[] { m.P(bone, At(levels[l].Ring[k], levels[l].Z)), m.P(bone, At(levels[l].Ring[k2], levels[l].Z)), m.P(bone, At(levels[l + 1].Ring[k2], levels[l + 1].Z)), m.P(bone, At(levels[l + 1].Ring[k], levels[l + 1].Z)) };
                    m.Out(hs, rim.Colour, centre);
                }
    }

    // an outline (anticlockwise) moved in by `d` at each corner along its two edges' normals
    public static Vector2[] Inset(IReadOnlyList<Vector2> outline, float d)
    {
        var n = outline.Count;
        var result = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            Vector2 p = outline[(i + n - 1) % n], c = outline[i], q = outline[(i + 1) % n];
            Vector2 e0 = Vector2.Normalize(c - p), e1 = Vector2.Normalize(q - c);
            // (an anticlockwise outline's inside is on an edge's left)
            Vector2 n0 = new(-e0.Y, e0.X), n1 = new(-e1.Y, e1.X);
            var mid = n0 + n1;
            if (mid.LengthSquared() < 1e-6f) { result[i] = c + n0 * d; continue; }
            mid = Vector2.Normalize(mid);
            result[i] = c + mid * (d / MathF.Max(0.35f, Vector2.Dot(mid, n0)));
        }
        return result;
    }

    // an anticlockwise outline cut into triangles (its ears, one at a time)
    public static List<(int A, int B, int C)> Ears(IReadOnlyList<Vector2> outline)
    {
        var left = Enumerable.Range(0, outline.Count).ToList();
        var tris = new List<(int, int, int)>();
        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        var guard = 0;
        while (left.Count > 3 && guard++ < 10000)
        {
            var cut = false;
            for (var i = 0; i < left.Count; i++)
            {
                int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                Vector2 a = outline[ia], b = outline[ib], c = outline[ic];
                if (Cross(a, b, c) <= 1e-4f) continue;
                var holds = false;
                foreach (var j in left)
                {
                    if (j == ia || j == ib || j == ic) continue;
                    var p = outline[j];
                    if (Cross(a, b, p) >= 0 && Cross(b, c, p) >= 0 && Cross(c, a, p) >= 0) { holds = true; break; }
                }
                if (holds) continue;
                tris.Add((ia, ib, ic));
                left.RemoveAt(i);
                cut = true;
                break;
            }
            if (!cut) left.RemoveAt(0);   // (a sliver: let it go rather than turn for ever)
        }
        if (left.Count == 3) tris.Add((left[0], left[1], left[2]));
        return tris;
    }

    // A skin through `sections` (each as many points, going round the same way), their points shared: lit smoothly across and along (a
    // hull, a sail, a board). `closed`: each section a ring; else a strip. Faces away from `inside(i)` (the middle of the stretch between
    // sections i and i + 1) -- or, `towards` given, towards that point. Each stretch's panel k in the finish `finish` gives it.
    public static int[][] Loft(CarMesh m, IReadOnlyList<Vector3[]> sections, bool closed, Func<int, int, Finish> finish, Func<int, Vector3>? inside = null,
        Func<int, Vector3>? towards = null, int bone = 0)
    {
        var rows = new int[sections.Count][];
        for (var i = 0; i < sections.Count; i++)
        {
            m.Light = finish(Math.Min(i, sections.Count - 2), 0).Light;
            rows[i] = sections[i].Select(p => m.P(bone, p)).ToArray();
        }
        for (var i = 0; i + 1 < sections.Count; i++)
        {
            var count = sections[i].Length;
            var middle = (sections[i].Aggregate(Vector3.Zero, (s, p) => s + p) + sections[i + 1].Aggregate(Vector3.Zero, (s, p) => s + p)) / (2 * count);
            for (var k = 0; k < (closed ? count : count - 1); k++)
            {
                var k2 = (k + 1) % count;
                var hs = new[] { rows[i][k], rows[i][k2], rows[i + 1][k2], rows[i + 1][k] };
                if (towards is not null) m.In(hs, finish(i, k).Colour, towards(i));
                else m.Out(hs, finish(i, k).Colour, inside?.Invoke(i) ?? middle);
            }
        }
        return rows;
    }

    // a ring of points closed with a fan to its middle (a hull's transom, a tube's end), facing `normal`, the fan's points its own
    public static void Lid(CarMesh m, IReadOnlyList<Vector3> ring, Vector3 normal, Finish f, int bone = 0)
    {
        m.Light = f.Light;
        var centre = ring.Aggregate(Vector3.Zero, (s, p) => s + p) / ring.Count;
        var c = m.P(bone, centre);
        var hs = ring.Select(p => m.P(bone, p)).ToArray();
        for (var k = 0; k < hs.Length; k++) m.In(new[] { hs[k], hs[(k + 1) % hs.Length], c }, f.Colour, centre + normal * 1000);
    }
}

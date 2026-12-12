using System.IO;
using System.Numerics;

namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's modelling kit (FarmProps.Eggs, FarmProps.Owls*, FarmAnimals.Owl): HotelKit's shapes on any bone of a body, plates of any
// convex outline with bevelled faces, cogs, rivets and bolts, bevelled beams, glowing bulbs, tubes, and the mechanical eggs themselves.
// Hard faces have corners of their own (lit as the plane they are, their edges showing); round things share their points round them (the
// user, 2026-11-23: "make sure you use lots of normals to give the models a 3D look so they don't look flat"; 2026-12-08: "The whole scene
// seems very flat, most of the models seem very flat").
internal static class EggKit
{
    public static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // A plane to build on: At(a, b, n) the place a across, b up and n out of it; N the way it faces (given: a mirrored part keeps its faces out)
    public readonly record struct Frame(Vector3 O, Vector3 R, Vector3 U, Vector3 N)
    {
        public Vector3 At(float a, float b, float n = 0) => O + R * a + U * b + N * n;
        public Frame Up(float d) => this with { O = O + N * d };
        public static Frame Facing(Vector3 origin, Vector3 right, Vector3 up) =>
            new(origin, Vector3.Normalize(right), Vector3.Normalize(up), Vector3.Normalize(Vector3.Cross(right, up)));
    }

    // points round an ellipse centred (a, b): n of them for a whole turn, or n + 1 from deg0 to deg1 (0 along +a, 90 along +b)
    public static (float A, float B)[] Round(float a, float b, float ra, float rb, int n, float deg0 = 0, float deg1 = 360)
    {
        var whole = MathF.Abs(deg1 - deg0) >= 359.9f;
        return Enumerable.Range(0, whole ? n : n + 1).Select(k =>
        {
            var t = (deg0 + (deg1 - deg0) * k / n) * MathF.PI / 180;
            return (a + ra * MathF.Cos(t), b + rb * MathF.Sin(t));
        }).ToArray();
    }

    // ---- the camera: the interiors' looks from the south-east, 30 degrees down; a body placed at beta 0 never shows a face turned away from
    // it (north, west, down), so such faces of their own corners are left out (CarMesh.CullUnseen), and the body checked within its limit
    public static Vector3 ToCamera => Vector3.Normalize(new Vector3(0.612f, 0.5f, 0.612f));
    public static bool Seen(Vector3 normal) => Vector3.Dot(Vector3.Normalize(normal), ToCamera) > -0.04f;
    public static CarMesh Culled(CarMesh m)
    {
        m.CullUnseen(Seen);
        if (m.Count > FarmProps.BodyMax) throw new InvalidDataException($"{m.Count} points, of the {FarmProps.BodyMax} a body may have");
        return m;
    }

    // which faces of a block to make: a body's back against a wall, its bottom on the floor and the ends the camera never sees left out
    [Flags]
    public enum Sides { Top = 1, Bottom = 2, Front = 4, Back = 8, Left = 16, Right = 32, Seen = Top | Front | Left | Right, Round = Top | Front | Back | Left | Right, All = 63, Lit = Top | Front | Right }

    // A box from lo to hi, each face its own corners (lit as the plane it is), only the sides asked for; its top in its own finish if given;
    // its top front edge chamfered `chamfer` (a slope between the top and the front catching its own light)
    public static void Block(CarMesh m, Vector3 lo, Vector3 hi, Finish f, Sides sides = Sides.Seen, Finish? top = null, float chamfer = 0, int bone = 0)
    {
        var t = top ?? f;
        float x0 = lo.X, y0 = lo.Y, z0 = lo.Z, x1 = hi.X, y1 = hi.Y, z1 = hi.Z, c = MathF.Min(chamfer, MathF.Min(y1 - y0, z1 - z0) * 0.45f);
        void Q(Finish fin, Vector3 n, params Vector3[] p)
        {
            m.Light = fin.Light;
            var hs = p.Select(v => m.P(bone, v)).ToArray();
            var mid = p.Aggregate(Vector3.Zero, (s, v) => s + v) / p.Length;
            Fan(m, hs, fin.Colour, mid + n * 1000);
        }
        Vector3 V(float x, float y, float z) => new(x, y, z);
        if (sides.HasFlag(Sides.Top)) Q(t, Y, V(x0, y1, z0), V(x1, y1, z0), V(x1, y1, z1 - c), V(x0, y1, z1 - c));
        if (c > 0 && (sides.HasFlag(Sides.Top) || sides.HasFlag(Sides.Front))) Q(f, Y + Z, V(x0, y1, z1 - c), V(x1, y1, z1 - c), V(x1, y1 - c, z1), V(x0, y1 - c, z1));
        if (sides.HasFlag(Sides.Bottom)) Q(f, -Y, V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1), V(x0, y0, z1));
        if (sides.HasFlag(Sides.Front)) Q(f, Z, V(x0, y0, z1), V(x1, y0, z1), V(x1, y1 - c, z1), V(x0, y1 - c, z1));
        if (sides.HasFlag(Sides.Back)) Q(f, -Z, V(x0, y0, z0), V(x1, y0, z0), V(x1, y1, z0), V(x0, y1, z0));
        foreach (var (x, n, flag) in new[] { (x0, -X, Sides.Left), (x1, X, Sides.Right) })
        {
            if (!sides.HasFlag(flag)) continue;
            if (c > 0) Q(f, n, V(x, y0, z0), V(x, y1, z0), V(x, y1, z1 - c), V(x, y1 - c, z1), V(x, y0, z1));
            else Q(f, n, V(x, y0, z0), V(x, y1, z0), V(x, y1, z1), V(x, y0, z1));
        }
    }

    // A box with every edge the camera sees bevelled `b` (HotelKit.BevelBox: the top, four sloping bevels, the corners' facets, the sides and
    // the upright chamfers, each its own corners) -- from lo to hi
    public static void Bevel(CarMesh m, Vector3 lo, Vector3 hi, float b, Finish f, Finish? top = null) =>
        HotelKit.BevelBox(m, (lo + hi) / 2, hi - lo, MathF.Min(b, MathF.Min(hi.X - lo.X, MathF.Min(hi.Y - lo.Y, hi.Z - lo.Z)) * 0.45f), f, top);

    // A beam from a to b, w across (along `side`, squared to it) and h deep, its four long edges chamfered `c` -- eight long faces and its two
    // ends, each face its own corners: each catches its own light (TunnelProps.Beam's)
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
    // an upright post, a beam laid along x, along z: the same, square to the axes
    public static void Post(CarMesh m, Vector3 foot, float top, float w, float d, float c, Finish f, Finish? ends = null) =>
        Beam(m, foot, new Vector3(foot.X, top, foot.Z), X, w, d, c, f, ends);
    public static void AlongX(CarMesh m, float x0, float x1, float y, float z, float h, float d, float c, Finish f, Finish? ends = null) =>
        Beam(m, new Vector3(x0, y, z), new Vector3(x1, y, z), Z, d, h, c, f, ends);
    public static void AlongZ(CarMesh m, float z0, float z1, float y, float x, float h, float w, float c, Finish f, Finish? ends = null) =>
        Beam(m, new Vector3(x, y, z0), new Vector3(x, y, z1), X, w, h, c, f, ends);

    // a hexagonal bolt head (or a nut) standing off a face at `at` along `normal`
    public static void Bolt(CarMesh m, Vector3 at, Vector3 normal, float r, Finish f)
    {
        normal = Vector3.Normalize(normal);
        var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(normal, u);
        HotelKit.Lathe(m, at, normal, u, v, new[] { (r, 0f), (r, r * 0.6f), (r * 0.55f, r * 0.85f), (0f, r * 0.9f) }, 6, _ => f, 0.5f);
    }

    // a ball drawn as it is (a lamp's bulb): smooth rings, unlit, its upper half the hotter colour
    public static void GlowOrb(CarMesh m, Vector3 c, float r, int colour, int colourHot, int n = 6, float tall = 1.3f)
    {
        var rings = new List<int[]>();
        var top = m.P(0, c + Y * r * tall);
        var bottom = m.P(0, c - Y * r * tall);
        foreach (var t in new[] { 0.33f, 0.66f })
        {
            var a = MathF.PI * t;
            rings.Add(Enumerable.Range(0, n).Select(j => { var b = MathF.Tau * j / n; return m.P(0, c + new Vector3(MathF.Sin(a) * r * MathF.Cos(b), MathF.Cos(a) * r * tall, MathF.Sin(a) * r * MathF.Sin(b))); }).ToArray());
        }
        for (var j = 0; j < n; j++)
        {
            var k = (j + 1) % n;
            m.Out(new[] { rings[0][j], rings[0][k], top }, colourHot, c, unlit: true);
            m.Out(new[] { rings[0][j], rings[0][k], rings[1][k], rings[1][j] }, colourHot, c, unlit: true);
            m.Out(new[] { rings[1][j], rings[1][k], bottom }, colour, c, unlit: true);
        }
    }

    // a tube along a path (a pipe bent round, a cable), its rings' points shared
    public static void Tube(CarMesh m, Vector3[] path, float r, Finish f, int n = 6)
    {
        m.Light = f.Light;
        var rings = new int[path.Length][];
        for (var i = 0; i < path.Length; i++)
        {
            var d = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
            var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? X : Y));
            var v = Vector3.Cross(d, u);
            rings[i] = Enumerable.Range(0, n).Select(j => { var a = MathF.Tau * j / n; return m.P(0, path[i] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var i = 0; i + 1 < path.Length; i++)
            for (var j = 0; j < n; j++)
            {
                var hs = new[] { rings[i][j], rings[i][(j + 1) % n], rings[i + 1][(j + 1) % n], rings[i + 1][j] };
                m.Out(hs, f.Colour, (path[i] + path[i + 1]) / 2);
            }
    }
    // a thin rod from a to b as a three-sided prism without ends (six points, lit round): a clip's arm, a wire, a handle
    public static void Wire(CarMesh m, Vector3 a, Vector3 b, float r, Finish f) => Tube(m, new[] { a, b }, r, f, 3);

    // a hanging line from a to b sagging `sag` at its middle
    public static void Sagging(CarMesh m, Vector3 a, Vector3 b, float sag, float r, Finish f, int segments = 6, int n = 4) =>
        Tube(m, Enumerable.Range(0, segments + 1).Select(i => { var t = (float)i / segments; return Vector3.Lerp(a, b, t) - Y * sag * 4 * t * (1 - t); }).ToArray(), r, f, n);

    // a convex polygon of the handles given (round it in order) as quads (and a last triangle) fanned from its first corner, facing `towards`
    public static void Fan(CarMesh m, int[] hs, int colour, Vector3 towards, bool unlit = false)
    {
        for (var k = 1; k + 1 < hs.Length; k += 2)
            m.In(k + 2 < hs.Length ? new[] { hs[0], hs[k], hs[k + 1], hs[k + 2] } : new[] { hs[0], hs[k], hs[k + 1] }, colour, towards, unlit);
    }

    // a flat polygon (convex) on the plane: unlit (a lamp, a lens lit from within) or lit paint
    public static void Decal(CarMesh m, int bone, Frame f, IReadOnlyList<(float A, float B)> outline, Finish paint, bool unlit = false)
    {
        m.Light = unlit ? 1 : paint.Light;
        var hs = outline.Select(p => m.P(bone, f.At(p.A, p.B))).ToArray();
        var c = outline.Aggregate((0f, 0f), (s, p) => (s.Item1 + p.A, s.Item2 + p.B));
        Fan(m, hs, paint.Colour, f.At(c.Item1 / outline.Count, c.Item2 / outline.Count) + f.N * 1000, unlit);
    }

    // A plate: a convex outline (round it in either order) on f, its face on f's plane, `thick` deep behind it (along -N); the face inset by
    // `bevel` with sloping bevels round it to the outline, then the edge's walls back to the plate's back (its back face if asked: a thing
    // seen from behind as well). Each band its own corners (the bevel lit apart from the face and the wall), shared round it.
    public static void Plate(CarMesh m, int bone, Frame f, IReadOnlyList<(float A, float B)> outline, float thick, float bevel, Finish face, Finish? edge = null, bool back = false)
    {
        var e = edge ?? face;
        var n = outline.Count;
        float ca = outline.Average(p => p.A), cb = outline.Average(p => p.B);
        bevel = MathF.Min(bevel, thick);
        (float, float) Inset((float A, float B) p)
        {
            float da = p.A - ca, db = p.B - cb, l = MathF.Sqrt(da * da + db * db);
            var k = l > bevel * 1.6f ? (l - bevel) / l : 0.4f;
            return (ca + da * k, cb + db * k);
        }
        var mid = f.At(ca, cb, -thick / 2);
        m.Light = face.Light;
        var front = outline.Select(p => { var q = Inset(p); return m.P(bone, f.At(q.Item1, q.Item2)); }).ToArray();
        Fan(m, front, face.Colour, f.At(ca, cb) + f.N * 1000);
        Vector3 Out(int i)
        {
            var a = f.At(outline[i].A, outline[i].B); var b = f.At(outline[(i + 1) % n].A, outline[(i + 1) % n].B);
            var d = Vector3.Normalize(Vector3.Cross(b - a, f.N));
            return Vector3.Dot(d, (a + b) / 2 - f.At(ca, cb)) < 0 ? -d : d;
        }
        if (bevel > 0.5f)
        {
            m.Light = e.Light;
            var inner = outline.Select(p => { var q = Inset(p); return m.P(bone, f.At(q.Item1, q.Item2)); }).ToArray();
            var outer = outline.Select(p => m.P(bone, f.At(p.A, p.B, -bevel))).ToArray();
            for (var i = 0; i < n; i++)
            {
                var hs = new[] { inner[i], inner[(i + 1) % n], outer[(i + 1) % n], outer[i] };
                var c = (m.At(hs[0]) + m.At(hs[1]) + m.At(hs[2]) + m.At(hs[3])) / 4;
                m.In(hs, e.Colour, c + (Out(i) + f.N) * 1000);
            }
        }
        m.Light = e.Light;
        if (thick - bevel > 0.5f)
        {
            var top = outline.Select(p => m.P(bone, f.At(p.A, p.B, -bevel))).ToArray();
            var foot = outline.Select(p => m.P(bone, f.At(p.A, p.B, -thick))).ToArray();
            for (var i = 0; i < n; i++)
            {
                var hs = new[] { top[i], top[(i + 1) % n], foot[(i + 1) % n], foot[i] };
                var c = (m.At(hs[0]) + m.At(hs[1]) + m.At(hs[2]) + m.At(hs[3])) / 4;
                m.In(hs, e.Colour, c + Out(i) * 1000);
            }
        }
        if (back) Fan(m, outline.Select(p => m.P(bone, f.At(p.A, p.B, -thick))).ToArray(), e.Colour, mid - f.N * 1000);
    }

    // A cog on the plane at (a, b): `teeth` teeth round a disc r across (their roots 0.78 r), its face on f's plane and `thick` deep behind it
    // (0: a cog flat on what it's on), a hub boss in the middle if `hub` is given
    public static void Cog(CarMesh m, int bone, Frame f, float a, float b, float r, int teeth, float thick, Finish face, Finish? hub = null, float phase = 0)
    {
        var outline = new List<(float A, float B)>();
        for (var k = 0; k < teeth; k++)
            foreach (var (t, rr) in new[] { (0.0f, 0.78f), (0.2f, 1f), (0.45f, 1f), (0.65f, 0.78f) })
            {
                var ang = (k + t + phase) * MathF.Tau / teeth;
                outline.Add((a + r * rr * MathF.Cos(ang), b + r * rr * MathF.Sin(ang)));
            }
        m.Light = face.Light;
        var centre = m.P(bone, f.At(a, b));
        var ring = outline.Select(p => m.P(bone, f.At(p.A, p.B))).ToArray();
        var towards = f.At(a, b) + f.N * 1000;
        for (var i = 0; i < ring.Length; i++) m.In(new[] { centre, ring[i], ring[(i + 1) % ring.Length] }, face.Colour, towards);
        if (thick > 0.5f)
        {
            var foot = outline.Select(p => m.P(bone, f.At(p.A, p.B, -thick))).ToArray();
            for (var i = 0; i < ring.Length; i++)
            {
                var hs = new[] { ring[i], ring[(i + 1) % ring.Length], foot[(i + 1) % ring.Length], foot[i] };
                var c = (m.At(hs[0]) + m.At(hs[1])) / 2;
                m.In(hs, face.Colour, c + (c - f.At(a, b, (thick > 0 ? -thick / 2 : 0))) * 10);
            }
        }
        if (hub is { } h)
            Lathe(m, bone, f.At(a, b), f.N, f.R, f.U, new[] { (r * 0.34f, -1f), (r * 0.34f, r * 0.12f), (r * 0.22f, r * 0.22f), (0f, r * 0.26f) }, 6, _ => h);
    }

    // A rivet, a bolt's head: a low pyramid of `sides` on a surface at p facing n
    public static void Rivet(CarMesh m, int bone, Vector3 p, Vector3 n, float r, Finish f, int sides = 4, float phase = 0.5f)
    {
        n = Vector3.Normalize(n);
        var u = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(n, u);
        m.Light = f.Light;
        var tip = m.P(bone, p + n * r * 0.7f);
        var ring = Enumerable.Range(0, sides).Select(k => { var a = (k + phase) * MathF.Tau / sides; return m.P(bone, p + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        for (var k = 0; k < sides; k++) m.Out(new[] { ring[k], ring[(k + 1) % sides], tip }, f.Colour, p - n * r);
    }

    // HotelKit.Lathe's turned shape on a bone of its own (the profile's radius along u and v, its height along axis; a radius of 0 a point)
    public static void Lathe(CarMesh m, int bone, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] profile, int n, Func<int, Finish> finish, float phase = 0)
    {
        var rings = new int[profile.Length][];
        for (var k = 0; k < profile.Length; k++)
        {
            m.Light = finish(Math.Min(k, profile.Length - 2)).Light;
            var (r, y) = profile[k];
            var centre = origin + axis * y;
            rings[k] = r == 0 ? new[] { m.P(bone, centre) }
                : Enumerable.Range(0, n).Select(j => { var a = (j + phase) * MathF.Tau / n; return m.P(bone, centre + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var k = 0; k + 1 < profile.Length; k++)
        {
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k + 1];
            if ((r0 == r1 && y0 == y1) || (r0 == 0 && r1 == 0)) continue;
            float nr = y1 - y0, ny = -(r1 - r0);
            var f = finish(k);
            if (f.Colour < 0) continue;
            for (var j = 0; j < n; j++)
            {
                var a = (j + 0.5f + phase) * MathF.Tau / n;
                var radial = Vector3.Normalize(u * MathF.Cos(a) + v * MathF.Sin(a));
                var outward = radial * nr + axis * ny;
                int[] hs = r0 == 0 ? new[] { rings[k][0], rings[k + 1][j], rings[k + 1][(j + 1) % n] }
                    : r1 == 0 ? new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][0] }
                    : new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][(j + 1) % n], rings[k + 1][j] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / hs.Length;
                m.In(hs, f.Colour, mid + outward * 1000);
            }
        }
    }

    // a rod of radius r from a to b on a bone, its ends closed (rounded a little if `round`)
    public static void Rod(CarMesh m, int bone, Vector3 a, Vector3 b, float r, Finish f, int n = 6, bool round = true)
    {
        var d = b - a;
        var len = d.Length();
        var axis = d / len;
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        Lathe(m, bone, a, axis, u, v, round
            ? new[] { (0f, 0f), (r * 0.8f, 0f), (r, r * 0.3f), (r, len - r * 0.3f), (r * 0.8f, len), (0f, len) }
            : new[] { (0f, 0f), (r, 0f), (r, len), (0f, len) }, n, _ => f);
    }

    // a ball on a bone (squashed or stretched along `axis` by `tall`)
    public static void Orb(CarMesh m, int bone, Vector3 c, float r, Finish f, int n = 6, int rings = 3, float tall = 1, Vector3? axis = null)
    {
        var ax = Vector3.Normalize(axis ?? Y);
        var u = Vector3.Normalize(Vector3.Cross(ax, MathF.Abs(ax.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(ax, u);
        var p = Enumerable.Range(0, rings + 1).Select(k =>
        {
            var t = MathF.PI * k / rings;
            return (k == 0 || k == rings ? 0f : r * MathF.Sin(t), r * tall * (1 - MathF.Cos(t)));
        }).ToArray();
        Lathe(m, bone, c - ax * r * tall, ax, u, v, p, n, _ => f);
    }

    // ---- the mechanical eggs (the user, 2026-12-08: "This NPC is mechanical so let's have it produce mechanical eggs"): an egg's shape in
    // riveted metal -- its broad half in one metal, its narrow half in another, a dark seam round its waist where the two are riveted
    // together, a little brass winding stud at its tip. Its broad end at `foot`, along `axis`, `len` long and `r` round at its widest.
    public sealed record EggLook(Finish Broad, Finish Narrow, Finish Seam, Finish Stud);
    public static readonly Finish Brass = new(6 * 16 + 3, 1f), Copper = new(5 * 16 + 2, 1f), Steel = new(11 * 16 + 3, 0.95f), Iron = new(3 * 16 + 1, 0.95f),
        DarkSeam = new(3 * 16 + 0, 0.5f), BrassStud = new(6 * 16 + 4, 0.9f);
    public static readonly EggLook[] EggLooks =
    {
        new(Brass, Brass, DarkSeam, new(5 * 16 + 3, 0.9f)),
        new(Copper, Brass, DarkSeam, BrassStud),
        new(Steel, Copper, DarkSeam, BrassStud),
        new(Steel, Steel, new(5 * 16 + 2, 0.6f), BrassStud),
        new(Copper, Copper, DarkSeam, new(11 * 16 + 2, 0.9f)),
    };
    // (`detail`: 0 the whole egg, 6 round, its stud; 1 the same in 5 sides without the stud (a tray's or a crate's many); 2 only its top half
    // and seam over a tray's cell; 3 a cheap whole one (five sides, six rings); 4 only its cap out of a tray's cell, five sides, two rings)
    public static void Egg(CarMesh m, int bone, Vector3 foot, Vector3 axis, float len, float r, EggLook look, int detail = 0, float phase = 0)
    {
        axis = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        var n = detail == 0 ? 6 : 5;
        (float R, float Y)[] profile = detail switch
        {
            2 => new[] { (r * 0.97f, len * 0.38f), (r, len * 0.42f), (r * 0.98f, len * 0.46f), (r * 0.8f, len * 0.7f), (r * 0.42f, len * 0.92f), (0f, len) },
            3 => new[] { (0f, 0f), (r * 0.8f, len * 0.1f), (r, len * 0.38f), (r, len * 0.47f), (r * 0.62f, len * 0.82f), (0f, len) },
            _ => new[] { (0f, 0f), (r * 0.66f, len * 0.05f), (r * 0.94f, len * 0.2f), (r, len * 0.38f), (r * 1.02f, len * 0.42f), (r * 0.98f, len * 0.46f),
                         (r * 0.8f, len * 0.7f), (r * 0.42f, len * 0.92f), (0f, len) },
        };
        if (detail == 4)
        {
            Lathe(m, bone, foot, axis, u, v, new[] { (r * 0.97f, len * 0.4f), (r * 0.8f, len * 0.68f), (0f, len) }, 5, _ => look.Broad, phase);
            return;
        }
        var seamBand = detail switch { 2 => 0, 3 => 2, _ => 3 };
        if (detail == 3) { Lathe(m, bone, foot, axis, u, v, profile, n, k => k < 2 ? look.Broad : k == 2 ? look.Seam : look.Narrow, phase); return; }
        Lathe(m, bone, foot, axis, u, v, profile, n, k => k < seamBand ? look.Broad : k <= seamBand + 1 ? look.Seam : look.Narrow, phase);
        if (detail == 0)
        {
            // the winding stud at its tip, and two rivets on its seam
            Lathe(m, bone, foot + axis * len * 0.97f, axis, u, v, new[] { (r * 0.16f, 0f), (r * 0.16f, r * 0.22f), (r * 0.26f, r * 0.26f), (r * 0.26f, r * 0.36f), (0f, r * 0.4f) }, 5, _ => look.Stud);
            foreach (var t in new[] { 0.6f, 2.6f })
            {
                var dir = u * MathF.Cos(t) + v * MathF.Sin(t);
                Rivet(m, bone, foot + axis * len * 0.42f + dir * r * 1.02f, dir, r * 0.14f, look.Stud, 3);
            }
        }
    }
}

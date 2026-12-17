using System.Numerics;

namespace LBAAssembler.Terrain.Beacon;

// HotelKit's modelling with normals on any bone of a body (HotelKit's own put every point on bone 0): what the clock tower's animated
// works (TowerWorks: each wheel a bone of its own, turning) and the clockwork wings (ClockworkWings, drawn on a bone of Twinsen's) are
// made of. The same rule: a hard face has corners of its own, a round thing shares them.
internal static class TowerKit
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // a polygon (3 or 4 corners) of new points of its own on `bone`, facing `normal`
    public static void Face(CarMesh m, int bone, Finish f, Vector3 normal, params Vector3[] corners)
    {
        m.Light = f.Light;
        var hs = corners.Select(c => m.P(bone, c)).ToArray();
        var centre = corners.Aggregate(Vector3.Zero, (s, c) => s + c) / corners.Length;
        m.In(hs, f.Colour, centre + normal * 1000);
    }

    // a polygon in its colour as it is (a lamp's glow), on `bone`
    public static void Unlit(CarMesh m, int bone, int colour, Vector3 normal, params Vector3[] corners)
    {
        var hs = corners.Select(c => m.P(bone, c)).ToArray();
        var centre = corners.Aggregate(Vector3.Zero, (s, c) => s + c) / corners.Length;
        m.In(hs, colour, centre + normal * 1000, unlit: true);
    }

    // HotelKit.Lathe on `bone`: a turned shape round `axis` through `origin`, its rings sharing their points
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

    // a rod of radius r from a to b, its ends rounded off a little
    public static void Rod(CarMesh m, int bone, Vector3 a, Vector3 b, float r, Finish f, int n = 6)
    {
        var d = b - a;
        var len = d.Length();
        var axis = d / len;
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        Lathe(m, bone, a, axis, u, v, new[] { (0f, 0f), (r * 0.8f, 0f), (r, r * 0.3f), (r, len - r * 0.3f), (r * 0.8f, len), (0f, len) }, n, _ => f);
    }

    // a ball (squashed or stretched along y by `tall`), smooth
    public static void Orb(CarMesh m, int bone, Vector3 c, float r, Finish f, int n = 8, int rings = 4, float tall = 1)
    {
        var p = Enumerable.Range(0, rings + 1).Select(k =>
        {
            var t = MathF.PI * k / rings;
            return (k == 0 || k == rings ? 0f : r * MathF.Sin(t), r * tall * (1 - MathF.Cos(t)));
        }).ToArray();
        Lathe(m, bone, c - Y * r * tall, Y, X, Z, p, n, _ => f);
    }

    // HotelKit.BevelBox on `bone`: a box, its top edges and upright edges chamfered `b`, each face its own corners
    public static void BevelBox(CarMesh m, int bone, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null, bool bottom = false)
    {
        var h = size / 2;
        float x0 = c.X - h.X, x1 = c.X + h.X, y0 = c.Y - h.Y, y1 = c.Y + h.Y, z0 = c.Z - h.Z, z1 = c.Z + h.Z, yb = y1 - b;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        Face(m, bone, top ?? f, Y, V(x0 + b, y1, z0 + b), V(x1 - b, y1, z0 + b), V(x1 - b, y1, z1 - b), V(x0 + b, y1, z1 - b));
        Face(m, bone, f, new(1, 1, 0), V(x1 - b, y1, z0 + b), V(x1 - b, y1, z1 - b), V(x1, yb, z1 - b), V(x1, yb, z0 + b));
        Face(m, bone, f, new(-1, 1, 0), V(x0 + b, y1, z0 + b), V(x0 + b, y1, z1 - b), V(x0, yb, z1 - b), V(x0, yb, z0 + b));
        Face(m, bone, f, new(0, 1, 1), V(x0 + b, y1, z1 - b), V(x1 - b, y1, z1 - b), V(x1 - b, yb, z1), V(x0 + b, yb, z1));
        Face(m, bone, f, new(0, 1, -1), V(x0 + b, y1, z0 + b), V(x1 - b, y1, z0 + b), V(x1 - b, yb, z0), V(x0 + b, yb, z0));
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
        {
            float cx = sx > 0 ? x1 : x0, cz = sz > 0 ? z1 : z0;
            Face(m, bone, f, new(sx, 1, sz), V(cx - sx * b, y1, cz - sz * b), V(cx, yb, cz - sz * b), V(cx - sx * b, yb, cz));
        }
        Face(m, bone, f, X, V(x1, y0, z0 + b), V(x1, yb, z0 + b), V(x1, yb, z1 - b), V(x1, y0, z1 - b));
        Face(m, bone, f, -X, V(x0, y0, z0 + b), V(x0, yb, z0 + b), V(x0, yb, z1 - b), V(x0, y0, z1 - b));
        Face(m, bone, f, Z, V(x0 + b, y0, z1), V(x0 + b, yb, z1), V(x1 - b, yb, z1), V(x1 - b, y0, z1));
        Face(m, bone, f, -Z, V(x0 + b, y0, z0), V(x0 + b, yb, z0), V(x1 - b, yb, z0), V(x1 - b, y0, z0));
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
        {
            float cx = sx > 0 ? x1 : x0, cz = sz > 0 ? z1 : z0;
            Face(m, bone, f, new(sx, 0, sz), V(cx, y0, cz - sz * b), V(cx, yb, cz - sz * b), V(cx - sx * b, yb, cz), V(cx - sx * b, y0, cz));
        }
        if (bottom) Face(m, bone, f, -Y, V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1), V(x0, y0, z1));
    }

    // A gear wheel facing `normal` (its teeth in the plane of `u` and `v`, u x v = normal) at `c`: `teeth` teeth from `root` out to `tip`,
    // `thick` deep (from c back along -normal to c), its face a toothed ring round `inner` (-1: a solid wheel, its face a fan to the middle),
    // its rim's band shared round (lit as the turned edge it is), `spokes` crossings from the ring to the hub (`hub` its radius) when it is a
    // ring. `pointed`: an escape wheel's hooked teeth (a point each, leaning on), else a clock wheel's (flat-topped).
    public static void Gear(CarMesh m, int bone, Vector3 c, Vector3 normal, Vector3 u, float root, float tip, int teeth, float thick, Finish face, Finish rim,
        float inner = -1, int spokes = 0, float hub = 0, bool pointed = false, Finish? hubFinish = null)
    {
        var w = Vector3.Normalize(normal);
        u = Vector3.Normalize(u - w * Vector3.Dot(u, w));
        var v = Vector3.Cross(w, u);
        var outline = new List<Vector2>();
        for (var k = 0; k < teeth; k++)
        {
            float step = MathF.Tau / teeth, a = k * step;
            var at = pointed ? new[] { (0f, root), (0.62f, root), (0.92f, tip) } : new[] { (0f, root), (0.24f, tip), (0.56f, tip) };
            foreach (var (t, r) in at) outline.Add(new Vector2(r * MathF.Cos(a + t * step), r * MathF.Sin(a + t * step)));
        }
        Vector3 At(Vector2 p, float depth) => c + u * p.X + v * p.Y - w * depth;
        var n = outline.Count;
        // the face
        m.Light = face.Light;
        var front = outline.Select(p => m.P(bone, At(p, 0))).ToArray();
        if (inner < 0)
        {
            var mid = m.P(bone, c);
            for (var k = 0; k < n; k++) m.In(new[] { front[k], front[(k + 1) % n], mid }, face.Colour, c + w * 1000);
        }
        else
        {
            // (the ring's inside: a point on the inner circle under each tooth's foot; each tooth's three outline points and the next's
            // foot fanned to it)
            var ring = Enumerable.Range(0, teeth).Select(k => m.P(bone, At(Vector2.Normalize(outline[k * 3]) * inner, 0))).ToArray();
            for (var k = 0; k < teeth; k++)
            {
                int f0 = front[k * 3], f1 = front[k * 3 + 1], f2 = front[k * 3 + 2], f3 = front[(k * 3 + 3) % n], r0 = ring[k], r1 = ring[(k + 1) % teeth];
                var at = c + w * 1000;
                m.In(new[] { r0, f0, f1 }, face.Colour, at);
                m.In(new[] { r0, f1, f2 }, face.Colour, at);
                m.In(new[] { r0, f2, r1 }, face.Colour, at);
                m.In(new[] { r1, f2, f3 }, face.Colour, at);
            }
            // (the ring's inner edge, a band back from it, every third point)
            m.Light = rim.Light;
            var ia = Enumerable.Range(0, n / 3).Select(k => m.P(bone, At(Vector2.Normalize(outline[k * 3]) * inner, 0))).ToArray();
            var ib = Enumerable.Range(0, n / 3).Select(k => m.P(bone, At(Vector2.Normalize(outline[k * 3]) * inner, thick))).ToArray();
            for (var k = 0; k < ia.Length; k++) m.In(new[] { ia[k], ia[(k + 1) % ia.Length], ib[(k + 1) % ia.Length], ib[k] }, rim.Colour, c - w * thick / 2);
            // the crossings: flat bars from the ring to the hub, chamfered; and the hub, a boss proud of the face
            for (var s = 0; s < spokes; s++)
            {
                var a = s * MathF.Tau / spokes + MathF.PI / spokes;
                var dir = u * MathF.Cos(a) + v * MathF.Sin(a);
                var side = Vector3.Cross(w, dir);
                var half = Math.Max(10, inner * 0.09f);
                Vector3 p0 = c + dir * (hub * 0.8f), p1 = c + dir * (inner + 4);
                Face(m, bone, face, w, p0 - side * half, p1 - side * half * 0.8f, p1 + side * half * 0.8f, p0 + side * half);
                Face(m, bone, rim, side, p0 + side * half, p1 + side * half * 0.8f, p1 + side * half * 0.8f - w * thick * 0.7f, p0 + side * half - w * thick * 0.7f);
                Face(m, bone, rim, -side, p0 - side * half, p1 - side * half * 0.8f, p1 - side * half * 0.8f - w * thick * 0.7f, p0 - side * half - w * thick * 0.7f);
            }
        }
        // the rim's band, shared round: the teeth lit as their turned edges
        m.Light = rim.Light;
        var ra = outline.Select(p => m.P(bone, At(p, 0))).ToArray();
        var rb = outline.Select(p => m.P(bone, At(p, thick))).ToArray();
        for (var k = 0; k < n; k++) m.Out(new[] { ra[k], ra[(k + 1) % n], rb[(k + 1) % n], rb[k] }, rim.Colour, c - w * thick / 2);
        // the hub: a boss and its arbor's end
        if (hub > 0)
        {
            var hf = hubFinish ?? rim;
            Lathe(m, bone, c - w * thick, w, u, v, new[] { (hub, 0f), (hub, thick + 18), (hub * 0.75f, thick + 30), (hub * 0.4f, thick + 34), (0f, thick + 36) }, 8, _ => hf);
        }
    }

    // a disc facing `normal` (a fan to its middle), its points its own, lit or unlit
    public static void Disc(CarMesh m, int bone, Vector3 c, Vector3 normal, Vector3 u, float r, int n, Finish f, int unlit = -1)
    {
        var w = Vector3.Normalize(normal);
        u = Vector3.Normalize(u - w * Vector3.Dot(u, w));
        var v = Vector3.Cross(w, u);
        for (var k = 0; k < n; k++)
        {
            Vector3 p0 = c + (u * MathF.Cos(k * MathF.Tau / n) + v * MathF.Sin(k * MathF.Tau / n)) * r;
            Vector3 p1 = c + (u * MathF.Cos((k + 1) * MathF.Tau / n) + v * MathF.Sin((k + 1) * MathF.Tau / n)) * r;
            if (unlit >= 0) Unlit(m, bone, unlit, w, c, p0, p1); else Face(m, bone, f, w, c, p0, p1);
        }
    }
}

using System.Numerics;

namespace LBAAssembler.Terrain.FrancoFarm;

// The egg-laying house's modelling kit (FarmProps.Eggs, FarmAnimals.Hen): HotelKit's shapes on any bone of a body (the clockwork hens' parts
// hang on the mechanic owl's bones), plates of any convex outline with bevelled faces, cogs, rivets, and the mechanical eggs themselves.
// Hard faces have corners of their own (lit as the plane they are, their edges showing); round things share their points round them.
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

    // which faces of a block to make: a body's back against a wall, its bottom on the floor and the ends the camera never sees left out
    [Flags]
    public enum Sides { Top = 1, Bottom = 2, Front = 4, Back = 8, Left = 16, Right = 32, Seen = Top | Front | Left | Right, Round = Top | Front | Back | Left | Right, All = 63 }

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
    // seen from behind as well -- a wing flapped open, a key's bow). Each band its own corners (the bevel lit apart from the face and the
    // wall), shared round it (each band smooth round the outline's turns).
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
        // (each edge's way out from the middle, in the plane)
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

    // A clockwork hen sat on its nest, for a prop (a nest box's, the winding station's): what shows of it over a nest's lip -- its breast, its
    // head with the goggle eyes, beak, comb and wattles -- facing +z from `at` (on the nest's floor), in a look's metals (FarmAnimals.Hen's:
    // 0 brass, 1 copper, 2 steel)
    public static readonly Finish HenRedFinish = new(67, 0.7f), HenLensFinish = new(196, 0.55f);
    public static void SittingHen(CarMesh m, Vector3 at, int look, float turn = 0)
    {
        var from = m.Count;
        var (main, breast) = look switch { 1 => (Copper, Brass), 2 => (Steel, Copper), _ => (Brass, Copper) };
        // the breast, a dome of plates, its front band the breastplate, a dark seam over it
        Lathe(m, 0, Vector3.Zero, Y, X * 108, Z * 122, new[] { (1f, 0f), (0.92f, 70f), (0.88f, 84f), (0.6f, 150f), (0f, 196f) }, 6,
            k => k == 1 ? DarkSeam : k < 1 ? breast : main, 0.5f);
        // the head, its strap round it at the goggles' height
        var head = new Vector3(0, 210, 62);
        Lathe(m, 0, head, Y, X * 56, Z * 60, new[] { (0f, 0f), (0.9f, 22f), (1f, 50f), (0.7f, 86f), (0f, 104f) }, 6, k => k == 1 ? new Finish(17, 0.4f) : main);
        foreach (var s in new[] { 1f, -1f })
            Lathe(m, 0, head + new Vector3(s * 29, 50, 42), Z, X, Y, new[] { (25f, 0f), (25f, 16f), (0f, 19f) }, 5, k => k == 1 ? HenLensFinish : Brass);
        var beakAxis = Vector3.Normalize(new Vector3(0, -0.3f, 1));
        var beakUp = Vector3.Normalize(Vector3.Cross(beakAxis, X));
        if (beakUp.Y < 0) beakUp = -beakUp;
        Lathe(m, 0, head + new Vector3(0, 26, 52), beakAxis, X * 0.85f, beakUp, new[] { (19f, 0f), (9f, 26f), (0f, 40f) }, 4, _ => new Finish(102, 0.55f));
        foreach (var s in new[] { 1f, -1f }) Orb(m, 0, head + new Vector3(s * 10, -4, 56), 13, HenRedFinish, 5, 2, 1.5f);
        // the comb: three teeth, plates on its -x side (the side a nest bank, turned to face east, shows the camera: south)
        foreach (var (z0, z1, zt, yt) in new[] { (-58f, -20f, -46f, 158f), (-24f, 12f, -6f, 170f), (8f, 40f, 30f, 152f) })
            Decal(m, 0, new Frame(head - X * 6, Z, Y, -X), new (float, float)[] { (-z0, 90), (-z1, 90), (-zt, yt) }, HenRedFinish);
        var c = MathF.Cos(turn); var sn = MathF.Sin(turn);
        m.MoveFrom(from, p => at + new Vector3(p.X * c + p.Z * sn, p.Y, -p.X * sn + p.Z * c));
    }

    // ---- the mechanical eggs (the user, 2026-12-08: "This NPC is mechanical so let's have it produce mechanical eggs"): an egg's shape in
    // riveted metal -- its broad half in one metal, its narrow half in another, a dark seam round its waist where the two are riveted
    // together, a little brass winding stud at its tip. Its broad end at `foot`, along `axis`, `len` long and `r` round at its widest.
    public sealed record EggLook(Finish Broad, Finish Narrow, Finish Seam, Finish Stud);
    public static readonly Finish Brass = new(99, 0.85f), Copper = new(82, 0.8f), Steel = new(179, 0.8f), Iron = new(49, 0.7f), DarkSeam = new(48, 0.35f),
        BrassStud = new(101, 0.6f);
    public static readonly EggLook[] EggLooks =
    {
        new(Brass, Brass, DarkSeam, new(83, 0.6f)),
        new(Copper, Brass, DarkSeam, BrassStud),
        new(Steel, Copper, DarkSeam, BrassStud),
        new(Steel, Steel, new(82, 0.5f), BrassStud),
        new(Copper, Copper, DarkSeam, new(178, 0.6f)),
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

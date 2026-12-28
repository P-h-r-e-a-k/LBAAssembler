using System.Numerics;

namespace LBAAssembler.Terrain.BuTemple;

// What the Temple of Bù's rooms are modelled from (BuRoom, BrickBake): shapes put together from a few plain ones -- a box, a round
// thing (a column, a cone, an oval tube), a ball, a half of space -- joined where all of them are (a wedge: a box under a slanted half)
// and with others cut out of them (the freighter's hold: a box out of its hull). Each shape has a Surface: its colour at a point of the
// room, as it is seen lying flat in the open light.
internal delegate Vector3 Surface(Vector3 at, Vector3 facing);

// One plain shape: where it stands (C) and how it is turned (its own x, y and z in the room's)
internal abstract class Prim
{
    public Vector3 C, X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    public Vector3 In(Vector3 v) => new(Vector3.Dot(v, X), Vector3.Dot(v, Y), Vector3.Dot(v, Z));
    public Vector3 Out(Vector3 v) => X * v.X + Y * v.Y + Z * v.Z;
    // the ray o + d t, in the shape's own axes, is inside it from t0 to t1; the way its skin faces at each
    public abstract bool Span(Vector3 o, Vector3 d, out float t0, out Vector3 n0, out float t1, out Vector3 n1);
    // the middle of its bounds (its own axes) and their half size
    public virtual Vector3 Mid => Vector3.Zero;
    public abstract Vector3 Half { get; }
    // turned `yaw` about the upright (its x towards -z), tipped `pitch` about its own x, rolled `roll` about its own z (radians)
    public Prim Turn(float yaw, float pitch = 0, float roll = 0)
    {
        var m = Matrix4x4.CreateFromYawPitchRoll(yaw, pitch, roll);
        (X, Y, Z) = (Vector3.TransformNormal(Vector3.UnitX, m), Vector3.TransformNormal(Vector3.UnitY, m), Vector3.TransformNormal(Vector3.UnitZ, m));
        return this;
    }
    public (Vector3 Centre, Vector3 Extent) Bounds()
    {
        var h = Half;
        Vector3 Abs(Vector3 v) => new(MathF.Abs(v.X), MathF.Abs(v.Y), MathF.Abs(v.Z));
        return (C + Out(Mid), Abs(X) * h.X + Abs(Y) * h.Y + Abs(Z) * h.Z);
    }
}

// A box about its middle; its edges rounded in the light over `Round` units
internal sealed class PBox : Prim
{
    public Vector3 H;
    public float Round = 10;
    public override Vector3 Half => H;
    public static PBox Of(float x0, float y0, float z0, float x1, float y1, float z1, float round = 10) =>
        new() { C = new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), H = new(MathF.Abs(x1 - x0) / 2, MathF.Abs(y1 - y0) / 2, MathF.Abs(z1 - z0) / 2), Round = round };
    public static PBox At(Vector3 centre, Vector3 size, float round = 10) => new() { C = centre, H = size / 2, Round = round };
    public override bool Span(Vector3 o, Vector3 d, out float t0, out Vector3 n0, out float t1, out Vector3 n1)
    {
        t0 = float.NegativeInfinity; t1 = float.PositiveInfinity; n0 = n1 = default;
        int near = -1, far = -1;
        for (var i = 0; i < 3; i++)
        {
            if (MathF.Abs(d[i]) < 1e-7f) { if (MathF.Abs(o[i]) > H[i]) return false; continue; }
            float a = (-H[i] - o[i]) / d[i], b = (H[i] - o[i]) / d[i];
            if (a > b) (a, b) = (b, a);
            if (a > t0) { t0 = a; near = i; }
            if (b < t1) { t1 = b; far = i; }
        }
        if (near < 0 || far < 0 || t0 > t1) return false;
        n0[near] = d[near] > 0 ? -1 : 1;
        n1[far] = d[far] > 0 ? 1 : -1;
        if (Round > 0)
        {
            var p = o + d * t0;
            for (var i = 0; i < 3; i++)
            {
                if (i == near) continue;
                var from = H[i] - MathF.Abs(p[i]);
                if (from < Round) n0[i] = MathF.Sign(p[i]) * 0.8f * (1 - from / Round);
            }
            n0 = Vector3.Normalize(n0);
        }
        return true;
    }
}

// A round thing standing on its own y: from its foot (y 0, radius Foot) to its head (y Tall, radius Head), closed at both ends; squashed
// along its own x and z by Wide and Deep (an oval tube)
internal sealed class PRound : Prim
{
    public float Foot, Head, Tall, Wide = 1, Deep = 1;
    public override Vector3 Mid => new(0, Tall / 2, 0);
    public override Vector3 Half => new(MathF.Max(Foot, Head) * Wide, Tall / 2, MathF.Max(Foot, Head) * Deep);
    public static PRound Of(Vector3 foot, float radius, float tall, float head = -1) => new() { C = foot, Foot = radius, Head = head < 0 ? radius : head, Tall = tall };
    // lying from a to b
    public static PRound Along(Vector3 a, Vector3 b, float radius, float head = -1)
    {
        var p = new PRound { C = a, Foot = radius, Head = head < 0 ? radius : head, Tall = (b - a).Length() };
        var y = Vector3.Normalize(b - a);
        var x = Vector3.Normalize(MathF.Abs(y.Y) > 0.99f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, y));
        (p.X, p.Y, p.Z) = (x, y, Vector3.Cross(x, y));
        return p;
    }
    public override bool Span(Vector3 o, Vector3 d, out float t0, out Vector3 n0, out float t1, out Vector3 n1)
    {
        n0 = n1 = default;
        t0 = float.NegativeInfinity; t1 = float.PositiveInfinity;
        var capIn = false; var capOut = false;
        if (MathF.Abs(d.Y) < 1e-7f) { if (o.Y < 0 || o.Y > Tall) return false; }
        else
        {
            float a = -o.Y / d.Y, b = (Tall - o.Y) / d.Y;
            if (a > b) (a, b) = (b, a);
            (t0, t1) = (a, b); capIn = capOut = true;
        }
        float ox = o.X / Wide, oz = o.Z / Deep, dx = d.X / Wide, dz = d.Z / Deep;
        var k = (Head - Foot) / Tall;
        float r0 = Foot + k * o.Y, qa = dx * dx + dz * dz - k * k * d.Y * d.Y, qb = ox * dx + oz * dz - k * r0 * d.Y, qc = ox * ox + oz * oz - r0 * r0;
        float s0, s1;
        if (MathF.Abs(qa) < 1e-9f)
        {
            if (MathF.Abs(qb) < 1e-9f) { if (qc > 0) return false; s0 = float.NegativeInfinity; s1 = float.PositiveInfinity; }
            else if (qb > 0) { s0 = float.NegativeInfinity; s1 = -qc / (2 * qb); }
            else { s0 = -qc / (2 * qb); s1 = float.PositiveInfinity; }
        }
        else
        {
            var q = qb * qb - qa * qc;
            if (q < 0) { if (qa > 0) return false; s0 = float.NegativeInfinity; s1 = float.PositiveInfinity; }
            else
            {
                float root = MathF.Sqrt(q), ra = (-qb - root) / qa, rb = (-qb + root) / qa;
                if (ra > rb) (ra, rb) = (rb, ra);
                if (qa > 0) { s0 = ra; s1 = rb; }
                // (a ray steeper than the cone's side: inside before the first root or after the second -- the part between its ends)
                else if (MathF.Min(t1, ra) > t0) { s0 = float.NegativeInfinity; s1 = ra; }
                else { s0 = rb; s1 = float.PositiveInfinity; }
            }
        }
        if (s0 > t0) { t0 = s0; capIn = false; }
        if (s1 < t1) { t1 = s1; capOut = false; }
        if (t0 > t1 || float.IsInfinity(t0) || float.IsInfinity(t1)) return false;
        Vector3 Side(float t)
        {
            float px = ox + dx * t, pz = oz + dz * t, r = MathF.Sqrt(px * px + pz * pz);
            if (r < 1e-6f) return Vector3.UnitY;
            return Vector3.Normalize(new Vector3(px / r / Wide, -k, pz / r / Deep));
        }
        n0 = capIn ? new Vector3(0, d.Y > 0 ? -1 : 1, 0) : Side(t0);
        n1 = capOut ? new Vector3(0, d.Y > 0 ? 1 : -1, 0) : Side(t1);
        return true;
    }
}

// A ball, or an egg: its radius along each of its own axes
internal sealed class PBall : Prim
{
    public Vector3 R;
    public override Vector3 Half => R;
    public static PBall Of(Vector3 centre, float radius) => new() { C = centre, R = new(radius) };
    public static PBall Of(Vector3 centre, Vector3 radii) => new() { C = centre, R = radii };
    public override bool Span(Vector3 o, Vector3 d, out float t0, out Vector3 n0, out float t1, out Vector3 n1)
    {
        n0 = n1 = default; t0 = t1 = 0;
        Vector3 p = o / R, v = d / R;
        float a = Vector3.Dot(v, v), b = Vector3.Dot(p, v), q = b * b - a * (p.LengthSquared() - 1);
        if (q < 0 || a < 1e-12f) return false;
        var root = MathF.Sqrt(q);
        t0 = (-b - root) / a; t1 = (-b + root) / a;
        n0 = Vector3.Normalize((p + v * t0) / R);
        n1 = Vector3.Normalize((p + v * t1) / R);
        return true;
    }
}

// All of space under a flat face through C: what is on its own y's side is outside
internal sealed class PHalf : Prim
{
    public override Vector3 Half => new(1e6f);
    // the face through `at`, `facing` the outside
    public static PHalf Of(Vector3 at, Vector3 facing)
    {
        var y = Vector3.Normalize(facing);
        var x = Vector3.Normalize(MathF.Abs(y.Y) > 0.99f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, y));
        return new PHalf { C = at, X = x, Y = y, Z = Vector3.Cross(x, y) };
    }
    public override bool Span(Vector3 o, Vector3 d, out float t0, out Vector3 n0, out float t1, out Vector3 n1)
    {
        n0 = n1 = Vector3.UnitY;
        t0 = float.NegativeInfinity; t1 = float.PositiveInfinity;
        if (MathF.Abs(d.Y) < 1e-7f) return o.Y <= 0;
        if (d.Y > 0) t1 = -o.Y / d.Y; else t0 = -o.Y / d.Y;
        return true;
    }
}

// A shape: where all of `And` are, less every one of `Not`
internal sealed class Shape : BrickBake.Solid
{
    private readonly Prim[] and, not;
    private readonly Vector3 extent;
    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public Shape(Surface skin, Prim[] and, Prim[]? not = null, Func<Vector3, Vector3, float>? glow = null)
    {
        (this.and, this.not) = (and, not ?? Array.Empty<Prim>());
        // (its bounds: the first's, the others only take from it)
        (Centre, extent) = and[0].Bounds();
        for (var i = 1; i < and.Length; i++)
        {
            if (and[i] is PHalf) continue;
            var (c, e) = and[i].Bounds();
            Vector3 low = Vector3.Max(Centre - extent, c - e), top = Vector3.Min(Centre + extent, c + e);
            if (low.X < top.X && low.Y < top.Y && low.Z < top.Z) (Centre, extent) = ((low + top) / 2, (top - low) / 2);
        }
        var centre = Centre;
        Paint = (at, facing) => skin(at + centre, facing);
        if (glow is not null) Glow = (at, facing) => glow(at + centre, facing);
    }
    protected override float Reach => extent.Length();
    protected override Vector3? Extent => extent;
    // whether a point of the room is inside it
    public bool Has(Vector3 at)
    {
        bool In(Prim p) => p.Span(p.In(at - p.C), p.In(Vector3.UnitY), out var from, out _, out var to, out _) && from <= 0 && to >= 0;
        if (Vector3.Abs(at - Centre) is var away && (away.X > extent.X || away.Y > extent.Y || away.Z > extent.Z)) return false;
        foreach (var p in and) if (!In(p)) return false;
        foreach (var p in not) if (In(p)) return false;
        return true;
    }

    protected override bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n)
    {
        n = default;
        var w = o + Centre;
        float a = float.NegativeInfinity, b = float.PositiveInfinity;
        var na = Vector3.Zero;
        foreach (var p in and)
        {
            if (!p.Span(p.In(w - p.C), p.In(d), out var t0, out var n0, out var t1, out _)) return false;
            if (t0 > a) { a = t0; na = p.Out(n0); }
            if (t1 < b) b = t1;
            if (a >= b) return false;
        }
        if (b <= 0.01f || a >= t) return false;
        if (not.Length == 0)
        {
            if (a <= 0.01f) return false;
            t = a; n = na;
            return true;
        }
        const int Most = 8;
        Span<float> from = stackalloc float[Most], to = stackalloc float[Most];
        Span<Vector3> faces = stackalloc Vector3[Most];
        var count = 1;
        (from[0], to[0], faces[0]) = (a, b, na);
        foreach (var p in not)
        {
            if (!p.Span(p.In(w - p.C), p.In(d), out var c0, out _, out var c1, out var m1)) continue;
            var inner = -p.Out(m1);
            var have = count;
            for (var i = 0; i < have; i++)
            {
                if (c1 <= from[i] || c0 >= to[i]) continue;
                var end = to[i];
                if (c0 > from[i])
                {
                    to[i] = c0;
                    if (c1 < end && count < Most) { (from[count], to[count], faces[count]) = (c1, end, inner); count++; }
                }
                else if (c1 < end) { from[i] = c1; faces[i] = inner; }
                else from[i] = to[i] = float.PositiveInfinity;
            }
        }
        var best = t;
        for (var i = 0; i < count; i++)
            if (from[i] > 0.01f && from[i] < best && from[i] < to[i]) { best = from[i]; n = faces[i]; }
        if (best >= t) return false;
        t = best;
        return true;
    }
}

// Surfaces: colours (red, green, blue, 0-255) and the patterns the rooms are painted with. What covers a wide floor repeats from cell
// to cell (512 units), so that its bricks are the same few wherever nothing stands near.
internal static class Tex
{
    public static Vector3 Rgb(float r, float g, float b) => new(r, g, b);
    public static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);
    public static float Smooth(float a, float b, float x) { var t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static uint Hash(int a, int b, int c = 0)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263 + c * 1440662683 + 144665);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
    public static float Rand(int a, int b, int c = 0) => (Hash(a, b, c) & 0xFFFFFF) / 16777216f;
    public static int Wrap(int a, int m) => ((a % m) + m) % m;
    // noise 0-1, its grain `size` units; `period` (grains) makes it repeat
    public static float Noise(Vector3 p, float size, int period = 0)
    {
        p /= size;
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z);
        float fx = p.X - x, fy = p.Y - y, fz = p.Z - z;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        float V(int i, int j, int k) => period > 0 ? Rand(Wrap(x + i, period), Wrap(y + j, period), Wrap(z + k, period)) : Rand(x + i, y + j, z + k);
        float a = V(0, 0, 0) + (V(1, 0, 0) - V(0, 0, 0)) * fx, b = V(0, 1, 0) + (V(1, 1, 0) - V(0, 1, 0)) * fx,
              c = V(0, 0, 1) + (V(1, 0, 1) - V(0, 0, 1)) * fx, e = V(0, 1, 1) + (V(1, 1, 1) - V(0, 1, 1)) * fx;
        float ab = a + (b - a) * fy, ce = c + (e - c) * fy;
        return ab + (ce - ab) * fz;
    }
    public static float Cloud(Vector3 p, float size, int period = 0) => (Noise(p, size, period) * 4 + Noise(p + new Vector3(31, 17, 5), size / 2, period * 2) * 2 + Noise(p + new Vector3(7, 3, 11), size / 4, period * 4)) / 7;

    // which way a face looks most: 0 up or down, 1 east or west, 2 south or north
    public static int Side(Vector3 n) => MathF.Abs(n.Y) >= MathF.Abs(n.X) && MathF.Abs(n.Y) >= MathF.Abs(n.Z) ? 0 : MathF.Abs(n.X) >= MathF.Abs(n.Z) ? 1 : 2;
    // a point's place on the face it is on: across it and up it (a top: east and south)
    public static (float U, float V) OnFace(Vector3 p, Vector3 n) => Side(n) switch { 0 => (p.X, p.Z), 1 => (p.Z, p.Y), _ => (p.X, p.Y) };

    public static Surface Plain(Vector3 colour) => (_, _) => colour;
    public static Surface Plain(float r, float g, float b) => Plain(new Vector3(r, g, b));

    // Cut stone: courses `course` high of blocks `block` long on a wall, slabs `block` square on a top; `joint` units of mortar; each
    // block a little its own shade, the stone's grain over all. `period`: its blocks' shades repeat every so many (0: never, a wall)
    public static Surface Stone(Vector3 colour, float block = 512, float course = 256, float joint = 9, float grain = 0.10f, int period = 0, float worn = 0.10f, Vector3? mortar = null)
    {
        var dark = mortar ?? colour * 0.55f;
        return (p, n) =>
        {
            var (u, v) = OnFace(p, n);
            // (what repeats is the same to the unit wherever it is)
            if (period > 0) (u, v) = (MathF.Round(u), MathF.Round(v));
            var top = Side(n) == 0;
            var h = top ? block : course;
            var row = (int)MathF.Floor(v / h);
            var shift = top ? 0 : (row & 1) * block / 2;
            var col = (int)MathF.Floor((u + shift) / block);
            float fu = (u + shift) - col * block, fv = v - row * h;
            var edge = MathF.Min(MathF.Min(fu, block - fu), MathF.Min(fv, h - fv));
            int kc = period > 0 ? Wrap(col, period) : col, kr = period > 0 ? Wrap(row, period) : row;
            var shade = 1 - worn + 2 * worn * Rand(kc, kr, top ? 1 : 2);
            var g = period > 0 ? Noise(new Vector3(u, v, 0), 64, (int)(block * period / 64)) * 0.7f + Noise(new Vector3(u, v, 40), 16, (int)(block * period / 16)) * 0.3f : Cloud(p, 90);
            var c = colour * shade * (1 - grain + 2 * grain * g);
            return edge < joint ? Mix(dark, c, edge / joint * 0.6f) : c;
        };
    }

    // Sheet steel: plates `plate` square with a seam between and a rivet in each corner, scuffed; a deck's plates repeat (`period`)
    public static Surface Steel(Vector3 colour, float plate = 512, float seam = 6, int period = 2, float scuff = 0.08f)
    {
        return (p, n) =>
        {
            var (u, v) = OnFace(p, n);
            (u, v) = (MathF.Round(u), MathF.Round(v));
            int col = (int)MathF.Floor(u / plate), row = (int)MathF.Floor(v / plate);
            float fu = u - col * plate, fv = v - row * plate;
            var edge = MathF.Min(MathF.Min(fu, plate - fu), MathF.Min(fv, plate - fv));
            var shade = 0.94f + 0.12f * Rand(Wrap(col, period), Wrap(row, period), 9);
            var g = Noise(new Vector3(u, v, 0), 64, (int)(plate * period / 64)) * 0.6f + Noise(new Vector3(u, v, 40), 16, (int)(plate * period / 16)) * 0.4f;
            var c = colour * shade * (1 - scuff + 2 * scuff * g);
            if (edge < seam) return c * 0.55f;
            float ru = MathF.Min(fu, plate - fu) - 40, rv = MathF.Min(fv, plate - fv) - 40;
            if (ru * ru + rv * rv < 13 * 13) return c * (ru + rv < 0 ? 1.25f : 0.7f);
            return c;
        };
    }

    // stripes at a slant, `wide` units each, of a and b (a warning's yellow and black)
    public static Surface Stripes(Vector3 a, Vector3 b, float wide = 96) => (p, n) =>
    {
        var (u, v) = OnFace(p, n);
        return Wrap((int)MathF.Floor((u + v) / wide), 2) == 0 ? a : b;
    };

    // one surface on tops, another on sides
    public static Surface TopSide(Surface top, Surface side) => (p, n) => n.Y > 0.6f ? top(p, n) : side(p, n);
    public static Surface Lit(Surface s, float by) => (p, n) => s(p, n) * by;
}

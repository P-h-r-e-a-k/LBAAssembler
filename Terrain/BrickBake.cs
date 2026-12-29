using System.Numerics;
using System.Threading.Tasks;
using LBAAssembler.Assets;

namespace LBAAssembler.Terrain;

// Furniture for a room of bricks, made as the 1997 game's was: modelled, lit and rendered once, and the picture cut into bricks (the user,
// 2026-12-26, on the School of Magic's library: "a lot of the objects render very flat, and it doesn't really blend in to the rest of the
// school"). A body is a few plain polygons in the game's own light; a brick is a picture, with the grain, the soft shadows and the dither
// the rooms' own bricks have.
//
//   - The things are solids (Box, Frustum, Ball) in the room's own units (a cell 512 by 512, a layer 256 up), each with a Skin: its colour
//     at a point of it, as it is seen lying flat in the open light.
//   - The camera is the rooms' own: a unit along x is 24/512 pixels right and 12/512 down, along z as much left and down, a layer 15 up,
//     looking along (-1, -0.8, -1). The light is the 1997 bricks': from above and the south, a face to the south a little darker than a
//     top, one to the east about half as light; an open sky's part of it taken away in the corners (Occlusion).
//   - Bricks cuts the picture up: each pixel goes to the cell the seen point is in, so that whoever walks behind or before a thing is drawn
//     right, cell by cell, as with the game's own.
//   - Shade darkens a brick of the game's -- the floor under a bookcase, the wall behind it -- by what the things take of its light.
//   - The colours are the block library's own (Colours: the palette's entries its bricks use), dithered.
internal sealed class BrickBake
{
    public const int Cell = 512, Layer = 256, Wide = 48, High = 38;
    // (the light: its direction, how much of a flat top's light is the sky's; the rest the lamp's)
    private static readonly Vector3 Lamp = Vector3.Normalize(new Vector3(0.16f, 0.80f, 0.58f)), Eye = Vector3.Normalize(new Vector3(1, 0.8f, 1));
    private const float Sky = 0.42f;
    private static readonly float Key = (1 - Sky) / Lamp.Y;

    // A solid's colour at a point: the point and the way it faces in the solid's own axes; red, green and blue 0-255, as in full light
    public delegate Vector3 Skin(Vector3 at, Vector3 facing);

    // ---- the solids
    public abstract class Solid
    {
        public Vector3 Centre, AxisX = Vector3.UnitX, AxisY = Vector3.UnitY, AxisZ = Vector3.UnitZ;
        public required Skin Paint;
        // only takes light from the others: a thing of the game's own bricks (its table), the room's walls
        public bool Unseen;
        // keeps no lamp's light off anything (the post a lantern hangs from: its shadow, a lantern's width off, was a stripe up the wall behind)
        public bool NoShadow;
        // over 0: hung flat on a wall or painted on a floor -- what is seen of it is drawn into the brick of the unseen solid behind it (the
        // room's wall, its floor) within so many units along the camera's look, and stops nobody walking along it (the Francos' refinery's
        // pipes and lamps, 2026-12-28)
        public float Sink;
        // how much of its own colour it shows whatever the light (a lamp's glass, a lit window): 0 none, 1 all of it
        public Func<Vector3, Vector3, float>? Glow;
        public Vector3 Low, Top;
        protected abstract float Reach { get; }
        protected abstract bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n);
        internal void Bound() { Low = Centre - new Vector3(Reach); Top = Centre + new Vector3(Reach); if (Extent is { } e) { Low = Centre - e; Top = Centre + e; } }
        protected virtual Vector3? Extent => null;
        public Vector3 In(Vector3 v) => new(Vector3.Dot(v, AxisX), Vector3.Dot(v, AxisY), Vector3.Dot(v, AxisZ));
        public Vector3 Out(Vector3 v) => AxisX * v.X + AxisY * v.Y + AxisZ * v.Z;
        // the ray o + d t met nearer than t: t, and where (in the solid's axes) and the way it faces there
        internal bool Hit(Vector3 o, Vector3 d, ref float t, out Vector3 at, out Vector3 n)
        {
            Vector3 lo = In(o - Centre), ld = In(d);
            if (!Meet(lo, ld, ref t, out n)) { at = default; return false; }
            at = lo + ld * t;
            return true;
        }
        // turned about the upright by `beta` radians (its x towards -z), then leant by `lean` about its own z
        public Solid Turned(float beta, float lean = 0)
        {
            Vector3 x = new(MathF.Cos(beta), 0, -MathF.Sin(beta)), z = new(MathF.Sin(beta), 0, MathF.Cos(beta)), y = Vector3.UnitY;
            (AxisX, AxisY, AxisZ) = (x * MathF.Cos(lean) + y * MathF.Sin(lean), y * MathF.Cos(lean) - x * MathF.Sin(lean), z);
            return this;
        }
    }

    // A box; its edges are rounded in the light over `Round` units (a book's spine: its whole width)
    public sealed class Box : Solid
    {
        public Vector3 Half;
        public Vector3 Round = new(8);
        protected override float Reach => Half.Length();
        protected override Vector3? Extent => new Vector3(
            MathF.Abs(AxisX.X) * Half.X + MathF.Abs(AxisY.X) * Half.Y + MathF.Abs(AxisZ.X) * Half.Z,
            MathF.Abs(AxisX.Y) * Half.X + MathF.Abs(AxisY.Y) * Half.Y + MathF.Abs(AxisZ.Y) * Half.Z,
            MathF.Abs(AxisX.Z) * Half.X + MathF.Abs(AxisY.Z) * Half.Y + MathF.Abs(AxisZ.Z) * Half.Z);
        protected override bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n)
        {
            n = default;
            float near = float.MinValue, far = float.MaxValue;
            var axis = -1;
            for (var i = 0; i < 3; i++)
            {
                if (MathF.Abs(d[i]) < 1e-7f) { if (MathF.Abs(o[i]) > Half[i]) return false; continue; }
                float a = (-Half[i] - o[i]) / d[i], b = (Half[i] - o[i]) / d[i];
                if (a > b) (a, b) = (b, a);
                if (a > near) { near = a; axis = i; }
                if (b < far) far = b;
            }
            if (axis < 0 || near > far || near <= 0.01f || near >= t) return false;
            t = near;
            var p = o + d * near;
            n[axis] = d[axis] > 0 ? -1 : 1;
            for (var i = 0; i < 3; i++)
            {
                if (i == axis || Round[i] <= 0) continue;
                var from = Half[i] - MathF.Abs(p[i]);
                if (from < Round[i]) n[i] = MathF.Sign(p[i]) * 0.8f * (1 - from / Round[i]);
            }
            n = Vector3.Normalize(n);
            return true;
        }
    }

    // A round thing standing on its axis (y), from its foot (y 0, radius Foot) to its head (y Tall, radius Head), closed at both ends
    public sealed class Frustum : Solid
    {
        public float Foot, Head, Tall;
        protected override float Reach => MathF.Sqrt(Tall * Tall + MathF.Max(Foot, Head) * MathF.Max(Foot, Head));
        protected override bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n)
        {
            n = default;
            var best = t;
            var k = (Head - Foot) / Tall;
            float r0 = Foot + k * o.Y, a = d.X * d.X + d.Z * d.Z - k * k * d.Y * d.Y, b = o.X * d.X + o.Z * d.Z - k * r0 * d.Y, c = o.X * o.X + o.Z * o.Z - r0 * r0;
            var q = b * b - a * c;
            if (MathF.Abs(a) > 1e-7f && q >= 0)
            {
                var s = (-b - MathF.Sqrt(q)) / a;
                var y = o.Y + d.Y * s;
                if (s > 0.01f && s < best && y >= 0 && y <= Tall)
                {
                    best = s;
                    var p = o + d * s;
                    var out1 = Vector3.Normalize(new Vector3(p.X, 0, p.Z));
                    n = Vector3.Normalize(new Vector3(out1.X, -k, out1.Z));
                }
            }
            if (MathF.Abs(d.Y) > 1e-7f)
                foreach (var (y, r, up) in new[] { (0f, Foot, -1f), (Tall, Head, 1f) })
                {
                    var s = (y - o.Y) / d.Y;
                    if (s <= 0.01f || s >= best) continue;
                    var p = o + d * s;
                    if (p.X * p.X + p.Z * p.Z <= r * r) { best = s; n = new Vector3(0, up, 0); }
                }
            if (best >= t) return false;
            t = best;
            return true;
        }
    }

    public sealed class Ball : Solid
    {
        public float Radius;
        protected override float Reach => Radius;
        protected override bool Meet(Vector3 o, Vector3 d, ref float t, out Vector3 n)
        {
            n = default;
            float a = Vector3.Dot(d, d), b = Vector3.Dot(o, d), q = b * b - a * (o.LengthSquared() - Radius * Radius);
            if (q < 0) return false;
            var s = (-b - MathF.Sqrt(q)) / a;
            if (s <= 0.01f || s >= t) return false;
            t = s;
            n = Vector3.Normalize(o + d * s);
            return true;
        }
    }

    // ---- the things, in a tree of boxes
    private readonly List<Solid> solids = new();
    private readonly List<(Vector3 Low, Vector3 Top, int First, int Count, int Left, int Right)> tree = new();
    private Solid[] sorted = Array.Empty<Solid>();
    private readonly Colours colours;
    // the room's floor (y) and its back walls (x west, z north): they take a part of the sky from what stands by them, and give a little back
    private readonly Vector3 room;
    public BrickBake(Colours colours, Vector3 room) => (this.colours, this.room) = (colours, room);
    // A room under a roof: how much of the open sky's light and of the lamp's (the sun's) gets in (1: the open light, as the library has
    // it), and its own lamps -- each at a place, its colour as a part of full light at its foot, reaching `Reach` units and no further
    public float SkyPart = 1, KeyPart = 1;
    // what no light reaches is not drawn at all: from this brightness (red, green or blue, 0-255) down, more and more of the pixels are left
    // out of their bricks, dithered, till none is there (a cave's far dark: the darkest colours there are, laid flat, end in an edge against
    // the black round the room; 0: everything is drawn)
    public float Dark;
    public sealed record PointLamp(Vector3 At, Vector3 Colour, float Reach);
    public readonly List<PointLamp> Lamps = new();
    private Vector3 LampLight(Vector3 p, Vector3 n, (float A, float B) turn)
    {
        var sum = Vector3.Zero;
        if (Lamps.Count == 0) return sum;
        var from = p + n * 1.5f;
        foreach (var lamp in Lamps)
        {
            // (a lamp is a little wide: its shadows' edges soft)
            var to = lamp.At + new Vector3(turn.A - 0.5f, 0, turn.B - 0.5f) * 90 - from;
            var far = to.Length();
            if (far >= lamp.Reach || far < 1) continue;
            var d = to / far;
            var faces = Vector3.Dot(n, d);
            if (faces <= 0) continue;
            var fall = 1 - far / lamp.Reach * (far / lamp.Reach);
            if (Trace(from, d, far - 8, true, false, out _, out _, out _) is not null) continue;
            sum += lamp.Colour * (faces * fall * fall);
        }
        return sum;
    }
    public T Add<T>(T solid) where T : Solid { solids.Add(solid); return solid; }

    // The things all in: call once before Bricks and Shade
    public void Ready()
    {
        foreach (var s in solids) s.Bound();
        sorted = solids.ToArray();
        tree.Clear();
        if (sorted.Length > 0) Grow(0, sorted.Length);
    }
    private int Grow(int first, int count)
    {
        Vector3 low = new(float.MaxValue), top = new(float.MinValue);
        for (var i = first; i < first + count; i++) { low = Vector3.Min(low, sorted[i].Low); top = Vector3.Max(top, sorted[i].Top); }
        var node = tree.Count;
        tree.Add((low, top, first, count, -1, -1));
        if (count <= 3) return node;
        var size = top - low;
        var axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        // (a stable order: the same picture every time)
        var part = sorted.Skip(first).Take(count).OrderBy(s => s.Low[axis] + s.Top[axis]).ToArray();
        part.CopyTo(sorted, first);
        int left = Grow(first, count / 2), right = Grow(first + count / 2, count - count / 2);
        tree[node] = (low, top, first, 0, left, right);
        return node;
    }

    private Solid? Trace(Vector3 o, Vector3 d, float reach, bool any, bool seenOnly, out float t, out Vector3 at, out Vector3 n)
    {
        t = reach; at = n = default;
        Solid? hit = null;
        if (tree.Count == 0) return null;
        Span<int> stack = stackalloc int[64];
        var top = 0;
        stack[top++] = 0;
        var inv = new Vector3(1 / (MathF.Abs(d.X) < 1e-9f ? 1e-9f : d.X), 1 / (MathF.Abs(d.Y) < 1e-9f ? 1e-9f : d.Y), 1 / (MathF.Abs(d.Z) < 1e-9f ? 1e-9f : d.Z));
        while (top > 0)
        {
            var b = tree[stack[--top]];
            Vector3 a0 = (b.Low - o) * inv, a1 = (b.Top - o) * inv, lo = Vector3.Min(a0, a1), hi = Vector3.Max(a0, a1);
            if (MathF.Max(MathF.Max(lo.X, lo.Y), MathF.Max(lo.Z, 0)) > MathF.Min(MathF.Min(hi.X, hi.Y), MathF.Min(hi.Z, t))) continue;
            if (b.Left >= 0) { stack[top++] = b.Left; stack[top++] = b.Right; continue; }
            for (var i = b.First; i < b.First + b.Count; i++)
            {
                if (seenOnly && sorted[i].Unseen || any && sorted[i].NoShadow) continue;
                if (!sorted[i].Hit(o, d, ref t, out var p, out var m)) continue;
                (hit, at, n) = (sorted[i], p, m);
                if (any) return hit;
            }
        }
        return hit;
    }

    // ---- the light at a point facing `n`: a part of a flat top's in the open. `turn` (0-1, 0-1) turns the samples, pixel by pixel
    private float Light(Vector3 p, Vector3 n, int skyRays, int lampRays, (float A, float B) turn, bool relative)
    {
        var from = p + n * 1.5f;
        var tangent = Vector3.Normalize(MathF.Abs(n.Y) > 0.9f ? Vector3.Cross(n, Vector3.UnitX) : Vector3.Cross(n, Vector3.UnitY));
        var bi = Vector3.Cross(n, tangent);
        float open = 0;
        for (var i = 0; i < skyRays; i++)
        {
            // (more of them near the way it faces; a thing further off than Near takes less)
            const float Near = 900;
            float u = ((i + 0.5f) / skyRays + turn.A) % 1, v = (Radical(i) + turn.B) % 1, r = MathF.Sqrt(u), a = v * MathF.Tau;
            var d = tangent * (r * MathF.Cos(a)) + bi * (r * MathF.Sin(a)) + n * MathF.Sqrt(MathF.Max(0, 1 - u));
            float reach = Near, back = 1;
            if (!relative)
            {
                if (d.Y < 0 && (room.Y - from.Y) / d.Y is var floor && floor < reach) (reach, back) = (MathF.Max(0, floor), 0.55f);
                if (d.X < 0 && (room.X - from.X) / d.X is var west && west < reach) (reach, back) = (MathF.Max(0, west), 0.6f);
                if (d.Z < 0 && (room.Z - from.Z) / d.Z is var north && north < reach) (reach, back) = (MathF.Max(0, north), 0.6f);
            }
            open += Trace(from, d, reach, false, false, out var t, out _, out _) is null ? back : t / Near * (t / Near) * 0.6f;
        }
        open /= skyRays;
        var faces = MathF.Max(0, Vector3.Dot(n, Lamp));
        float lit = 0;
        if (faces > 0)
        {
            Vector3 side = Vector3.Normalize(Vector3.Cross(Lamp, Vector3.UnitX)), up = Vector3.Cross(Lamp, side);
            for (var i = 0; i < lampRays; i++)
            {
                float a = ((i + turn.A) / lampRays) * MathF.Tau, r = 0.13f * MathF.Sqrt((Radical(i) + turn.B) % 1);
                if (Trace(from, Vector3.Normalize(Lamp + side * (r * MathF.Cos(a)) + up * (r * MathF.Sin(a))), 6000, true, false, out _, out _, out _) is null) lit++;
            }
            lit /= lampRays;
        }
        var light = Sky * SkyPart * open + Key * KeyPart * faces * lit;
        return relative ? light / (Sky + Key * faces) : light;
    }
    private static float Radical(int i) { float f = 0.5f, r = 0; for (; i > 0; i >>= 1, f /= 2) if ((i & 1) != 0) r += f; return r; }
    private static (float, float) TurnOf(int x, int y) { var h = Hash(x & 3, y & 3); return ((h & 0xFFFF) / 65536f, (h >> 16) / 65536f); }
    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263 + 144665);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // ---- the picture and its bricks
    // (the room's picture: cell (x, y, z)'s brick has its left edge at (x - z) 24 and its top at (x + z) 12 - y 15; the top face's back corner
    // is at (24, -0.5) of the brick, as the game's own bricks have it)
    private static (int X, int Y) At(int x, int y, int z) => ((x - z) * 24, (x + z) * 12 - y * 15);
    private static Vector3 Through(float sx, float sy)
    {
        // (the point of the ray that a point of the picture looks along where it goes through layer 0's top)
        float d = (sx - 24) * Cell / 24, s = (sy + 0.5f) * Cell / 12;
        return new Vector3((s + d) / 2, Layer, (s - d) / 2);
    }

    // The things in the cells (x0, y0, z0) to (x1, y1, z1), inclusive, as bricks: only those with something of them in
    // (kept from one build to the next while nothing of the picture changes -- the things, their skins' code, the lamps, the colours:
    // BuildMemo. The rooms' pictures are a quarter of a build's time)
    public Dictionary<(int X, int Y, int Z), GphImage> Bricks(int x0, int y0, int z0, int x1, int y1, int z1) =>
        BuildMemo.Run("bricks", () => Render(x0, y0, z0, x1, y1, z1));

    private Dictionary<(int X, int Y, int Z), GphImage> Render(int x0, int y0, int z0, int x1, int y1, int z1)
    {
        int left = (x0 - z1) * 24, right = (x1 - z0) * 24 + Wide, top = (x0 + z0) * 12 - y1 * 15, bottom = (x1 + z1) * 12 - y0 * 15 + High;
        int w = right - left, h = bottom - top;
        var cells = new (int X, int Y, int Z)?[w * h];
        var pixels = new byte[w * h];
        Vector3 low = new(x0 * Cell, y0 * Layer, z0 * Cell), high = new((x1 + 1) * Cell, (y1 + 1) * Layer, (z1 + 1) * Cell);
        bool Inside(Vector3 p) => p.X >= low.X - 2 && p.Y >= low.Y - 2 && p.Z >= low.Z - 2 && p.X <= high.X + 2 && p.Y <= high.Y + 2 && p.Z <= high.Z + 2;
        Parallel.For(0, h, py =>
        {
            for (var px = 0; px < w; px++)
            {
                int sx = left + px, sy = top + py;
                Vector3 Start(float ox, float oy) => Through(sx + ox, sy + oy) + Eye * 20000;
                if (Trace(Start(0.5f, 0.5f), -Eye, 40000, false, true, out var t, out _, out _) is not { } first) continue;
                var seen = Start(0.5f, 0.5f) - Eye * t;
                if (!Inside(seen) || CellOf(first.Sink > 0 ? Behind(seen, first.Sink) : seen, sx, sy, (x0, y0, z0), (x1, y1, z1)) is not { } cell) continue;
                // (the pixel's colour: four points of it, those that meet something)
                var sum = Vector3.Zero;
                var n = 0;
                var turn = TurnOf(sx, sy);
                foreach (var (ox, oy) in new[] { (0.375f, 0.125f), (0.875f, 0.375f), (0.125f, 0.625f), (0.625f, 0.875f) })
                {
                    var o = Start(ox, oy);
                    if (Trace(o, -Eye, 40000, false, true, out var s, out var at, out var facing) is not { } solid || !Inside(o - Eye * s)) continue;
                    var turned = ((turn.Item1 + n * 0.25f) % 1, turn.Item2);
                    var colour = solid.Paint(at, facing);
                    var lit = colour * (new Vector3(Light(o - Eye * s, solid.Out(facing), 12, 3, turned, false)) + LampLight(o - Eye * s, solid.Out(facing), turned));
                    if (solid.Glow is { } glow) lit = Vector3.Max(lit, colour * glow(at, facing));
                    sum += lit;
                    n++;
                }
                if (n == 0 || Dark > 0 && MathF.Max(sum.X, MathF.Max(sum.Y, sum.Z)) < Dark * n * Colours.Threshold(sx, sy)) continue;
                cells[py * w + px] = cell;
                pixels[py * w + px] = colours.Nearest(sum / n, sx, sy);
            }
        });
        var bricks = new Dictionary<(int X, int Y, int Z), GphImage>();
        for (var py = 0; py < h; py++)
            for (var px = 0; px < w; px++)
            {
                if (cells[py * w + px] is not { } c) continue;
                if (!bricks.TryGetValue(c, out var image)) bricks[c] = image = new GphImage(Wide, High);
                var (bx, by) = At(c.X, c.Y, c.Z);
                image.Set(left + px - bx, top + py - by, pixels[py * w + px]);
            }
        return bricks.ToDictionary(b => b.Key, b => Cropped(b.Value));
    }

    // the first unseen solid behind a seen point, at most `reach` units off: where the camera's look meets it; else the point itself
    private Vector3 Behind(Vector3 seen, float reach)
    {
        var p = seen;
        for (var k = 0; k < 8 && reach > 0; k++)
        {
            if (Trace(p, -Eye, reach, false, false, out var t, out _, out _) is not { } solid) break;
            p -= Eye * t;
            reach -= t;
            if (solid.Unseen) return p;
        }
        return seen;
    }

    // the cell of `seen` whose brick has the picture's pixel (sx, sy) in it: its own, or -- a point on a face's very edge -- the one beside it
    private static (int X, int Y, int Z)? CellOf(Vector3 seen, int sx, int sy, (int X, int Y, int Z) from, (int X, int Y, int Z) to)
    {
        (int, int, int)? best = null;
        var bestAway = float.MaxValue;
        var p = seen - Eye * 0.5f;
        int cx = (int)MathF.Floor(p.X / Cell), cy = (int)MathF.Floor(p.Y / Layer), cz = (int)MathF.Floor(p.Z / Cell);
        for (var k = -1; k <= 1; k++)
            for (var j = -1; j <= 1; j++)
                for (var i = -1; i <= 1; i++)
                {
                    int x = cx + i, y = cy + j, z = cz + k;
                    if (x < from.X || y < from.Y || z < from.Z || x > to.X || y > to.Y || z > to.Z) continue;
                    var (bx, by) = At(x, y, z);
                    if (!InBrick(sx - bx, sy - by)) continue;
                    var away = Vector3.Max(Vector3.Zero, Vector3.Max(new Vector3(x * Cell, y * Layer, z * Cell) - p, p - new Vector3((x + 1) * Cell, (y + 1) * Layer, (z + 1) * Cell))).Length();
                    if (away < bestAway) { bestAway = away; best = (x, y, z); }
                }
        return best;
    }
    // (a whole brick's shape: its top's diamond, 48 by 23, and the sides' 15 under it)
    private static bool InBrick(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Wide || y >= High) return false;
        var half = y < 11 ? 2 * (y + 1) : y > 26 ? 2 * (High - y) : 24;
        return x >= 24 - half && x < 24 + half;
    }
    private static GphImage Cropped(GphImage image)
    {
        int x0 = Wide, y0 = High, x1 = -1, y1 = -1;
        for (var y = 0; y < High; y++)
            for (var x = 0; x < Wide; x++)
                if (image.Opaque[y * Wide + x]) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        var part = new GphImage(x1 - x0 + 1, y1 - y0 + 1) { OffsetX = (sbyte)x0, OffsetY = (sbyte)y0 };
        for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
                if (image.Opaque[y * Wide + x]) part.Set(x - x0, y - y0, image.Pixels[y * Wide + x]);
        return part;
    }

    // ---- a brick of the game's in cell (x, y, z), in the things' shadow: null where nothing of it changes
    public GphImage? Shade(GphImage brick, int x, int y, int z)
    {
        var (bx, by) = At(x, y, z);
        GphImage? shaded = null;
        for (var py = 0; py < brick.Height; py++)
            for (var px = 0; px < brick.Width; px++)
            {
                var q = py * brick.Width + px;
                if (!brick.Opaque[q]) continue;
                float sx = px + brick.OffsetX + 0.5f, sy = py + brick.OffsetY + 1f;
                float u = sx - 24 + 2 * sy, v = 2 * sy - sx + 24;
                Vector3 p, n;
                if (u <= 48 && v <= 48) (p, n) = (new Vector3(x + u / 48, y + 1, z + v / 48), Vector3.UnitY);
                else if (sx < 24) (p, n) = (new Vector3(x + sx / 24, y + 1 - (sy - sx / 2 - 12) / 15, z + 1), Vector3.UnitZ);
                else (p, n) = (new Vector3(x + 1, y + 1 - (sy - (48 - sx) / 2 - 12) / 15, z + (48 - sx) / 24), Vector3.UnitX);
                var light = Light(p * new Vector3(Cell, Layer, Cell), n, 16, 4, TurnOf(bx + px, by + py), true);
                if (light > 0.955f) continue;
                if (shaded is null)
                {
                    shaded = new GphImage(brick.Width, brick.Height) { OffsetX = brick.OffsetX, OffsetY = brick.OffsetY };
                    brick.Pixels.CopyTo(shaded.Pixels, 0);
                    brick.Opaque.CopyTo(shaded.Opaque, 0);
                }
                shaded.Pixels[q] = colours.Nearest(colours.Of(brick.Pixels[q]) * (0.12f + 0.88f * light), bx + px + brick.OffsetX, by + py + brick.OffsetY);
            }
        return shaded;
    }

    // ---- the colours a block library's own bricks use, in the palette they are shown in: what the baked ones are made of
    public sealed class Colours
    {
        private readonly Vector3[] palette;
        private readonly byte[] used;
        // (the colours asked for before, by their top seven bits of red, green and blue: the answer, never 0. A table, not a dictionary
        // under a lock: the bake's rows are worked on side by side, and they spent more time waiting for the lock than colouring)
        [BuildMemo.Scratch] private readonly byte[] near = new byte[1 << 21];
        public Colours(byte[] palette, IEnumerable<GphImage> bricks, int least = 40)
        {
            var scale = palette.Take(768).Max() <= 63 ? 4 : 1;
            this.palette = Enumerable.Range(0, 256).Select(i => new Vector3(palette[i * 3], palette[i * 3 + 1], palette[i * 3 + 2]) * scale).ToArray();
            var count = new int[256];
            foreach (var b in bricks) for (var q = 0; q < b.Pixels.Length; q++) if (b.Opaque[q]) count[b.Pixels[q]]++;
            // (entry 0 is what is see-through elsewhere)
            used = Enumerable.Range(1, 255).Where(i => count[i] >= least).Select(i => (byte)i).ToArray();
            if (used.Length < 16) throw new System.IO.InvalidDataException("the block library's bricks use too few colours to bake others from");
        }
        public Vector3 Of(byte index) => palette[index];
        // (the dither's order, 0-1: where a pixel is among the sixteen round it)
        internal static float Threshold(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;
        private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        public byte Nearest(Vector3 colour, int x, int y)
        {
            var dither = (Bayer[(y & 3) * 4 + (x & 3)] - 7.5f) * 0.45f;
            int r = (int)Math.Clamp(colour.X + dither, 0, 255), g = (int)Math.Clamp(colour.Y + dither, 0, 255), b = (int)Math.Clamp(colour.Z + dither, 0, 255);
            var key = r >> 1 << 14 | g >> 1 << 7 | b >> 1;
            if (near[key] is var have and not 0) return have;
            byte best = 0;
            var least = float.MaxValue;
            foreach (var i in used)
            {
                var d = palette[i] - new Vector3(r & ~1, g & ~1, b & ~1);
                var e = d.X * d.X * 0.35f + d.Y * d.Y * 0.5f + d.Z * d.Z * 0.15f;
                if (e < least) { least = e; best = i; }
            }
            near[key] = best;
            return best;
        }
    }

    // ---- the grain of a table's top, off its own bricks: planks along x, laid flat (a pixel's u along x and v along z, 48 to a cell)
    public sealed class Grain
    {
        private const int Ends = 14;
        private readonly Vector3[] colour;
        private readonly int wide, deep, plank;
        // `top` the brick of cell (i, k) of a top `cellsX` by `cellsZ` with `planks` planks across it
        public Grain(Func<int, int, GphImage?> top, int cellsX, int cellsZ, int planks, Colours colours)
        {
            (wide, deep) = (cellsX * 48, cellsZ * 48);
            plank = deep / planks;
            colour = new Vector3[wide * deep];
            var have = new bool[wide * deep];
            for (var k = 0; k < cellsZ; k++)
                for (var i = 0; i < cellsX; i++)
                {
                    if (top(i, k) is not { } image) continue;
                    for (var y = 0; y < image.Height; y++)
                        for (var x = 0; x < image.Width; x++)
                        {
                            if (!image.Opaque[y * image.Width + x]) continue;
                            float sx = x + image.OffsetX + 0.5f, sy = y + image.OffsetY + 1f, u = sx - 24 + 2 * sy, v = 2 * sy - sx + 24;
                            if (u < 0 || v < 0 || u >= 48 || v >= 48) continue;
                            var q = (k * 48 + (int)v) * wide + i * 48 + (int)u;
                            colour[q] = colours.Of(image.Pixels[y * image.Width + x]);
                            have[q] = true;
                        }
                }
            // (a brick's top has one pixel to two of these: the others from beside them)
            for (var pass = 0; pass < 4 && have.Contains(false); pass++)
            {
                var was = (bool[])have.Clone();
                for (var v = 0; v < deep; v++)
                    for (var u = 0; u < wide; u++)
                    {
                        var q = v * wide + u;
                        if (was[q]) continue;
                        foreach (var (du, dv) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                            if ((uint)(u + du) < wide && (uint)(v + dv) < deep && was[(v + dv) * wide + u + du]) { colour[q] = colour[(v + dv) * wide + u + du]; have[q] = true; break; }
                    }
            }
        }
        // the wood `along` its grain and `across` a board, in units, board number `board`: each board its own piece of a plank
        public Vector3 At(float along, float across, int board)
        {
            var h = Hash(board, 7);
            int u = (int)MathF.Floor(along * 48 / Cell) + (int)(h % 97), v = (int)MathF.Floor(across * 48 / Cell);
            // (inside the plank, off its dark joints and its ends; along it there and back again, so no end shows)
            int inner = Math.Max(1, plank - 4), first = (int)(h / 97 % (uint)(deep / plank)) * plank + 2, run = wide - 2 * Ends;
            u = ((u % (2 * run)) + 2 * run) % (2 * run);
            u = Ends + (u < run ? u : 2 * run - 1 - u);
            // (a thin board from the plank's middle)
            v = first + (((v + inner / 2) % inner) + inner) % inner;
            return colour[v * wide + u];
        }
    }
}

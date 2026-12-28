using System.Numerics;
using LBAAssembler.Terrain.BuTemple;

namespace LBAAssembler.Terrain.FrancoRefinery;

// What the refinery's halls are furnished with that its 1997 block library hasn't (RefineryRoom): pipes with their bends and flanges,
// tanks, pumps, dials, stairs' cheeks and rails, gratings, painted floors, lamps -- each a few solids in the library's own colours (dark
// riveted steel, the ribbed red pipe, the blue lamps, a vat's teal), brass and copper where a thing is meant to be looked at.
internal static class RefineryKit
{
    public static readonly Vector3 Iron = new(92, 92, 85), IronDark = new(54, 54, 51), Deep = new(26, 26, 28), Teal = new(46, 76, 90), Red = new(172, 28, 20), Brass = new(188, 146, 64),
        Copper = new(178, 98, 56), Cream = new(214, 204, 168), Yellow = new(206, 164, 44), Black = new(22, 22, 24), Ice = new(150, 238, 252), Green = new(88, 118, 62), Tan = new(176, 128, 100),
        Wood = new(128, 84, 48), Fire = new(255, 150, 40), Olive = new(98, 104, 60), Blue = new(52, 78, 140), Bone = new(224, 218, 200);
    public static Vector3 V(float x, float y, float z) => new(x, y, z);
    // (a cell's units)
    public static float C(double cell) => (float)(cell * 512);
    public static float L(double layer) => (float)(layer * 256);

    // ---- surfaces
    // sheet steel in plates, riveted along their edges as the library's panels are; on a round thing's side the plates go round it
    public static Surface Plates(Vector3 colour, float wide = 512, float high = 512, (float X, float Z, float R)? round = null) => (p, n) =>
    {
        var (u, v) = Tex.OnFace(p, n);
        if (round is { } c && Tex.Side(n) != 0) (u, v) = (MathF.Atan2(p.Z - c.Z, p.X - c.X) * c.R, p.Y);
        int col = (int)MathF.Floor(u / wide), row = (int)MathF.Floor(v / high);
        float fu = u - col * wide, fv = v - row * high, eu = MathF.Min(fu, wide - fu), ev = MathF.Min(fv, high - fv), edge = MathF.Min(eu, ev);
        var shade = 0.95f + 0.1f * Tex.Rand(col, row, 7);
        var c1 = colour * shade * (0.95f + 0.1f * Tex.Noise(p, 48));
        if (edge < 7) return c1 * 0.5f;
        // (rivets a hand apart along the seams)
        float run = eu < ev ? fv : fu, off = MathF.Abs(run - (MathF.Floor(run / 96) + 0.5f) * 96), away = edge - 30;
        if (off * off + away * away < 14 * 14) return c1 * (away < 0 ? 1.35f : 0.75f);
        return c1;
    };
    // a ribbed hose or pipe along `dir` from `a`, as the library's red ones
    public static Surface Ribbed(Vector3 colour, Vector3 a, Vector3 dir, float pitch = 58) => (p, n) =>
    {
        var t = Vector3.Dot(p - a, dir) / pitch;
        var s = 0.5f + 0.5f * MathF.Cos(t * MathF.Tau);
        return colour * (0.42f + 0.72f * s);
    };
    public static Surface Brushed(Vector3 colour, float grain = 0.12f) => (p, n) => colour * (1 - grain + 2 * grain * Tex.Noise(new Vector3(p.X, p.Y * 6, p.Z), 60));
    public static Surface Planks(Vector3 colour) => Tex.Stone(colour, 700, 86, 5, 0.12f, 0, 0.08f);
    public static Surface Brick => Tex.Stone(new(122, 66, 48), 150, 72, 7, 0.14f, 0, 0.16f, new(70, 62, 56));
    // the wells' gazogem in a tank or a vat: teal and brown swirled, a film of colours on it
    public static Surface Fuel(Vector3 a, Vector3 b, Vector3 film, float size = 260) => (p, n) =>
    {
        var w = Tex.Cloud(p + new Vector3(Tex.Noise(p, 300) * 400, 0, Tex.Noise(p + new Vector3(90, 0, 40), 300) * 400), size);
        var c = Tex.Mix(a, b, Tex.Smooth(0.3f, 0.7f, w));
        var line = MathF.Abs(MathF.Sin(w * 19));
        return line < 0.16f ? Tex.Mix(film, c, line / 0.16f * 0.6f) : c;
    };
    // a grating: bars along x over the dark
    public static Surface Grate(Vector3 colour, float bar = 64) => (p, n) =>
    {
        if (n.Y < 0.6f) return colour * 0.8f;
        var z = MathF.Round(p.Z);
        var f = z - MathF.Floor(z / bar) * bar;
        var x = p.X - MathF.Floor(p.X / 256) * 256;
        return x < 14 ? colour * 0.9f : f < bar * 0.45f ? colour * 1.05f : colour * 0.18f;
    };

    // ---- pipes
    // a pipe through the points, its corners rounded; a flange at every end that `ends` says and either side of a bend
    public static void Pipe(RefineryRoom r, float radius, Vector3 colour, bool ribbed, bool ends, params Vector3[] at)
    {
        var dark = Tex.Plain(Iron);
        Surface Skin(Vector3 a, Vector3 b) => ribbed ? Ribbed(colour, a, Vector3.Normalize(b - a)) : Brushed(colour);
        void Collar(Vector3 p, Vector3 d) => r.Add(dark, PRound.Along(p - d * 20, p + d * 20, radius + 26));
        var from = at[0];
        for (var i = 1; i < at.Length; i++)
        {
            var d = Vector3.Normalize(at[i] - at[i - 1]);
            var last = i == at.Length - 1;
            var turn = last ? 0 : MathF.Min(radius * 1.9f, (at[i] - at[i - 1]).Length() * 0.45f);
            var to = at[i] - d * turn;
            r.Add(Skin(from, to), PRound.Along(from, to, radius));
            if (i == 1 && ends) Collar(at[0] + d * 20, d);
            if (last) { if (ends) Collar(at[i] - d * 20, d); break; }
            // the bend: a quarter of a ring in short lengths, a ball where they meet
            var e = Vector3.Normalize(at[i + 1] - at[i]);
            Collar(to, d);
            var was = to;
            const int Parts = 5;
            for (var k = 1; k <= Parts; k++)
            {
                var a = k / (float)Parts * MathF.PI / 2;
                // (round the point both sides turn about: `to` moved by e, its circle's radius `turn`)
                var here = to + e * turn - e * (turn * MathF.Cos(a)) + d * (turn * MathF.Sin(a));
                var skin = ribbed ? Tex.Plain(colour * (k % 2 == 0 ? 0.62f : 1.0f)) : Brushed(colour);
                r.Add(skin, PRound.Along(was, here, radius));
                if (k < Parts) r.Add(skin, PBall.Of(here, radius));
                was = here;
            }
            Collar(was, e);
            from = was;
        }
    }
    // the library's box where pipes meet: bevelled iron, a bolted plate on each face
    public static void Box(RefineryRoom r, Vector3 at, float half)
    {
        r.Add(Tex.Plain(Iron), PBox.At(at, new Vector3(half * 2), 18));
        foreach (var d in new[] { Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY })
        {
            r.Add(Tex.Plain(Iron * 1.35f), PRound.Along(at + d * half, at + d * (half + 12), half * 0.62f));
            r.Add(Tex.Plain(Deep), PRound.Along(at + d * (half + 12), at + d * (half + 20), half * 0.26f));
        }
    }

    // ---- lamps: the library's blue one in its cage on a wall (its face looking south, or east), its own light
    public static void WallLamp(RefineryRoom r, Vector3 at, bool south, Vector3? light = null)
    {
        var glass = light ?? Ice;
        Vector3 n = south ? Vector3.UnitZ : Vector3.UnitX, u = south ? Vector3.UnitX : Vector3.UnitZ;
        r.OnWall(() =>
        {
            r.Add(Tex.Plain(Deep), PBox.At(at + n * 10, u * 330 + V(0, 520, 0) + n * 20, 14));
            r.Add(Tex.Plain(IronDark), PBox.At(at + n * 6, u * 390 + V(0, 580, 0) + n * 12, 14));
            r.Glow((p, f) => glass * (0.62f + 0.38f * MathF.Max(0, 1 - (p - at - n * 40).Length() / 260)), 1.0f, PBall.Of(at + n * 26, u * 118 + V(0, 200, 0) + n * 84));
            foreach (var k in new[] { -1, 1 }) r.Add(Tex.Plain(IronDark), PBox.At(at + n * 108 + u * (k * 62), u * 18 + V(0, 420, 0) + n * 16, 4));
            foreach (var k in new[] { -1, 0, 1 }) r.Add(Tex.Plain(IronDark), PBox.At(at + n * 108 + V(0, k * 120, 0), u * 270 + V(0, 18, 0) + n * 16, 4));
        });
    }

    // ---- the floor: a warning's band painted on it (yellow and black at a slant), a line, letters
    public static void Hazard(RefineryRoom r, float x0, float x1, float z0, float z1, float y) =>
        r.OnFloor(() => r.Add(Tex.Stripes(Yellow, Black, 90), PBox.Of(x0, y, z0, x1, y + 6, z1, 0)));
    public static void Paint(RefineryRoom r, float x0, float x1, float z0, float z1, float y, Vector3 colour) =>
        r.OnFloor(() => r.Add(Brushed(colour), PBox.Of(x0, y, z0, x1, y + 6, z1, 0)));
    // words on the floor, read from the south; `dot` the size of a letter's dot
    public static void FloorWords(RefineryRoom r, string words, float x, float z, float y, float dot, Vector3 ink)
    {
        // (each letter's rows of dots as strips: only the paint is there, the plate between)
        for (var row = 0; row < 7; row++)
        {
            var v = (6 - row) * dot + dot / 2;
            var from = -1;
            var n = words.Length * 6;
            for (var c = 0; c <= n; c++)
            {
                var on = c < n && Kit.Ink(words, c * dot + dot / 2, v, dot);
                if (on && from < 0) from = c;
                if (on || from < 0) continue;
                float a = x + from * dot, b = x + c * dot, z0 = z + row * dot;
                r.OnFloor(() => r.Add(Brushed(ink), PBox.Of(a, y, z0, b, y + 6, z0 + dot, 0)));
                from = -1;
            }
        }
    }
    // words on a wall that looks south, read from there
    public static void WallWords(RefineryRoom r, string words, float x, float y, float z, float dot, Vector3 ink)
    {
        for (var row = 0; row < 7; row++)
        {
            var from = -1;
            var n = words.Length * 6;
            for (var c = 0; c <= n; c++)
            {
                var on = c < n && Kit.Ink(words, c * dot + dot / 2, row * dot + dot / 2, dot);
                if (on && from < 0) from = c;
                if (on || from < 0) continue;
                float a = x + from * dot, b = x + c * dot, y0 = y + row * dot;
                r.OnWall(() => r.Add(Tex.Plain(ink), PBox.Of(a, y0, z, b, y0 + dot, z + 6, 0)));
                from = -1;
            }
        }
    }

    // ---- stairs' sides, falling along x from (x0, high) to (x1, low), `z` where the cheek's middle is: a riveted plate down to `foot`, a
    // tread strip along its top, and over it the library's railing -- tan posts, black cables -- at the stairs' slant
    public static void CheekX(RefineryRoom r, float x0, float x1, float high, float low, float z, float foot, float thick = 120, bool rail = true)
    {
        float dx = x1 - x0, dy = low - high;
        var up = Vector3.Normalize(new Vector3(-dy, dx, 0));
        if (up.Y < 0) up = -up;
        const float Proud = 90;
        Vector3 a = new(x0, high + Proud, z), b = new(x1, low + Proud, z);
        r.Add(Plates(Iron * 0.72f, 768, 768), PBox.Of(x0, foot, z - thick / 2, x1, MathF.Max(high, low) + Proud + 60, z + thick / 2, 8), PHalf.Of(a, up));
        for (var x = x0 + 768; x < x1; x += 768) r.Add(Tex.Plain(Iron), PBox.Of(x - 34, foot, z - thick / 2 - 26, x + 34, MathF.Max(high, low) + Proud + 60, z + thick / 2 + 26, 10), PHalf.Of(a, up));
        r.Add(Tex.Plain(Iron), PBox.Of(x0, foot, z - thick / 2 - 26, x1, foot + 70, z + thick / 2 + 26, 10));
        r.Add(Tex.Plain(Iron * 1.3f), Slab(a, b, up, thick + 50, 44));
        if (rail) SlantRail(r, a + up * 22, b + up * 22);
    }
    public static void CheekZ(RefineryRoom r, float z0, float z1, float high, float low, float x, float foot, float thick = 120, bool rail = true)
    {
        float dz = z1 - z0, dy = low - high;
        var up = Vector3.Normalize(new Vector3(0, dz, -dy));
        if (up.Y < 0) up = -up;
        const float Proud = 90;
        Vector3 a = new(x, high + Proud, z0), b = new(x, low + Proud, z1);
        r.Add(Plates(Iron * 0.72f, 768, 768), PBox.Of(x - thick / 2, foot, z0, x + thick / 2, MathF.Max(high, low) + Proud + 60, z1, 8), PHalf.Of(a, up));
        for (var z = z0 + 768; z < z1; z += 768) r.Add(Tex.Plain(Iron), PBox.Of(x - thick / 2 - 26, foot, z - 34, x + thick / 2 + 26, MathF.Max(high, low) + Proud + 60, z + 34, 10), PHalf.Of(a, up));
        r.Add(Tex.Plain(Iron), PBox.Of(x - thick / 2 - 26, foot, z0, x + thick / 2 + 26, foot + 70, z1, 10));
        r.Add(Tex.Plain(Iron * 1.3f), Slab(a, b, up, thick + 50, 44));
        if (rail) SlantRail(r, a + up * 22, b + up * 22);
    }
    // a flat bar from a to b, `up` its top's way, `wide` across it and `thick`
    private static PBox Slab(Vector3 a, Vector3 b, Vector3 up, float wide, float thick)
    {
        var x = Vector3.Normalize(b - a);
        return new PBox { C = (a + b) / 2, X = x, Y = up, Z = Vector3.Cross(x, up), H = new((b - a).Length() / 2, thick / 2, wide / 2), Round = 12 };
    }
    public static void SlantRail(RefineryRoom r, Vector3 a, Vector3 b, float tall = 430)
    {
        var n = Math.Max(1, (int)MathF.Round((b - a).Length() / 1300));
        var up = V(0, tall, 0);
        foreach (var k in new[] { 1f, 0.55f }) r.Add(Tex.Plain(Black), PRound.Along(a + up * k, b + up * k, 13));
        for (var k = 0; k <= n; k++)
        {
            var at = Vector3.Lerp(a, b, k / (float)n);
            r.Add(Tex.Plain(Tan), PRound.Of(at, 26, tall + 20, 20));
            r.Add(Tex.Plain(Tan * 0.8f), PRound.Of(at, 58, 24, 44));
            r.Add(Tex.Plain(Tan * 1.1f), PBall.Of(at + up * 1.04f, 34));
            r.Add(Tex.Plain(Tan * 0.85f), PBall.Of(at + up * 0.55f, 30));
        }
    }
    // a steel column under a gallery, a gusset at its head
    public static void Column(RefineryRoom r, float x, float z, float y, float top, float half = 60)
    {
        r.Add(Plates(IronDark, 300, 420), PBox.Of(x - half, y, z - half, x + half, top, z + half, 10));
        r.Add(Tex.Plain(Iron), PBox.Of(x - half - 50, y, z - half - 50, x + half + 50, y + 50, z + half + 50, 10));
        r.Add(Tex.Plain(Iron), PBox.Of(x - half - 60, top - 70, z - half - 60, x + half + 60, top, z + half + 60, 10));
    }

    // ---- a tank standing on its end: riveted plates, two hoops, a domed head with its hatch, a sight glass and a ladder; `band` painted round it
    public static void Tank(RefineryRoom r, float x, float z, float y, float radius, float tall, Vector3 colour, Vector3 band, float full = 0.6f, bool ladder = true)
    {
        var skin = Plates(colour, radius * MathF.Tau / 6, 560, (x, z, radius));
        r.Add(Tex.Plain(IronDark), PRound.Of(V(x, y, z), radius + 40, 90, radius + 24));
        r.Add(skin, PRound.Of(V(x, y + 90, z), radius, tall - 90));
        foreach (var k in new[] { 0.16f, 0.9f }) r.Add(Tex.Plain(Iron), PRound.Of(V(x, y + tall * k, z), radius + 20, 56));
        r.Add(Tex.Plain(band), PRound.Of(V(x, y + tall * 0.66f, z), radius + 7, 150));
        r.Add(Brushed(colour * 1.12f), PBall.Of(V(x, y + tall, z), V(radius * 0.985f, radius * 0.42f, radius * 0.985f)));
        r.Add(Tex.Plain(Iron), PRound.Of(V(x, y + tall + radius * 0.30f, z), radius * 0.34f, radius * 0.22f));
        r.Add(Tex.Plain(Iron * 1.3f), PRound.Of(V(x, y + tall + radius * 0.52f, z), radius * 0.40f, 34));
        // (the sight glass, down its front: how full it is, lit from behind)
        var (sin, cos) = MathF.SinCos(MathF.PI * 0.30f);
        var g = V(x + radius * cos, 0, z + radius * sin);
        float g0 = y + tall * 0.24f, g1 = y + tall * 0.60f;
        r.Add(Tex.Plain(Deep), PRound.Of(g + V(0, g0 - 40, 0), 58, g1 - g0 + 80));
        r.Glow((p, n) => p.Y < g0 + (g1 - g0) * full ? new(90, 200, 150) : new(60, 70, 74), 0.85f, PRound.Of(g + V(16, g0, 16), 50, g1 - g0));
        if (!ladder) return;
        // (the ladder, up its side towards the camera's right)
        var l = V(x + radius * 1.04f, 0, z - radius * 0.18f);
        foreach (var k in new[] { -1, 1 }) r.Add(Tex.Plain(Tan * 0.9f), PRound.Of(l + V(20, y + 60, k * 90), 14, tall + 60));
        for (var k = 0; k * 130 < tall - 80; k++) r.Add(Tex.Plain(Tan * 0.75f), PRound.Along(l + V(20, y + 140 + k * 130, -90), l + V(20, y + 140 + k * 130, 90), 10));
    }

    // ---- a beam pump's engine: a bed, a cylinder lying along z, its bright head, a flywheel in a guard at its side, an air dome, a small dial
    public static void Pump(RefineryRoom r, float x, float z, float y, Vector3 colour)
    {
        r.Add(Plates(IronDark, 512, 200), PBox.Of(x - 540, y, z - 700, x + 500, y + 150, z + 700, 16));
        foreach (var k in new[] { -1, 1 }) r.Add(Tex.Plain(Iron), PBox.Of(x - 330, y + 150, z + k * 380 - 90, x + 330, y + 420, z + k * 380 + 90, 16));
        r.Add(Plates(colour, 400, 400), PRound.Along(V(x, y + 560, z - 640), V(x, y + 560, z + 520), 330));
        foreach (var k in new[] { -420f, 0, 420 }) r.Add(Tex.Plain(Iron), PRound.Along(V(x, y + 560, z + k - 30), V(x, y + 560, z + k + 30), 358));
        r.Add(Brushed(Brass), PRound.Along(V(x, y + 560, z + 520), V(x, y + 560, z + 600), 290, 230));
        r.Add(Tex.Plain(Iron), PRound.Along(V(x, y + 560, z + 600), V(x, y + 560, z + 640), 110));
        for (var k = 0; k < 8; k++)
        {
            var (s, c) = MathF.SinCos(k * MathF.Tau / 8 + 0.2f);
            r.Add(Tex.Plain(Iron * 1.5f), PBall.Of(V(x + c * 200, y + 560 + s * 200, z + 590), 26));
        }
        // the air dome on its back
        r.Add(Tex.Plain(Iron), PRound.Of(V(x - 60, y + 860, z - 260), 150, 60));
        r.Add(Brushed(Copper), PRound.Of(V(x - 60, y + 900, z - 260), 128, 220));
        r.Add(Brushed(Copper * 1.1f), PBall.Of(V(x - 60, y + 1120, z - 260), V(128, 110, 128)));
        // the little dial on its shoulder
        r.Add(Brushed(Brass), PRound.Of(V(x + 40, y + 850, z + 240), 24, 160));
        r.Add(Brushed(Brass), PRound.Along(V(x + 40, y + 1080, z + 200), V(x + 40, y + 1080, z + 262), 104));
        r.Glow(Tex.Plain(Bone), 0.75f, PRound.Along(V(x + 40, y + 1080, z + 262), V(x + 40, y + 1080, z + 268), 84));
        r.Add(Tex.Plain(Black), PBox.At(V(x + 60, y + 1100, z + 270), V(12, 74, 8), 0).Turn(0, 0, -0.7f));
    }

    // ---- a great dial on a wall that looks south: brass round a white face, `marks` marks from the left over the top to the right, those
    // from `bad` on red
    public static void Dial(RefineryRoom r, float x, float y, float z, float radius, int marks, int bad)
    {
        r.OnWall(() =>
        {
            r.Add(Brushed(Brass), PRound.Along(V(x, y, z), V(x, y, z + 60), radius));
            r.Add(Brushed(Brass * 0.75f), PRound.Along(V(x, y, z + 60), V(x, y, z + 72), radius * 0.93f));
            r.Glow((p, n) =>
            {
                float dx = p.X - x, dy = p.Y - y, d = MathF.Sqrt(dx * dx + dy * dy) / radius;
                var a = MathF.Atan2(dx, dy) / MathF.PI * 180;   // 0 up, + to the right
                if (d > 0.62f && d < 0.84f)
                    for (var k = 0; k < marks; k++)
                        if (MathF.Abs(a - DialAngle(k, marks)) < 13) return k >= bad ? Red * 1.15f : new(60, 150, 70);
                return d < 0.10f ? Black : Bone;
            }, 0.8f, PRound.Along(V(x, y, z + 72), V(x, y, z + 78), radius * 0.86f));
            for (var k = 0; k < 10; k++)
            {
                var (s, c) = MathF.SinCos(k * MathF.Tau / 10);
                r.Add(Tex.Plain(Iron * 1.4f), PBall.Of(V(x + s * radius * 0.965f, y + c * radius * 0.965f, z + 62), radius * 0.045f + 6));
            }
        });
    }
    // where a dial's mark k is, in degrees clockwise from straight up
    public static float DialAngle(int k, int marks) => marks == 1 ? 0 : -100 + 200f * k / (marks - 1);

    // ---- a floor nozzle in its grating: where a jet comes up (x, z its middle). All of it flush: what stands proud of a floor stops
    // whoever walks there
    public static void Nozzle(RefineryRoom r, float x, float z, float y, float half = 210)
    {
        r.OnFloor(() =>
        {
            r.Add(Tex.Plain(Iron * 1.2f), PBox.Of(x - half - 26, y, z - half - 26, x + half + 26, y + 3, z + half + 26, 0));
            r.Add(Grate(Iron), PBox.Of(x - half, y + 3, z - half, x + half, y + 4, z + half, 0));
            r.Add((p, n) =>
            {
                float dx = p.X - x, dz = p.Z - z, d = MathF.Sqrt(dx * dx + dz * dz);
                // (a copper bell set in it: its rim lit from the south, its throat dark)
                return d < 38 ? Black : Copper * (d < 52 ? 0.55f : 0.85f + 0.45f * dz / 82);
            }, PRound.Of(V(x, y + 4, z), 82, 2));
        });
    }

    // ---- drums of the refinery's standing about: rolled rims, two hoops, a painted band
    public static void Keg(RefineryRoom r, float x, float z, float y, Vector3 colour, Vector3 band, float radius = 172, float tall = 466)
    {
        var skin = Brushed(colour);
        r.Add(skin, PRound.Of(V(x, y, z), radius, tall));
        r.Add(Tex.Plain(band), PRound.Of(V(x, y + tall * 0.40f, z), radius + 3, tall * 0.24f));
        foreach (var k in new[] { 0.03f, 0.34f, 0.68f, 0.97f }) r.Add(Brushed(colour * 1.25f), PRound.Of(V(x, y + tall * k - 12, z), radius + 13, 24));
        r.Add(Tex.Plain(colour * 0.6f), PRound.Of(V(x, y + tall, z), radius - 14, 4));
        r.Add(Tex.Plain(Brass), PRound.Of(V(x + radius * 0.45f, y + tall, z + radius * 0.3f), 28, 22));
    }
    // a crate with battens, its lid proud of it
    public static void Crate(RefineryRoom r, float x, float y, float z, float w, float h, float d, Vector3? wood = null)
    {
        var c = wood ?? Wood;
        r.Add(Planks(c), PBox.Of(x, y, z, x + w, y + h, z + d, 8));
        foreach (var k in new[] { 0.06f, 0.82f }) r.Add(Tex.Plain(c * 0.66f), PBox.Of(x - 10, y + h * k, z - 10, x + w + 10, y + h * (k + 0.13f), z + d + 10, 6));
        foreach (var a in new[] { 0f, 1 }) r.Add(Tex.Plain(c * 0.72f), PBox.Of(x + a * w - 34 + (0.5f - a) * 60, y, z + d - 4, x + a * w + 34 + (0.5f - a) * 60, y + h, z + d + 12, 5));
    }
    // a line painted on the floor through the points (x and z in units): which way people go
    public static void Way(RefineryRoom r, float y, float wide, Vector3 colour, params (float X, float Z)[] at)
    {
        for (var i = 1; i < at.Length; i++)
        {
            float x0 = MathF.Min(at[i - 1].X, at[i].X) - wide / 2, x1 = MathF.Max(at[i - 1].X, at[i].X) + wide / 2, z0 = MathF.Min(at[i - 1].Z, at[i].Z) - wide / 2, z1 = MathF.Max(at[i - 1].Z, at[i].Z) + wide / 2;
            Paint(r, x0, x1, z0, z1, y, colour);
        }
    }

    // ---- a boiler lying along z in its brick setting, its front to the south at `z1`: hoops, a bolted front with its fire door ajar (the
    // fire's light on what is before it), a sight glass and a dial, a copper dome and its stop valve, a stack at the back
    public static void Boiler(RefineryRoom r, float x, float z0, float z1, float y, Vector3 colour, float stack)
    {
        const float R = 455;
        float up = y + 600, c = up + R * 0.72f;
        r.Add(Brick, PBox.Of(x - 490, y, z0, x + 490, up, z1 - 40, 14));
        r.Add(Tex.Plain(IronDark), PBox.Of(x - 500, up - 46, z0 - 6, x + 500, up, z1 - 30, 8));
        // (the ash door under the fire: an arch of embers)
        r.Glow((p, n) => Fire * (0.45f + 0.75f * Tex.Noise(p, 60)), 1.0f, PBox.Of(x - 210, y + 90, z1 - 60, x + 210, y + 330, z1 - 34, 0));
        for (var k = -3; k <= 3; k++) r.Add(Tex.Plain(Black), PBox.Of(x + k * 64 - 12, y + 80, z1 - 36, x + k * 64 + 12, y + 340, z1 - 22, 4));
        r.Add(Tex.Plain(Iron), PBox.Of(x - 250, y + 330, z1 - 42, x + 250, y + 384, z1 - 16, 8)); r.Add(Tex.Plain(Iron), PBox.Of(x - 250, y + 50, z1 - 42, x + 250, y + 92, z1 - 16, 8));
        // the barrel, its hoops
        r.Add(Plates(colour, R * MathF.Tau / 8, 620, null), PRound.Along(V(x, c, z0), V(x, c, z1 - 90), R));
        for (var k = 0; k < 5; k++) { var z = z0 + 120 + (z1 - z0 - 420) * k / 4f; r.Add(Tex.Plain(Iron), PRound.Along(V(x, c, z), V(x, c, z + 64), R + 18)); }
        // the front: a flanged plate, bolts round it, the fire door in its frame, open a hand
        r.Add(Tex.Plain(Iron), PRound.Along(V(x, c, z1 - 130), V(x, c, z1 - 60), R + 34));
        r.Add(Brushed(colour * 0.85f), PRound.Along(V(x, c, z1 - 60), V(x, c, z1 - 44), R - 26));
        for (var k = 0; k < 14; k++) { var (s, co) = MathF.SinCos(k * MathF.Tau / 14); r.Add(Tex.Plain(Iron * 1.5f), PBall.Of(V(x + co * (R + 4), c + s * (R + 4), z1 - 58), 22)); }
        var d = c - 60;
        r.Add(Tex.Plain(IronDark), PRound.Along(V(x, d, z1 - 44), V(x, d, z1 - 20), 236));
        r.Glow((p, n) => Tex.Mix(new(255, 236, 150), Fire * 0.8f, MathF.Sqrt((p.X - x) * (p.X - x) + (p.Y - d + 60) * (p.Y - d + 60)) / 210 + 0.3f * Tex.Noise(p, 50) - 0.15f), 1.15f, PRound.Along(V(x, d, z1 - 20), V(x, d, z1 - 16), 196));
        r.Add(Tex.Plain(Iron), new[] { (Prim)PRound.Along(V(x - 96, d, z1 - 14), V(x - 96, d, z1 + 14), 200), PHalf.Of(V(x - 50, d, z1), Vector3.UnitX) });
        r.Add(Brushed(Brass), PRound.Along(V(x - 250, d, z1 + 14), V(x - 90, d, z1 + 14), 16));
        r.Lamps.Add(new BrickBake.PointLamp(V(x + 60, d - 60, z1 + 330), new Vector3(1.25f, 0.62f, 0.2f), 1500));
        // the dial and the glass over it
        r.Add(Brushed(Brass), PRound.Along(V(x + 150, c + 268, z1 - 44), V(x + 150, c + 268, z1 - 4), 92));
        r.Glow(Tex.Plain(Bone), 0.8f, PRound.Along(V(x + 150, c + 268, z1 - 4), V(x + 150, c + 268, z1), 72));
        r.Add(Tex.Plain(Red), PBox.At(V(x + 168, c + 284, z1 + 3), V(12, 64, 6), 0).Turn(0, 0, -0.8f));
        r.Add(Brushed(Brass), PRound.Of(V(x - 160, c + 190, z1 - 20), 26, 200)); r.Glow(Tex.Plain(new(120, 220, 230)), 0.8f, PRound.Of(V(x - 160, c + 216, z1 - 8), 24, 130));
        // the dome, its stop valve, the stack
        r.Add(Tex.Plain(Iron), PRound.Of(V(x, c + R - 40, z0 + (z1 - z0) * 0.46f), 236, 74));
        r.Add(Brushed(Copper), PRound.Of(V(x, c + R, z0 + (z1 - z0) * 0.46f), 200, 230)); r.Add(Brushed(Copper * 1.1f), PBall.Of(V(x, c + R + 230, z0 + (z1 - z0) * 0.46f), V(200, 130, 200)));
        r.Add(Plates(IronDark, 300, 420, (x, z0 + 240, 170)), PRound.Of(V(x, c + R * 0.8f, z0 + 240), 170, stack - c - R * 0.8f));
        foreach (var k in new[] { 0.35f, 0.99f }) r.Add(Tex.Plain(Iron), PRound.Of(V(x, c + R * 0.8f + (stack - c - R * 0.8f) * k - 40, z0 + 240), 200, 56));
        r.Add(Tex.Plain(Black), PRound.Of(V(x, stack + 16, z0 + 240), 140, 3));
    }
    // where a boiler's dome's head is
    public static float DomeTop(float y) => y + 600 + 455 * 1.72f + 340;

    // a clockwork egg: a brass shell in two halves, its key; `open`: its top off, the cogs in it
    public static void Egg(RefineryRoom r, Vector3 at, bool open, Vector3 shell, float size = 78)
    {
        if (!open)
        {
            r.Add(Brushed(shell), PBall.Of(at + V(0, size, 0), V(size * 0.8f, size, size * 0.8f)));
            r.Add(Tex.Plain(shell * 0.55f), PRound.Of(at + V(0, size - 6, 0), size * 0.82f, 12));
            return;
        }
        r.Add(Brushed(shell), new[] { (Prim)PBall.Of(at + V(0, size, 0), V(size * 0.8f, size, size * 0.8f)), PHalf.Of(at + V(0, size, 0), Vector3.UnitY) });
        r.Add((p, n) => Brass * (0.5f + 0.7f * Tex.Noise(p, 22)), PRound.Of(at + V(0, size - 4, 0), size * 0.7f, 12));
        r.Add(Brushed(Brass * 1.1f), PRound.Of(at + V(12, size + 6, 6), size * 0.34f, 12));
    }
    // a toothed wheel lying flat
    public static void Cog(RefineryRoom r, Vector3 at, float radius, Vector3 colour)
    {
        r.Add(Brushed(colour), PRound.Of(at, radius, 14));
        for (var k = 0; k < 8; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 8); r.Add(Tex.Plain(colour), PBox.At(at + V(c * radius, 7, s * radius), V(radius * 0.36f, 14, radius * 0.36f), 3).Turn(-k * MathF.Tau / 8)); }
        r.Add(Tex.Plain(Black), PRound.Of(at + V(0, 14, 0), radius * 0.28f, 2));
    }

    // ---- an open vat: riveted staves round it, three hoops, a rolled lip, gazogem in it, a paddle on its bridge over it
    public static void Vat(RefineryRoom r, float x, float z, float y, float radius, float tall, Vector3 colour, Vector3 a, Vector3 b, Vector3 film, bool bridge = true, float turn = 0.5f)
    {
        r.Cut(Plates(colour, radius * MathF.Tau / 9, tall + 40, (x, z, radius)), new Prim[] { PRound.Of(V(x, y, z), radius, tall) }, PRound.Of(V(x, y + tall * 0.3f, z), radius - 60, tall));
        foreach (var k in new[] { 0.04f, 0.46f }) r.Cut(Tex.Plain(Iron), new Prim[] { PRound.Of(V(x, y + tall * k, z), radius + 20, 54) }, PRound.Of(V(x, y, z), radius - 30, tall * 0.9f));
        r.Cut(Brushed(Iron * 1.35f), new Prim[] { PRound.Of(V(x, y + tall - 20, z), radius + 34, 60) }, PRound.Of(V(x, y + tall - 60, z), radius - 62, 200));
        r.Glow(Fuel(a, b, film), 0.42f, PRound.Of(V(x, y + tall * 0.3f, z), radius - 58, tall * 0.7f - 130));
        // (bubbles coming up in it)
        for (var k = 0; k < 9; k++)
        {
            float w = Tex.Rand(k, (int)x) * MathF.Tau, d = MathF.Sqrt(Tex.Rand(k, (int)z, 3)) * (radius - 190), s = 26 + 40 * Tex.Rand(k, 11);
            r.Glow(Tex.Plain(film * 0.9f), 0.35f, PBall.Of(V(x + d * MathF.Cos(w), y + tall - 130, z + d * MathF.Sin(w)), V(s, s * 0.7f, s)));
        }
        if (!bridge) return;
        var (sn, cs) = MathF.SinCos(turn);
        Vector3 u = V(cs, 0, sn), at = V(x, y + tall + 90, z);
        r.Add(Tex.Plain(Tan * 0.8f), PBox.At(at, V(radius * 2 + 60, 60, 150), 10).Turn(-turn));
        r.Add(Brushed(Brass), PRound.Of(at + V(0, -30, 0), 150, 90)); r.Add(Plates(Olive, 300, 300), PRound.Of(at + V(0, 60, 0), 118, 250)); r.Add(Tex.Plain(Iron), PRound.Of(at + V(0, 310, 0), 134, 34));
        r.Add(Tex.Plain(Iron), PRound.Of(V(x, y + tall * 0.4f, z), 34, tall * 0.7f));
        foreach (var k in new[] { -1, 1 }) r.Add(Tex.Plain(Iron), PBox.At(at + u * (k * (radius - 10)) + V(0, -60, 0), V(120, 120, 220), 10).Turn(-turn));
    }

    // ---- the cracking tower (the still): a riveted column fourteen layers tall on a brick firebox, its trays' rings, sight glasses lit from
    // inside, a copper head whose neck goes over into the condenser beside it, a ladder up it
    public static void Still(RefineryRoom r, float x, float z, float y, float tall, float cx, float cz, float ctall)
    {
        const float R = 640, B = 900;
        r.Add(Brick, PRound.Of(V(x, y, z), R + 96, B)); r.Add(Tex.Plain(IronDark), PRound.Of(V(x, y + B - 40, z), R + 120, 60));
        foreach (var w in new[] { 0.95f, 1.75f })
        {
            var (s, c) = MathF.SinCos(w); Vector3 n = V(c, 0, s), at = V(x, y + 330, z) + n * (R + 90);
            r.Glow((p, f) => Fire * (0.7f + 0.6f * Tex.Noise(p, 70)), 1.1f, PRound.Along(at, at + n * 14, 170)); r.Add(Tex.Plain(Iron), PRound.Along(at - n * 10, at + n * 6, 215));
            r.Lamps.Add(new BrickBake.PointLamp(at + n * 260, new Vector3(1.0f, 0.5f, 0.16f), 1200));
        }
        r.Add(Plates(Teal * 1.05f, R * MathF.Tau / 8, 640, (x, z, R)), PRound.Of(V(x, y + B, z), R, tall - B));
        var trays = 6;
        for (var k = 0; k <= trays; k++)
        {
            var h = y + B + (tall - B) * k / trays;
            r.Add(Tex.Plain(Iron), PRound.Of(V(x, h - 40, z), R + 40, 80));
            if (k < trays)
                foreach (var w in new[] { 1.05f }) { var (s, c) = MathF.SinCos(w); Vector3 n = V(c, 0, s), at = V(x, h + (tall - B) / trays * 0.5f, z) + n * (R - 6); r.Add(Brushed(Brass), PRound.Along(at, at + n * 34, 104)); r.Glow(Tex.Plain(k < 2 ? new(255, 176, 70) : k < 4 ? new(236, 214, 110) : new(150, 230, 190)), 0.95f, PRound.Along(at + n * 34, at + n * 40, 76)); }
        }
        // (a gallery round it at two thirds, its ladder)
        r.Add(Grate(Iron), PRound.Of(V(x, y + tall * 0.64f, z), R + 210, 34));
        for (var k = 0; k < 14; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 14); r.Add(Tex.Plain(Tan), PRound.Of(V(x + c * (R + 190), y + tall * 0.64f, z + s * (R + 190)), 14, 330)); }
        for (var k = 0; k < 28; k++) { float w0 = k * MathF.Tau / 28, w1 = (k + 1) * MathF.Tau / 28; foreach (var h in new[] { 170f, 330 }) r.Add(Tex.Plain(Black), PRound.Along(V(x + MathF.Cos(w0) * (R + 190), y + tall * 0.64f + h, z + MathF.Sin(w0) * (R + 190)), V(x + MathF.Cos(w1) * (R + 190), y + tall * 0.64f + h, z + MathF.Sin(w1) * (R + 190)), 10)); }
        { var (s, c) = MathF.SinCos(1.45f); Vector3 n = V(c, 0, s), t = V(-s, 0, c), at = V(x, 0, z) + n * (R + 70); foreach (var k in new[] { -1, 1 }) r.Add(Tex.Plain(Tan * 0.9f), PRound.Of(at + t * (k * 88) + V(0, y + B, 0), 14, tall * 0.64f - B + 300)); for (var k = 0; k * 130 < tall * 0.64f - B + 260; k++) r.Add(Tex.Plain(Tan * 0.75f), PRound.Along(at - t * 88 + V(0, y + B + 60 + k * 130, 0), at + t * 88 + V(0, y + B + 60 + k * 130, 0), 10)); }
        // its head and the neck over to the condenser, copper
        r.Add(Brushed(Copper), PRound.Of(V(x, y + tall, z), R - 20, 330, 250)); r.Add(Brushed(Brass), PRound.Of(V(x, y + tall + 320, z), 270, 50));
        Pipe(r, 170, Copper, false, false, V(x, y + tall + 330, z), V(x, y + tall + 640, z), V(cx, y + tall + 640, cz), V(cx, y + ctall, cz));
        r.Add(Plates(IronDark * 1.2f, 420, 420, (cx, cz, 420)), PRound.Of(V(cx, y, cz), 420, 420));
        r.Add(Brushed(Copper * 0.92f), PRound.Of(V(cx, y + 420, cz), 330, ctall - 420));
        for (var k = 0; k * 118 < ctall - 640; k++) r.Add(Brushed(k % 2 == 0 ? Copper * 1.12f : Copper * 0.8f), PRound.Of(V(cx, y + 500 + k * 118, cz), 392, 62));
        r.Add(Tex.Plain(Iron), PRound.Of(V(cx, y + ctall - 40, cz), 400, 70));
    }

    // ---- the organ: five brass pipes on a case, taller to shorter from the west, each with its mouth and lip; a swell pipe behind that
    // feeds them. Its case's front is at `z1`
    public static void Organ(RefineryRoom r, float[] at, float z, float z1, float y)
    {
        float x0 = at[0] - 420, x1 = at[^1] + 420;
        r.Add(Plates(IronDark * 1.25f, 640, 380), PBox.Of(x0, y, z - 330, x1, y + 380, z1, 16));
        r.Add(Tex.Plain(Iron), PBox.Of(x0 - 30, y + 360, z - 360, x1 + 30, y + 420, z1 + 24, 12)); r.Add(Tex.Plain(Iron), PBox.Of(x0 - 30, y, z - 360, x1 + 30, y + 56, z1 + 24, 12));
        foreach (var h in new[] { 86f, 326 }) r.Add(Brushed(Brass), PBox.Of(x0 + 30, y + h, z1 - 4, x1 - 30, y + h + 22, z1 + 14, 4));
        for (var k = 0; k <= at.Length; k++) { var px = k == at.Length ? x1 - 60 : k == 0 ? x0 + 60 : (at[k - 1] + at[k]) / 2; r.Add(Tex.Plain(Iron * 1.2f), PBox.Of(px - 30, y + 56, z1 - 4, px + 30, y + 360, z1 + 18, 8)); }
        Pipe(r, 96, Red, true, true, V(x0 - 60, y + 560, z - 250), V(x1 + 60, y + 560, z - 250));
        for (var k = 0; k < at.Length; k++)
        {
            float x = at[k], tall = 1560 - k * 170, b = y + 420;
            r.Add(Brushed(Brass * 0.85f), PRound.Of(V(x, b, z), 96, 190, 172));                                    // (its foot, a cone up to it)
            r.Add(Tex.Plain(Brass * 0.6f), PRound.Of(V(x, b + 180, z), 186, 40));
            r.Cut(Brushed(Brass * 1.06f), new Prim[] { PRound.Of(V(x, b + 200, z), 172, tall - 200) }, PRound.Of(V(x, b + tall - 240, z), 142, 400), PBox.Of(x - 96, b + 236, z + 90, x + 96, b + 356, z + 260, 0));
            r.Add(Tex.Plain(Black), PRound.Of(V(x, b + 210, z), 138, 160));                                         // (the mouth's dark)
            r.Add(Brushed(Copper), PBox.At(V(x, b + 372, z + 156), V(210, 40, 60), 8)); r.Add(Brushed(Copper), PBox.At(V(x, b + 226, z + 156), V(210, 26, 60), 8));
            r.Add(Tex.Plain(Copper * 0.8f), PRound.Of(V(x, b + tall - 40, z), 186, 40));
            r.Cut(Brushed(Brass), new Prim[] { PRound.Of(V(x, b + tall - 6, z), 190, 34) }, PRound.Of(V(x, b + tall - 60, z), 140, 200));
        }
    }

    // ---- the still operator's board on a wall that looks south: a steel panel, five dials, rows of lamps, a run of small levers, a lamp over it
    public static void Board(RefineryRoom r, float x0, float x1, float y, float z)
    {
        r.OnWall(() =>
        {
            r.Add(Tex.Plain(Iron * 1.25f), PBox.Of(x0 - 30, y - 30, z, x1 + 30, y + 930, z + 30, 12)); r.Add(Brushed(IronDark * 1.4f), PBox.Of(x0, y, z, x1, y + 900, z + 44, 8));
            for (var k = 0; k < 5; k++)
            {
                float x = x0 + (x1 - x0) * (k + 0.5f) / 5, a = -1.4f + 2.6f * Tex.Rand(k, 41);
                r.Add(Brushed(Brass), PRound.Along(V(x, y + 660, z + 40), V(x, y + 660, z + 64), 150)); r.Glow(Tex.Plain(Bone), 0.8f, PRound.Along(V(x, y + 660, z + 64), V(x, y + 660, z + 68), 124));
                r.Add(Tex.Plain(Red), PBox.At(V(x + MathF.Sin(a) * 44, y + 660 + MathF.Cos(a) * 44, z + 70), V(16, 104, 6), 0).Turn(0, 0, -a));
                for (var c = 0; c < 3; c++) r.Glow(Tex.Plain((k * 3 + c * 5) % 7 is 0 or 3 ? new(255, 90, 60) : (k + c) % 3 == 0 ? new(255, 200, 80) : new(120, 230, 130)), 1.0f, PBall.Of(V(x - 96 + c * 96, y + 400, z + 48), V(28, 28, 16)));
                r.Add(Tex.Plain(Black), PBox.Of(x - 60, y + 120, z + 40, x + 60, y + 300, z + 48, 6)); r.Add(Brushed(Brass), PRound.Along(V(x, y + 210, z + 44), V(x, y + 210 + (k % 2 == 0 ? 60 : -60), z + 96), 14)); r.Add(Tex.Plain(Red), PBall.Of(V(x, y + 210 + (k % 2 == 0 ? 66 : -66), z + 100), 26));
            }
        });
    }

    // ---- a smooth pipe along x with arrows painted on its side: the way its steam runs, from x0 to x1
    public static void ArrowPipe(RefineryRoom r, float radius, float x0, float x1, float y, float z, Vector3 colour, Vector3 ink)
    {
        var way = MathF.Sign(x1 - x0);
        r.Add((p, n) =>
        {
            // (round the pipe from its front's middle, tipped up to the eye)
            float round = (MathF.Atan2(p.Y - y, p.Z - z) - 0.55f) * radius, t = (p.X - x0) * way, u = t - MathF.Floor(t / 720) * 720 - 170, v = MathF.Abs(round);
            var on = u is > 0 and < 250 && v < 17 || u is >= 210 and < 330 && v < 58 * (330 - u) / 120;
            return on ? ink : colour * (0.9f + 0.16f * Tex.Noise(p, 60));
        }, PRound.Along(V(MathF.Min(x0, x1), y, z), V(MathF.Max(x0, x1), y, z), radius));
        for (var x = MathF.Min(x0, x1) + 1440; x < MathF.Max(x0, x1) - 200; x += 1440) r.Add(Tex.Plain(Iron), PRound.Along(V(x - 22, y, z), V(x + 22, y, z), radius + 26));
    }

    // ---- a gantry over the floor, two legs each end and a beam along x, a chain block's loop of chain hanging from it (what it lifts is a body)
    public static void Gantry(RefineryRoom r, float x, float z, float y, float half, float tall, float low)
    {
        foreach (var k in new[] { -1, 1 })
        {
            foreach (var t in new[] { -1, 1 }) { r.Add(Plates(Yellow * 0.85f, 400, 400), PRound.Along(V(x + k * half, y, z + t * 420), V(x + k * half, y + tall, z + t * 60), 52)); r.Add(Tex.Plain(Iron), PBox.At(V(x + k * half, y + 26, z + t * 420), V(230, 52, 230), 12)); }
            r.Add(Tex.Plain(Yellow * 0.7f), PRound.Along(V(x + k * half, y + tall * 0.42f, z - 270), V(x + k * half, y + tall * 0.42f, z + 270), 34));
        }
        foreach (var h in new[] { 0f, 170 }) r.Add(Tex.Plain(Yellow * 0.9f), PBox.Of(x - half - 160, y + tall + h, z - 90, x + half + 160, y + tall + h + 40, z + 90, 8));
        r.Add(Plates(Yellow * 0.75f, 500, 400), PBox.Of(x - half - 160, y + tall + 30, z - 22, x + half + 160, y + tall + 180, z + 22, 4));
        foreach (var k in new[] { -1, 1 }) for (var c = 0; low + c * 74 < y + tall - 40; c++) r.Add(Tex.Plain(Iron * 0.8f), PBox.At(V(x + k * 44, low + c * 74, z), (c & 1) == 0 ? V(34, 66, 14) : V(14, 66, 34), 5));
        r.Add(Tex.Plain(Red), PBox.At(V(x, y + tall - 70, z), V(330, 220, 220), 26));
    }
}

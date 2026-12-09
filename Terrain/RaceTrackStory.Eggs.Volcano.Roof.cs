using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Volcano's piece of cave roof, modelled (2026-12-09, the quality sweep: two boards with a black or red strip between them, boxes
// under them for lumps, a flat red sheet floating over them, and the statue's toes two unlit boxes with the engine's spheres for tips).
// It hangs high over the road and is seen from under it and from the road the cars come along, where the light of the scene never falls:
// a face that looks down is drawn in its colour's first shade. So every face is painted for the light that would reach it there -- the
// lava's, from below and from the cars' side -- by the way it looks; the scene's own light adds what little it can.
internal static partial class RaceTrackStory
{
    // The roof's piece (units: its middle at the actor's place, y up, the road's way +z): two slabs of rock either side of a crack across
    // the road (along x) -- their undersides rough, lumps and hollows in facets, stalactites hanging from them, their edges broken and
    // wandering, the crack's too (never narrower than it was) -- the crack black, or -- `risen` -- glowing red, its walls lit red, a vault
    // of red light over it (the lava-lit sky round the statue, brightest in its crown), and two great grey stone toes side by side hanging
    // down through it: carved stone, squarish and round-cornered, a crease at the joint, a round tip, a nail standing off each tip's
    // front, towards the cars coming. As long, wide and high as it was.
    internal static Body RoofLook(byte[] header, bool risen) => Roof(header, risen);
    private static Body Roof(byte[] header, bool risen)
    {
        var m = new CarMesh(risen ? "the cave's roof, the statue's toes" : "the cave's roof", new[] { -1 }) { Limit = 1100 };
        const float W = 9000, D = 7000, T = 1100, Gap = 1400;
        const int NX = 10, NZ = 3;
        Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
        var toLight = Vector3.Normalize(new Vector3(0.3f, -1f, -0.75f));
        float Lit(Vector3 n) => Math.Clamp(Vector3.Dot(n, toLight) * 0.6f + 0.4f, 0, 1);
        int Rock(Vector3 n) => RoofRock + 1 + (int)MathF.Round(6 * Lit(n));
        int Top(Vector3 n) => RoofRock + 2;
        int Wall(Vector3 n) => risen ? GlowRed - 6 + (int)MathF.Round(4 * Lit(n)) : RoofRock + (Lit(n) > 0.6f ? 1 : 0);
        int Stone(Vector3 n) => ToeStone + 5 + (int)MathF.Round(5 * Lit(n));
        int Nail(Vector3 n) => ToeStone + 10 + (int)MathF.Round(3 * Lit(n));
        // (a number from 0 to 1 for a place: the same every build)
        static float H(int i, int j, int k)
        {
            var h = unchecked((uint)(i * 374761393 + j * 668265263 + k * 1274126177 + 12345));
            h = unchecked((h ^ (h >> 13)) * 1103515245u);
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
        // a face painted by the way it looks: `outward` a direction it looks along, more or less
        void Face(Func<Vector3, int> paint, Vector3 outward, params int[] hs)
        {
            var p = hs.Select(m.At).ToArray();
            var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
            if (n.LengthSquared() < 1e-3f) return;
            n = Vector3.Normalize(n);
            if (Vector3.Dot(n, outward) < 0) n = -n;
            var centre = p.Aggregate(Vector3.Zero, (s, v) => s + v) / p.Length;
            m.In(hs, paint(n), centre + n * 1000);
        }
        // (the same, `inside` a point behind it)
        void Out(Func<Vector3, int> paint, Vector3 inside, params int[] hs)
        {
            var centre = hs.Select(m.At).Aggregate(Vector3.Zero, (s, v) => s + v) / hs.Length;
            Face(paint, centre - inside, hs);
        }

        // the two slabs
        foreach (var side in new[] { -1, 1 })
        {
            var seed = side < 0 ? 0 : 50;
            var under = new int[NX + 1, NZ + 1];
            var over = new int[NX + 1, NZ + 1];
            m.Light = 0.5f;
            for (var i = 0; i <= NX; i++)
                for (var j = 0; j <= NZ; j++)
                {
                    bool endX = i == 0 || i == NX, crack = j == 0, outer = j == NZ;
                    var t = (float)j / NZ;
                    var x = -W / 2 + W * i / NX + (endX ? 0 : (H(i, j, seed) - 0.5f) * 420);
                    // (the crack's edge wanders outwards only: the toes fill its old width; the outer edge inwards only)
                    var z0 = Gap / 2 + H(i, 0, seed + 1) * 330;
                    var z1 = D / 2 - H(i, NZ, seed + 2) * 380 - (endX ? 260 : 0);
                    var z = z0 + (z1 - z0) * t + (crack || outer ? 0 : (H(i, j, seed + 3) - 0.5f) * 320);
                    var y = endX || outer ? 90 + H(i, j, seed + 4) * 220 : crack ? 10 + H(i, j, seed + 4) * 150 : -MathF.Pow(H(i, j, seed + 4), 1.5f) * 560;
                    under[i, j] = m.P(0, new Vector3(x, y, side * z));
                    // (the top drawn in from the edges)
                    var zt = z0 + 200 + (z1 - 330 - z0 - 200) * t;
                    var xt = x + (i == 0 ? 320 : i == NX ? -320 : 0);
                    var yt = endX || outer || crack ? T - 130 - H(i, j, seed + 5) * 150 : T - H(i, j, seed + 5) * 70;
                    over[i, j] = m.P(0, new Vector3(xt, yt, side * zt));
                }
            for (var i = 0; i < NX; i++)
                for (var j = 0; j < NZ; j++)
                {
                    int a = under[i, j], b = under[i + 1, j], c = under[i + 1, j + 1], d = under[i, j + 1];
                    if ((i + j) % 2 == 0) { Face(Rock, -Y, a, b, c); Face(Rock, -Y, a, c, d); } else { Face(Rock, -Y, a, b, d); Face(Rock, -Y, b, c, d); }
                    (a, b, c, d) = (over[i, j], over[i + 1, j], over[i + 1, j + 1], over[i, j + 1]);
                    if ((i + j) % 2 == 0) { Face(Top, Y, a, b, c); Face(Top, Y, a, c, d); } else { Face(Top, Y, a, b, d); Face(Top, Y, b, c, d); }
                }
            for (var i = 0; i < NX; i++)
            {
                Face(Wall, -Z * side, under[i, 0], under[i + 1, 0], over[i + 1, 0], over[i, 0]);
                Face(Rock, Z * side, under[i, NZ], under[i + 1, NZ], over[i + 1, NZ], over[i, NZ]);
            }
            for (var j = 0; j < NZ; j++)
            {
                Face(Rock, -X, under[0, j], under[0, j + 1], over[0, j + 1], over[0, j]);
                Face(Rock, X, under[NX, j], under[NX, j + 1], over[NX, j + 1], over[NX, j]);
            }
        }
        // stalactites under them, clear of the crack: each a crooked cone in two stretches, its root up in the rock
        foreach (var (sx, sz, len, r) in new[] { (-3300f, -2300f, 820f, 360f), (-1700f, 2500f, 640f, 290f), (2500f, -2100f, 760f, 340f), (3400f, 2300f, 880f, 380f),
                     (-500f, -2900f, 560f, 260f), (1300f, 2800f, 600f, 280f), (-3700f, 1800f, 500f, 240f), (700f, -1700f, 430f, 220f), (-2300f, -1500f, 480f, 230f) })
        {
            const int N = 6;
            const float Root = 120;
            var phase = H((int)sx, (int)sz, 9) * MathF.Tau;
            var lean = new Vector3((H((int)sx, 1, 5) - 0.5f) * r * 0.5f, 0, (H((int)sz, 2, 5) - 0.5f) * r * 0.5f);
            int[] Ring(float y, float rad, Vector3 off) => Enumerable.Range(0, N).Select(k =>
            {
                var a = phase + k * MathF.Tau / N;
                return m.P(0, new Vector3(sx + MathF.Cos(a) * rad * (0.85f + 0.3f * H(k, (int)sx, 7)), y, sz + MathF.Sin(a) * rad * (0.85f + 0.3f * H(k, (int)sz, 8))) + off);
            }).ToArray();
            var root = Ring(Root, r, Vector3.Zero);
            var waist = Ring(Root - len * 0.45f, r * 0.5f, lean * 0.5f);
            var tip = m.P(0, new Vector3(sx, Root - len, sz) + lean);
            var axis = new Vector3(sx, Root - len * 0.4f, sz);
            for (var k = 0; k < N; k++)
            {
                Out(Rock, axis, root[k], root[(k + 1) % N], waist[(k + 1) % N], waist[k]);
                Out(Rock, axis, waist[k], waist[(k + 1) % N], tip);
            }
        }
        // the crack: darkness in it, or the glow -- brightest where the toes come through
        float py = T * 0.6f, pz = Gap / 2 + 520;
        void Strip(float x0, float x1, int colour) =>
            m.Flat(0, colour, new Vector3(x0, py, -pz), new Vector3(x1, py, -pz), new Vector3(x1, py, pz), new Vector3(x0, py, pz));
        if (!risen)
        {
            Strip(-W / 2 + 250, W / 2 - 250, CrackBlack);
            return m.ToBody(header);
        }
        Strip(-W / 2 + 250, -2700, GlowRed - 2);
        Strip(-2700, -1500, GlowRed);
        Strip(-1500, 1500, GlowCore + 1);
        Strip(1500, 2700, GlowRed);
        Strip(2700, W / 2 - 250, GlowRed - 2);
        // the red light over the roof: a vault of it, seen from under and from far along the road, dark at its rim, bright in its crown
        {
            const int N = 14;
            int[] Ring(float rx, float rz, float y) => Enumerable.Range(0, N).Select(k => { var a = (k + 0.5f) * MathF.Tau / N; return m.P(0, new Vector3(MathF.Cos(a) * rx, y, MathF.Sin(a) * rz)); }).ToArray();
            var rings = new[] { Ring(W / 2, D / 2, T + 1500), Ring(3500, 2750, T + 2100), Ring(2000, 1600, T + 2420) };
            var crown = m.P(0, new Vector3(0, T + 2500, 0));
            var below = new Vector3(0, T, 0);
            var reds = new[] { GlowRed - 5, GlowRed - 2, GlowRed };
            for (var k = 0; k < N; k++)
            {
                for (var i = 0; i + 1 < rings.Length; i++)
                    m.In(new[] { rings[i][k], rings[i][(k + 1) % N], rings[i + 1][(k + 1) % N], rings[i + 1][k] }, reds[i], below, unlit: true);
                m.In(new[] { rings[^1][k], rings[^1][(k + 1) % N], crown }, GlowCore, below, unlit: true);
            }
        }
        // the toes: the big toe and the next, side by side, from over the roof down through the crack
        foreach (var (tx, half, low) in new[] { (-650f, 600f, -900f), (650f, 470f, -600f) })
        {
            m.Light = 0.3f;
            const int N = 12;
            const float P = 3.2f;
            var hz = MathF.Min((Gap - 160) / 2, half * 1.04f);
            Vector3 Surf(float a, float y, float s)
            {
                float c = MathF.Cos(a), sn = MathF.Sin(a);
                return new Vector3(tx + half * s * MathF.Sign(c) * MathF.Pow(MathF.Abs(c), 2 / P), y, hz * s * MathF.Sign(sn) * MathF.Pow(MathF.Abs(sn), 2 / P));
            }
            // (down the toe: the crease of its joint, the pad's swell, then the tip rounded under)
            var rings = new List<(float Y, float S)> { (T + 900, 1), (low + 760, 1), (low + 690, 0.95f), (low + 600, 1.03f), (low + 300, 1.04f), (low, 1) };
            foreach (var deg in new[] { 28f, 54f, 75f }) { var t = deg * MathF.PI / 180; rings.Add((low - half * MathF.Sin(t), MathF.Cos(t))); }
            var loops = rings.Select(r => Enumerable.Range(0, N).Select(k => m.P(0, Surf((k + 0.5f) * MathF.Tau / N, r.Y, r.S))).ToArray()).ToArray();
            for (var i = 0; i + 1 < loops.Length; i++)
                for (var k = 0; k < N; k++)
                    Out(Stone, new Vector3(tx, (rings[i].Y + rings[i + 1].Y) / 2, 0), loops[i][k], loops[i][(k + 1) % N], loops[i + 1][(k + 1) % N], loops[i + 1][k]);
            var tip = m.P(0, new Vector3(tx, low - half, 0));
            var cap = m.P(0, new Vector3(tx, T + 900, 0));
            for (var k = 0; k < N; k++)
            {
                Out(Stone, new Vector3(tx, low, 0), loops[^1][k], loops[^1][(k + 1) % N], tip);
                Face(Stone, Y, loops[0][k], loops[0][(k + 1) % N], cap);
            }
            // the nail: a plate standing off the tip's front (towards the cars: -z), following its round, a rim down to the stone round it
            float Scale(float y) => y >= low ? 1 : MathF.Sqrt(MathF.Max(0.01f, 1 - MathF.Pow((low - y) / half, 2)));
            float Front(float x, float y) { var s = Scale(y); return -hz * s * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Abs((x - tx) / (half * s)), P)), 1 / P); }
            var rows = new (float Y, float Wide)[] { (low + 430, 0.54f), (low + 150, 0.62f), (low - half * 0.2f, 0.62f), (low - half * 0.44f, 0.46f) };
            const int NU = 4;
            var nail = new int[rows.Length, NU + 1];
            var bed = new int[rows.Length, NU + 1];
            for (var r = 0; r < rows.Length; r++)
                for (var u = 0; u <= NU; u++)
                {
                    var (y, wide) = rows[r];
                    var x = tx + half * Scale(y) * wide * (2f * u / NU - 1);
                    nail[r, u] = m.P(0, new Vector3(x, y, Front(x, y) - 44));
                    if (r > 0 && r < rows.Length - 1 && u > 0 && u < NU) continue;
                    var by = y + (r == 0 ? 36 : r == rows.Length - 1 ? -36 : 0);
                    var bx = tx + (x - tx) * (u == 0 || u == NU ? 1.1f : 1);
                    bed[r, u] = m.P(0, new Vector3(bx, by, Front(bx, by) - 4));
                }
            var behind = new Vector3(tx, low, 300);
            for (var r = 0; r + 1 < rows.Length; r++)
                for (var u = 0; u < NU; u++)
                    Face(Nail, -Z, nail[r, u], nail[r, u + 1], nail[r + 1, u + 1], nail[r + 1, u]);
            for (var u = 0; u < NU; u++)
            {
                Out(Stone, behind, nail[0, u], nail[0, u + 1], bed[0, u + 1], bed[0, u]);
                Out(Stone, behind, nail[rows.Length - 1, u], nail[rows.Length - 1, u + 1], bed[rows.Length - 1, u + 1], bed[rows.Length - 1, u]);
            }
            for (var r = 0; r + 1 < rows.Length; r++)
            {
                Out(Stone, behind, nail[r, 0], nail[r + 1, 0], bed[r + 1, 0], bed[r, 0]);
                Out(Stone, behind, nail[r, NU], nail[r + 1, NU], bed[r + 1, NU], bed[r, NU]);
            }
        }
        return m.ToBody(header);
    }
}

using System.Numerics;
using LBAAssembler.Assets;
using LBAAssembler.Grids;

namespace LBAAssembler.Terrain;

// Island CX's secret arcade's carpet (A2, 2026-12-04): the hall's stone floor tiles laid over with an arcade carpet in the grid itself --
// bricks, not props, so nothing sorts wrong with Twinsen standing on it. Deep navy, busy with neon: four-point sparkles, ringed planets,
// LBA's own clover leaves and magic balls, zigzags and triangles, a scatter of confetti, and a violet and cyan border where it meets a
// wall, the platform or the lift's sill. One picture over the whole floor (Picture: 48 to a cell each way, U along the grid's x, V along
// its z), each cell its own brick (Lay): the floor's own brick with its top repainted from the picture, its sides as they were.
internal static class ArcadeCarpet
{
    public const int Cell = 48;
    // the picture's cells: the hall's west arm and the main hall, x 26-43, z 24-39 (ArcadeRoom's floor at layer 4)
    public const int X0 = 26, Z0 = 24, Wide = 18, Deep = 16;
    // the blocks laid: the main hall (x 34-43, z 24-39) and the west arm (x 26-33, z 32-39) -- a block's cells are numbered by a byte
    public static readonly (int X, int Z, int W, int D)[] Rects = { (34, 24, 10, 16), (26, 32, 8, 8) };
    // the floor's blocks in CX's library the carpet goes over: the 2 by 2 tile and the drains' grates
    private static readonly int[] FloorBlocks = { 7, 15, 90 };
    private const int Tile = 7;

    // (the palette's ramps: 12 the navy blues, 13 the violet greys, 10 the cyans, 15 the fire yellows, 4 the reds and pinks, 8 and 9 the
    // greens, 3 the greys; entry 1 the palette's vivid violet)
    private const byte Navy = 12 * 16 + 0, Speck = 12 * 16 + 2, SpeckViolet = 13 * 16 + 2, Violet = 1, VioletGlow = 12 * 16 + 4,
        Cyan = 10 * 16 + 14, CyanHot = 10 * 16 + 15, CyanGlow = 10 * 16 + 8, Yellow = 15 * 16 + 5, Gold = 15 * 16 + 4, Orange = 15 * 16 + 2,
        Pink = 4 * 16 + 14, PinkHot = 4 * 16 + 15, PinkGlow = 4 * 16 + 9, Green = 9 * 16 + 14, Leaf = 8 * 16 + 12, LeafGlow = 8 * 16 + 6,
        White = 3 * 16 + 15;
    private static readonly byte[] Confetti = { Cyan, Pink, Yellow, Violet, Green, Orange };

    // The carpet laid: the room's cells (layer `layer`, ArcadeRoom's At) over the floor's tiles, in the rectangles' blocks appended to the
    // library (its own copy: the caller's), each cell's brick its own. `brick` reads a brick's bytes, `add` adds a brick and gives its number.
    public static byte[] Lay(byte[] library, Func<int, byte[]?> brick, Func<byte[], int> add, byte[] room, Func<int, int, int, int> at, int layer, out int laid)
    {
        bool Floor(int x, int z)
        {
            if (x < X0 || x >= X0 + Wide || z < Z0 || z >= Z0 + Deep) return false;
            return FloorBlocks.Contains(room[at(x, layer, z)]) && room[at(x, layer + 1, z)] == 0;
        }
        var canvas = Picture((cx, cz) => Floor(X0 + cx, Z0 + cz));
        var tile = GridPaint.Entries(library, Tile).ToList();
        laid = 0;
        foreach (var (rx, rz, w, d) in Rects)
        {
            var sound = tile[0].Sound;
            var number = GridPaint.BlockCount(library) + 1;
            library = GridPaint.AppendBlock(library, w, 1, d, tile[0].Brick, 1, sound);
            var cells = new List<(int X, int Z, int Pos)>();
            for (var k = 0; k < d; k++)
                for (var i = 0; i < w; i++)
                    if (Floor(rx + i, rz + k)) cells.Add((rx + i, rz + k, i + w * k));
            foreach (var (x, z, pos) in cells)
            {
                // (the floor's own quarter of its 2 by 2 tile under it, its sides kept: a drain's cell takes the tile's quarter there)
                var quarter = tile[(x & 1) + 2 * (z & 1)].Brick;
                var cur = room[at(x, layer, z)];
                var under = cur == Tile ? tile[room[at(x, layer, z) + 1] & 3].Brick : quarter;
                if (brick(under) is not { Length: >= 4 } data) continue;
                var image = Repaint(GphImage.Decode(data), canvas, x - X0, z - Z0);
                library = GridPaint.SetEntry(library, number, pos, add(Citadel.CitadelMuseum.EncodeBrick(image)), 1, sound);
                room[at(x, layer, z)] = (byte)number;
                room[at(x, layer, z) + 1] = (byte)pos;
                laid++;
            }
        }
        return library;
    }

    // A floor brick's top (its 48 by 48 diamond, U and V from its back corner: U = x + 2y, V = 2y - x on its picture) taken from the
    // carpet's picture at cell (cx, cz); a pixel or two past the diamond's front edges too, so the carpet runs on under the next cell's
    // edge with no seam of the stone's
    private static GphImage Repaint(GphImage image, byte[] canvas, int cx, int cz)
    {
        int cu = int.MaxValue, cv = int.MaxValue;
        for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
                if (image.Opaque[y * image.Width + x]) { cu = Math.Min(cu, x + 2 * y); cv = Math.Min(cv, 2 * y - x); }
        var result = new GphImage(image.Width, image.Height) { OffsetX = image.OffsetX, OffsetY = image.OffsetY };
        int width = Wide * Cell, height = Deep * Cell;
        for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
            {
                var q = y * image.Width + x;
                result.Opaque[q] = image.Opaque[q];
                result.Pixels[q] = image.Pixels[q];
                if (!image.Opaque[q]) continue;
                int u = x + 2 * y - cu, v = 2 * y - x - cv;
                if (u > 49 || v > 49) continue;
                int U = Math.Clamp(cx * Cell + u, 0, width - 1), V = Math.Clamp(cz * Cell + v, 0, height - 1);
                result.Pixels[q] = canvas[V * width + U];
            }
        return result;
    }

    // The carpet's picture, Wide by Deep cells, 48 a cell: what `carpeted` says is carpet gets its border where it meets what isn't
    public static byte[] Picture(Func<int, int, bool> carpeted)
    {
        int W = Wide * Cell, H = Deep * Cell;
        var c = new byte[W * H];
        // the ground: navy, a fine speckle of lighter blues and violets, and confetti -- little squares of every neon
        for (var v = 0; v < H; v++)
            for (var u = 0; u < W; u++)
            {
                var h = Hash(u, v);
                c[v * W + u] = (h % 23) switch { 0 => Speck, 1 => SpeckViolet, _ => Navy };
            }
        var rnd = new Random(1997);
        for (var n = 0; n < W * H / 900; n++)
        {
            int u = rnd.Next(W - 4), v = rnd.Next(H - 4), s = 2 + rnd.Next(2);
            var colour = Confetti[rnd.Next(Confetti.Length)];
            for (var dv = 0; dv < s; dv++) for (var du = 0; du < s; du++) c[(v + dv) * W + u + du] = colour;
        }
        // the motifs, spread so none crowds another
        var placed = new List<Vector2>();
        for (var tries = 0; tries < 20000 && placed.Count < 400; tries++)
        {
            var p = new Vector2(16 + rnd.Next(W - 32), 16 + rnd.Next(H - 32));
            if (!carpeted((int)p.X / Cell, (int)p.Y / Cell)) continue;
            if (placed.Any(q => Vector2.DistanceSquared(p, q) < 44 * 44)) continue;
            placed.Add(p);
            var turn = (float)(rnd.NextDouble() * Math.PI * 2);
            switch (rnd.Next(100))
            {
                case < 24: Sparkle(c, W, H, p, 11 + rnd.Next(6), rnd.Next(2) == 0 ? (Yellow, Orange) : (CyanHot, CyanGlow), rnd.Next(2) == 0 ? 0 : MathF.PI / 4); break;
                case < 38: Planet(c, W, H, p, 9 + rnd.Next(4), turn, rnd.Next(3) switch { 0 => (Violet, VioletGlow), 1 => (Pink, PinkGlow), _ => (Cyan, CyanGlow) }); break;
                case < 51: Clover(c, W, H, p, 13 + rnd.Next(4), turn); break;
                case < 63: MagicBall(c, W, H, p, 8 + rnd.Next(3)); break;
                case < 82: Zigzag(c, W, H, p, turn, rnd.Next(3) switch { 0 => (Pink, PinkGlow), 1 => (Cyan, CyanGlow), _ => (Yellow, Orange) }); break;
                default: Triangle(c, W, H, p, 13 + rnd.Next(5), turn, rnd.Next(3) switch { 0 => (Cyan, CyanGlow), 1 => (PinkHot, PinkGlow), _ => (Gold, Orange) }); break;
            }
        }
        // the border: violet at the edge, a navy gap, a cyan line -- along every side (and inside corner) of a carpet cell that meets no carpet
        for (var v = 0; v < H; v++)
            for (var u = 0; u < W; u++)
            {
                int cx = u / Cell, cz = v / Cell;
                if (!carpeted(cx, cz)) continue;
                float fu = u % Cell + 0.5f, fv = v % Cell + 0.5f, d = float.MaxValue;
                bool Open(int dx, int dz) => !carpeted(cx + dx, cz + dz);
                if (Open(-1, 0)) d = Math.Min(d, fu);
                if (Open(1, 0)) d = Math.Min(d, Cell - fu);
                if (Open(0, -1)) d = Math.Min(d, fv);
                if (Open(0, 1)) d = Math.Min(d, Cell - fv);
                foreach (var (dx, dz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                    if (Open(dx, dz))
                        d = Math.Min(d, Math.Max(dx < 0 ? fu : Cell - fu, dz < 0 ? fv : Cell - fv));
                if (d < 4) c[v * W + u] = Violet;
                else if (d < 6) c[v * W + u] = Navy;
                else if (d < 8.5f) c[v * W + u] = Cyan;
            }
        return c;
    }

    private static uint Hash(int u, int v)
    {
        var h = (uint)(u * 73856093) ^ (uint)(v * 19349663);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return h;
    }

    // (every pixel within r of p where the test holds: the test given the offset from p)
    private static void Fill(byte[] c, int W, int H, Vector2 p, float r, byte colour, Func<Vector2, bool> inside)
    {
        int u0 = Math.Max(0, (int)(p.X - r - 1)), u1 = Math.Min(W - 1, (int)(p.X + r + 1)), v0 = Math.Max(0, (int)(p.Y - r - 1)), v1 = Math.Min(H - 1, (int)(p.Y + r + 1));
        for (var v = v0; v <= v1; v++)
            for (var u = u0; u <= u1; u++)
                if (inside(new Vector2(u + 0.5f, v + 0.5f) - p)) c[v * W + u] = colour;
    }

    private static Vector2 Rotate(Vector2 d, float a) => new(d.X * MathF.Cos(a) + d.Y * MathF.Sin(a), -d.X * MathF.Sin(a) + d.Y * MathF.Cos(a));

    private static float Segment(Vector2 q, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = Math.Clamp(Vector2.Dot(q - a, ab) / ab.LengthSquared(), 0, 1);
        return Vector2.Distance(q, a + ab * t);
    }

    // a four-point sparkle (an astroid), its glow round it, a white heart
    private static void Sparkle(byte[] c, int W, int H, Vector2 p, float r, (byte Fill, byte Glow) col, float turn)
    {
        bool Star(Vector2 d, float rr) { d = Rotate(d, turn); return MathF.Pow(MathF.Abs(d.X), 2f / 3) + MathF.Pow(MathF.Abs(d.Y), 2f / 3) <= MathF.Pow(rr, 2f / 3); }
        Fill(c, W, H, p, r + 3, col.Glow, d => Star(d, r + 3));
        Fill(c, W, H, p, r, col.Fill, d => Star(d, r));
        Fill(c, W, H, p, 3, White, d => d.Length() < 2.6f);
    }

    // a planet with its ring tilted across it: the ring's far half behind the ball, its near half over it
    private static void Planet(byte[] c, int W, int H, Vector2 p, float r, float turn, (byte Fill, byte Glow) col)
    {
        float a = r * 1.9f, b = r * 0.55f;
        bool Ring(Vector2 d, float grow)
        {
            d = Rotate(d, turn);
            var e = d.X * d.X / ((a + grow) * (a + grow)) + d.Y * d.Y / ((b + grow) * (b + grow));
            var inner = d.X * d.X / ((a - 3) * (a - 3)) + d.Y * d.Y / ((b - 1.5f) * (b - 1.5f));
            return e <= 1 && inner >= 1;
        }
        Fill(c, W, H, p, a + 3, Orange, d => Ring(d, 2) && (d.Length() > r || Rotate(d, turn).Y > 0));
        Fill(c, W, H, p, r + 3, col.Glow, d => d.Length() < r + 2.5f);
        Fill(c, W, H, p, r, col.Fill, d => d.Length() < r);
        Fill(c, W, H, p, r, White, d => (d - new Vector2(-r * 0.35f, -r * 0.35f)).Length() < r * 0.22f);
        Fill(c, W, H, p, a + 1, Gold, d => Ring(d, 0) && (d.Length() > r + 1 || Rotate(d, turn).Y > 0));
    }

    // LBA's clover leaf: four round leaves and a stem, a lighter vein down each leaf's middle
    private static void Clover(byte[] c, int W, int H, Vector2 p, float s, float turn)
    {
        var leaves = new[] { new Vector2(0.46f, 0), new Vector2(-0.46f, 0), new Vector2(0, 0.46f), new Vector2(0, -0.46f) }.Select(v => Rotate(v * s, -turn)).ToArray();
        var stemEnd = Rotate(new Vector2(0.62f, 0.62f) * s * 1.25f, -turn);
        bool Shape(Vector2 d, float grow) => leaves.Any(l => (d - l).Length() < s * 0.42f + grow) || Segment(d, Vector2.Zero, stemEnd) < 1.8f + grow;
        Fill(c, W, H, p, s * 1.4f, LeafGlow, d => Shape(d, 2.5f));
        Fill(c, W, H, p, s * 1.4f, Leaf, d => Shape(d, 0));
        Fill(c, W, H, p, s, Green, d => leaves.Any(l => Segment(d, Vector2.Zero, l * 1.3f) < 1.1f));
    }

    // Twinsen's magic ball: a gold ball, an orange glow, a white glint
    private static void MagicBall(byte[] c, int W, int H, Vector2 p, float r)
    {
        Fill(c, W, H, p, r + 4, Orange, d => d.Length() < r + 3);
        Fill(c, W, H, p, r, Gold, d => d.Length() < r);
        Fill(c, W, H, p, r, Yellow, d => (d - new Vector2(-r * 0.25f, -r * 0.25f)).Length() < r * 0.55f);
        Fill(c, W, H, p, r, White, d => (d - new Vector2(-r * 0.4f, -r * 0.4f)).Length() < r * 0.2f);
    }

    // a zigzag of four strokes
    private static void Zigzag(byte[] c, int W, int H, Vector2 p, float turn, (byte Fill, byte Glow) col)
    {
        var pts = Enumerable.Range(0, 5).Select(k => Rotate(new Vector2(-20 + 10 * k, k % 2 == 0 ? -6 : 6), -turn)).ToArray();
        bool Stroke(Vector2 d, float t) { for (var k = 0; k < 4; k++) if (Segment(d, pts[k], pts[k + 1]) < t) return true; return false; }
        Fill(c, W, H, p, 26, col.Glow, d => Stroke(d, 4.4f));
        Fill(c, W, H, p, 26, col.Fill, d => Stroke(d, 2.4f));
    }

    // a triangle's outline
    private static void Triangle(byte[] c, int W, int H, Vector2 p, float r, float turn, (byte Fill, byte Glow) col)
    {
        var pts = Enumerable.Range(0, 3).Select(k => Rotate(new Vector2(MathF.Cos(k * MathF.PI * 2 / 3), MathF.Sin(k * MathF.PI * 2 / 3)) * r, -turn)).ToArray();
        bool Stroke(Vector2 d, float t) { for (var k = 0; k < 3; k++) if (Segment(d, pts[k], pts[(k + 1) % 3]) < t) return true; return false; }
        Fill(c, W, H, p, r + 5, col.Glow, d => Stroke(d, 4.2f));
        Fill(c, W, H, p, r + 3, col.Fill, d => Stroke(d, 2.2f));
    }
}

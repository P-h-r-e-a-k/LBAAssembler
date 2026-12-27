using System.Numerics;

namespace LBAAssembler.Terrain.BuTemple;

// What the three rooms are furnished from: painted letters, lamps on masts, crates, drums, pipes, columns, urns -- each a few solids
// (BuSolids), drawn into the room's bricks with everything else, and what of each stops a walker or the car.
internal static class Kit
{
    public static float C(float cell) => cell * 512;
    public static Vector3 V(float x, float y, float z) => new(x, y, z);

    // ---- letters five by seven, for what is painted on hulls and boards
    private static readonly Dictionary<char, string> Glyphs = new()
    {
        ['A'] = "01110 10001 10001 11111 10001 10001 10001", ['B'] = "11110 10001 10001 11110 10001 10001 11110",
        ['C'] = "01110 10001 10000 10000 10000 10001 01110", ['D'] = "11110 10001 10001 10001 10001 10001 11110",
        ['E'] = "11111 10000 10000 11110 10000 10000 11111", ['F'] = "11111 10000 10000 11110 10000 10000 10000",
        ['G'] = "01110 10001 10000 10111 10001 10001 01111", ['H'] = "10001 10001 10001 11111 10001 10001 10001",
        ['I'] = "01110 00100 00100 00100 00100 00100 01110", ['J'] = "00111 00010 00010 00010 00010 10010 01100",
        ['K'] = "10001 10010 10100 11000 10100 10010 10001", ['L'] = "10000 10000 10000 10000 10000 10000 11111",
        ['M'] = "10001 11011 10101 10101 10001 10001 10001", ['N'] = "10001 11001 10101 10011 10001 10001 10001",
        ['O'] = "01110 10001 10001 10001 10001 10001 01110", ['P'] = "11110 10001 10001 11110 10000 10000 10000",
        ['Q'] = "01110 10001 10001 10001 10101 10010 01101", ['R'] = "11110 10001 10001 11110 10100 10010 10001",
        ['S'] = "01111 10000 10000 01110 00001 00001 11110", ['T'] = "11111 00100 00100 00100 00100 00100 00100",
        ['U'] = "10001 10001 10001 10001 10001 10001 01110", ['V'] = "10001 10001 10001 10001 10001 01010 00100",
        ['W'] = "10001 10001 10001 10101 10101 11011 10001", ['X'] = "10001 10001 01010 00100 01010 10001 10001",
        ['Y'] = "10001 10001 01010 00100 00100 00100 00100", ['Z'] = "11111 00001 00010 00100 01000 10000 11111",
        ['0'] = "01110 10001 10011 10101 11001 10001 01110", ['1'] = "00100 01100 00100 00100 00100 00100 01110",
        ['2'] = "01110 10001 00001 00010 00100 01000 11111", ['3'] = "11110 00001 00001 01110 00001 00001 11110",
        ['4'] = "00010 00110 01010 10010 11111 00010 00010", ['5'] = "11111 10000 11110 00001 00001 10001 01110",
        ['6'] = "00110 01000 10000 11110 10001 10001 01110", ['7'] = "11111 00001 00010 00100 01000 01000 01000",
        ['8'] = "01110 10001 10001 01110 10001 10001 01110", ['9'] = "01110 10001 10001 01111 00001 00010 01100",
        ['-'] = "00000 00000 00000 11111 00000 00000 00000", ['.'] = "00000 00000 00000 00000 00000 01100 01100",
        ['>'] = "01000 00100 00010 00001 00010 00100 01000", [':'] = "00000 01100 01100 00000 01100 01100 00000",
    };
    // whether (u, v) -- u along the words from their left end, v up from their foot, in units -- is on a letter; a dot `dot` units
    public static bool Ink(string words, float u, float v, float dot)
    {
        if (u < 0 || v < 0 || v >= 7 * dot) return false;
        var k = (int)(u / (6 * dot));
        if (k >= words.Length || !Glyphs.TryGetValue(words[k], out var g)) return false;
        var col = (int)((u - k * 6 * dot) / dot);
        var row = 6 - (int)(v / dot);
        return col < 5 && g[row * 6 + col] == '1';
    }
    public static float Wide(string words, float dot) => words.Length * 6 * dot;

    // a surface with words painted on its faces that look along `axis` (0: faces of constant x, read along z; 2: of constant z, read
    // along x), their left end at `left` (the co-ordinate along the wall), their foot at height `foot`; `flip`: read towards lesser
    public static Surface Words(Surface under, string words, int axis, float left, float foot, float dot, Vector3 ink, bool flip = false) => (p, n) =>
    {
        if (Tex.Side(n) != (axis == 0 ? 1 : 2)) return under(p, n);
        var along = axis == 0 ? p.Z : p.X;
        var u = flip ? left - along : along - left;
        return Ink(words, u, p.Y - foot, dot) ? ink : under(p, n);
    };

    // ---- lamps
    public static readonly Vector3 Warm = new(1.0f, 0.86f, 0.62f), Cold = new(0.75f, 0.9f, 1.0f), Amber = new(1.0f, 0.62f, 0.25f), Red = new(1.0f, 0.25f, 0.2f);
    // a floodlight mast in cell (x, z) on the floor at `y`: a slim post, an arm, a lit head; its pool of light
    public static void Mast(BuRoom r, int x, int z, float y, float tall, Vector3 light, float reach = 2600, float strength = 0.9f, int armX = -1, int armZ = 0)
    {
        var steel = Tex.Plain(70, 74, 82);
        float cx = C(x) + 256, cz = C(z) + 256;
        r.Add(steel, PRound.Of(V(cx, y, cz), 60, 40, 46));
        r.Add(steel, PRound.Of(V(cx, y, cz), 26, tall, 20));
        var head = V(cx + armX * 230, y + tall, cz + armZ * 230);
        r.Add(steel, PRound.Along(V(cx, y + tall - 20, cz), head, 16));
        r.Glow(Tex.Plain(light * 255), 1.6f, PBox.At(head - V(0, 34, 0), V(150, 44, 110), 12));
        r.Add(steel, PBox.At(head, V(170, 26, 130), 8));
        r.Lamp(head.X, head.Y - 120, head.Z, light * strength, reach);
        r.Block(x, x, (int)(y / 256), (int)((y + tall) / 256), z, z);
    }
    // a strip lamp on a wall or under a beam: a lit bar from a to b, its light
    public static void Strip(BuRoom r, Vector3 a, Vector3 b, Vector3 light, float reach = 2200, float strength = 0.8f)
    {
        r.Glow(Tex.Plain(light * 255), 1.6f, PRound.Along(a, b, 22));
        var mid = (a + b) / 2;
        r.Lamp(mid.X, mid.Y - 60, mid.Z, light * strength, reach);
    }

    // ---- things
    // a crate with battens: its low corner, its size (units)
    public static void Crate(BuRoom r, float x, float y, float z, float w, float h, float d, Vector3 colour)
    {
        var wood = Tex.Stone(colour, w, 86, 5, 0.12f, 0, 0.08f);
        r.Add(wood, PBox.Of(x, y, z, x + w, y + h, z + d, 8));
        var batten = Tex.Plain(colour * 0.72f);
        r.Add(batten, PBox.Of(x - 8, y + h * 0.08f, z - 8, x + w + 8, y + h * 0.2f, z + d + 8, 6));
        r.Add(batten, PBox.Of(x - 8, y + h * 0.8f, z - 8, x + w + 8, y + h * 0.92f, z + d + 8, 6));
    }
    // a stack of crates filling whole cells x0-x1, z0-z1 to `layers` layers over the floor at layer `floor` (what stops is the cells)
    public static void Stack(BuRoom r, int x0, int x1, int z0, int z1, int floor, int layers, Vector3 colour, int seed = 0)
    {
        for (var x = x0; x <= x1; x++)
            for (var z = z0; z <= z1; z++)
            {
                var n = Math.Max(1, layers - (int)(Tex.Rand(x, z, seed) * 2.2f));
                var y = (float)BuRoom.TopOf(floor);
                for (var k = 0; k < n; k++)
                {
                    var j = Tex.Rand(x + k * 7, z, seed + 3) * 40;
                    var tint = colour * (0.85f + 0.3f * Tex.Rand(x, z + k * 5, seed + 1));
                    Crate(r, C(x) + 30 + j, y, C(z) + 30 + (40 - j), 420, 250, 420, tint);
                    y += 256;
                }
                r.Block(x, x, floor + 1, floor + n, z, z);
            }
    }
    // an oil drum standing at (x, z) on y
    public static void Drum(BuRoom r, float x, float y, float z, Vector3 colour, float radius = 120, float tall = 330)
    {
        r.Add(Tex.Plain(colour), PRound.Of(V(x, y, z), radius, tall));
        foreach (var k in new[] { 0.3f, 0.7f }) r.Add(Tex.Plain(colour * 0.75f), PRound.Of(V(x, y + tall * k, z), radius + 8, 16));
        r.Add(Tex.Plain(colour * 0.6f), PRound.Of(V(x, y + tall, z), radius - 14, 6));
    }
    // a pipe from a to b with collars
    public static void Pipe(BuRoom r, Vector3 a, Vector3 b, float radius, Vector3 colour, int collars = 2)
    {
        r.Add(Tex.Plain(colour), PRound.Along(a, b, radius));
        for (var k = 1; k <= collars; k++)
        {
            var at = Vector3.Lerp(a, b, k / (collars + 1f));
            var d = Vector3.Normalize(b - a) * 22;
            r.Add(Tex.Plain(colour * 0.7f), PRound.Along(at - d, at + d, radius + 12));
        }
    }
    // a round column on a square base with a capital; `tall` over all, standing in cell (x, z); `broken`: its shaft ends ragged there
    public static void Column(BuRoom r, int x, int z, float y, float tall, Surface skin, float radius = 190, bool capital = true)
    {
        float cx = C(x) + 256, cz = C(z) + 256;
        r.Add(skin, PBox.Of(cx - 240, y, cz - 240, cx + 240, y + 90, cz + 240, 14));
        r.Add(skin, PRound.Of(V(cx, y + 90, cz), radius + 30, 60, radius));
        r.Add(Fluted(skin, cx, cz), PRound.Of(V(cx, y + 150, cz), radius, tall - 150 - (capital ? 200 : 0), radius * 0.86f));
        if (capital)
        {
            r.Add(skin, PRound.Of(V(cx, y + tall - 200, cz), radius * 0.86f, 110, radius + 60));
            r.Add(skin, PBox.Of(cx - 250, y + tall - 90, cz - 250, cx + 250, y + tall, cz + 250, 12));
        }
        else r.Add(skin, PBall.Of(V(cx + 30, y + tall - 40, cz - 20), V(radius * 0.8f, 70, radius * 0.7f)));
        r.Block(x, x, (int)(y / 256), Math.Min(BuRoom.Height - 1, (int)((y + tall - 1) / 256)), z, z);
    }
    // a column's flutes: its skin darker in sixteen grooves round (cx, cz)
    public static Surface Fluted(Surface skin, float cx, float cz) => (p, n) =>
    {
        var a = MathF.Atan2(p.Z - cz, p.X - cx);
        var f = MathF.Abs(MathF.Sin(a * 8));
        return skin(p, n) * (0.78f + 0.22f * MathF.Min(1, f * 2.2f));
    };
    // a great urn standing at (x, z) on y, `tall` high
    public static void Urn(BuRoom r, float x, float y, float z, float tall, Vector3 clay, Vector3 band)
    {
        var skin = (Surface)((p, n) =>
        {
            var v = (p.Y - y) / tall;
            var c = v > 0.52f && v < 0.62f ? band : v > 0.30f && v < 0.34f ? band * 0.8f : clay;
            return c * (0.9f + 0.2f * Tex.Noise(p, 60));
        });
        r.Add(skin, PRound.Of(V(x, y, z), tall * 0.16f, tall * 0.08f, tall * 0.2f));
        r.Add(skin, PBall.Of(V(x, y + tall * 0.45f, z), V(tall * 0.36f, tall * 0.42f, tall * 0.36f)));
        r.Add(skin, PRound.Of(V(x, y + tall * 0.78f, z), tall * 0.17f, tall * 0.16f, tall * 0.2f));
        r.Add(Tex.Plain(clay * 0.8f), PRound.Of(V(x, y + tall * 0.94f, z), tall * 0.24f, tall * 0.06f));
    }
    // a hand rail on posts from cell edge a to b along x or z at height y (seen only: what stops is the caller's)
    public static void Rail(BuRoom r, Vector3 a, Vector3 b, Vector3 colour, float tall = 230, int posts = 0)
    {
        var up = V(0, tall, 0);
        r.Add(Tex.Plain(colour), PRound.Along(a + up, b + up, 16));
        r.Add(Tex.Plain(colour), PRound.Along(a + up * 0.5f, b + up * 0.5f, 10));
        var n = posts > 0 ? posts : Math.Max(1, (int)((b - a).Length() / 512));
        for (var k = 0; k <= n; k++)
        {
            var at = Vector3.Lerp(a, b, k / (float)n);
            r.Add(Tex.Plain(colour * 0.85f), PRound.Of(at, 14, tall));
        }
    }
    // paint on a floor: `paint` where `where` says (a top face), the floor's own elsewhere
    public static Surface Painted(Surface floor, Func<float, float, Vector3?> where) => (p, n) =>
        n.Y > 0.6f && where(MathF.Round(p.X), MathF.Round(p.Z)) is { } c ? c * (0.9f + 0.1f * Tex.Rand(Tex.Wrap((int)p.X >> 4, 32), Tex.Wrap((int)p.Z >> 4, 32))) : floor(p, n);
}

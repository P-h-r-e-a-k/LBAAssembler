namespace LBAAssembler.Terrain;

// The velodrome's colours: what each thing is painted, a shade of a ramp of the room's palette (16 ramps of 16, dark to light), as it was when the
// hall was a room's picture; and its textures, those paints on the pages of its island's object textures (256 x 256 each).
internal static partial class DomeVelodrome
{
    // a colour: a ramp of the palette, the shade it has lit as the floor is
    private readonly record struct Paint(int Ramp, double Shade);

    private static uint Hash(int a, int b = 0, int c = 0)
    {
        unchecked
        {
            var h = (uint)a * 0x8DA6B343u ^ (uint)b * 0xD8163841u ^ (uint)c * 0xCB1AB31Fu;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return h;
        }
    }
    private static double Rand(int a, int b = 0, int c = 0) => (Hash(a, b, c) & 0xFFFFFF) / (double)0x1000000;

    // the 5 x 7 letters the floor's and the seats' words are made of
    private static readonly Dictionary<char, string[]> Font = new()
    {
        ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
        ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
        ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
        ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
        ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
        ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
        ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
        ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
        ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
        ['2'] = new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
        ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
    };
    // a word's lit pixel: column `c` (0 at the left) and row `r` (0 at the top) of the letters, one column between them
    private static bool Lettered(string word, int c, int r)
    {
        if (r < 0 || r > 6 || c < 0) return false;
        var i = c / 6; var cc = c % 6;
        if (i >= word.Length || cc == 5 || !Font.TryGetValue(word[i], out var g)) return false;
        return g[r][cc] == '1';
    }

    // the boards, `s` up from their foot and `along` the track: varnished pine, each board its own shade, their joints, a little grain; the
    // black, red and blue lines. The pattern closes on itself every BoardRepeat along
    private const double BoardRepeat = 3712, BoardWide = Wd / 64;
    private static Paint? Line(double s) => s is >= 170 and < 250 ? new Paint(3, 1) : s is >= 620 and < 700 ? new Paint(4, 9) : s is >= 1250 and < 1330 ? new Paint(12, 7) : null;
    private static Paint Boards(double s, double along)
    {
        if (Line(s) is { } line) return line;
        var bi = (int)Math.Floor(s / BoardWide);
        // (two boards end to end to each repeat, their joints each row's own)
        var at = (along + Rand(bi, 7) * BoardRepeat) % (BoardRepeat / 2);
        var board = (int)Math.Floor((along + Rand(bi, 7) * BoardRepeat) / (BoardRepeat / 2)) % 2;
        if (at < 14) return new Paint(6, 7.6);
        if (s - bi * BoardWide < 7) return new Paint(6, 8.8);
        var grain = 0.30 * Math.Sin(along * 2 * Math.PI * (2 + bi % 3) / BoardRepeat + Rand(bi, 3) * 6.28);
        return new Paint(6, 10.2 + 1.0 * (Rand(bi, 11, board) - 0.5) + grain);
    }

    // the hall's floor: slate tiles two cells square, each its own shade, grout between
    private static Paint Slate(double x, double z)
    {
        int tx = (int)Math.Floor(x / 1024), tz = (int)Math.Floor(z / 1024);
        double fx = x - tx * 1024, fz = z - tz * 1024;
        if (fx < 18 || fz < 18) return new Paint(11, 3);
        return new Paint(11, 8 + 1.2 * (Rand(tx, tz, 5) - 0.5) + 0.3 * (Rand((int)(x / 43), (int)(z / 43)) - 0.5));
    }

    // the shut back door's two leaves in its arch, across its middle and up from its sill: dark oak, each leaf a frame round two raised
    // panels, the seam between them, brass handles; over them a fanlight of oak rays
    private static Paint Leaves(double across, double up)
    {
        var grain = 0.5 * (Rand((int)Math.Floor((across + 2000) / 23), (int)Math.Floor(up / 140), 4) - 0.5);
        if (Math.Abs(across) < 12) return new Paint(1, 2);
        if (up > DoorRise)
        {
            var ang = Math.Atan2(up - DoorRise, across);
            var ray = Math.Abs(Math.IEEERemainder(ang, Math.PI / 8));
            if (ray < 0.03 || Math.Sqrt(across * across + (up - DoorRise) * (up - DoorRise)) < 90) return new Paint(1, 4);
            return new Paint(1, 8 + grain);
        }
        double hx = Math.Abs(Math.Abs(across) - DoorHalf / 2);
        if (Math.Abs(Math.Abs(across) - 80) < 24 && Math.Abs(up - 1000) < 24) return new Paint(6, 12);
        foreach (var (lo, hi) in new[] { (180.0, 860.0), (960.0, 1620.0) })
        {
            if (up < lo || up > hi || hx > DoorHalf / 2 - 80) continue;
            var edge = Math.Min(Math.Min(up - lo, hi - up), DoorHalf / 2 - 80 - hx);
            return edge < 22 ? new Paint(1, edge < 11 ? 5 : 12) : new Paint(1, 10 + grain);
        }
        return new Paint(1, 8.5 + grain);
    }

    // the dome's sky between the columns and over them: deep blue, darker up, with stars (`u`, `v` texels of its page, `up` 0 to 1)
    private static Paint Sky(int u, int v, double up, int seed, double stars)
    {
        // (a star to some of the squares of 4 texels, a texel or a cross of five)
        int su = u / 4, sv = v / 4;
        var r = Rand(su, sv, seed);
        if (r < stars)
        {
            int cu = 1 + (int)(Rand(su, sv, seed + 1) * 2), cv = 1 + (int)(Rand(su, sv, seed + 2) * 2);
            int du = Math.Abs(u % 4 - cu), dv = Math.Abs(v % 4 - cv);
            if (du + dv == 0) return r < stars * 0.3 ? new Paint(10, 15) : new Paint(3, 15);
            if (du + dv == 1 && r < stars * 0.16) return new Paint(12, 10);
        }
        return new Paint(12, 3.4 - 2.6 * up + 0.4 * (Rand(u, v, seed + 3) - 0.5));
    }

    // ------------------------------------------------------------------------------------------------ the palette's ramps' brightness
    private static readonly double[,] lum = new double[16, 16];
    private static void UsePalette(byte[] palette)
    {
        for (var r = 0; r < 16; r++)
            for (var s = 0; s < 16; s++)
            {
                var i = (r * 16 + s) * 3;
                lum[r, s] = (0.3 * palette[i] + 0.59 * palette[i + 1] + 0.11 * palette[i + 2]) / 255.0;
            }
    }
    private static double LumAt(int r, double f)
    {
        f = Math.Clamp(f, 0, 15);
        var i = (int)Math.Floor(f);
        return i >= 15 ? lum[r, 15] : lum[r, i] + (lum[r, i + 1] - lum[r, i]) * (f - i);
    }
    // the place along a ramp of a brightness
    private static double ShadeOf(int r, double target)
    {
        if (target <= lum[r, 0]) return 0;
        for (var s = 0; s < 15; s++)
            if (target <= lum[r, s + 1])
            {
                var span = lum[r, s + 1] - lum[r, s];
                return s + (span > 1e-6 ? (target - lum[r, s]) / span : 0);
            }
        return 15;
    }
    private static byte Index(Paint p) => (byte)(p.Ramp * 16 + Math.Clamp((int)Math.Round(p.Shade), 0, 15));

    // ------------------------------------------------------------------------------------------------ the pages
    // A page of the island's object textures. A place on it: where it starts, and how it repeats (the engine's masks, a power of two less
    // one each way)
    private sealed class Page(int number)
    {
        public readonly int Number = number;
        public readonly byte[] Texels = new byte[256 * 256];

        // a texel the mean of its paints (4 x 4 of them), in the ramp most of them are of
        public void Fill(int x0, int y0, int w, int h, Func<double, double, Paint> paint, int samples = 4) =>
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                var sum = new double[16]; var count = new int[16];
                for (var x = 0; x < w; x++)
                {
                    Array.Clear(sum); Array.Clear(count);
                    for (var j = 0; j < samples; j++)
                        for (var i = 0; i < samples; i++)
                        {
                            var p = paint(x + (i + 0.5) / samples, y + (j + 0.5) / samples);
                            sum[p.Ramp] += LumAt(p.Ramp, p.Shade); count[p.Ramp]++;
                        }
                    var ramp = Array.IndexOf(count, count.Max());
                    Texels[(y0 + y) * 256 + x0 + x] = Index(new Paint(ramp, ShadeOf(ramp, sum[ramp] / count[ramp])));
                }
            });

        // the plain colours: a swatch of 4 texels square each, in the page's first 64 x 64
        private readonly Dictionary<byte, int> swatches = new();
        public (uint Entry, float U, float V) Swatch(Paint paint)
        {
            var c = Index(paint);
            if (!swatches.TryGetValue(c, out var n))
            {
                n = swatches[c] = swatches.Count;
                if (n >= 256) throw new InvalidOperationException("the velodrome's swatches are full");
                for (var j = 0; j < 4; j++) for (var i = 0; i < 4; i++) Texels[(n / 16 * 4 + j) * 256 + n % 16 * 4 + i] = c;
            }
            return (0x3F3F0000u, n % 16 * 4 + 1.2f, n / 16 * 4 + 1.2f);
        }
    }
    // a texture: its table entry (the masks and the corner's offset)
    private static uint Entry(int x, int y, int w, int h) => (uint)(h - 1) << 24 | (uint)(w - 1) << 16 | (uint)(y * 256 + x);

    // ------------------------------------------------------------------------------------------------ what is on them
    private static Page boards = null!, marks = null!, slate = null!, stars = null!, vault = null!, things = null!;
    private const int ThingsTile = 64;
    private static readonly uint Concrete = Entry(64, 0, 64, 64), Stone = Entry(128, 0, 64, 64), Marble = Entry(192, 0, 64, 64),
        Azure = Entry(0, 64, 64, 64), Band = Entry(64, 64, 64, 64), Green = Entry(128, 64, 64, 64);
    // (the Dome's name on the infield, 101 letters' pixels by 7, each NameTexel texels: in two halves; the podium's faces; the back door)
    private const string Name = "DOME OF THE SLATE";
    private const int NameTexel = 4, NameSplit = 51;
    private const double NamePixel = 143, NameTop = -1900;
    private static int NameColumns => Name.Length * 6 - 1;
    private static double NameLeft => -NameColumns * NamePixel / 2;
    private static readonly uint NameA = Entry(0, 128, 256, 32), NameB = Entry(0, 160, 256, 32), DoorLeaves = Entry(192, 64, 64, 256);
    private static readonly uint[] Steps = { Entry(0, 192, 64, 32), Entry(64, 192, 64, 32), Entry(128, 192, 64, 32) };
    private const double DoorTexel = 16.25;
    // (the lines across the boards, each a strip of a few texels along: the finish, the 200 m, the pursuit's)
    private const int FinishRows = 32, LineRows = 4;

    private static List<Page> Paintings(byte[] palette)
    {
        UsePalette(palette);
        boards = new Page(1); marks = new Page(2); slate = new Page(3); stars = new Page(4); vault = new Page(5); things = new Page(6);
        // the boards: across them the page's 256, along them a repeat
        boards.Fill(0, 0, 256, 256, (x, y) => Boards(x * Wd / 256, y * BoardRepeat / 256), 6);
        marks.Fill(0, 64, 256, FinishRows, (x, y) => Line(x * Wd / 256) ?? (Math.Abs(y - FinishRows / 2.0) < FinishRows * 0.12 ? new Paint(3, 1) : new Paint(3, 14)));
        marks.Fill(0, 96, 256, LineRows, (x, _) => Line(x * Wd / 256) ?? new Paint(3, 14));
        marks.Fill(0, 100, 256, LineRows, (x, y) => x < 128 ? Line(x * Wd / 256) ?? new Paint(4, 9) : Boards(x * Wd / 256, y * 14));
        // the floor: four squares of 2 x 2 slates, each its own (a texel 16 units)
        for (var k = 0; k < 4; k++) { var n = k; slate.Fill(k % 2 * 128, k / 2 * 128, 128, 128, (x, y) => Slate(x * 16 + n * 20480, y * 16 + n * 40960)); }
        stars.Fill(0, 0, 256, 256, (x, y) => Sky((int)x, (int)y, 1 - y / 256, 9, 0.055), 1);
        vault.Fill(0, 0, 256, 256, (x, y) => Sky((int)x, (int)y, 1, 29, 0.04), 1);
        Paint Grain(int ramp, double shade, double by, double x, double y, int seed) => new(ramp, shade + by * (Rand((int)x / 2, (int)y / 2, seed) - 0.5) + by * 0.5 * (Rand((int)x, (int)y, seed + 1) - 0.5));
        things.Fill(64, 0, 64, 64, (x, y) => Grain(3, 8, 1.3, x, y, 41), 1);
        // (the wall's foot: stone in two courses, its blocks' joints)
        things.Fill(128, 0, 64, 64, (x, y) => (int)y % 32 == 0 || ((int)x + ((int)y / 32 % 2 == 0 ? 0 : 32)) % 64 == 0 ? new Paint(14, 6) : Grain(14, 9, 1.2, x, y, 43), 1);
        things.Fill(192, 0, 64, 64, (x, y) => Grain(3, 11, 0.9, x / 2, y, 45), 1);
        things.Fill(0, 64, 64, 64, (x, y) => Grain(12, 13, 0.8, x, y, 47), 1);
        things.Fill(64, 64, 64, 64, (x, y) => Grain(3, 10, 0.9, x, y, 49), 1);
        things.Fill(128, 64, 64, 64, (x, y) => Grain(8, 6, 1.0, x, y, 51), 1);
        foreach (var (row, from) in new[] { (128, 0), (160, NameSplit) })
            things.Fill(0, row, 256, 32, (x, y) =>
                Lettered(Name, from + (int)x / NameTexel, (int)y / NameTexel) && (from > 0 || (int)x / NameTexel < NameSplit) ? new Paint(3, 14) : Grain(8, 6, 1.0, x, y, 51), 1);
        // (the podium's steps: gold, silver and bronze, a number on each)
        for (var k = 0; k < 3; k++)
        {
            var side = k switch { 0 => new Paint(6, 11), 1 => new Paint(3, 10), _ => new Paint(1, 13) };
            var number = (k + 1).ToString();
            // (the number's pixels 3 texels; the second and third's faces half as high as the first's: the picture's lower half theirs)
            int px = k == 0 ? 3 : 2, top = k == 0 ? 5 : 1;
            things.Fill(k * 64, 192, 64, 32, (x, y) =>
                Lettered(number, (int)Math.Floor((x - 32) / px + 2.5), (int)Math.Floor((y - top) / px)) && x - 32 >= -2.5 * px ? new Paint(3, 2) : side, 1);
        }
        things.Fill(192, 64, 64, 140, (x, y) => Leaves((x - 32) * DoorTexel, 140 * DoorTexel - y * DoorTexel));
        return new List<Page> { boards, marks, slate, stars, vault, things };
    }
}

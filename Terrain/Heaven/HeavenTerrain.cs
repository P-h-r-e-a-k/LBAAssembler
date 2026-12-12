using System.IO;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;
using LBAAssembler.Terrain.Temple;

namespace LBAAssembler.Terrain.Heaven;

// The cloud's ground (HeavenDesign's heights) as an island file, as the skate park's is made (SkatePark.ParkTerrain): its cube's settings the
// Elevator Platform's but for the fog -- the sky's pale blue, far off -- each cell a tile of its kind drawn here from nothing in the cloud's
// palette (HeavenPalette). The light is the cloud's own (Light): each vertex's level from the way its ground faces a sun high in the
// south-west and from how deep it lies among its neighbours -- white tops, blue hollows (the palette's shading of the cloud's whites
// runs down into blue, not grey: HeavenPalette.Build). Every triangle past the top's rim is a wall (the game's Col flag).
internal static class HeavenTerrain
{
    public const string LookIsland = "ASCENCE";
    // the sky plane high over the cloud, the light on flat ground, the fog's start and the far plane
    private const int SkyHeight = 30000, NormalLight = 12, StartZFog = 15000, ClipZFar = 34000, SunAlpha = 700;
    private const int Variants = 4;

    public sealed record Result(IslandFile Island, List<string> Log);

    public static Result Build(string gameDirectory, HeavenDesign design, byte[] palette, string fileName)
    {
        var log = new List<string>();
        var source = IslandFile.Load(Path.Combine(gameDirectory, LookIsland + ".ILE"));
        var cubes = design.Cubes().ToList();
        var island = IslandFile.Parse(IslandScaler.NewFile(source, cubes), fileName);
        var settings = source.Cubes.Values.Where(c => c.HasPolygons).OrderByDescending(c => c.Heights.Count(h => h > 0)).First();
        foreach (var (cx, cz) in cubes)
        {
            var cube = island.CubeAt(cx, cz)!;
            cube.Info = (int[])settings.Info.Clone();
            cube.AlphaLight = SunAlpha;
            cube.Info[IslandCube.InfoNbDecors] = 0;
            cube.Info[IslandCube.InfoSkyY] = SkyHeight;
            cube.Info[IslandCube.InfoStartZFog] = StartZFog; cube.Info[IslandCube.InfoClipZFar] = ClipZFar;
            cube.BitField = 0xFFFF;
            for (var i = 6; i < IslandCube.InfoSize; i++) cube.Info[i] = -1;
            for (var z = 0; z <= HeavenDesign.Size; z++)
                for (var x = 0; x <= HeavenDesign.Size; x++)
                    cube.Heights[z * IslandCube.Vertices + x] = (short)Math.Clamp(Math.Round(design.Heights[x, z]), -32000, 32000);
        }
        var all = new List<(int Gx, int Gz)>();
        foreach (var (cx, cz) in cubes) for (var z = 0; z < 64; z++) for (var x = 0; x < 64; x++) all.Add((cx * 64 + x, cz * 64 + z));
        IslandGround.OptimiseDiagonals(island, new Cells(all));

        var pages = new PolarTextures.Pages(island.GroundTexture, PolarTextures.Colours.AsTheyAre(palette), IslandFile.MaxGroundPages);
        pages.Reserve(PolarTextures.Pages.SlotsPerRow - 1);
        // (the cloud's tiles ringed by spare cloud tiles on the page: a polygon's edge may take a texel of the tile next to its own, and a
        // texel of gold or of the platform's own ground showed as a speck on the cloud)
        var order = Enumerable.Range(0, 9).Select(n => ((object)("pad", n), HeavenDesign.Kind.Cloud, n))
            .Concat(new[] { HeavenDesign.Kind.Cloud, HeavenDesign.Kind.Sea }.SelectMany(k => Enumerable.Range(0, Variants).Select(n => ((object)(k, n), k, n))))
            .Concat(Enumerable.Range(9, 8).Select(n => ((object)("pad", n), HeavenDesign.Kind.Cloud, n)))
            .Concat(Enum.GetValues<HeavenDesign.Kind>().Where(k => k is not (HeavenDesign.Kind.Cloud or HeavenDesign.Kind.Sea)).SelectMany(k => Enumerable.Range(0, Variants).Select(n => ((object)(k, n), k, n))));
        foreach (var (key, kind, n) in order)
                if (!pages.Add(key, HeavenTiles.Tile(kind, n), PolarTextures.TileSize, PolarTextures.TileSize))
                    throw new InvalidOperationException($"The cloud's ground textures take more than {IslandFile.MaxGroundPages} pages.");
        island.GroundPages.Clear();
        island.GroundPages.AddRange(pages.List.Skip(1));

        var counts = new Dictionary<HeavenDesign.Kind, int>();
        int most = 0, walls = 0;
        foreach (var (gx, gz) in all)
        {
            var cube = island.CubeAt(gx / 64, gz / 64)!;
            int u = gx % 64, v = gz % 64;
            var kind = design.Kinds[u, v];
            counts[kind] = counts.TryGetValue(kind, out var c) ? c + 1 : 1;
            var (page, tx, ty) = pages.Place[(kind, (int)(Noise.Of(gx, gz, 5) * 1000) % Variants)];
            var diagonal = new IslandPolygon(cube.Polygon(u, v, 0)).Diagonal;
            for (var half = 0; half < 2; half++)
            {
                var definition = IslandGround.TileDefinition(tx, ty, PolarTextures.TileSize, PolarTextures.TileSize, diagonal, half);
                var index = IslandGround.TextureIndexFor(cube, definition);
                if (index >= island.MaxGroundDefinitions) throw new InvalidOperationException($"Cube {cube.Id} needs more than {island.MaxGroundDefinitions} texture definitions.");
                most = Math.Max(most, index + 1);
                // (a wall where the triangle's middle is past the rim)
                var corners = HalfCorners[(diagonal ? 2 : 0) + half];
                double mx = u + corners.Average(k => CornerOffsets[k].X), mz = v + corners.Average(k => CornerOffsets[k].Z);
                var wall = HeavenDesign.Blocked(mx, mz);
                if (wall) walls++;
                var p = new IslandPolygon(cube.Polygon(u, v, half));
                cube.SetPolygon(u, v, half, island.WithGroundTexture(p.With(bank: Land.Bank, texFlag: Land.TexFlag, polyFlag: Land.PolyFlag, sampleStep: Land.SampleStep, codeJeu: 0, col: wall), page, index).Raw);
            }
        }
        log.Add("the cloud's ground: " + string.Join(", ", counts.OrderByDescending(k => k.Value).Select(k => $"{k.Value} {k.Key}")) + $"; {pages.Place.Count} tiles on {pages.Count} page(s), at most {most} texture definitions in its cube; {walls} triangles past the rim walls");

        var bake = BakeOptions.For(island.CubeAt(cubes[0].X, cubes[0].Z)!);
        var vertices = new List<(int, int)>();
        foreach (var (cx, cz) in cubes) for (var z = 0; z <= 64; z++) for (var x = 0; x <= 64; x++) vertices.Add((cx * 64 + x, cz * 64 + z));
        IslandBake.Bake(island, new Cells(vertices), bake);
        foreach (var (cx, cz) in cubes)
        {
            var cube = island.CubeAt(cx, cz)!;
            for (var z = 0; z <= HeavenDesign.Size; z++)
                for (var x = 0; x <= HeavenDesign.Size; x++)
                {
                    var i = z * IslandCube.Vertices + x;
                    cube.Intensity[i] = (byte)((cube.Intensity[i] & 0xF0) | Light(design, x, z));
                }
        }
        return new Result(island, log);
    }

    // The light at a vertex (0-15; NormalLight the tile's colours as they are): how its ground (Shade's heights) faces the sun -- high
    // in the south-west, so what turns to the camera in the south is lit and the east's sides are in shade -- less where it lies in a
    // hollow among its neighbours
    private static int Light(HeavenDesign design, int x, int z)
    {
        double H(int px, int pz) => design.Shade[Math.Clamp(px, 0, HeavenDesign.Size), Math.Clamp(pz, 0, HeavenDesign.Size)];
        double dx = (H(x + 1, z) - H(x - 1, z)) / 1024, dz = (H(x, z + 1) - H(x, z - 1)) / 1024;
        var length = Math.Sqrt(dx * dx + 1 + dz * dz);
        var (nx, ny, nz) = (-dx / length, 1 / length, -dz / length);
        var (sx, sy, sz) = (-0.42, 0.80, 0.43);
        var facing = nx * sx + ny * sy + nz * sz;
        double round = 0; var n = 0;
        for (var a = -2; a <= 2; a++) for (var b = -2; b <= 2; b++) if (a != 0 || b != 0) { round += H(x + a, z + b); n++; }
        var hollow = Math.Clamp((round / n - H(x, z)) / 420, -0.6, 1.2);
        var level = NormalLight + (facing - sy) * 15 - hollow * 4;
        // (the path's paving, flat: as it is)
        return (int)Math.Clamp(Math.Round(level), 2, 15);
    }

    private static readonly int[][] HalfCorners = { new[] { 0, 1, 2 }, new[] { 2, 3, 0 }, new[] { 3, 0, 1 }, new[] { 1, 2, 3 } };
    private static readonly (int X, int Z)[] CornerOffsets = { (0, 0), (0, 1), (1, 1), (1, 0) };

    // (a land cell's flags, SnowTerrain's: textured, Gouraud-lit)
    private static readonly IslandPolygon Land = new IslandPolygon(0).With(bank: 1, texFlag: 3, polyFlag: 0, sampleStep: 2);

    private sealed class Cells(IEnumerable<(int Gx, int Gz)> cells) : IslandRegion
    {
        private readonly List<(int Gx, int Gz)> list = cells.ToList();
        public override IEnumerable<(int Gx, int Gz, double Weight)> Vertices(IslandFile island) => list.Select(c => (c.Gx, c.Gz, 1.0));
        public override (double Gx, double Gz) Center => list.Count == 0 ? (0, 0) : (list.Average(c => c.Gx), list.Average(c => c.Gz));
    }
}

// The cloud's ground tiles, 32 x 32, in its palette's own ramps (HeavenPalette: Cloud, Gold): the cloud's soft white -- hardly a grain,
// each tile's pattern closing on itself, so no cell shows its edges: the billows are the light's -- the path's gold paving, slabs with
// a darker joint and a lit edge, the cloud lapping over its sides in scallops, and the cloud sea's a shade bluer.
internal static class HeavenTiles
{
    private const int Size = PolarTextures.TileSize;

    public static int[] Tile(HeavenDesign.Kind kind, int n)
    {
        var tile = new int[Size * Size];
        var seed = 410 + (int)kind * 17 + n * 7;
        // (noise that closes on itself across the tile: a lattice of `cells` a side, wrapped)
        double Wrapped(double x, double y, int cells, int s)
        {
            double u = x * cells / Size, v = y * cells / Size;
            int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
            double fu = u - i, fv = v - j;
            fu = fu * fu * (3 - 2 * fu); fv = fv * fv * (3 - 2 * fv);
            double L(int a, int b) => Noise.Of(((a % cells) + cells) % cells, ((b % cells) + cells) % cells, seed + s);
            return (L(i, j) * (1 - fu) + L(i + 1, j) * fu) * (1 - fv) + (L(i, j + 1) * (1 - fu) + L(i + 1, j + 1) * fu) * fv;
        }
        // (a level between two of a ramp's colours: dithered by place)
        int Step(double level, int x, int y) => (int)Math.Floor(level + ((x * 7 + y * 13) % 8) / 8.0);
        int Cloud(int x, int y, double shade = 0)
            => HeavenPalette.Cloud + Math.Clamp(Step(HeavenPalette.CloudFlat + shade + (Wrapped(x, y, 4, 0) - 0.5) * 2.6 + (Wrapped(x, y, 8, 1) - 0.5) * 1.3, x, y), 0, 15);
        int Gold(int x, int y)
        {
            // slabs of 16: a dark joint, a lit edge inside its north and west, a shaded one inside its south and east
            int sx = x % 16, sy = y % 16;
            if (sx == 0 || sy == 0) return HeavenPalette.Gold + 4;
            var level = 10.2 + (Wrapped(x, y, 4, 2) - 0.5) * 2.2 + (Noise.Of(x / 16 + n * 3, y / 16 + n * 5, seed) - 0.5) * 1.6;
            if (sx == 1 || sy == 1) level += 2.5;
            if (sx == 15 || sy == 15) level -= 2;
            return HeavenPalette.Gold + Math.Clamp(Step(level, x, y), 0, 15);
        }
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                // how far the cloud laps over the paving from this tile's outer side (pixels): scallops
                double Lap(int along) => 9 + 2.2 * Math.Sin(along * Math.PI / 8) + 1.6 * Math.Sin(along * Math.PI / 16 + 1);
                int Lapped(double into, int along)
                {
                    var lap = Lap(along);
                    if (into >= lap) return into < lap + 1.5 ? HeavenPalette.Gold + 5 : Gold(x, y);
                    return Cloud(x, y, into > lap - 2.5 ? -2.2 : 0);
                }
                tile[y * Size + x] = kind switch
                {
                    HeavenDesign.Kind.Path => Gold(x, y),
                    HeavenDesign.Kind.PathWest => Lapped(x, y),
                    HeavenDesign.Kind.PathEast => Lapped(Size - 1 - x, y),
                    HeavenDesign.Kind.PathHead => Lapped(Math.Min(y, Math.Min(x, Size - 1 - x) + 100), x),
                    HeavenDesign.Kind.PathFoot => Lapped(Math.Min(Size - 1 - y, Math.Min(x, Size - 1 - x) + 100), x),
                    HeavenDesign.Kind.Sea => Cloud(x, y, -1.2),
                    _ => Cloud(x, y),
                };
            }
        return tile;
    }
}

// The cloud's palette: the Elevator Platform's (RESS.HQR 37, island 10's) with four of its ramps -- the ones Twinsen's bodies hardly
// use: 7, 9, 10 and 11 -- made the cloud's own:
//   - Cloud (7): from a soft blue-lilac shade up to white -- the ground's tiles, the cloud's bodies, God's hair;
//   - Gold (9): from a deep amber up to a pale bright gold -- the path, the throne's and the gates' gilding (and his words' colour);
//   - Sky (10): the sky's blues, deep to pale;
//   - Pearl (11): a warm white with a rose-lilac shade -- his robe, the gates.
// A body's polygon runs up its ramp with the light; the ground is shaded by the palette's table (a row a light level and a fog level):
// the table here is TemplePalette's -- each colour times the level's ratio, faded to the haze -- but for the Cloud ramp, whose shade
// runs down its own ramp into blue and never to grey, and whose light runs up to white. Its sky and sea: a clear bright blue sky with
// a few wisps, a sea of cloud tops.
internal static class HeavenPalette
{
    public const int Source = 37, SourceSky = 21;
    public const int Cloud = 7 * 16, Gold = 9 * 16, SkyBlue = 10 * 16, Pearl = 11 * 16;
    // the cloud tile's own level on its ramp: lit flat as it is; the light's levels run it this many steps each up or down
    public const double CloudFlat = 11.5, StepsALevel = 1.0;
    public static readonly (int R, int G, int B) Haze = (176, 204, 242);

    private static readonly (double At, int R, int G, int B)[] CloudStops = { (0, 112, 134, 204), (4, 146, 168, 224), (8, 188, 204, 240), (12, 226, 234, 251), (15, 255, 255, 255) };
    private static readonly (double At, int R, int G, int B)[] GoldStops = { (0, 84, 46, 6), (4, 150, 96, 16), (8, 214, 158, 36), (11, 246, 204, 72), (13, 255, 228, 120), (15, 255, 246, 190) };
    private static readonly (double At, int R, int G, int B)[] SkyStops = { (0, 40, 84, 176), (5, 66, 124, 214), (10, 110, 168, 238), (15, 190, 222, 250) };
    private static readonly (double At, int R, int G, int B)[] PearlStops = { (0, 122, 100, 138), (5, 176, 156, 186), (10, 226, 212, 222), (13, 246, 238, 236), (15, 255, 252, 244) };

    private static (double R, double G, double B) Along((double At, int R, int G, int B)[] stops, double at)
    {
        at = Math.Clamp(at, stops[0].At, stops[^1].At);
        for (var k = 0; k + 1 < stops.Length; k++)
            if (at <= stops[k + 1].At)
            {
                var t = (at - stops[k].At) / (stops[k + 1].At - stops[k].At);
                return (stops[k].R + (stops[k + 1].R - stops[k].R) * t, stops[k].G + (stops[k + 1].G - stops[k].G) * t, stops[k].B + (stops[k + 1].B - stops[k].B) * t);
            }
        return (stops[^1].R, stops[^1].G, stops[^1].B);
    }

    public static TemplePalette.Result Build(byte[] sourceXpl)
    {
        var source = (byte[])sourceXpl.Clone();
        var at = BitConverter.ToInt32(source, 4);
        foreach (var (ramp, stops) in new[] { (Cloud, CloudStops), (Gold, GoldStops), (SkyBlue, SkyStops), (Pearl, PearlStops) })
            for (var i = 0; i < 16; i++)
            {
                var (r, g, b) = Along(stops, i);
                source[at + (ramp + i) * 3] = (byte)Math.Round(r); source[at + (ramp + i) * 3 + 1] = (byte)Math.Round(g); source[at + (ramp + i) * 3 + 2] = (byte)Math.Round(b);
            }
        var built = TemplePalette.Build(source, new byte[768], new long[256], maxShift: 0, fogRgb: Haze);
        // the Cloud ramp's shading: down and up its own ramp
        var xpl = built.Xpl;
        var pal = built.Palette;
        int Near(double r, double g, double b)
        {
            var best = 16; var bestD = double.MaxValue;
            for (var p = 16; p <= 239; p++)
            {
                double dr = r - pal[p * 3], dg = g - pal[p * 3 + 1], db = b - pal[p * 3 + 2];
                var d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }
        var fogSlot = BitConverter.ToInt32(xpl, 32);
        double fr = pal[fogSlot * 3], fg = pal[fogSlot * 3 + 1], fb = pal[fogSlot * 3 + 2];
        for (var fog = 0; fog < 16; fog++)
            for (var level = 0; level < 16; level++)
                for (var i = 0; i < 16; i++)
                {
                    var (r, g, b) = Along(CloudStops, i + (level - TemplePalette.NormalLevel) * StepsALevel);
                    var f = fog / 15.0;
                    xpl[TemplePalette.FogAt + (level + 16 * fog) * 256 + Cloud + i] = fog == 0 && level == TemplePalette.NormalLevel ? (byte)(Cloud + i) : (byte)Near(r + (fr - r) * f, g + (fg - g) * f, b + (fb - b) * f);
                }
        return built;
    }

    // RESS.HQR's SKYSEA entry, 256 x 256 (TemplePalette.Sky's layout): the sea the left half of the top 128 rows -- cloud tops -- the sky
    // the right half -- a clear blue with a few wisps -- each repeating across its 128 x 128 square.
    public static byte[] Sky(byte[] palette)
    {
        var sky = new byte[256 * 256];
        var random = new Random(4406);
        int[] scales = { 4, 8, 16, 32 };
        var lattices = scales.Select(n => Enumerable.Range(0, n * n).Select(_ => random.NextDouble()).ToArray()).ToArray();
        double Fbm(int x, int y)
        {
            double sum = 0, weight = 0, amp = 1;
            for (var o = 0; o < scales.Length; o++)
            {
                var n = scales[o];
                double u = x * n / 128.0, v = y * n / 128.0;
                int i0 = (int)Math.Floor(u), j0 = (int)Math.Floor(v);
                double fu = u - i0, fv = v - j0;
                fu = fu * fu * (3 - 2 * fu); fv = fv * fv * (3 - 2 * fv);
                double L(int i, int j) => lattices[o][((j % n + n) % n) * n + (i % n + n) % n];
                sum += ((L(i0, j0) * (1 - fu) + L(i0 + 1, j0) * fu) * (1 - fv) + (L(i0, j0 + 1) * (1 - fu) + L(i0 + 1, j0 + 1) * fu) * fv) * amp;
                weight += amp; amp *= 0.55;
            }
            return sum / weight;
        }
        int Dither(double level, int x, int y) => (int)Math.Clamp(Math.Floor(level + ((x * 5 + y * 11) % 8) / 8.0), 0, 15);
        for (var y = 0; y < 128; y++)
            for (var x = 0; x < 128; x++)
            {
                // the sky: its blue, a few thin wisps drawn out east to west
                var wisp = Math.Clamp((Fbm(x, (y * 3) % 128) - 0.6) / 0.22, 0, 1);
                sky[y * 256 + 128 + x] = (byte)(wisp > 0.72 ? Cloud + Dither(9 + 6 * (wisp - 0.72) / 0.28, x, y) : SkyBlue + Dither(7.5 + 7.5 * wisp / 0.72 + (Fbm(y, x) - 0.5) * 1.5, x, y));
                // the sea: cloud tops, round and white over blue hollows
                var top = 1 - Math.Abs(Fbm(x, y) - 0.5) * 3.4;
                sky[y * 256 + x] = (byte)(Cloud + Dither(4.5 + 8.5 * Math.Clamp(top, 0, 1), x, y));
            }
        return sky;
    }
}

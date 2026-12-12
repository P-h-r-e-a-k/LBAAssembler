using System.IO;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;
using LBAAssembler.Terrain.Temple;

namespace LBAAssembler.Terrain.Heaven;

// The cloud's ground (HeavenDesign's heights) as an island file, as the skate park's is made (SkatePark.ParkTerrain): its cube's settings the
// Elevator Platform's but for the fog -- the sky's pale blue, far off -- each cell a tile of its kind drawn here from nothing in the cloud's
// palette (HeavenPalette), the light baked from the cube's sun.
internal static class HeavenTerrain
{
    public const string LookIsland = "ASCENCE";
    // the sky plane high over the banks, the light on flat ground, the fog's start and the far plane
    private const int SkyHeight = 24000, NormalLight = 12, StartZFog = 16000, ClipZFar = 32000, SunAlpha = 700;
    private const double SlopeLight = 0.8;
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
        foreach (var kind in Enum.GetValues<HeavenDesign.Kind>())
            for (var n = 0; n < Variants; n++)
                if (!pages.Add((kind, n), HeavenTiles.Tile(kind, n, palette), PolarTextures.TileSize, PolarTextures.TileSize))
                    throw new InvalidOperationException($"The cloud's ground textures take more than {IslandFile.MaxGroundPages} pages.");
        island.GroundPages.Clear();
        island.GroundPages.AddRange(pages.List.Skip(1));

        var counts = new Dictionary<HeavenDesign.Kind, int>();
        var most = 0;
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
                var p = new IslandPolygon(cube.Polygon(u, v, half));
                cube.SetPolygon(u, v, half, island.WithGroundTexture(p.With(bank: Land.Bank, texFlag: Land.TexFlag, polyFlag: Land.PolyFlag, sampleStep: Land.SampleStep, codeJeu: 0), page, index).Raw);
            }
        }
        log.Add("the cloud's ground: " + string.Join(", ", counts.OrderByDescending(k => k.Value).Select(k => $"{k.Value} {k.Key}")) + $"; {pages.Place.Count} tiles on {pages.Count} page(s), at most {most} texture definitions in its cube");

        var bake = BakeOptions.For(island.CubeAt(cubes[0].X, cubes[0].Z)!);
        bake.TerrainShadows = true;
        var vertices = new List<(int, int)>();
        foreach (var (cx, cz) in cubes) for (var z = 0; z <= 64; z++) for (var x = 0; x <= 64; x++) vertices.Add((cx * 64 + x, cz * 64 + z));
        IslandBake.Bake(island, new Cells(vertices), bake);
        var flat = cubes.SelectMany(c => island.CubeAt(c.X, c.Z)!.Intensity).GroupBy(b => b & 15).OrderByDescending(g => g.Count()).First().Key;
        foreach (var (cx, cz) in cubes)
        {
            var cube = island.CubeAt(cx, cz)!;
            for (var i = 0; i < cube.Intensity.Length; i++)
                cube.Intensity[i] = (byte)((cube.Intensity[i] & 0xF0) | Math.Clamp(NormalLight + (int)Math.Round(((cube.Intensity[i] & 15) - flat) * SlopeLight), 0, 15));
        }
        return new Result(island, log);
    }

    // (a land cell's flags, SnowTerrain's: textured, Gouraud-lit)
    private static readonly IslandPolygon Land = new IslandPolygon(0).With(bank: 1, texFlag: 3, polyFlag: 0, sampleStep: 2);

    private sealed class Cells(IEnumerable<(int Gx, int Gz)> cells) : IslandRegion
    {
        private readonly List<(int Gx, int Gz)> list = cells.ToList();
        public override IEnumerable<(int Gx, int Gz, double Weight)> Vertices(IslandFile island) => list.Select(c => (c.Gx, c.Gz, 1.0));
        public override (double Gx, double Gz) Center => list.Count == 0 ? (0, 0) : (list.Average(c => c.Gx), list.Average(c => c.Gz));
    }
}

// The cloud's ground tiles, 32 x 32, in its palette: the cloud's soft white, its shaded hollows, the banks' deeper billows, the path's pale
// gold paving, the cloud sea's tops.
internal static class HeavenTiles
{
    private const int Size = PolarTextures.TileSize;

    public static int[] Tile(HeavenDesign.Kind kind, int n, byte[] palette) => Rgb(kind, n).Select(c => SnowColour.Nearest(palette, c.R, c.G, c.B)).ToArray();

    public static (double R, double G, double B)[] Rgb(HeavenDesign.Kind kind, int n)
    {
        var tile = new (double R, double G, double B)[Size * Size];
        var seed = 410 + (int)kind * 17 + n * 7;
        double N(int x, int y, double scale, int s) => Noise.Fbm(x / scale, y / scale, 2, seed + s);
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                double a = N(x, y, 9, 0), b = N(x, y, 3, 1);
                tile[y * Size + x] = kind switch
                {
                    HeavenDesign.Kind.Cloud => Mix((222, 230, 244), (252, 252, 255), a * 0.75 + b * 0.25),
                    HeavenDesign.Kind.Shade => Mix((196, 208, 230), (232, 238, 250), a * 0.7 + b * 0.3),
                    HeavenDesign.Kind.Bank => Mix((182, 196, 224), (246, 248, 255), a * 0.8 + b * 0.2),
                    HeavenDesign.Kind.Path => (x % 16 == 0 || y % 16 == 0) ? (196, 160, 84) : Mix((232, 200, 120), (250, 226, 156), a * 0.6 + b * 0.4),
                    _ => Mix((176, 192, 222), (240, 244, 252), a * 0.8 + b * 0.2),
                };
            }
        return tile;
    }

    private static (double R, double G, double B) Mix((double R, double G, double B) a, (double R, double G, double B) b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return (a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }
}

// The cloud's palette: the Elevator Platform's (RESS.HQR 37, island 10's -- its people's colours kept) with the cloud's whites, blues and
// golds given slots of their own, its fog the sky's pale blue (TemplePalette, as the Temple of Bu's). Its sky and sea: a clear blue sky with
// a few wisps, a sea of cloud tops.
internal static class HeavenPalette
{
    public const int Source = 37, SourceSky = 21;
    public static readonly (int R, int G, int B) Haze = (184, 206, 238);
    public static readonly (int R, int G, int B)[] Colours =
    {
        (252, 252, 255), (240, 244, 252), (228, 234, 248), (214, 222, 240), (200, 210, 232), (186, 198, 226), (172, 186, 218),   // cloud whites to shade
        (232, 200, 120), (250, 226, 156), (196, 160, 84),                                                                           // the path's gold
        (96, 150, 226), (120, 170, 236), (148, 190, 242), (176, 208, 246), (70, 124, 208),                                         // the sky's blues
    };

    public static TemplePalette.Result Build(byte[] sourceXpl)
    {
        var fake = new byte[768];
        var counts = new long[256];
        for (var c = 0; c < Colours.Length; c++)
        {
            fake[c * 3] = (byte)Colours[c].R; fake[c * 3 + 1] = (byte)Colours[c].G; fake[c * 3 + 2] = (byte)Colours[c].B;
            counts[c] = Colours.Length - c;
        }
        return TemplePalette.Build(sourceXpl, fake, counts, maxShift: 40, fogRgb: Haze);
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
        byte Near(double r, double g, double b) => (byte)SnowColour.Nearest(palette, r, g, b);
        for (var y = 0; y < 128; y++)
            for (var x = 0; x < 128; x++)
            {
                var wisp = Math.Clamp((Fbm(x, y) - 0.55) / 0.25, 0, 1);
                sky[y * 256 + 128 + x] = Near(110 + 130 * wisp, 164 + 80 * wisp, 236 + 16 * wisp);
                var top = Fbm((x * 2) % 128, y);
                sky[y * 256 + x] = Near(186 + 66 * top, 198 + 56 * top, 226 + 29 * top);
            }
        return sky;
    }
}

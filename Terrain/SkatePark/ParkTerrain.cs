using System.IO;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;
using LBAAssembler.Terrain.Temple;

namespace LBAAssembler.Terrain.SkatePark;

// The park's ground (ParkDesign's heights) as an island file, as the Long Table's is made (HarvestTerrain): its cubes' settings the Wannies'
// outside cube's but for the fog -- black, as the Temple of Bu's void, from StartZFog to the far plane -- each cell a tile of its own kind
// drawn here from nothing in the park's palette (ParkPalette), the light baked from the cubes' sun.
internal static class ParkTerrain
{
    public const string LookIsland = "PLATFORM";
    // the sky plane well over the cliffs (black: ParkPalette.Sky), the light on flat ground (SnowTerrain's), the black fog's start and end
    private const int SkyHeight = 20000, NormalLight = 12, StartZFog = 14000, ClipZFar = 32000, SunAlpha = 640;
    private const double SlopeLight = 0.8;
    private const int Variants = 4;

    public sealed record Result(IslandFile Island, List<string> Log);

    public static Result Build(string gameDirectory, ParkDesign design, byte[] palette, string fileName)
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
            // (the sun high, the cave's lamps over it: the models' faces lit as the ground is -- the source cube's low sun from one side lit
            // the vert ramp's walls and left its floor dark, 2026-12-02; the ground's own light is made level on the flat anyway, below)
            cube.AlphaLight = SunAlpha;
            cube.Info[IslandCube.InfoNbDecors] = 0;
            cube.Info[IslandCube.InfoSkyY] = SkyHeight;
            cube.Info[IslandCube.InfoStartZFog] = StartZFog; cube.Info[IslandCube.InfoClipZFar] = ClipZFar;
            cube.BitField = 0xFFFF;
            for (var i = 6; i < IslandCube.InfoSize; i++) cube.Info[i] = -1;
            int u0 = (cx - ParkDesign.CubeX0) * 64, v0 = (cz - ParkDesign.CubeZ0) * 64;
            for (var z = 0; z <= 64; z++)
                for (var x = 0; x <= 64; x++)
                    cube.Heights[z * IslandCube.Vertices + x] = (short)Math.Clamp(Math.Round(design.Heights[u0 + x, v0 + z]), -32000, 32000);
        }
        var all = new List<(int Gx, int Gz)>();
        foreach (var (cx, cz) in cubes) for (var z = 0; z < 64; z++) for (var x = 0; x < 64; x++) all.Add((cx * 64 + x, cz * 64 + z));
        IslandGround.OptimiseDiagonals(island, new Cells(all));

        var pages = new PolarTextures.Pages(island.GroundTexture, PolarTextures.Colours.AsTheyAre(palette), IslandFile.MaxGroundPages);
        pages.Reserve(PolarTextures.Pages.SlotsPerRow - 1);
        foreach (var kind in Enum.GetValues<ParkDesign.Kind>())
            for (var n = 0; n < Variants; n++)
                if (!pages.Add((kind, n), ParkTiles.Tile(kind, n, palette), PolarTextures.TileSize, PolarTextures.TileSize))
                    throw new InvalidOperationException($"The park's ground textures take more than {IslandFile.MaxGroundPages} pages.");
        island.GroundPages.Clear();
        island.GroundPages.AddRange(pages.List.Skip(1));

        var counts = new Dictionary<ParkDesign.Kind, int>();
        var most = 0;
        foreach (var (gx, gz) in all)
        {
            var cube = island.CubeAt(gx / 64, gz / 64)!;
            int u = gx - ParkDesign.CubeX0 * 64, v = gz - ParkDesign.CubeZ0 * 64;
            var kind = design.Kinds[u, v];
            counts[kind] = counts.TryGetValue(kind, out var c) ? c + 1 : 1;
            var (page, tx, ty) = pages.Place[(kind, (int)(Noise.Of(gx, gz, 5) * 1000) % Variants)];
            var diagonal = new IslandPolygon(cube.Polygon(gx % 64, gz % 64, 0)).Diagonal;
            for (var half = 0; half < 2; half++)
            {
                var definition = IslandGround.TileDefinition(tx, ty, PolarTextures.TileSize, PolarTextures.TileSize, diagonal, half);
                var index = IslandGround.TextureIndexFor(cube, definition);
                if (index >= island.MaxGroundDefinitions) throw new InvalidOperationException($"Cube {cube.Id} needs more than {island.MaxGroundDefinitions} texture definitions.");
                most = Math.Max(most, index + 1);
                var p = new IslandPolygon(cube.Polygon(gx % 64, gz % 64, half));
                cube.SetPolygon(gx % 64, gz % 64, half, island.WithGroundTexture(p.With(bank: Land.Bank, texFlag: Land.TexFlag, polyFlag: Land.PolyFlag, sampleStep: Land.SampleStep, codeJeu: 0), page, index).Raw);
            }
        }
        log.Add($"the park's sun: alpha {island.CubeAt(cubes[0].X, cubes[0].Z)!.AlphaLight} (was {settings.AlphaLight}), beta {settings.BetaLight}");
        log.Add("the park's ground: " + string.Join(", ", counts.OrderByDescending(k => k.Value).Select(k => $"{k.Value} {k.Key}")) + $"; {pages.Place.Count} tiles on {pages.Count} page(s), at most {most} texture definitions in a cube");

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

// The park's ground tiles, 32 x 32 (a cell, 0.72 m), in its palette: poured concrete with its slabs' joints, the ramps' smooth trowelled
// concrete, the cave's rock, the upper tier's deck boards, glowing lava with its dark crust, the office's gravel, the steps' treads.
internal static class ParkTiles
{
    private const int Size = PolarTextures.TileSize;

    public static int[] Tile(ParkDesign.Kind kind, int n, byte[] palette) => Rgb(kind, n).Select(c => SnowColour.Nearest(palette, c.R, c.G, c.B)).ToArray();

    // (its colours, before the palette: the graffiti's walls under them -- ParkGraffiti)
    public static (double R, double G, double B)[] Rgb(ParkDesign.Kind kind, int n)
    {
        var tile = new (double R, double G, double B)[Size * Size];
        var seed = 70 + (int)kind * 13 + n * 5;
        double N(int x, int y, double scale, int s) => Noise.Fbm(x / scale, y / scale, 2, seed + s);
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                double a = N(x, y, 8, 0), b = N(x, y, 3, 1);
                tile[y * Size + x] = kind switch
                {
                    // (a joint along the slab's edge every second cell: the tile's own left and top edges in two of the four variants)
                    ParkDesign.Kind.Concrete => (n % 2 == 0 && x == 0) || (n >= 2 && y == 0) ? (104, 102, 98) : Mix((150, 148, 142), (172, 170, 162), a * 0.7 + b * 0.3),
                    ParkDesign.Kind.Smooth => Mix((178, 176, 170), (198, 196, 188), a * 0.5 + b * 0.2),
                    // (low and broad: the cliffs stretch a tile up their whole face, and fine specks came out as streaks like rain)
                    ParkDesign.Kind.Rock => Mix((56, 48, 44), (84, 74, 66), N(x, y, 12, 2) * 0.85 + b * 0.15),
                    ParkDesign.Kind.Deck => y % 8 == 0 ? (58, 40, 28) : Mix((120, 84, 52), (150, 108, 66), b * 0.6 + (y / 8 % 2) * 0.3),
                    ParkDesign.Kind.Lava => b > 0.62 ? (86, 30, 20) : Mix((228, 84, 20), (252, 178, 44), a),
                    ParkDesign.Kind.Gravel => Mix((104, 94, 84), (134, 122, 106), b),
                    _ => y >= Size - 3 ? (92, 90, 86) : Mix((160, 158, 152), (180, 178, 170), a * 0.6 + b * 0.4),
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

// The park's palette: the Wannies' (RESS.HQR 33, island 6's -- its people's colours kept) with the park's ground colours given slots of
// their own, and its fog black (TemplePalette, as the Temple of Bu's): the cave fades into the dark beyond the light. Its sky: black.
internal static class ParkPalette
{
    public const int Source = 33;
    public static readonly (int R, int G, int B)[] Colours =
    {
        (150, 148, 142), (172, 170, 162), (104, 102, 98), (178, 176, 170), (198, 196, 188),      // concrete, its joints, the smooth ramps
        (52, 44, 40), (72, 62, 56), (92, 80, 70),                                                  // the cave's rock
        (120, 84, 52), (150, 108, 66), (58, 40, 28),                                               // deck boards
        (228, 84, 20), (252, 178, 44), (86, 30, 20), (244, 130, 30),                               // lava, its crust
        (104, 94, 84), (134, 122, 106),                                                            // gravel
        (160, 158, 152), (92, 90, 86),                                                             // the steps
        // (a neutral grey ramp: the light's darker levels of the concrete find greys, not the palette's mauves -- banded purple without)
        (36, 36, 36), (50, 50, 49), (64, 64, 62), (78, 78, 76), (92, 92, 90), (106, 106, 104), (120, 120, 118), (134, 134, 132),
        (210, 210, 206), (224, 224, 220),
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
        return TemplePalette.Build(sourceXpl, fake, counts, maxShift: 40);
    }

    // RESS.HQR's SKYSEA entry (256 x 256: the sea and the sky): all black -- the cave's void past its rock
    public static byte[] Sky() => new byte[256 * 256];
}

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
    private const int SkyHeight = (int)ParkDesign.Roof, StartZFog = 14000, ClipZFar = 32000, SunAlpha = 640;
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
            // (the concrete's saw-cut joints: a slab every four cells each way, 2.9 m -- its variants the tile with a joint along its
            // first column, its first row, both or neither; they were strewn by chance, a maze of lines)
            var variant = kind == ParkDesign.Kind.Concrete ? (u % 4 == 0 ? 1 : 0) | (v % 4 == 0 ? 2 : 0) : (int)(Noise.Of(gx, gz, 5) * 1000) % Variants;
            var (page, tx, ty) = pages.Place[(kind, variant)];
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
        // (the ground's light: the hall's lamps at each of its points -- ParkLight -- in place of the sun's)
        foreach (var (cx, cz) in cubes)
        {
            var cube = island.CubeAt(cx, cz)!;
            int u0 = (cx - ParkDesign.CubeX0) * 64, v0 = (cz - ParkDesign.CubeZ0) * 64;
            for (var z = 0; z <= 64; z++)
                for (var x = 0; x <= 64; x++)
                {
                    int u = u0 + x, v = v0 + z;
                    double H(int a, int b) => design.Heights[Math.Clamp(a, 0, ParkDesign.Width), Math.Clamp(b, 0, ParkDesign.Depth)];
                    var n = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3((float)(H(u - 1, v) - H(u + 1, v)), 1024, (float)(H(u, v - 1) - H(u, v + 1))));
                    var level = ParkLight.Level(new System.Numerics.Vector3(u * 512, (float)H(u, v), v * 512), n);
                    // (past the walls: the rock's own dark -- the camera looks in over it from outside)
                    if (ParkDesign.Inside(u, v) < -ParkDesign.WallOut - 0.3) level = 0;
                    var i = z * IslandCube.Vertices + x;
                    cube.Intensity[i] = (byte)((cube.Intensity[i] & 0xF0) | Math.Clamp((int)Math.Round(level), 0, 15));
                }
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
                    // (a joint along the slab's edge: the tile's own first column in variants 1 and 3, its first row in 2 and 3)
                    ParkDesign.Kind.Concrete => ((n & 1) != 0 && x == 0) || ((n & 2) != 0 && y == 0) ? (104, 102, 98) : Mix((150, 148, 142), (172, 170, 162), a * 0.7 + b * 0.3),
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
    // (2026-12-24: the hall's light is baked from dark to bright, and the engine shades a texture through the palette's light table --
    // each colour times the level's ratio, the palette's nearest: a ramp of each of the park's materials from nearly black to nearly
    // white, so a concrete in the dark is a dark grey and not the Wannies' olive or mauve)
    public static readonly (int R, int G, int B)[] Colours = Ramp((178, 176, 168), 22, 0.12, 1.42)        // concrete: warm greys
        .Concat(Ramp((90, 78, 68), 11, 0.16, 1.35))                                                        // the rock
        .Concat(Ramp((150, 108, 66), 8, 0.2, 1.3))                                                         // deck boards, timber
        .Concat(Ramp((186, 152, 102), 6, 0.3, 1.25))                                                       // plywood
        .Concat(new[] { (228, 84, 20), (252, 178, 44), (86, 30, 20), (244, 130, 30), (160, 52, 16) })      // lava, its crust
        .Concat(Ramp((64, 132, 168), 5, 0.3, 1.3)).Concat(Ramp((30, 78, 132), 3, 0.4, 1.2))                // the pool's tiles
        .Concat(Ramp((204, 196, 176), 4, 0.5, 1.2))                                                        // coping blocks
        .Concat(new[] { (252, 244, 200), (214, 170, 40), (150, 96, 56), (96, 58, 36) })                    // a lamp's glass, hazard yellow, rust
        .ToArray();
    public static readonly (int R, int G, int B) Fog = (36, 31, 27);
    private static IEnumerable<(int R, int G, int B)> Ramp((int R, int G, int B) c, int n, double lo, double hi) =>
        Enumerable.Range(0, n).Select(i => { var s = lo + (hi - lo) * i / (n - 1); return ((int)Math.Min(255, c.R * s), (int)Math.Min(255, c.G * s), (int)Math.Min(255, c.B * s)); });

    public static TemplePalette.Result Build(byte[] sourceXpl)
    {
        var fake = new byte[768];
        var counts = new long[256];
        for (var c = 0; c < Colours.Length; c++)
        {
            fake[c * 3] = (byte)Colours[c].R; fake[c * 3 + 1] = (byte)Colours[c].G; fake[c * 3 + 2] = (byte)Colours[c].B;
            counts[c] = Colours.Length - c;
        }
        // (the fog the rock's own dark, not black: what is past the far plane, and what shows past a wall's back, is the mine going on
        // in the dark -- black, it was a hole in the picture)
        return TemplePalette.Build(sourceXpl, fake, counts, maxShift: 40, fogRgb: Fog);
    }

    // RESS.HQR's SKYSEA entry (256 x 256: the sea and the sky): all black -- the cave's void past its rock
    // (2026-12-24: the mine's roof -- the engine's sky is a plane of this picture's right half, 128 texels over an eighth of a cube, 8 units
    // a texel... a texel 32 units: dark rock in broad beds with cracks, drawn dim (the plane takes no light but the fog's dark))
    public static byte[] Sky(byte[] palette)
    {
        var sky = new byte[256 * 256];
        for (var y = 0; y < 256; y++)
            for (var x = 0; x < 128; x++)
            {
                // (it repeats every 128 both ways)
                double N(double scale, int seed)
                {
                    double fx = x / 128.0, fy = (y % 128) / 128.0;
                    double a = Noise.Fbm(x / scale, (y % 128) / scale, 3, seed), b = Noise.Fbm((x - 128) / scale, (y % 128) / scale, 3, seed),
                        c = Noise.Fbm(x / scale, (y % 128 - 128) / scale, 3, seed), d = Noise.Fbm((x - 128) / scale, (y % 128 - 128) / scale, 3, seed);
                    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
                }
                var beds = N(34, 91) * 0.7 + N(9, 92) * 0.3;
                var crack = Math.Abs(N(20, 93) - 0.5) < 0.012 ? 0.45 : 1;
                var v = (0.55 + 0.9 * beds) * crack;
                sky[y * 256 + 128 + x] = (byte)SnowColour.Nearest(palette, 30 * v, 25 * v, 22 * v);
                // (the left half, the sea's -- the engine draws it under any hole in the ground, and where the ground near the camera is
                // cut off at the near plane: the same rock, darker; black, it was a hole in the picture)
                sky[y * 256 + x] = (byte)SnowColour.Nearest(palette, 24 * v, 20 * v, 18 * v);
            }
        return sky;
    }
}

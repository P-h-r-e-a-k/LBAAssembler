using LbaBodyStudio;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's object textures (2026-12-24: "surfaces that tell what they are"): tiles of 32 texels (0.9 m at 20 units a texel) drawn here
// from nothing, each on the page of the island's object pages that the piece using it is on (a body's textures are all on its decor's
// page: IslandFile.DecorPageShift), put there when first asked for; and the plain colours' swatches (Mesh.Plain), 64 to a slot.
internal static partial class ParkModels
{
    private const int MaxPages = 6;
    // Smooth: steel-trowelled concrete (flat and ledge tops); Trans: the transitions' concrete, a tone darker and bluer, wheel marks up it;
    // Panel: board-marked concrete (sides, walls); Planks: deck boards; Worn: a ledge's top, waxed edges; Ply: a plywood sheet's face;
    // Sheet: a ramp's plywood skin, its sheets' joints and screw rows; Rock0-2: the mine's rock in beds; Timber: a mine timber, rough sawn;
    // Coping: a pool's coping blocks, one a tile; Tile: the pool's band of tiles; Hazard: yellow and black stripes; Tin: corrugated iron;
    // Rust: rusty steel plate; PaintRed, PaintBlue, PaintYellow: a ledge's concrete painted, the paint chipped off along its top
    private enum Tex { Smooth, Planks, Panel, Worn, Ply, Trans, Sheet, Rock0, Rock1, Rock2, Timber, Coping, Tile, Hazard, Tin, Rust, PaintRed, PaintBlue, PaintYellow }

    private static Atlas? atlas;
    private static int currentPage;
    private static readonly Dictionary<Body, int> pageOf = new(ReferenceEqualityComparer.Instance);
    public static int PageOf(Body body) => pageOf.TryGetValue(body, out var p) ? p : 0;
    // the pieces made inside `make` have their textures on `page`
    private static void OnPage(int page, Action make)
    {
        var was = currentPage;
        currentPage = page;
        try { make(); } finally { currentPage = was; }
    }

    private sealed class Atlas(PolarTextures.Pages pages, byte[] palette)
    {
        private readonly Dictionary<(int Page, int Colour), (int X, int Y, int Sx, int Sy)> swatches = new();
        private readonly Dictionary<int, (int X, int Y, int Used)> swatchSlot = new();

        public (int X, int Y) Tile(Tex tex, int page)
        {
            var key = (tex, page);
            if (!pages.Place.ContainsKey(key))
            {
                var tile = Rgb(tex).Select(c => SnowColour.Nearest(palette, c.R, c.G, c.B)).ToArray();
                if (!pages.Add(key, tile, PolarTextures.TileSize, PolarTextures.TileSize, page)) throw new InvalidOperationException($"the park's object page {page} is full");
            }
            var p = pages.Place[key];
            return (p.X, p.Y);
        }

        // a colour's swatch on a page: its slot's corner and the swatch's own, 4 texels square
        public (int X, int Y, int Sx, int Sy) Swatch(int colour, int page)
        {
            if (swatches.TryGetValue((page, colour), out var known)) return known;
            if (!swatchSlot.TryGetValue(page, out var slot) || slot.Used >= 64)
            {
                var key = ("swatches", page, swatches.Count);
                if (!pages.Add(key, new int[PolarTextures.TileSize * PolarTextures.TileSize], PolarTextures.TileSize, PolarTextures.TileSize, page))
                    throw new InvalidOperationException($"the park's object page {page} is full");
                var p = pages.Place[key];
                slot = (p.X, p.Y, 0);
            }
            int sx = slot.Used % 8 * 4, sy = slot.Used / 8 * 4;
            for (var j = 0; j < 4; j++)
                for (var k = 0; k < 4; k++)
                    pages.List[page][(slot.Y + sy + j) * 256 + slot.X + sx + k] = (byte)colour;
            swatchSlot[page] = (slot.X, slot.Y, slot.Used + 1);
            return swatches[(page, colour)] = (slot.X, slot.Y, sx, sy);
        }
    }

    private const int rockSeeds = 5;
    private static (double R, double G, double B)[] Rgb(Tex tex)
    {
        const int T = PolarTextures.TileSize;
        var tile = new (double R, double G, double B)[T * T];
        // (noise that repeats every tile both ways)
        double N(int x, int y, double scale, int seed)
        {
            double fx = (double)x / T, fy = (double)y / T;
            double S(int ax, int ay) => Noise.Fbm(ax / scale, ay / scale, 2, 500 + (int)tex * 17 + seed);
            return (S(x, y) * (1 - fx) + S(x - T, y) * fx) * (1 - fy) + (S(x, y - T) * (1 - fx) + S(x - T, y - T) * fx) * fy;
        }
        switch (tex)
        {
            case Tex.Planks: return ParkTiles.Rgb(ParkDesign.Kind.Deck, 1);
            case Tex.Worn: return WornRgb();
            case Tex.Ply: return PlyRgb();
        }
        var rng = new Random(900 + (int)tex);
        for (var y = 0; y < T; y++)
            for (var x = 0; x < T; x++)
            {
                double a = N(x, y, 9, 0), b = N(x, y, 3, 1);
                (double, double, double) c = (255, 0, 255);
                switch (tex)
                {
                    case Tex.Smooth:
                        c = ParkGraffiti.Mix((166, 164, 156), (190, 188, 178), a * 0.75 + b * 0.25);
                        break;
                    case Tex.Trans:
                    {
                        // (wheel marks: faint dark streaks up the transition, v)
                        var streak = Math.Pow(0.5 + 0.5 * Math.Sin(MathF.Tau * (x * 3 + 2 * Math.Sin(MathF.Tau * y / T)) / T), 6) * 0.22 + (x % 16 == 5 ? 0.08 : 0);
                        c = ParkGraffiti.Mix(ParkGraffiti.Mix((126, 123, 116), (148, 145, 137), a * 0.7 + b * 0.3), (80, 78, 74), streak);
                        break;
                    }
                    case Tex.Panel:
                    {
                        // (the formwork's boards: a line every 16 texels up, a tie hole in each)
                        c = ParkGraffiti.Mix((128, 126, 120), (154, 152, 144), a * 0.6 + b * 0.4);
                        if (y % 16 == 0) c = ParkGraffiti.Mix(c, (92, 90, 86), 0.7);
                        else if (y % 16 == 1) c = ParkGraffiti.Mix(c, (176, 174, 166), 0.35);
                        if ((x == 8 || x == 24) && y % 16 == 8) c = (78, 76, 74);
                        // (a rust-brown weep under one hole)
                        if (x == 24 && y % 16 > 8 && y < 16) c = ParkGraffiti.Mix(c, (120, 96, 76), 0.35);
                        break;
                    }
                    case Tex.Sheet:
                    {
                        // (a ramp's skin: sheets' joints along the tile's left and top edges, a row of screws beside each and down the middle)
                        var grain = 0.5 + 0.5 * Math.Sin(MathF.Tau * (y * 2 + 1.6 * Math.Sin(MathF.Tau * x / T)) / T);
                        c = ParkGraffiti.Mix((150, 118, 74), (186, 152, 102), 0.3 + 0.5 * grain + 0.2 * b);
                        if (x == 0 || y == 0) c = (84, 62, 40);
                        else if ((x == 2 || x == 16 || x == 30) && y % 8 == 4) c = (70, 66, 62);
                        // (scuffed grey where the wheels run)
                        c = ParkGraffiti.Mix(c, (128, 122, 112), 0.25 * Math.Max(0, a - 0.45) * 2);
                        break;
                    }
                    case Tex.Rock0: case Tex.Rock1: case Tex.Rock2:
                    {
                        // (broken rock: blocks of no two shapes alike -- the nearest of a handful of points scattered over the tile, the
                        // tile's neighbours' too, so it joins itself -- each its own tone, a broken dark crack where two meet,
                        // grain over all. In beds with wavy edges it read as corrugated sheet)
                        double d1 = 1e9, d2 = 1e9; var cell = 0;
                        for (var k = 0; k < rockSeeds; k++)
                        {
                            var sx = Noise.Of(k, (int)tex, 41) * T; var sy = Noise.Of(k, (int)tex, 42) * T;
                            // (stretched: the blocks lie flatter than they are tall)
                            double dx = Math.Abs(x - sx), dy = Math.Abs(y - sy);
                            dx = Math.Min(dx, T - dx); dy = Math.Min(dy, T - dy);
                            var dd = Math.Sqrt(dx * dx * (0.5 + 0.5 * Noise.Of(k, (int)tex, 43)) + dy * dy * (1.1 + 0.8 * Noise.Of(k, (int)tex, 47)));
                            if (dd < d1) { d2 = d1; d1 = dd; cell = k; } else if (dd < d2) d2 = dd;
                        }
                        var tone = Noise.Of(cell, (int)tex, 44) * 0.4 + a * 0.35 + b * 0.25;
                        c = ParkGraffiti.Mix((66, 57, 50), (104, 91, 78), tone);
                        var gap = d2 - d1;
                        if (gap < 0.8) c = ParkGraffiti.Mix(c, (46, 39, 34), 0.3 + 0.4 * Noise.Of(x, y, 45));
                        if (Noise.Of(x * 7 + (int)tex, y * 3, 46) > 0.93) c = ParkGraffiti.Mix(c, (48, 41, 36), 0.5);
                        break;
                    }
                    case Tex.Timber:
                    {
                        var grain = 0.5 + 0.5 * Math.Sin(MathF.Tau * (y * 5 + 2.4 * Math.Sin(MathF.Tau * x / T) + Math.Sin(MathF.Tau * 3 * x / T)) / T);
                        c = ParkGraffiti.Mix((70, 50, 34), (116, 84, 54), 0.25 + 0.55 * grain + 0.2 * b);
                        if (y % 16 == 0) c = (48, 34, 24);
                        break;
                    }
                    case Tex.Coping:
                    {
                        // (a block a tile along, u: its joint at the tile's left edge; the bullnose's worn, darker lip along v's start)
                        c = ParkGraffiti.Mix((176, 168, 150), (204, 196, 176), a * 0.5 + b * 0.5);
                        if (x == 0) c = (96, 92, 86);
                        if (y < 5) c = ParkGraffiti.Mix(c, (112, 108, 104), 0.5 - y * 0.09);
                        break;
                    }
                    case Tex.Tile:
                    {
                        // (tiles 8 texels square, grout between; a darker line of them along the middle rows)
                        var grout = x % 8 == 0 || y % 8 == 0;
                        var row = y / 8;
                        var blue = row == 1 ? ParkGraffiti.Mix((30, 78, 132), (44, 96, 150), b) : ParkGraffiti.Mix((64, 132, 168), (92, 160, 190), Noise.Of(x / 8, row, 77) * 0.7 + b * 0.3);
                        c = grout ? (186, 190, 186) : blue;
                        break;
                    }
                    case Tex.Hazard:
                        c = ((x + y) / 8) % 2 == 0 ? ParkGraffiti.Mix((214, 170, 40), (232, 192, 60), b) : ParkGraffiti.Mix((34, 32, 34), (52, 50, 50), b);
                        break;
                    case Tex.Tin:
                    {
                        var wave = 0.5 + 0.5 * Math.Sin(MathF.Tau * x / 8.0);
                        c = ParkGraffiti.Mix((84, 92, 98), (150, 158, 160), wave);
                        c = ParkGraffiti.Mix(c, (124, 78, 48), Math.Max(0, a - 0.55) * 1.6);
                        break;
                    }
                    case Tex.PaintRed: case Tex.PaintBlue: case Tex.PaintYellow:
                    {
                        // (v up the side from its foot: the tile's top rows the ledge's top edge on a side a tile high or less -- bare
                        // concrete there in ragged bites, scuffs lower down, a dirty foot)
                        var paint = tex == Tex.PaintRed ? (168.0, 52.0, 44.0) : tex == Tex.PaintBlue ? (58.0, 104.0, 150.0) : (206.0, 164.0, 48.0);
                        var bare = ParkGraffiti.Mix((128, 126, 120), (154, 152, 144), a * 0.6 + b * 0.4);
                        c = ParkGraffiti.Mix(paint, (paint.Item1 * 0.8, paint.Item2 * 0.8, paint.Item3 * 0.8), b);
                        var up = y % 16;
                        if (up > 11 + 4 * N(x, 0, 2.5, 3) - 2) c = bare;
                        else if (Noise.Of(x, y, 48) > 0.94) c = bare;
                        if (up < 2) c = ParkGraffiti.Mix(c, (70, 66, 62), 0.5);
                        break;
                    }
                    case Tex.Rust:
                        c = ParkGraffiti.Mix((96, 58, 36), (150, 96, 56), a * 0.6 + b * 0.4);
                        break;
                }
                tile[y * T + x] = c;
            }
        if (tex == Tex.Smooth)
            // (a few pale trowel arcs)
            for (var k = 0; k < 3; k++)
            {
                int cx = rng.Next(T), cy = rng.Next(T), r = 9 + rng.Next(8);
                for (var t = 0; t < 40; t++)
                {
                    var ang = 0.6 + t * 0.03 + k;
                    int px = ((cx + (int)Math.Round(r * Math.Cos(ang))) % T + T) % T, py = ((cy + (int)Math.Round(r * Math.Sin(ang))) % T + T) % T;
                    tile[py * T + px] = ParkGraffiti.Mix(tile[py * T + px], (204, 202, 194), 0.3);
                }
            }
        return tile;
    }
}

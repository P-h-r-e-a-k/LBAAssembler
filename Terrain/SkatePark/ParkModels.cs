using System.IO;
using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Polar;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's big pieces as island objects (milestone 4.2 -- E:/dump/TEMP/nov30/skate/M4_park_spec.md), each with the skate engine's shape
// built from the same numbers (RACESKATE.CPP: the models collide with nothing, the physics reads only the shapes). Retail-quality scenery
// (the user, 2026-11-30: "make sure ... it's all modelled to a high degree of quality, the same as the retail game, using lots of normals"):
// Gouraud-lit textured polygons (type 10) in the park's own textures on the island's object atlas, smooth shared normals round the curves,
// own corners on the edges; a round steel coping.
//   - The vert ramp (ParkDesign.VertRamp, the Pit's east side, its axis east-west): two quarter-pipes facing each other across its flat,
//     each a circle of VertRadius up from the floor to vertical, VertStraight upright to its coping (ParkDesign.Vert over the floor in all),
//     a deck DeckDepth deep behind each; four segments of a wall along its length, the ends closed by side panels.
internal static partial class ParkModels
{
    // the walls' circle and their upright part over it (together ParkDesign.Vert), the decks behind them, a segment's length (4 make
    // the ramp's 28 cells), the facets round the circle (one every 0.1 m), the coping's radius and sides
    public const float VertRadius = 2048, VertStraight = (float)ParkDesign.Vert - VertRadius, DeckDepth = 1024, Segment = 3584;
    // the Big Wall: down from the Deck's edge (the upper tier, 5.4 m over the pit) to the pit's floor, 6 cells out -- a circle of 6 cells
    // and the rest upright; its deck the Deck's own boards (the ground), a strip of the model's over the ground's last cell
    public const float BigRadius = 3072, BigStraight = (float)(ParkDesign.Upper - ParkDesign.Floor) - BigRadius, BigDeck = 600;
    private const int CopingSides = 10;
    // (a wall's faces at most this long along it)
    private const float WallPiece = 700;
    // (the vert ramp's floor box a cell past its ends: the ground under the ramp is sunk a little -- ParkDesign.UnderFlat -- and riding in
    // off the pit's floor across its end, the dip and the step back up to the box launched the board like a lip, 2026-12-02)
    private const float FloorPast = 600;
    // a wall: its circle, upright part, deck, segment length, whether its deck has a back panel down to the floor, facets round the circle
    private sealed record WallSpec(float Radius, float Straight, float Deck, float Length, bool Back, int Facets);
    private static readonly WallSpec VertSpec = new(VertRadius, VertStraight, DeckDepth, Segment, true, 30);
    private const float CopingRadius = 46;
    // world units a texel (a 32-texel tile = 640 units, nearly a metre of concrete or boards)
    private const float TexelUnits = 20;
    // the deck's planks, the ramp's smooth concrete, the side panels' (the concrete slabs')
    // (Worn: the ledges' tops -- WornRgb; Ply: plywood -- PlyRgb)
    // the ledges' tops worn by riding (M4.4: "wear"): the smooth concrete with dark wax down both grind edges (the tile's first and last
    // columns: a ledge's top maps its width to one tile across -- BoxBody), wheels' streaks along it, a few black scuffs; each repeating
    // every tile along (its v)
    // plywood (the dressing's sheets): a wavy grain along v and two darker knots, repeating every tile both ways -- saturated ochres (a
    // lit texture's shades darken towards the palette's nearest: a pale tan's went olive, then green)
    private static (double R, double G, double B)[] PlyRgb()
    {
        const int T = PolarTextures.TileSize;
        var tile = new (double R, double G, double B)[T * T];
        for (var y = 0; y < T; y++)
            for (var x = 0; x < T; x++)
            {
                var grain = 0.5 + 0.5 * Math.Sin(MathF.Tau * (x * 3 + 2.2 * Math.Sin(MathF.Tau * y / T) + 0.8 * Math.Sin(MathF.Tau * 2 * y / T + 1)) / T);
                var c = ParkGraffiti.Mix((168, 112, 44), (212, 164, 92), 0.35 + 0.65 * grain * grain);
                foreach (var (kx, ky) in new[] { (9, 7), (24, 22) })
                {
                    double dx = Math.Min(Math.Abs(x - kx), T - Math.Abs(x - kx)), dy = Math.Min(Math.Abs(y - ky), T - Math.Abs(y - ky)) * 0.55;
                    var d = Math.Sqrt(dx * dx + dy * dy);
                    if (d < 2.2) c = ParkGraffiti.Mix(c, (110, 62, 14), 0.75 * (1 - d / 2.2) + 0.2);
                }
                tile[y * T + x] = c;
            }
        return tile;
    }
    private static (double R, double G, double B)[] WornRgb()
    {
        const int T = PolarTextures.TileSize;
        var tile = ParkTiles.Rgb(ParkDesign.Kind.Smooth, 1);
        var rng = new Random(41);
        var streak = new double[T];
        for (var x = 0; x < T; x++) { var e = Math.Min(x, T - 1 - x); streak[x] = e < 3 ? 0.5 - e * 0.13 : 0; }
        for (var k = 0; k < 4; k++) { var c = 6 + rng.Next(T - 12); streak[c] = Math.Max(streak[c], 0.16 + rng.NextDouble() * 0.1); }
        for (var y = 0; y < T; y++)
            for (var x = 0; x < T; x++)
            {
                var along = 0.8 + 0.2 * Math.Sin(MathF.Tau * (y + x * 7) / T) + 0.1 * Math.Sin(MathF.Tau * 3 * y / T + x);
                tile[y * T + x] = ParkGraffiti.Mix(tile[y * T + x], (72, 68, 66), streak[x] * along);
            }
        for (var k = 0; k < 3; k++)
        {
            int sx = 6 + rng.Next(T - 14), sy = rng.Next(T);
            for (var j = 0; j < 5; j++) { var p = (sy + j) % T * T + sx + j / 2; tile[p] = ParkGraffiti.Mix(tile[p], (40, 38, 36), 0.55); }
        }
        return tile;
    }
    private const int NoBoxTop = -32000;

    // (West: in the west cube, the street side -- scene 403; else the east, the Pit -- 404)
    public sealed record Piece(string Name, Body Body, int X, int Y, int Z, int Beta, int XMin, int XMax, int ZMin, int ZMax, int YMin, bool West = false);
    public sealed record Built(List<Piece> Pieces, List<string> SkateLines, List<string> Log, List<byte[]> Pages);

    // ---- the graffiti (M4.4 -- ParkGraffiti): a picture of whole slots on the object page for a face of its own, over the face's own
    // concrete (its tile as the face around it would show it: `wall` its kind, (u0, v0) where the face's corner falls on it, world units)
    private sealed record Art(uint Entry, int W, int H);
    // (`tile`: the face's own texture coordinates, world units, at a place on the picture -- x across from its left, y up from its foot --
    // when they aren't those; the picture padded out to whole slots across and whole slots or half a slot down, its last texels repeated)
    private static Art? Paint(PolarTextures.Pages pages, byte[] palette, string key, ParkGraffiti.Look look, int w, int h, double width, double height,
        ParkDesign.Kind wall, (double X, double Y)? centre = null, List<string>? log = null, (double W, double H)? box = null,
        Func<double, double, (double U, double V)>? tile = null)
    {
        var rgb = ParkTiles.Rgb(wall, 1);
        const int T = PolarTextures.TileSize, S = PolarTextures.Pages.Slot;
        (double R, double G, double B) Wall(double x, double y)
        {
            var (wu, wv) = tile?.Invoke(x, y) ?? (x, y);
            int u = ((int)Math.Floor(wu / TexelUnits) % T + T) % T, v = ((int)Math.Floor(wv / TexelUnits) % T + T) % T;
            return rgb[v * T + u];
        }
        var picture = ParkGraffiti.Indices(ParkGraffiti.Draw(look, w, h, width, height, Wall, centre, box), palette);
        int pw = (w + S - 1) / S * S, ph = h <= S / 2 ? S / 2 : (h + S - 1) / S * S;
        if (pw != w || ph != h)
        {
            var padded = new int[pw * ph];
            for (var y = 0; y < ph; y++)
                for (var x = 0; x < pw; x++) padded[y * pw + x] = picture[Math.Min(y, h - 1) * w + Math.Min(x, w - 1)];
            picture = padded;
        }
        var at = pages.AddBlock(key, picture, pw, ph);
        if (at is not { } p) { log?.Add($"the graffiti \"{look.Word}\" left out: no room on the object page"); return null; }
        return new Art(0x7F7F0000u | (uint)(p.Y * 256 + p.X), w, h);
    }
    // A picture for a rectangle of a face `span` along and `high` up, w x h texels, its outer texels' middles on the rectangle's edges (a
    // face's corners at texels (0.5, 0.5) and (w - 0.5, h - 0.5)); `tile(s, y)`: the face's own texture coordinates at s along the rectangle
    // from its left edge and y up from its foot -- the concrete under the paint as the face round it shows it, so its edges don't show
    private static Art? PaintOn(PolarTextures.Pages pages, byte[] palette, string key, ParkGraffiti.Look look, int w, int h, double span, double high,
        ParkDesign.Kind wall, Func<double, double, (double U, double V)> tile, List<string> log)
    {
        double sx = span / (w - 1), sy = high / (h - 1);
        return Paint(pages, palette, key, look, w, h, w * sx, h * sy, wall, log: log, tile: (x, y) => tile(x - sx / 2, y - sy / 2));
    }
    // a run of a face's pieces given a picture: piece k (of k0 .. k1, left to right as one in front of the face sees it) its columns
    private static (float U0, float U1) Columns(Art art, int k, int k0, int k1) =>
        (0.5f + (art.W - 1) * (float)(k - k0) / (k1 - k0), 0.5f + (art.W - 1) * (float)(k + 1 - k0) / (k1 - k0));
    // the vert ramp's south deck's back panels, a production wall facing the Pit (west to east): words of the mine and of skating in the
    // park's palette's reds, ochres, greens and blue-greys (its ends' side panels stand a cell or two from the Big Wall and the track: seen
    // from nowhere, no throw-ups there)
    private static readonly ParkGraffiti.Look[] BackPieces =
    {
        new(ParkGraffiti.Style.Piece, "SKATE", (232, 196, 120), (196, 56, 40), (70, 36, 64), (36, 100, 80), 11),
        new(ParkGraffiti.Style.Piece, "WANNIE", (100, 200, 140), (28, 100, 72), (44, 30, 58), (176, 60, 48), 12, Fade: 0.35),
        new(ParkGraffiti.Style.Piece, "GRIND", (244, 160, 132), (168, 40, 36), (36, 26, 48), (204, 150, 72), 13),
        new(ParkGraffiti.Style.Piece, "SHRED", (150, 172, 186), (52, 72, 92), (30, 22, 36), (212, 112, 84), 14),
    };
    private const int BackW = 128, BackH = 64;

    // The graffiti as pictures (the tool's parkgraffiti: a look at them without building the park) -- each a PPM in `folder`, `zoom` times
    // its texels, in `palette` (768 bytes)
    public static List<string> GraffitiPreview(string folder, byte[] palette, int zoom)
    {
        var made = new List<string>();
        var tile = ParkTiles.Rgb(ParkDesign.Kind.Concrete, 1);
        (double R, double G, double B) Wall(double x, double y) =>
            tile[(((int)Math.Floor(y / TexelUnits) % 32 + 32) % 32) * 32 + ((int)Math.Floor(x / TexelUnits) % 32 + 32) % 32];
        var jobs = BackPieces.Select((l, i) => ($"back{i}_{l.Word}", l, BackW, BackH, (double)Segment, ParkDesign.Vert, ((double, double)?)null, ((double, double)?)null))
            .Concat(BankPieces.Select((p, i) => ($"bank{i}_{p.Look.Word}", p.Look, 128, 64, BankArtCells * 512 * 128 / 127, (double)BankArtHigh * 64 / 63, ((double, double)?)null, ((double, double)?)null)))
            .Concat(StreetTags.Select(t => ($"tag_{t.Value.Look.Word.Trim('!')}", t.Value.Look, 52, 15, 1024.0 * 52 / 51, 300.0, ((double, double)?)null, ((double, double)?)null)))
            .Append(("kicker_AIR", KickerPiece, 52, 21, 1024.0 * 52 / 51, 420.0, ((double, double)?)null, ((double, double)?)null));
        foreach (var (name, look, w, h, width, height, centre, box) in jobs)
        {
            var idx = ParkGraffiti.Indices(ParkGraffiti.Draw(look, w, h, width, height, Wall, centre, box), palette);
            var ppm = new List<byte>();
            ppm.AddRange(System.Text.Encoding.ASCII.GetBytes($"P6 {w * zoom} {h * zoom} 255\n"));
            for (var y = 0; y < h * zoom; y++)
                for (var x = 0; x < w * zoom; x++)
                {
                    var c = idx[y / zoom * w + x / zoom];
                    ppm.Add(palette[c * 3]); ppm.Add(palette[c * 3 + 1]); ppm.Add(palette[c * 3 + 2]);
                }
            var path = Path.Combine(folder, name + ".ppm");
            File.WriteAllBytes(path, ppm.ToArray());
            made.Add(path);
        }
        return made;
    }

    // The object atlas's tiles (page 0 of the island's object textures: `objectTexture`, cleared) and the pieces of the park's east cube
    public static Built Build(byte[] objectTexture, byte[] palette)
    {
        var log = new List<string>();
        var pages = new PolarTextures.Pages(objectTexture, PolarTextures.Colours.AsTheyAre(palette), MaxPages);
        atlas = new Atlas(pages, palette);
        pageOf.Clear();
        ParkLight.Glow.Clear();
        var place = new Dictionary<Tex, (int X, int Y)>();
        var steel = SnowColour.Nearest(palette, 128, 130, 134);
        var pieces = new List<Piece>();
        var lines = new List<string>();

        // ---- the vert ramp: the east cube's own coordinates (its cells from x 64)
        var r = ParkDesign.VertRamp;
        float x0 = (float)((r.X0 - 64) * 512), x1 = (float)((r.X1 - 64) * 512), north = (float)(r.Z0 * 512), south = (float)(r.Z1 * 512);
        var floor = (float)ParkDesign.Floor;
        var segments = (int)Math.Round((x1 - x0) / Segment);
        var bodies = new Dictionary<int, Body>();
        Body Wall(int caps) => bodies.TryGetValue(caps, out var b) ? b : bodies[caps] = VertWall(place, steel, caps, VertSpec);
        // (the graffiti: a piece on each of the south wall's back panels -- a body of its own each)
        var backArt = BackPieces.Select((look, i) => Paint(pages, palette, $"vert back {i}", look, BackW, BackH, Segment, ParkDesign.Vert, ParkDesign.Kind.Concrete, log: log)).ToArray();
        for (var i = 0; i < segments; i++)
        {
            var cx = x0 + Segment * (i + 0.5f);
            // (caps: 1 a side panel at the segment's -x end, 2 at its +x; the south wall turned round, its -x the world's +x)
            int westEnd = i == 0 ? 1 : 0, eastEnd = i == segments - 1 ? 2 : 0;
            var southWall = VertWall(place, steel, (i == 0 ? 2 : 0) | (i == segments - 1 ? 1 : 0), VertSpec, back: i < backArt.Length ? backArt[i] : null);
            pieces.Add(Place($"the vert ramp's north wall, segment {i + 1}", Wall(westEnd | eastEnd), cx, floor, north, 0));
            pieces.Add(Place($"the vert ramp's south wall, segment {i + 1}", southWall, cx, floor, south, 2048));
        }
        // (its flat: slabs of the model's own, the ground sunk under them -- ParkDesign.UnderFlat; two a segment across the flat)
        float flat0 = north + VertRadius, flat1 = south - VertRadius, slabDepth = (flat1 - flat0) / 2;
        var slab = Slab(place, Segment, slabDepth);
        for (var i = 0; i < segments; i++)
            for (var j = 0; j < 2; j++)
                pieces.Add(Place($"the vert ramp's flat, slab {i * 2 + j + 1}", slab, x0 + Segment * (i + 0.5f), floor, flat0 + slabDepth * (j + 0.5f), 0));
        var top = floor + (float)ParkDesign.Vert;
        lines.Add($"skate_scene={ParkIsland.East}");
        lines.Add($"skate_quarter={(x0 + x1) / 2:0} {north:0} {top:0} {x1 - x0:0} 0 {VertRadius:0} {VertStraight:0} {DeckDepth:0}");
        lines.Add($"skate_quarter={(x0 + x1) / 2:0} {south:0} {top:0} {x1 - x0:0} 2048 {VertRadius:0} {VertStraight:0} {DeckDepth:0}");
        lines.Add($"skate_floor={x0 - FloorPast:0} {north + VertRadius:0} {x1 + FloorPast:0} {south - VertRadius:0} {floor:0}");
        lines.Add($"skate_rail={x0:0} {top:0} {north:0} {x1:0} {top:0} {north:0} 2");
        lines.Add($"skate_rail={x0:0} {top:0} {south:0} {x1:0} {top:0} {south:0} 2");
        log.Add($"the vert ramp: {segments} segments a wall ({bodies.Count} bodies: {string.Join(", ", bodies.Values.Select(b => $"{b.Vertices.Count} points, {b.Faces.Count} faces"))}), " +
                $"coping {top:0} high (the floor {floor:0}: a circle of {VertRadius:0} and {VertStraight:0} upright), decks {DeckDepth:0} deep");

        // ---- the Big Wall: facing east into the pit (beta 1024: its +z the world's +x, its +x the world's -z -- so its -x end the south)
        {
            var w = ParkDesign.BigWall;
            float wx = (float)((w.X0 - 64) * 512), z0 = (float)(w.Z0 * 512), z1 = (float)(w.Z1 * 512), upper = (float)ParkDesign.Upper;
            var length = z1 - z0;
            const int Parts = 4;
            var spec = new WallSpec(BigRadius, BigStraight, BigDeck, length / Parts, false, 45);
            var big = new Dictionary<int, Body>();
            Body BigWall(int caps) => big.TryGetValue(caps, out var b) ? b : big[caps] = VertWall(place, steel, caps, spec);
            for (var i = 0; i < Parts; i++)
                pieces.Add(Place($"the Big Wall, segment {i + 1}", BigWall((i == Parts - 1 ? 1 : 0) | (i == 0 ? 2 : 0)), wx, floor, z0 + spec.Length * (i + 0.5f), 1024));
            lines.Add($"skate_quarter={wx:0} {(z0 + z1) / 2:0} {upper:0} {length:0} 1024 {BigRadius:0} {BigStraight:0} 4000");
            lines.Add($"skate_rail={wx:0} {upper:0} {z0:0} {wx:0} {upper:0} {z1:0} 2");
            log.Add($"the Big Wall: {Parts} segments ({string.Join(", ", big.Values.Select(b => $"{b.Vertices.Count} points, {b.Faces.Count} faces"))}), its coping {upper:0} high at x {wx:0}, " +
                    $"a circle of {BigRadius:0} and {BigStraight:0} upright down to the pit's floor");
        }
        RollIn(place, steel, pieces, lines, log);
        TempleSteps(place, steel, pieces, lines, log);
        LongBankWall(place, steel, pages, palette, pieces, lines, log);
        LavaGaps(lines, log);
        Spine(place, steel, pieces, lines, log);
        Street(place, steel, pages, palette, pieces, lines, log);
        KidneyBowl(place, steel, pieces, lines, log);
        TimberLine(place, steel, pieces, lines, log);
        var design = ParkDesign.Build();
        MineTrack(place, steel, SnowColour.Nearest(palette, 88, 60, 38), design, pieces, lines, log);
        Hall(place, palette, design, pieces, log);
        ParkProps(place, palette, design, pieces, log);
        ParkDressing(place, palette, design, pieces, log);
        log.Add($"the park's object textures: {pages.Count} page(s), {string.Join(", ", Enumerable.Range(0, pages.Count).Select(p => $"{pages.Free(p) / 2} slots free"))}");
        return new Built(pieces, lines, log, pages.List.Skip(1).ToList());
    }

    // ---- the Timber Line (ParkDesign.TimberLine, the Pit's south-west): a street of wood, ridden east towards the bowl -- a plank bank up
    // to a deck, a gap of two cells, a second deck, three steps down with a hubba beside them; a long timber beam along its south side
    // to grind. The decks' and the beam's long edges ledges to grind. In cells (x east, z south), heights over the floor.
    private const float TimberHigh = 384, TimberBeamHigh = 240;
    private const double TimberZ0 = 48, TimberZ1 = 53;
    private static void TimberLine(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        float floor = (float)ParkDesign.Floor, top = floor + TimberHigh;
        float X(double cells) => (float)((cells - 64) * 512);
        float Z(double cells) => (float)(cells * 512);
        float z0 = Z(TimberZ0), z1 = Z(TimberZ1), zm = (z0 + z1) / 2, width = z1 - z0;
        lines.Add($"skate_scene={ParkIsland.East}");
        // the bank up (its foot at x 74, the deck's edge at 77: turned, its z the world's x)
        {
            float x0 = X(74), x1 = X(77);
            var body = KickerBody(place, steel, width, x1 - x0, TimberHigh, Tex.Planks, Tex.Planks);
            pieces.Add(Place("the Timber Line's bank", body, x0, floor, zm, 1024));
            lines.Add($"skate_bank={x0:0} {z0:0} {x1:0} {z1:0} {floor:0} {top:0} 0");
        }
        // the decks: planks, their north edges ledges
        foreach (var (name, a, b) in new[] { ("the Timber Line's first deck", 77.0, 81.0), ("the Timber Line's second deck", 83.0, 87.0) })
        {
            float x0 = X(a), x1 = X(b);
            var body = BoxBody(place, steel, x1 - x0, width, TimberHigh, 0, Tex.Planks, Tex.Planks, steelEdges: false);
            pieces.Add(Place(name, body, (x0 + x1) / 2, floor, zm, 0));
            lines.Add($"skate_box={x0:0} {z0:0} {x1:0} {z1:0} {top:0} 0");
            lines.Add($"skate_rail={x0:0} {top:0} {z0:0} {x1:0} {top:0} {z0:0} 1");
        }
        // the steps down (from the second deck's east edge) and the hubba beside them
        {
            float x0 = X(87), x1 = X(89.5);
            var body = StairsBody(place, width, x1 - x0, TimberHigh, 3);
            pieces.Add(Place("the Timber Line's steps", body, x0, floor, zm, 1024));
            lines.Add($"skate_bank={x0:0} {z0:0} {x1:0} {z1:0} {top:0} {floor:0} 0");
            var hz = Z(TimberZ0 - 0.55);
            var hubba = Hubba(place, steel, x1 - x0, TimberHigh);
            pieces.Add(Place("the Timber Line's hubba", hubba, x0, floor, hz, 1024));
            foreach (var side in new[] { -1f, 1f })
                lines.Add($"skate_rail={x0:0} {top + HubbaHigh:0} {hz + side * HubbaHalf:0} {x1:0} {floor + HubbaHigh:0} {hz + side * HubbaHalf:0} 1");
        }
        // the timber beam: a mine timber laid along the south side, both its top edges ledges
        {
            float x0 = X(75), x1 = X(91), bz0 = Z(55), bz1 = Z(55.7f);
            var body = BoxBody(place, steel, bz1 - bz0, x1 - x0, TimberBeamHigh, 0, Tex.Planks, Tex.Planks, steelEdges: false);
            pieces.Add(Place("the Timber Line's beam", body, (x0 + x1) / 2, floor, (bz0 + bz1) / 2, 1024));
            lines.Add($"skate_box={x0:0} {bz0:0} {x1:0} {bz1:0} {floor + TimberBeamHigh:0} 0");
            foreach (var z in new[] { bz0, bz1 })
                lines.Add($"skate_rail={x0:0} {floor + TimberBeamHigh:0} {z:0} {x1:0} {floor + TimberBeamHigh:0} {z:0} 1");
        }
        log.Add($"the Timber Line: a bank up to a deck {TimberHigh:0} high, a gap of 2 cells, a second deck, 3 steps down with a hubba, " +
                $"a timber beam {TimberBeamHigh:0} high along its south side");
    }

    // ---- the mine-cart track (M4.3): the mine's old cart track round the open floor's upper rim, a grind line (the skate engine's kind 3:
    // the board across both its rails) -- from the lift landing east along the north ledge and the Deck, level on the ground; then down
    // on timber trestles, gently over the gap north of the Big Wall and along the vert ramp's north deck, round the north-east corner,
    // steeply down the east side and round to the west onto the Pit's floor, the spine ahead. In cells, TrackIn in from the outline's
    // edge (ParkDesign.Outline); its rails' tops TrackHigh over the ground where it lies on it. The engine's lines join end to end: the
    // grind carries on round its bends and across the cubes' edge (the west line a little past it, the east from a little short of it).
    private const double TrackIn = 1.1, TrackStart = 13, TrackDown = 84, TrackExitZ = 33.5, TrackExitRun = 2.5;
    private const float TrackHigh = 130, Gauge = 426, RailTall = 84, RailHalf = 14, SleeperTall = 50, SleeperLong = 620, SleeperWide = 110,
        SleeperEvery = 320, StringerTall = 90, StringerHalf = 55, CapTall = 70, CapLong = 720, PostHalf = 45, BentEvery = 1024,
        TrackOverlap = 400, TrackChunk = 4096;
    private static void MineTrack(Dictionary<Tex, (int X, int Y)> place, int steel, int wood, ParkDesign design, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var o = ParkDesign.Outline;
        // (the outline's north edge's z at x -- its first three edges -- and its east edge's x at z)
        double North(double x)
        {
            for (var i = 0; i < 3; i++)
                if (x <= o[i + 1].X) return o[i].Z + (o[i + 1].Z - o[i].Z) * (x - o[i].X) / (o[i + 1].X - o[i].X);
            return o[3].Z;
        }
        double East(double z) => o[3].X + (o[4].X - o[3].X) * (z - o[3].Z) / (o[4].Z - o[3].Z);
        // the route (cells): along the north to where it goes down, round the first corner into the east side, round the second to the west
        var route = new List<Vector2>();
        foreach (var x in new[] { TrackStart, o[1].X, 64, o[2].X, TrackDown })
            route.Add(new((float)x, (float)(North(x) + TrackIn)));
        var down = route.Count - 1;
        var northWay = Vector2.Normalize(new((float)(o[3].X - o[2].X), (float)(o[3].Z - o[2].Z)));
        var eastWay = Vector2.Normalize(new((float)(o[4].X - o[3].X), (float)(o[4].Z - o[3].Z)));
        var eastAt = new Vector2((float)(East(TrackExitZ) - TrackIn), (float)TrackExitZ);
        route.AddRange(Fillet(Intersect(route[^1], northWay, eastAt, eastWay), northWay, eastWay, 2, 4));
        var round1 = route.Count - 1;
        route.AddRange(Fillet(eastAt, eastWay, -Vector2.UnitX, 3, 4));
        route.Add(route[^1] - Vector2.UnitX * (float)TrackExitRun);
        // its rails' tops: level on the upper tier, down to the vert ramp's deck by the first corner and level round it, down the east
        // side to the floor by the second, level round it and out
        float floor = (float)ParkDesign.Floor, upper = (float)ParkDesign.Upper + TrackHigh, deck = floor + (float)ParkDesign.Vert + TrackHigh, low = floor + TrackHigh;
        var at = route.Select((p, i) => new Vector3(p.X * 512, i <= down ? upper : i <= round1 ? deck : low, p.Y * 512)).ToList();
        var from = new float[at.Count];
        for (var i = 1; i < at.Count; i++) from[i] = from[i - 1] + Vector2.Distance(new(at[i - 1].X, at[i - 1].Z), new(at[i].X, at[i].Z));

        // ---- the engine's lines, one a stretch (kind 3), the west cube's then the east's
        const float CubeEdge = 64 * 512;
        foreach (var west in new[] { true, false })
        {
            lines.Add($"skate_scene={(west ? ParkIsland.West : ParkIsland.East)}");
            for (var i = 0; i + 1 < at.Count; i++)
            {
                Vector3 a = at[i], b = at[i + 1];
                if ((b.X <= CubeEdge + 1) != west) continue;
                var way = Vector3.Normalize(b - a);
                if (west && b.X >= CubeEdge - 1) b += way * TrackOverlap;
                if (!west && a.X <= CubeEdge + 1) a -= way * TrackOverlap;
                var dx = west ? 0 : CubeEdge;
                lines.Add($"skate_rail={a.X - dx:0} {a.Y:0} {a.Z:0} {b.X - dx:0} {b.Y:0} {b.Z:0} 3");
            }
        }

        // ---- the model: a piece a chunk of a stretch (none across the cubes' edge), halved till its points fit
        float Ground(float wx, float wz)
        {
            double cx = Math.Clamp(wx / 512.0, 0, ParkDesign.Width - 1e-3), cz = Math.Clamp(wz / 512.0, 0, ParkDesign.Depth - 1e-3);
            int ix = (int)cx, iz = (int)cz;
            double fx = cx - ix, fz = cz - iz, h = design.Heights[ix, iz] * (1 - fx) * (1 - fz) + design.Heights[ix + 1, iz] * fx * (1 - fz)
                + design.Heights[ix, iz + 1] * (1 - fx) * fz + design.Heights[ix + 1, iz + 1] * fx * fz;
            return (float)h;
        }
        var count = 0;
        var points = 0;
        void Chunk(int i, float s0, float s1)
        {
            Vector3 a = at[i], b = at[i + 1];
            var len = from[i + 1] - from[i];
            Vector3 P(float s) => Vector3.Lerp(a, b, s / len);
            var mid = P((s0 + s1) / 2);
            var origin = new Vector3(mid.X, MathF.Floor(Ground(mid.X, mid.Z)), mid.Z);
            var body = TrackBody(place, steel, wood, a - origin, b - origin, len, s0, s1, from[i], i == 0 && s0 == 0, i + 2 == at.Count && s1 >= len,
                (x, z) => Ground(x + origin.X, z + origin.Z) - origin.Y);
            if (body.Vertices.Count > 540 && s1 - s0 > 600) { Chunk(i, s0, (s0 + s1) / 2); Chunk(i, (s0 + s1) / 2, s1); return; }
            var west = mid.X < CubeEdge;
            pieces.Add(Place($"the mine-cart track, piece {++count}", body, origin.X - (west ? 0 : CubeEdge), origin.Y, origin.Z, 0, west));
            points += body.Vertices.Count;
        }
        for (var i = 0; i + 1 < at.Count; i++)
        {
            var len = from[i + 1] - from[i];
            var n = Math.Max(1, (int)MathF.Ceiling(len / TrackChunk));
            for (var k = 0; k < n; k++) Chunk(i, len * k / n, len * (k + 1) / n);
        }
        log.Add($"the mine-cart track: {from[^1] / 512:0} cells round the rim from the lift landing ({at[0].X / 512:0.#}, {at[0].Z / 512:0.#}), level at {upper:0} " +
                $"to x {TrackDown:0}, down to {deck:0} by the north-east corner, to {low:0} by the second, out west at z {TrackExitZ}; {at.Count - 1} grind lines, " +
                $"{count} pieces ({points} points)");
    }

    // the points round a bend of `radius` (cells) at the corner `p` from the way `a` into the way `b` (both lines through `p`), `pieces` of it
    private static IEnumerable<Vector2> Fillet(Vector2 p, Vector2 a, Vector2 b, float radius, int pieces)
    {
        var turn = MathF.Acos(Math.Clamp(Vector2.Dot(a, b), -1f, 1f));
        var start = p - a * radius * MathF.Tan(turn / 2);
        // (its middle off to the inside of the bend: the side `b` turns to)
        var side = a.X * b.Y - a.Y * b.X >= 0 ? 1 : -1;
        var centre = start + new Vector2(-a.Y, a.X) * side * radius;
        var r = start - centre;
        for (var k = 0; k <= pieces; k++)
        {
            float ang = turn * k / pieces * side, c = MathF.Cos(ang), s = MathF.Sin(ang);
            yield return centre + new Vector2(r.X * c - r.Y * s, r.X * s + r.Y * c);
        }
    }
    private static Vector2 Intersect(Vector2 p, Vector2 d, Vector2 q, Vector2 e)
    {
        var t = ((q.X - p.X) * e.Y - (q.Y - p.Y) * e.X) / (d.X * e.Y - d.Y * e.X);
        return p + d * t;
    }

    // A chunk of the mine-cart track, from `s0` to `s1` along a stretch from `a` to `b` (its rails' tops; `len` long across the ground,
    // `before` along the track before it -- the sleepers and trestles spaced along the whole), round the piece's origin; `ground`: the
    // ground's height there. Two steel rails, timber sleepers under them; where the ground falls away, two stringers under the sleepers on
    // trestle bents -- a cap beam, two posts, a brace across the tall ones. The track's first and last ends a buffer stop, the rails' ends closed.
    private static Body TrackBody(Dictionary<Tex, (int X, int Y)> place, int steel, int wood, Vector3 a, Vector3 b, float len, float s0, float s1, float before,
        bool first, bool last, Func<float, float, float> ground)
    {
        var m = new Mesh(place);
        var flat = Vector2.Normalize(new(b.X - a.X, b.Z - a.Z));
        Vector3 along = new(flat.X, 0, flat.Y), across = new(-flat.Y, 0, flat.X);
        float slope = (b.Y - a.Y) / len;
        Vector3 P(float s) => a + along * s + Vector3.UnitY * slope * s;
        // (a bar's rings along a straight stretch: pieces of a cell at most)
        List<Vector3> Run(Vector3 p, Vector3 q) => Line(p, q);
        float sleeperFoot = RailTall + SleeperTall, stringerFoot = sleeperFoot + StringerTall;
        // the rails
        var rail = new (float A, float B)[] { (-RailHalf, 0), (RailHalf, 0), (RailHalf, -RailTall), (-RailHalf, -RailTall) };
        foreach (var side in new[] { -1f, 1f })
        {
            var off = across * side * Gauge / 2;
            Bar(m, Run(P(s0) + off, P(s1) + off), across, Vector3.UnitY, rail, null, steel, first && s0 == 0, last);
        }
        // the sleepers, every SleeperEvery along the track (from its start), their tops under the rails, sloping with them
        for (var k = (int)MathF.Ceiling((before + s0 - SleeperEvery / 2) / SleeperEvery); ; k++)
        {
            var s = k * SleeperEvery + SleeperEvery / 2 - before;
            if (s >= s1) break;
            if (s < s0) continue;
            var c = P(s) - Vector3.UnitY * RailTall;
            var corners = new List<int>();
            foreach (var (u, v, h) in new[] { (-1, -1, 0), (1, -1, 0), (1, 1, 0), (-1, 1, 0), (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1) })
                corners.Add(m.P(c + across * u * SleeperLong / 2 + along * v * SleeperWide / 2 + Vector3.UnitY * (slope * v * SleeperWide / 2 - h * SleeperTall)));
            m.Textured(new[] { corners[0], corners[1], corners[2], corners[3] }, new[] { (0f, 0f), (SleeperLong, 0f), (SleeperLong, SleeperWide), (0f, SleeperWide) }, Tex.Planks, Vector3.UnitY);
            foreach (var (i0, i1, n) in new[] { (0, 1, -along), (1, 2, across), (2, 3, along), (3, 0, -across) })
            {
                var w = (i0 + i1) % 2 == 1 ? SleeperLong : SleeperWide;
                m.Textured(new[] { corners[i0], corners[i1], corners[i1 + 4], corners[i0 + 4] }, new[] { (0f, 0f), (w, 0f), (w, SleeperTall), (0f, SleeperTall) }, Tex.Planks, n);
            }
        }
        // the trestle: where the sleepers' feet are over the ground anywhere along the chunk, the stringers; the bents every BentEvery
        float Clear(float s) => P(s).Y - sleeperFoot - MathF.Max(ground(P(s).X + across.X * Gauge / 2, P(s).Z + across.Z * Gauge / 2),
            ground(P(s).X - across.X * Gauge / 2, P(s).Z - across.Z * Gauge / 2));
        var high = Enumerable.Range(0, 9).Max(k => Clear(s0 + (s1 - s0) * k / 8));
        if (high > 20)
        {
            var stringer = new (float A, float B)[] { (-StringerHalf, -sleeperFoot), (StringerHalf, -sleeperFoot), (StringerHalf, -stringerFoot), (-StringerHalf, -stringerFoot) };
            foreach (var side in new[] { -1f, 1f })
            {
                var off = across * side * Gauge / 2;
                Bar(m, Run(P(s0) + off, P(s1) + off), across, Vector3.UnitY, stringer, Tex.Planks, wood, first && s0 == 0, last);
            }
            for (var k = (int)MathF.Ceiling((before + s0 - BentEvery / 2) / BentEvery); ; k++)
            {
                var s = k * BentEvery + BentEvery / 2 - before;
                if (s >= s1) break;
                if (s < s0) continue;
                var top = P(s) - Vector3.UnitY * stringerFoot;
                if (Clear(s) < 30) continue;
                var cap = new (float A, float B)[] { (-PostHalf, 0), (PostHalf, 0), (PostHalf, -CapTall), (-PostHalf, -CapTall) };
                Bar(m, new[] { top - across * CapLong / 2, top + across * CapLong / 2 }, along, Vector3.UnitY, cap, Tex.Planks, wood, true, true);
                var capFoot = top.Y - CapTall;
                var feet = new List<(Vector3 Top, float Foot)>();
                foreach (var side in new[] { -1f, 1f })
                {
                    var p = top + across * side * Gauge / 2;
                    var foot = ground(p.X, p.Z) - 40;
                    if (capFoot - foot < 60) continue;
                    var post = new (float A, float B)[] { (-PostHalf, -PostHalf), (PostHalf, -PostHalf), (PostHalf, PostHalf), (-PostHalf, PostHalf) };
                    var n = Math.Max(1, (int)MathF.Ceiling((capFoot - foot) / WallPiece));
                    var path = Enumerable.Range(0, n + 1).Select(j => new Vector3(p.X, foot + (capFoot - foot) * j / n, p.Z)).ToList();
                    Bar(m, path, across, along, post, Tex.Planks, wood, false, true);
                    feet.Add((new Vector3(p.X, capFoot, p.Z), foot));
                }
                // (a brace across a tall bent, one way and the next the other)
                if (feet.Count == 2 && capFoot - MathF.Max(feet[0].Foot, feet[1].Foot) > 800)
                {
                    var (lo, hi) = k % 2 == 0 ? (feet[0], feet[1]) : (feet[1], feet[0]);
                    Vector3 p0 = new(lo.Top.X, lo.Foot + 160, lo.Top.Z), p1 = new(hi.Top.X, capFoot - 60, hi.Top.Z);
                    var dir = Vector3.Normalize(p1 - p0);
                    var brace = new (float A, float B)[] { (-25, -40), (25, -40), (25, 40), (-25, 40) };
                    // (just off the posts' faces, along the track: in front of them)
                    var front = along * (PostHalf + 26);
                    Bar(m, Line(p0 + front, p1 + front), along, Vector3.Normalize(Vector3.Cross(dir, along)), brace, Tex.Planks, wood, true, true);
                }
            }
        }
        // the buffer stop at the track's start: two posts and a beam across, just past its end
        if (first && s0 == 0)
        {
            var c = P(0) - along * 160;
            var beam = new (float A, float B)[] { (-60, 0), (60, 0), (60, -110), (-60, -110) };
            Bar(m, new[] { c - across * CapLong / 2 + Vector3.UnitY * 150, c + across * CapLong / 2 + Vector3.UnitY * 150 }, along, Vector3.UnitY, beam, Tex.Planks, wood, true, true);
            foreach (var side in new[] { -1f, 1f })
            {
                var p = c + across * side * Gauge / 2;
                var post = new (float A, float B)[] { (-PostHalf, -PostHalf), (PostHalf, -PostHalf), (PostHalf, PostHalf), (-PostHalf, PostHalf) };
                Bar(m, new[] { new Vector3(p.X, ground(p.X, p.Z) - 30, p.Z), new Vector3(p.X, c.Y + 40, p.Z) }, across, along, post, Tex.Planks, wood, false, true);
            }
        }
        return m.Body();
    }

    // A bar along a path: at each of its points a ring of the profile's corners (offsets along `a` and `b`, across the path), shared round
    // it (lit smooth) -- its sides textured (`tex`: u along it, v round it) or plain `colour`; its ends closed where asked
    private static void Bar(Mesh m, IReadOnlyList<Vector3> path, Vector3 a, Vector3 b, (float A, float B)[] profile, Tex? tex, int colour, bool capStart, bool capEnd)
    {
        var n = profile.Length;
        var rings = path.Select(p => profile.Select(c => m.P(p + a * c.A + b * c.B)).ToArray()).ToList();
        var centre = new Vector2(profile.Average(c => c.A), profile.Average(c => c.B));
        var round = new float[n + 1];
        for (var k = 0; k < n; k++) round[k + 1] = round[k] + Vector2.Distance(new(profile[k].A, profile[k].B), new(profile[(k + 1) % n].A, profile[(k + 1) % n].B));
        float run = 0;
        for (var i = 0; i + 1 < rings.Count; i++)
        {
            var step = Vector3.Distance(path[i], path[i + 1]);
            for (var k = 0; k < n; k++)
            {
                var k1 = (k + 1) % n;
                var side = new Vector2((profile[k].A + profile[k1].A) / 2, (profile[k].B + profile[k1].B) / 2) - centre;
                var normal = a * side.X + b * side.Y;
                var ids = new[] { rings[i][k], rings[i + 1][k], rings[i + 1][k1], rings[i][k1] };
                if (tex is { } t)
                    m.Textured(ids, new[] { (run, round[k]), (run + step, round[k]), (run + step, round[k + 1]), (run, round[k + 1]) }, t, normal);
                else
                    m.Plain(ids, colour, normal);
            }
            run += step;
        }
        foreach (var (ring, cap, way) in new[] { (rings[0], capStart, path[0] - path[1]), (rings[^1], capEnd, path[^1] - path[^2]) })
        {
            if (!cap) continue;
            if (tex is { } t)
                m.Textured(ring, profile.Select(c => (c.A - profile.Min(q => q.A), c.B - profile.Min(q => q.B))).ToArray(), t, way);
            else
                m.Plain(ring, colour, way);
        }
    }

    // Steps down, their own frame: x across (`w`, round its middle), z along from the top (0) to the foot (`run`), y over the floor -- `drop`
    // at the top; plank treads and risers (the last tread the floor's own), plank sides. Their nosings on the line from the top to the foot
    // (the skate engine's bank).
    private static Body StairsBody(Dictionary<Tex, (int X, int Y)> place, float w, float run, float drop, int steps)
    {
        var m = new Mesh(place);
        float hw = w / 2, t = run / steps;
        int nx = Math.Max(1, (int)MathF.Ceiling(w / StreetPiece));
        float Y(int k) => drop * (1 - (float)k / steps);
        for (var k = 0; k < steps; k++)
        {
            for (var i = 0; i < nx; i++)
            {
                float xa = -hw + w * i / nx, xb = -hw + w * (i + 1) / nx;
                // (the riser at z k*t, from Y(k) down to Y(k+1))
                m.Textured(new[] { m.P(new(xa, Y(k + 1), k * t)), m.P(new(xb, Y(k + 1), k * t)), m.P(new(xb, Y(k), k * t)), m.P(new(xa, Y(k), k * t)) },
                    new[] { (xa, 0f), (xb, 0f), (xb, drop / steps), (xa, drop / steps) }, Tex.Planks, Vector3.UnitZ);
                if (k + 1 < steps)
                    m.Textured(new[] { m.P(new(xa, Y(k + 1), k * t)), m.P(new(xb, Y(k + 1), k * t)), m.P(new(xb, Y(k + 1), (k + 1) * t)), m.P(new(xa, Y(k + 1), (k + 1) * t)) },
                        new[] { (xa, 0f), (xb, 0f), (xb, t), (xa, t) }, Tex.Planks, Vector3.UnitY);
            }
        }
        // (the sides: the steps' outline, a fan from the foot of the top riser)
        foreach (var (x, n) in new[] { (-hw, -Vector3.UnitX), (hw, Vector3.UnitX) })
        {
            var outline = new List<Vector2> { new(0, drop) };
            for (var k = 0; k < steps; k++) { outline.Add(new(k * t, Y(k + 1))); outline.Add(new((k + 1) * t, Y(k + 1))); }
            var hub = m.P(new Vector3(x, -20, 0));
            var ids = outline.Select(p => m.P(new Vector3(x, p.Y, p.X))).ToArray();
            for (var k = 0; k + 1 < ids.Length; k++)
                m.Textured(new[] { hub, ids[k], ids[k + 1] }, new[] { (0f, 0f), (outline[k].X, outline[k].Y + 20), (outline[k + 1].X, outline[k + 1].Y + 20) }, Tex.Planks, n);
        }
        return m.Body();
    }

    // ---- the kidney bowl (ParkDesign.Bowl, the Pit): two round bowls overlapping. Each in four quarters (a body's points), its centre the
    // quarter's origin: round its rim a short upright, the wall's circle down to the flat bottom (smooth: the rows shared), the bottom to
    // the middle; a steel pool coping round the rim, a flat concrete deck BowlDeck cells out. Where the other bowl is deeper a point goes
    // down onto the other's surface (the two walls meet in a hip at the waist) and a face all on the other's is left to the other; the
    // coping and the deck stop at the other's rim. The skate engine: a bowl each (the deeper the ground where they overlap: RACESKATE.CPP),
    // a disc of floor under each deck (the ground is sunk there), the coping in straight pieces to grind.
    private const int BowlArcFacets = 8, BowlDeckRows = 2;
    private const float BowlFacet = 640, BowlCopingRadius = 40;
    private static void KidneyBowl(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        float floor = (float)ParkDesign.Floor, depth = (float)ParkDesign.BowlDepth, wall = (float)ParkDesign.BowlWall, deck = (float)(ParkDesign.BowlDeck * 512);
        var bowls = ParkDesign.Bowl.Select(b => (C: new Vector2((float)((b.Cx - 64) * 512), (float)(b.Cz * 512)), Rim: (float)(b.Rx * 512))).ToArray();
        // (a bowl's surface `d` in from its rim, over the floor: the top of its wall's circle at the rim -- its upright part above that --
        // down to the bottom)
        float Profile(float d) => d >= wall ? -depth : -depth + wall - MathF.Sqrt(MathF.Max(0, wall * wall - (wall - d) * (wall - d)));
        // (the deepest other bowl's surface at a point, if it is in one)
        float? Other(int self, Vector2 p)
        {
            float? best = null;
            for (var j = 0; j < bowls.Length; j++)
            {
                if (j == self) continue;
                var d = bowls[j].Rim - Vector2.Distance(p, bowls[j].C);
                if (d <= 1) continue;
                var y = Profile(d);
                if (best is null || y < best) best = y;
            }
            return best;
        }
        lines.Add($"skate_scene={ParkIsland.East}");
        var counts = new List<string>();
        for (var i = 0; i < bowls.Length; i++)
        {
            var (c, rim) = bowls[i];
            var n = (int)MathF.Ceiling(MathF.Tau * rim / BowlFacet / 4) * 4;
            // the profile in from the rim: (d, y over the floor, its way in (cos) and up (sin) for the normal, its length so far)
            var prof = new List<(float D, float Y, float In, float Up, float S)> { (0, 0, 1, 0, 0), (0, -(depth - wall), 1, 0, depth - wall) };
            for (var k = 0; k <= BowlArcFacets; k++)
            {
                var phi = MathF.PI / 2 * k / BowlArcFacets;
                prof.Add((wall - wall * MathF.Cos(phi), -depth + wall - wall * MathF.Sin(phi), MathF.Cos(phi), MathF.Sin(phi), depth - wall + wall * phi));
            }
            var bottomS = depth - wall + wall * MathF.PI / 2;
            prof.Add((wall + (rim - wall) / 2, -depth, 0, 1, bottomS + (rim - wall) / 2));
            for (var qd = 0; qd < 4; qd++)
            {
                var m = new Mesh(place);
                int k0 = qd * n / 4, cols = n / 4;
                Vector2 Dir(int k) { var t = MathF.Tau * k / n; return new Vector2(MathF.Sin(t), MathF.Cos(t)); }
                // the wall and the bottom: a point each row and column, down onto the other bowl where it is deeper
                var ids = new int[prof.Count, cols + 1];
                var down = new bool[prof.Count, cols + 1];
                for (var r = 0; r < prof.Count; r++)
                    for (var k = 0; k <= cols; k++)
                    {
                        var dir = Dir(k0 + k);
                        var local = dir * (rim - prof[r].D);
                        var y = prof[r].Y;
                        var o = Other(i, c + local);
                        if (o is float oy && oy < y - 1) { y = oy; down[r, k] = true; }
                        ids[r, k] = m.P(new Vector3(local.X, y, local.Y));
                    }
                var centre = m.P(new Vector3(0, -depth, 0));
                var centreDown = Other(i, c) is float cy && cy < -depth - 1;
                for (var r = 0; r + 1 < prof.Count; r++)
                    for (var k = 0; k < cols; k++)
                    {
                        if (down[r, k] && down[r, k + 1] && down[r + 1, k] && down[r + 1, k + 1]) continue;
                        // (its normal: in and up at the face's middle -- the upright top and the bottom a crease from the circle)
                        var mid = Dir(k0 + k) + Dir(k0 + k + 1);
                        var inward = -Vector2.Normalize(mid);
                        float ni = (prof[r].In + prof[r + 1].In) / 2, nu = (prof[r].Up + prof[r + 1].Up) / 2;
                        if (r == 1) { ni = 1; nu = 0; }
                        var nrm = Vector3.Normalize(new Vector3(inward.X * ni, nu, inward.Y * ni));
                        float u0 = rim * MathF.Tau * (k0 + k) / n, u1 = rim * MathF.Tau * (k0 + k + 1) / n;
                        // (rows 1 and 2 are the same place, the upright's foot and the circle's top: no face between them)
                        if (r == 1) continue;
                        m.Textured(new[] { ids[r, k], ids[r, k + 1], ids[r + 1, k + 1], ids[r + 1, k] },
                            new[] { (u0, prof[r].S), (u1, prof[r].S), (u1, prof[r + 1].S), (u0, prof[r + 1].S) }, Tex.Smooth, nrm);
                    }
                for (var k = 0; k < cols; k++)
                {
                    var last = prof.Count - 1;
                    if (down[last, k] && down[last, k + 1] && centreDown) continue;
                    float u0 = rim * MathF.Tau * (k0 + k) / n, u1 = rim * MathF.Tau * (k0 + k + 1) / n;
                    m.Textured(new[] { ids[last, k], ids[last, k + 1], centre }, new[] { (u0, prof[last].S), (u1, prof[last].S), ((u0 + u1) / 2, prof[last].S + (rim - wall) / 2) }, Tex.Smooth, Vector3.UnitY);
                }
                // the coping: round the rim, broken where it runs into the other bowl
                var run = new List<Vector3>();
                void Flush() { if (run.Count >= 2) Tube(m, run.ToList(), BowlCopingRadius, 6, steel); run.Clear(); }
                for (var k = 0; k <= cols; k++)
                {
                    var p = Dir(k0 + k) * (rim + 10);
                    if (Inside(i, c + p, BowlCopingRadius + 20)) { Flush(); continue; }
                    run.Add(new Vector3(p.X, 16, p.Y));
                }
                Flush();
                // the deck: flat, from the rim out, its pieces nearer this bowl's rim than another's and clear of the other's inside
                var ring = new int[BowlDeckRows + 1, cols + 1];
                for (var r = 0; r <= BowlDeckRows; r++)
                    for (var k = 0; k <= cols; k++)
                    {
                        var p = Dir(k0 + k) * (rim + deck * r / BowlDeckRows);
                        ring[r, k] = m.P(new Vector3(p.X, 0, p.Y));
                    }
                for (var r = 0; r < BowlDeckRows; r++)
                    for (var k = 0; k < cols; k++)
                    {
                        var corners = new[] { (r, k), (r, k + 1), (r + 1, k + 1), (r + 1, k) }.Select(rk => c + Dir(k0 + rk.Item2) * (rim + deck * rk.Item1 / BowlDeckRows)).ToArray();
                        if (corners.Any(p => Inside(i, p, 20))) continue;
                        var middle = corners.Aggregate(Vector2.Zero, (a, b) => a + b) / 4;
                        var mine = Vector2.Distance(middle, c) - rim;
                        if (Enumerable.Range(0, bowls.Length).Any(j => j != i && Vector2.Distance(middle, bowls[j].C) - bowls[j].Rim < mine)) continue;
                        var pts = new[] { ring[r, k], ring[r, k + 1], ring[r + 1, k + 1], ring[r + 1, k] };
                        var cuv = corners.Select(p => (p.X, p.Y)).ToArray();
                        m.Textured(pts, cuv, Tex.Panel, Vector3.UnitY);
                        // (its outer edge a skirt down to the ground, UnderFlat under it)
                        if (r == BowlDeckRows - 1)
                        {
                            Vector3 a = m.Points[ring[r + 1, k]], b = m.Points[ring[r + 1, k + 1]];
                            var skirt = new[] { m.P(a), m.P(b), m.P(b - new Vector3(0, (float)ParkDesign.UnderFlat, 0)), m.P(a - new Vector3(0, (float)ParkDesign.UnderFlat, 0)) };
                            var outward = Vector3.Normalize(new Vector3(a.X + b.X, 0, a.Z + b.Z));
                            var len = Vector3.Distance(a, b);
                            m.Textured(skirt, new[] { (0f, 0f), (len, 0f), (len, (float)ParkDesign.UnderFlat), (0f, (float)ParkDesign.UnderFlat) }, Tex.Panel, outward);
                        }
                    }
                var body = m.Body();
                pieces.Add(Place($"the kidney bowl's {(i == 0 ? "big" : "small")} bowl, quarter {qd + 1}", body, c.X, floor, c.Y, 0));
                counts.Add($"{body.Vertices.Count}");
            }
            lines.Add($"skate_bowl={c.X:0} {c.Y:0} {floor:0} {rim:0} {depth:0} {wall:0}");
            // (to the deck's edge: past it the ground rises back from under it, a 60-unit step up to the disc -- no further, the big bowl's
            // deck reaches the lava channel's edge)
            lines.Add($"skate_disc={c.X:0} {c.Y:0} {rim + deck:0} {floor:0}");
            // (the coping to grind, in straight pieces -- not where it runs into the other bowl)
            var pieces16 = n / 2;
            for (var k = 0; k < pieces16; k++)
            {
                Vector2 a = c + new Vector2(MathF.Sin(MathF.Tau * k / pieces16), MathF.Cos(MathF.Tau * k / pieces16)) * rim,
                    b = c + new Vector2(MathF.Sin(MathF.Tau * (k + 1) / pieces16), MathF.Cos(MathF.Tau * (k + 1) / pieces16)) * rim;
                if (Inside(i, a, BowlCopingRadius) || Inside(i, b, BowlCopingRadius)) continue;
                lines.Add($"skate_rail={a.X:0} {floor:0} {a.Y:0} {b.X:0} {floor:0} {b.Y:0} 2");
            }
        }
        log.Add($"the kidney bowl: {bowls.Length} bowls {depth:0} deep (a circle of {wall:0} and {depth - wall:0} upright), rims {string.Join(" and ", bowls.Select(b => $"{b.Rim:0}"))}, " +
                $"a deck {deck:0} wide round them; bodies of {string.Join(", ", counts)} points");

        // (in another bowl than `self`, or less than `margin` outside its rim)
        bool Inside(int self, Vector2 p, float margin) => Enumerable.Range(0, bowls.Length).Any(j => j != self && Vector2.Distance(p, bowls[j].C) < bowls[j].Rim + margin);
    }

    // ---- the street side's obstacles (scene 403): the plaza's (ParkDesign.Plaza) -- two flat rails along the run down from the Temple
    // Steps, a funbox and a manual pad, a long ledge on its east edge, a kicker before the lava moat; the ledges' (ParkDesign.Ledges) --
    // three, low to high; the rail garden's (ParkDesign.RailGarden) -- flat rails low to high, a ledge, a rail on the diagonal. In cells
    // (x across the run, z along it -- the street circuit's way, south); heights over the floor within the board's ollie (0.44 m from a
    // slow roll: RACESKATE.CPP; the Temple Steps' rails came down to 280 for it).
    private sealed record StreetRail(string Name, double X0, double Z0, double X1, double Z1, float High);
    private sealed record StreetBox(string Name, double X0, double Z0, double X1, double Z1, float High, float Bank, bool Ledge);
    private static readonly StreetRail[] StreetRails =
    {
        new("the plaza's west rail", 30, 22, 30, 32, 240), new("the plaza's east rail", 44, 22, 44, 32, 280),
        new("the rail garden's low rail", 30, 42, 30, 53, 200), new("the rail garden's rail", 34, 42, 34, 53, 280),
        new("the rail garden's high rail", 42, 42, 42, 53, 320), new("the rail garden's diagonal rail", 45, 42, 53, 52, 260),
    };
    private static readonly StreetBox[] StreetBoxes =
    {
        new("the plaza's funbox", 46.5, 23, 49.5, 27, 400, 768, false), new("the plaza's manual pad", 46, 30, 50, 32.5, 160, 0, true),
        new("the plaza's long ledge", 51.5, 22, 52.5, 33, 260, 0, true),
        new("the low ledge", 17.5, 20, 19, 32, 200, 0, true), new("the ledge", 14.5, 19, 15.5, 33, 280, 0, true), new("the high ledge", 21.5, 19, 22.5, 33, 300, 0, true),
        new("the rail garden's ledge", 38, 42, 39, 53, 240, 0, true),
    };
    // (the kicker: on the run's middle line before the moat, its lip half a cell short of the moat's edge)
    private static readonly (double X0, double Z0, double X1, double Z1, float High) Kicker = (35, 33, 39, 35.5, 380);
    private const float StreetRailRadius = 28, StreetPiece = 512, LedgeSteel = 16;
    // the street's tags and throw-ups (M4.4): on a box's side (0 its north, 1 east, 2 south, 3 west -- BoxBody's) over its pieces k0 to k1
    // (a cell each, left to right as one in front of it sees them), as tall as the side; and a throw-up on the kicker's back, facing
    // the moat
    private sealed record Tag(int Side, int K0, int K1, Art Art);
    private static readonly Dictionary<string, (int Side, int K0, int K1, ParkGraffiti.Look Look)> StreetTags = new()
    {
        ["the plaza's long ledge"] = (1, 4, 6, new(ParkGraffiti.Style.ThrowUp, "DUST", (224, 226, 220), (156, 158, 160), (36, 28, 44), (60, 128, 96), 31, Size: 1.35)),
        ["the high ledge"] = (1, 5, 7, new(ParkGraffiti.Style.Tag, "MOLE", (28, 26, 30), (28, 26, 30), (0, 0, 0), (0, 0, 0), 32, Size: 3.8)),
        ["the ledge"] = (1, 2, 4, new(ParkGraffiti.Style.Tag, "RUST!", (176, 48, 36), (176, 48, 36), (0, 0, 0), (0, 0, 0), 33, Size: 3.6)),
        ["the rail garden's ledge"] = (3, 3, 5, new(ParkGraffiti.Style.ThrowUp, "ZIP", (240, 204, 100), (196, 128, 48), (40, 24, 44), (84, 52, 96), 34, Size: 1.35)),
    };
    private static readonly ParkGraffiti.Look KickerPiece = new(ParkGraffiti.Style.ThrowUp, "AIR", (128, 214, 172), (32, 112, 92), (40, 24, 48), (232, 192, 112), 35, Size: 1.4);
    private static void Street(Dictionary<Tex, (int X, int Y)> place, int steel, PolarTextures.Pages pages, byte[] palette, List<Piece> pieces,
        List<string> lines, List<string> log)
    {
        var floor = (float)ParkDesign.Floor;
        lines.Add($"skate_scene={ParkIsland.West}");
        foreach (var r in StreetRails)
        {
            float x0 = (float)(r.X0 * 512), z0 = (float)(r.Z0 * 512), x1 = (float)(r.X1 * 512), z1 = (float)(r.Z1 * 512);
            float dx = x1 - x0, dz = z1 - z0, length = MathF.Sqrt(dx * dx + dz * dz);
            var beta = (int)MathF.Round(MathF.Atan2(dx, dz) * 4096 / MathF.Tau) & 4095;
            var body = FlatRail(place, steel, length, r.High);
            pieces.Add(Place(r.Name, body, (x0 + x1) / 2, floor, (z0 + z1) / 2, beta, west: true));
            lines.Add($"skate_rail={x0:0} {floor + r.High:0} {z0:0} {x1:0} {floor + r.High:0} {z1:0} 0");
            log.Add($"{r.Name}: {length / 512:0.#} cells, {r.High:0} high ({body.Vertices.Count} points)");
        }
        foreach (var b in StreetBoxes)
        {
            float x0 = (float)(b.X0 * 512), z0 = (float)(b.Z0 * 512), x1 = (float)(b.X1 * 512), z1 = (float)(b.Z1 * 512);
            Tag? tag = null;
            if (b.Bank == 0 && StreetTags.TryGetValue(b.Name, out var t))
            {
                // (the side's pieces as BoxBody cuts them: u along it from its left end, v up from its foot under the floor)
                var length = t.Side % 2 == 0 ? x1 - x0 : z1 - z0;
                var n = Math.Max(1, (int)MathF.Ceiling(length / StreetPiece));
                double span = length * (t.K1 - t.K0) / n, high = b.High + 20, u0 = length * t.K0 / n;
                int w = (int)Math.Round(span / TexelUnits) + 1, h = Math.Min(PolarTextures.Pages.Slot / 2, (int)Math.Round(high / TexelUnits) + 1);
                if (PaintOn(pages, palette, $"tag on {b.Name}", t.Look, w, h, span, high, ParkDesign.Kind.Concrete, (s, y) => (u0 + s, y), log) is { } art)
                    tag = new Tag(t.Side, t.K0, t.K1, art);
            }
            // (a ledge's top worn by the grinds along its edges)
            var body = BoxBody(place, steel, x1 - x0, z1 - z0, b.High, b.Bank, topTex: b.Bank == 0 && x1 - x0 <= 800 ? Tex.Worn : Tex.Smooth, tag: tag);
            pieces.Add(Place(b.Name, body, (x0 + x1) / 2, floor, (z0 + z1) / 2, 0, west: true));
            lines.Add($"skate_box={x0:0} {z0:0} {x1:0} {z1:0} {floor + b.High:0} {b.Bank:0}");
            // (its long edges ledges to grind)
            foreach (var x in new[] { x0, x1 })
                lines.Add($"skate_rail={x:0} {floor + b.High:0} {z0:0} {x:0} {floor + b.High:0} {z1:0} 1");
            log.Add($"{b.Name}: {(x1 - x0) / 512:0.#} by {(z1 - z0) / 512:0.#} cells, {b.High:0} high{(b.Bank > 0 ? $", its sides sloping over {b.Bank:0}" : "")} ({body.Vertices.Count} points)");
        }
        {
            var k = Kicker;
            float x0 = (float)(k.X0 * 512), z0 = (float)(k.Z0 * 512), x1 = (float)(k.X1 * 512), z1 = (float)(k.Z1 * 512);
            // (its back's middle two pieces: seen from the moat, u running right to left along it)
            float kw = x1 - x0;
            int nx = Math.Max(1, (int)MathF.Ceiling(kw / StreetPiece)), a1 = nx / 2 + 1;
            double span = kw * 2 / nx, high = k.High + 20, uLeft = kw * a1 / nx;
            var back = nx < 2 ? null : PaintOn(pages, palette, "piece on the kicker", KickerPiece, (int)Math.Round(span / TexelUnits) + 1, (int)Math.Round(high / TexelUnits) + 1,
                span, high, ParkDesign.Kind.Concrete, (s, y) => (uLeft - s, y), log);
            var body = KickerBody(place, steel, kw, z1 - z0, k.High, backArt: back);
            pieces.Add(Place("the kicker before the lava moat", body, (x0 + x1) / 2, floor, z0, 0, west: true));
            lines.Add($"skate_bank={x0:0} {z0:0} {x1:0} {z1:0} {floor:0} {floor + k.High:0} 1");
            log.Add($"the kicker before the lava moat: {(x1 - x0) / 512:0} cells wide, up {k.High:0} over {(z1 - z0) / 512:0.#} cells, its lip {(ParkDesign.LavaMoat.Z0 - k.Z1) * 512:0} short of the moat");
        }
    }

    // A straight path in pieces of a cell or less (a tube's face as long as a rail had the ground drawn over it between its posts)
    private static List<Vector3> Line(Vector3 a, Vector3 b)
    {
        var n = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a, b) / StreetPiece));
        return Enumerable.Range(0, n + 1).Select(k => Vector3.Lerp(a, b, (float)k / n)).ToList();
    }

    // A flat rail, its own frame: z along it (-length/2 .. +length/2), its bar `high` over the floor; posts with base plates every 1,600 or so
    private static Body FlatRail(Dictionary<Tex, (int X, int Y)> place, int steel, float length, float high)
    {
        var m = new Mesh(place);
        float h = length / 2;
        Tube(m, Line(new Vector3(0, high, -h), new Vector3(0, high, h)), StreetRailRadius, 8, steel);
        var posts = Math.Max(2, (int)MathF.Ceiling(length / 1600) + 1);
        for (var i = 0; i < posts; i++)
        {
            var z = -h + 120 + (length - 240) * i / (posts - 1);
            Tube(m, new[] { new Vector3(0, -40, z), new Vector3(0, high - StreetRailRadius, z) }, 22, 6, steel, caps: false);
            Tube(m, new[] { new Vector3(0, -6, z), new Vector3(0, 12, z) }, 70, 6, steel);
        }
        return m.Body();
    }

    // A box on the floor, its own frame round its footprint's middle: x across (`w`), z along (`d`), its top `high` up -- smooth concrete
    // on top, its sides upright concrete (bank 0: a ledge, a manual pad -- a steel angle along each long top edge) or sloping out over
    // `bank` to the floor on all four sides, meeting on the diagonals (a funbox: as the skate engine's box slopes -- steel round its top)
    private static Body BoxBody(Dictionary<Tex, (int X, int Y)> place, int steel, float w, float d, float high, float bank,
        Tex topTex = Tex.Smooth, Tex sideTex = Tex.Panel, bool steelEdges = true, Tag? tag = null)
    {
        var m = new Mesh(place);
        float hw = w / 2, hd = d / 2;
        int nx = Math.Max(1, (int)MathF.Ceiling(w / StreetPiece)), nz = Math.Max(1, (int)MathF.Ceiling(d / StreetPiece));
        var top = new int[nx + 1, nz + 1];
        for (var i = 0; i <= nx; i++)
            for (var j = 0; j <= nz; j++)
                top[i, j] = m.P(new(-hw + w * i / nx, high, -hd + d * j / nz));
        for (var i = 0; i < nx; i++)
            for (var j = 0; j < nz; j++)
            {
                // (worn: its width one tile across, the wax down both its edges)
                var across = topTex == Tex.Worn ? PolarTextures.TileSize * TexelUnits : w;
                float u0 = across * i / nx, u1 = across * (i + 1) / nx, v0 = d * j / nz, v1 = d * (j + 1) / nz;
                m.Textured(new[] { top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1] }, new[] { (u0, v0), (u1, v0), (u1, v1), (u0, v1) }, topTex, Vector3.UnitY);
            }
        // the sides: each its own points along its edge (a crisp edge), pieces of StreetPiece or so; (sx, sz) its outward way, the edge
        // from (ax, az) to (bx, bz) on top -- out over `bank` and down to the floor (below it a little: the ground's under the box)
        var outward = new[] { (0f, -1f), (1f, 0f), (0f, 1f), (-1f, 0f) };
        for (var side = 0; side < outward.Length; side++)
        {
            var (sx, sz) = outward[side];
            // (the edge on top, wound so the face looks out)
            Vector2 a, b;
            if (sz < 0) { a = new(hw, -hd); b = new(-hw, -hd); }
            else if (sz > 0) { a = new(-hw, hd); b = new(hw, hd); }
            else if (sx > 0) { a = new(hw, hd); b = new(hw, -hd); }
            else { a = new(-hw, -hd); b = new(-hw, hd); }
            var len = Vector2.Distance(a, b);
            var n = Math.Max(1, (int)MathF.Ceiling((len + 2 * bank) / StreetPiece));
            // (the floor edge: out by bank, longer by bank each end along the side)
            var along = Vector2.Normalize(b - a);
            Vector2 fa = a + new Vector2(sx, sz) * bank - along * bank, fb = b + new Vector2(sx, sz) * bank + along * bank;
            var up = bank > 0 ? Vector3.Normalize(new Vector3(sx * high, bank, sz * high)) : new Vector3(sx, 0, sz);
            var upper = Enumerable.Range(0, n + 1).Select(k => m.P(new Vector3(a.X + (b.X - a.X) * k / n, high, a.Y + (b.Y - a.Y) * k / n))).ToArray();
            var lower = Enumerable.Range(0, n + 1).Select(k => m.P(new Vector3(fa.X + (fb.X - fa.X) * k / n, -20, fa.Y + (fb.Y - fa.Y) * k / n))).ToArray();
            var slant = MathF.Sqrt(bank * bank + (high + 20) * (high + 20));
            for (var k = 0; k < n; k++)
            {
                float u0 = (len + 2 * bank) * k / n, u1 = (len + 2 * bank) * (k + 1) / n;
                // (a tag's pieces: its picture's columns, left to right along the edge from a to b)
                if (tag is { } t && t.Side == side && k >= t.K0 && k < t.K1)
                {
                    var (c0, c1) = Columns(t.Art, k, t.K0, t.K1);
                    m.Art(new[] { lower[k], lower[k + 1], upper[k + 1], upper[k] }, new[] { (c0, t.Art.H - 0.5f), (c1, t.Art.H - 0.5f), (c1, 0.5f), (c0, 0.5f) }, t.Art, up);
                }
                else
                    m.Textured(new[] { lower[k], lower[k + 1], upper[k + 1], upper[k] }, new[] { (u0, 0f), (u1, 0f), (u1, slant), (u0, slant) }, bank > 0 ? Tex.Smooth : sideTex, up);
            }
        }
        // the steel: along the long top edges (a ledge), round the top (a funbox)
        if (!steelEdges) { }
        else if (bank > 0)
            Tube(m, new[] { new Vector3(-hw, high, -hd), new Vector3(hw, high, -hd), new Vector3(hw, high, hd), new Vector3(-hw, high, hd), new Vector3(-hw, high, -hd) }, LedgeSteel, 6, steel, caps: false);
        else
            foreach (var x in new[] { -hw, hw })
                Tube(m, Line(new Vector3(x, high, -hd), new Vector3(x, high, hd)), LedgeSteel, 6, steel);
        return m.Body();
    }

    // A kicker, its own frame: x across (`w`, round its middle), z from its foot (0) up to its lip (`run`), `high` there -- a plane of
    // smooth concrete (the skate engine's bank), upright concrete sides and back, a steel lip
    private static Body KickerBody(Dictionary<Tex, (int X, int Y)> place, int steel, float w, float run, float high, Tex surface = Tex.Smooth, Tex sides = Tex.Panel,
        Art? backArt = null)
    {
        var m = new Mesh(place);
        float hw = w / 2;
        int nx = Math.Max(1, (int)MathF.Ceiling(w / StreetPiece)), nz = Math.Max(1, (int)MathF.Ceiling(run / StreetPiece));
        var slant = MathF.Sqrt(run * run + high * high);
        var up = Vector3.Normalize(new Vector3(0, run, -high));
        var top = new int[nx + 1, nz + 1];
        for (var i = 0; i <= nx; i++)
            for (var j = 0; j <= nz; j++)
                top[i, j] = m.P(new(-hw + w * i / nx, high * j / nz, run * j / nz));
        for (var i = 0; i < nx; i++)
            for (var j = 0; j < nz; j++)
            {
                float u0 = w * i / nx, u1 = w * (i + 1) / nx, v0 = slant * j / nz, v1 = slant * (j + 1) / nz;
                m.Textured(new[] { top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1] }, new[] { (u0, v0), (u1, v0), (u1, v1), (u0, v1) }, surface, up);
            }
        // (its sides: a triangle each in pieces along z, their own points)
        foreach (var (x, n) in new[] { (-hw, -Vector3.UnitX), (hw, Vector3.UnitX) })
        {
            var edge = Enumerable.Range(0, nz + 1).Select(j => m.P(new Vector3(x, high * j / nz, run * j / nz))).ToArray();
            var foot = Enumerable.Range(0, nz + 1).Select(j => m.P(new Vector3(x, -20, run * j / nz))).ToArray();
            for (var j = 0; j < nz; j++)
            {
                float za = run * j / nz, zb = run * (j + 1) / nz;
                var quad = x < 0 ? new[] { foot[j], foot[j + 1], edge[j + 1], edge[j] } : new[] { foot[j + 1], foot[j], edge[j], edge[j + 1] };
                var uv = x < 0 ? new[] { (za, 0f), (zb, 0f), (zb, high * (j + 1) / nz + 20), (za, high * j / nz + 20) } : new[] { (zb, 0f), (za, 0f), (za, high * j / nz + 20), (zb, high * (j + 1) / nz + 20) };
                m.Textured(quad, uv, sides, n);
            }
        }
        var back = Enumerable.Range(0, nx + 1).Select(i => (m.P(new Vector3(hw - w * i / nx, -20, run)), m.P(new Vector3(hw - w * i / nx, high, run)))).ToArray();
        // (`backArt`: a picture over its middle two pieces -- seen from behind, the pieces run right to left: piece i the picture's k = nx - 1 - i)
        int a0 = nx / 2 - 1, a1 = nx / 2 + 1;
        for (var i = 0; i < nx; i++)
            if (backArt is { } art && nx >= 2 && i >= a0 && i < a1)
            {
                var (c0, c1) = Columns(art, nx - 1 - i, nx - a1, nx - a0);
                m.Art(new[] { back[i].Item1, back[i + 1].Item1, back[i + 1].Item2, back[i].Item2 }, new[] { (c1, art.H - 0.5f), (c0, art.H - 0.5f), (c0, 0.5f), (c1, 0.5f) }, art, Vector3.UnitZ);
            }
            else
                m.Textured(new[] { back[i].Item1, back[i + 1].Item1, back[i + 1].Item2, back[i].Item2 }, new[] { (w * i / nx, 0f), (w * (i + 1) / nx, 0f), (w * (i + 1) / nx, high + 20), (w * i / nx, high + 20) }, sides, Vector3.UnitZ);
        Tube(m, new[] { new Vector3(-hw, high - 8, run - 10), new Vector3(hw, high - 8, run - 10) }, 20, 6, steel);
        return m.Body();
    }

    // ---- the spine (ParkDesign.SpineArea, the Pit): two mini quarter-pipes back to back, north-south, the west one facing west (the pit
    // plaza's way in), the east one east, their copings meeting at the crest under one steel pipe. Two segments along its 11 cells (turned:
    // their x the world's -z, their z the world's x), the ends closed by side panels. The skate engine: a quarter each side (stopped short
    // of upright: up one at speed, off its lip and over the crest onto the other), each with the crest between the copings as its deck,
    // and the crest a coping to grind.
    private const int SpineFacets = 14, SpineSegments = 2;
    private static void Spine(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var a = ParkDesign.SpineArea;
        float z0 = (float)(a.Z0 * 512), z1 = (float)(a.Z1 * 512), crest = (float)((ParkDesign.SpineCrest - 64) * 512), floor = (float)ParkDesign.Floor;
        var length = (z1 - z0) / SpineSegments;
        var bodies = new Dictionary<int, Body>();
        Body Part(int caps) => bodies.TryGetValue(caps, out var b) ? b : bodies[caps] = SpineSegment(place, steel, caps, length);
        // (beta 1024: a segment's -x end the world's south, its +x the north)
        for (var i = 0; i < SpineSegments; i++)
            pieces.Add(Place($"the spine, segment {i + 1}", Part((i == SpineSegments - 1 ? 1 : 0) | (i == 0 ? 2 : 0)), crest, floor, z0 + length * (i + 0.5f), 1024));
        float top = floor + (float)ParkDesign.Spine, dc = (float)ParkDesign.SpineDc, r = (float)ParkDesign.SpineRadius, vert = (float)ParkDesign.Spine - r;
        lines.Add($"skate_scene={ParkIsland.East}");
        lines.Add($"skate_quarter={crest - dc:0.#} {(z0 + z1) / 2:0} {top:0} {z1 - z0:0} 3072 {r:0} {vert:0.#} {2 * dc + 1:0.#}");
        lines.Add($"skate_quarter={crest + dc:0.#} {(z0 + z1) / 2:0} {top:0} {z1 - z0:0} 1024 {r:0} {vert:0.#} {2 * dc + 1:0.#}");
        lines.Add($"skate_rail={crest:0} {top:0} {z0:0} {crest:0} {top:0} {z1:0} 2");
        log.Add($"the spine: {SpineSegments} segments ({string.Join(", ", bodies.Values.Select(b => $"{b.Vertices.Count} points, {b.Faces.Count} faces"))}), its crest {ParkDesign.Spine:0} " +
                $"over the floor at x {crest:0} (two circles of {r:0} to {ParkDesign.SpineLip} degrees, their copings {2 * dc:0} apart), z {z0:0} to {z1:0}");
    }

    // One segment of the spine, its own frame: x along it (-length/2 .. +length/2), y up from the floor, z across from the crest (0) --
    // one wall's circle to z -SpineRadius, the other's to +SpineRadius. `caps`: side panels at its -x end (1), its +x end (2).
    private static Body SpineSegment(Dictionary<Tex, (int X, int Y)> place, int steel, int caps, float length)
    {
        var m = new Mesh(place);
        float h = length / 2, R = (float)ParkDesign.SpineRadius, top = (float)ParkDesign.Spine, lip = (float)(ParkDesign.SpineLip * Math.PI / 180);
        // the profile across, north foot to south foot: round the north circle to its lip, over the crest, down the south one -- v its length
        var profile = new List<(float Z, float Y, Vector3 N, float S)>();
        for (var k = 0; k <= SpineFacets; k++)
        {
            var t = lip * k / SpineFacets;
            profile.Add((-(R - R * MathF.Sin(t)), R - R * MathF.Cos(t), new Vector3(0, MathF.Cos(t), -MathF.Sin(t)), R * t));
        }
        var arc = R * lip;
        for (var k = SpineFacets; k >= 0; k--)
        {
            var t = lip * k / SpineFacets;
            profile.Add((R - R * MathF.Sin(t), R - R * MathF.Cos(t), new Vector3(0, MathF.Cos(t), MathF.Sin(t)), 2 * arc + 2 * (R - R * MathF.Sin(lip)) - R * t));
        }
        var pieces = (int)MathF.Ceiling(length / WallPiece);
        var rows = Enumerable.Range(0, pieces + 1).Select(i => profile.Select(p => m.P(new Vector3(-h + length * i / pieces, p.Y, p.Z))).ToArray()).ToArray();
        for (var i = 0; i < pieces; i++)
        {
            float u0 = length * i / pieces, u1 = length * (i + 1) / pieces;
            for (var k = 0; k + 1 < profile.Count; k++)
            {
                // (the crest's strip between the two lips: flat, up)
                var n = k == SpineFacets ? Vector3.UnitY : Vector3.Normalize(profile[k].N + profile[k + 1].N);
                m.Textured(new[] { rows[i][k + 1], rows[i + 1][k + 1], rows[i + 1][k], rows[i][k] },
                    new[] { (u0, profile[k + 1].S), (u1, profile[k + 1].S), (u1, profile[k].S), (u0, profile[k].S) }, Tex.Smooth, n);
            }
        }
        // the coping: one steel pipe over the crest, along its length
        {
            float cy = top + CopingRadius * 0.3f;
            var ca = new int[CopingSides]; var cb = new int[CopingSides];
            for (var k = 0; k < CopingSides; k++)
            {
                var t = MathF.PI * 2 * k / CopingSides;
                ca[k] = m.P(new(-h, cy + CopingRadius * MathF.Sin(t), CopingRadius * MathF.Cos(t)));
                cb[k] = m.P(new(h, cy + CopingRadius * MathF.Sin(t), CopingRadius * MathF.Cos(t)));
            }
            for (var k = 0; k < CopingSides; k++)
            {
                int k1 = (k + 1) % CopingSides;
                var t = MathF.PI * 2 * (k + 0.5f) / CopingSides;
                m.Plain(new[] { ca[k], cb[k], cb[k1], ca[k1] }, steel, new Vector3(0, MathF.Sin(t), MathF.Cos(t)));
            }
        }
        // the side panels: the profile filled down to the floor (a fan from the floor under the crest), their own points (a sharp edge)
        foreach (var (bit, x, n) in new[] { (1, -h, -Vector3.UnitX), (2, h, Vector3.UnitX) })
        {
            if ((caps & bit) == 0) continue;
            var hub = m.P(new(x, 0, 0));
            var ids = profile.Select(p => m.P(new(x, p.Y, p.Z))).ToArray();
            for (var k = 0; k + 1 < ids.Length; k++)
                m.Textured(new[] { hub, ids[k], ids[k + 1] }, new[] { (R, 0f), (profile[k].Z + R, profile[k].Y), (profile[k + 1].Z + R, profile[k + 1].Y) }, Tex.Panel, n);
        }
        return m.Body();
    }

    // ---- the lava gaps: the street side's moat and the Pit's channel (ParkDesign.LavaMoat, LavaChannel), to ollie or air over. Dropped
    // into, the board hovers on over the lava and the heat builds (RACESKATE.CPP's skate_lava: slowly at speed, fast when slow -- full, he
    // burns); their sides ParkDesign's 45 degrees, ridden out of.
    private static void LavaGaps(List<string> lines, List<string> log)
    {
        foreach (var (name, r) in new[] { ("the lava moat", ParkDesign.LavaMoat), ("the lava channel", ParkDesign.LavaChannel) })
        {
            var west = r.X1 <= 64;
            double cx = west ? 0 : 64;
            lines.Add($"skate_scene={(west ? ParkIsland.West : ParkIsland.East)}");
            lines.Add($"skate_lava={(r.X0 - cx) * 512:0} {r.Z0 * 512:0} {(r.X1 - cx) * 512:0} {r.Z1 * 512:0}");
            log.Add($"{name}: lava to the skate engine over cells {r.X0}..{r.X1} x {r.Z0}..{r.Z1} ({(west ? "the street side" : "the Pit")}), {ParkDesign.LavaDrop:0} down");
        }
    }

    // ---- the Deck's roll-in (ParkDesign.RollIn, the Pit's side: scene 404): off the Deck's south edge at its west end, south down into the
    // junction plaza. Its surface ParkDesign.RollInHeight -- a rounded lip, a straight slope, a curved foot -- smooth concrete on the
    // cells' lines across (the ground sunk under it), its rows shared (Gouraud round the curves), the straight slope's faces under 700
    // along; its sides upright concrete down past the floor; a flat apron from its foot to the next cell line (the ground sunk there too:
    // its dip under the apron, a 60-unit rise past it). Steel angles along both top edges and a coping across the lip. The skate engine:
    // the surface a run of plane banks along z (the lip's and the foot's chords a few units off the curve), a flat bank past the foot over
    // the sunk ground (a dip and a step back up launched the board 'off a lip' at the vert ramp's ends, 2026-12-02), each side's edge a
    // ledge and the lip's edge a coping.
    private const int RollInLipFacets = 8, RollInFootFacets = 16, RollInLipBanks = 3, RollInFootBanks = 6;
    private const float RollInFaceMax = 700, RollInApronPast = 512;
    private static void RollIn(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var ri = ParkDesign.RollIn;
        float x0 = (float)((ri.X0 - 64) * 512), width = (float)((ri.X1 - ri.X0) * 512), z0 = (float)(ri.Z0 * 512), floor = (float)ParkDesign.Floor;
        double length = ParkDesign.RollInLength, from = ParkDesign.RollInSlopeFrom, to = ParkDesign.RollInSlopeTo;
        float H(double u) => (float)ParkDesign.RollInHeight(u);
        // (the rows: round the lip by angle, down the slope in pieces under RollInFaceMax along it, round the foot by angle)
        double th = ParkDesign.RollInAngle * Math.PI / 180;
        var us = new List<double>();
        for (var k = 0; k < RollInLipFacets; k++) us.Add(ParkDesign.RollInLip * Math.Sin(th * k / RollInLipFacets));
        var slopeAlong = (to - from) / Math.Cos(th);
        var slopePieces = (int)Math.Ceiling(slopeAlong / RollInFaceMax);
        for (var k = 0; k < slopePieces; k++) us.Add(from + (to - from) * k / slopePieces);
        for (var k = 0; k <= RollInFootFacets; k++) us.Add(length - ParkDesign.RollInFoot * Math.Sin(th * (1 - (double)k / RollInFootFacets)));
        var m = new Mesh(place);
        var cols = (int)Math.Round(width / 512);
        var top = new int[us.Count, cols + 1];
        // (v down the surface: its length so far)
        var along = new double[us.Count];
        for (var i = 1; i < us.Count; i++)
        {
            double du = us[i] - us[i - 1], dh = H(us[i]) - H(us[i - 1]);
            along[i] = along[i - 1] + Math.Sqrt(du * du + dh * dh);
        }
        for (var i = 0; i < us.Count; i++)
            for (var j = 0; j <= cols; j++)
                top[i, j] = m.P(new Vector3(width * j / cols, H(us[i]), z0 + (float)us[i]));
        for (var i = 0; i + 1 < us.Count; i++)
        {
            double du = us[i + 1] - us[i], dh = H(us[i + 1]) - H(us[i]);
            var up = Vector3.Normalize(new Vector3(0, (float)du, (float)-dh));
            float va = (float)along[i], vb = (float)along[i + 1];
            for (var j = 0; j < cols; j++)
            {
                float ua = width * j / cols, ub = width * (j + 1) / cols;
                m.Textured(new[] { top[i, j], top[i, j + 1], top[i + 1, j + 1], top[i + 1, j] }, new[] { (ua, va), (ub, va), (ub, vb), (ua, vb) }, Tex.Smooth, up);
            }
        }
        // (the apron: flat from the foot to the next cell line)
        float zFoot = z0 + (float)length, zApron = (float)(Math.Ceiling(ri.Z1) * 512), vEnd = (float)along[^1];
        var apron = Enumerable.Range(0, cols + 1).Select(j => m.P(new Vector3(width * j / cols, 0, zApron))).ToArray();
        for (var j = 0; j < cols; j++)
        {
            float ua = width * j / cols, ub = width * (j + 1) / cols;
            m.Textured(new[] { top[us.Count - 1, j], top[us.Count - 1, j + 1], apron[j + 1], apron[j] }, new[] { (ua, vEnd), (ub, vEnd), (ub, vEnd + zApron - zFoot), (ua, vEnd + zApron - zFoot) }, Tex.Smooth, Vector3.UnitY);
        }
        // (the lip's coping: across the Deck's edge, sunk a little into the deck so the board's way over it is the surface's)
        Tube(m, new[] { new Vector3(0, H(0) - 10, z0), new Vector3(width, H(0) - 10, z0) }, 30, 8, steel);
        var surface = m.Body();
        // (the sides, a body of their own -- the two over a body's 550 points: upright, from the surface down past the floor)
        m = new Mesh(place);
        foreach (var (sx, outward) in new[] { (0f, -Vector3.UnitX), (width, Vector3.UnitX) })
        {
            var edge = us.Select(u => m.P(new Vector3(sx, H(u), z0 + (float)u))).ToArray();
            var foot = us.Select(u => m.P(new Vector3(sx, -(float)ParkDesign.UnderFlat, z0 + (float)u))).ToArray();
            for (var i = 0; i + 1 < us.Count; i++)
            {
                float za = z0 + (float)us[i], zb = z0 + (float)us[i + 1], ha = H(us[i]), hb = H(us[i + 1]);
                if (ha < 1 && hb < 1) continue;
                m.Textured(new[] { foot[i], foot[i + 1], edge[i + 1], edge[i] }, new[] { (za, 0f), (zb, 0f), (zb, hb + (float)ParkDesign.UnderFlat), (za, ha + (float)ParkDesign.UnderFlat) }, Tex.Panel, outward);
            }
            // (the steel angle along its top: a ring at every other row round the curves)
            Tube(m, us.Where((u, i) => i % 2 == 0 || i == us.Count - 1).Select(u => new Vector3(sx == 0 ? 8 : sx - 8, H(u) + 6, z0 + (float)u)).ToList(), 22, 6, steel);
        }
        var sides = m.Body();
        pieces.Add(Place("the Deck's roll-in", surface, x0, floor, 0, 0));
        pieces.Add(Place("the Deck's roll-in's sides", sides, x0, floor, 0, 0));
        // the skate engine (scene 404's lines)
        lines.Add($"skate_scene={ParkIsland.East}");
        float x1 = x0 + width;
        var cuts = new List<double>();
        for (var k = 0; k < RollInLipBanks; k++) cuts.Add(from * k / RollInLipBanks);
        cuts.Add(from);
        for (var k = 0; k <= RollInFootBanks; k++) cuts.Add(to + (length - to) * k / RollInFootBanks);
        for (var k = 0; k + 1 < cuts.Count; k++)
            lines.Add($"skate_bank={x0:0} {z0 + cuts[k]:0} {x1:0} {z0 + cuts[k + 1]:0} {floor + H(cuts[k]):0} {floor + H(cuts[k + 1]):0} 1");
        lines.Add($"skate_bank={x0:0} {zFoot:0} {x1:0} {zApron + RollInApronPast:0} {floor:0} {floor:0} 1");
        // (each side's edge a ledge: two pieces round the lip, the slope, three round the foot)
        var ledge = new[] { 0, from / 2, from, to, to + (length - to) / 3, to + (length - to) * 2 / 3, length };
        foreach (var ex in new[] { x0 + 8, x1 - 8 })
            for (var k = 0; k + 1 < ledge.Length; k++)
                lines.Add($"skate_rail={ex:0} {floor + H(ledge[k]):0} {z0 + ledge[k]:0} {ex:0} {floor + H(ledge[k + 1]):0} {z0 + ledge[k + 1]:0} 1");
        lines.Add($"skate_rail={x0:0} {floor + H(0):0} {z0:0} {x1:0} {floor + H(0):0} {z0:0} 2");
        log.Add($"the Deck's roll-in: {surface.Vertices.Count} + {sides.Vertices.Count} points, {surface.Faces.Count} + {sides.Faces.Count} faces, {width / 512:0} cells wide from z {z0:0} to {zFoot:0} " +
                $"({ParkDesign.RollInAngle} degrees, {(ParkDesign.Upper - ParkDesign.Floor):0} down), {cuts.Count} skate banks, its edges ledges and its lip a coping");
    }

    // ---- the long bank's east side (ParkDesign.LongBank, the street side): the bank's own ground runs to its edge cell, then a cell's
    // slope down to the floor -- 5.4 m of stretched ground at its north end. Over that cell a retaining wall: its top the bank's surface
    // carried a cell further (eased as the bank is), its east face upright down to the floor, a steel angle along its top edge; the top
    // a run of skate banks (the ground under it slopes away) and the edge a ledge's grind line.
    private const int BankRows = 40, BankPhysics = 10;
    // the long bank's retaining wall's graffiti (its face looks east over the ledges, the street's riders along it): pieces BankArtCells
    // along from their south ends, BankArtFoot over the floor (over the ledges) and 63 texels high on the wall's own concrete's texels
    private const double BankArtCells = 5;
    private const float BankArtFoot = 310, BankArtHigh = 63 * TexelUnits;
    private static readonly (double South, ParkGraffiti.Look Look)[] BankPieces =
    {
        (25, new(ParkGraffiti.Style.Piece, "LAVA", (252, 208, 104), (204, 68, 36), (48, 24, 44), (64, 84, 104), 21)),
        (32, new(ParkGraffiti.Style.ThrowUp, "OLLIE", (220, 222, 216), (150, 152, 156), (40, 30, 52), (196, 72, 52), 22, Size: 1.0)),
    };
    private static void LongBankWall(Dictionary<Tex, (int X, int Y)> place, int steel, PolarTextures.Pages pages, byte[] palette, List<Piece> pieces,
        List<string> lines, List<string> log)
    {
        var lb = ParkDesign.LongBank;
        float x0 = (float)(lb.X1 * 512), x1 = x0 + 512, floor = (float)ParkDesign.Floor;
        double zTop = lb.Z0, zFoot = lb.Z1;
        float H(double zc) => (float)(ParkDesign.LongBankAt(zc) - ParkDesign.Floor);
        var m = new Mesh(place);
        var zs = Enumerable.Range(0, BankRows + 1).Select(i => zTop + (zFoot - zTop) * i / BankRows).ToArray();
        // (the top: smooth along the bank, one row of quads)
        var topW = zs.Select(z => m.P(new Vector3(0, H(z), (float)(z * 512)))).ToArray();
        var topE = zs.Select(z => m.P(new Vector3(512, H(z), (float)(z * 512)))).ToArray();
        for (var i = 0; i < BankRows; i++)
        {
            float za = (float)(zs[i] * 512), zb = (float)(zs[i + 1] * 512), ha = H(zs[i]), hb = H(zs[i + 1]);
            var along = Vector3.Normalize(new Vector3(0, hb - ha, zb - za));
            var up = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX) * -1);
            if (up.Y < 0) up = -up;
            m.Textured(new[] { topW[i], topE[i], topE[i + 1], topW[i + 1] }, new[] { (0f, za), (512f, za), (512f, zb), (0f, zb) }, Tex.Smooth, up);
        }
        // (the face: upright, each row line's points up it -- its foot, a piece's foot and top where one is, its top -- each row between two
        // lines in quads where their points meet and triangles where one side has more; a piece's rows its picture between its foot and top.
        // u along the wall (z), v up from the foot: the picture's left edge at its south end, as one in front of the wall sees it)
        var art = BankPieces.Select((p, i) => (p.South, North: p.South - BankArtCells,
            Art: PaintOn(pages, palette, $"long bank {i}", p.Look, 128, 64, BankArtCells * 512, BankArtHigh, ParkDesign.Kind.Concrete,
                (s, y) => (p.South * 512 - s, BankArtFoot + 60 + y), log))).Where(a => a.Art is not null).ToArray();
        int? PieceAt(double z) { for (var k = 0; k < art.Length; k++) if (z >= art[k].North - 1e-6 && z <= art[k].South + 1e-6) return k; return null; }
        var levels = zs.Select(z =>
        {
            var ys = new List<float> { -60 };
            if (PieceAt(z) is not null) { ys.Add(BankArtFoot); ys.Add(BankArtFoot + BankArtHigh); }
            ys.Add(H(z));
            return ys.Where((y, k) => k == 0 || k == ys.Count - 1 || y < H(z) - 40).Select(y => (Y: y, Id: m.P(new Vector3(512, y, (float)(z * 512))))).ToList();
        }).ToArray();
        for (var i = 0; i < BankRows; i++)
        {
            if (H(zs[i]) <= 1 && H(zs[i + 1]) <= 1) continue;
            var (L, R) = (levels[i], levels[i + 1]);
            float za = (float)(zs[i] * 512), zb = (float)(zs[i + 1] * 512);
            int? piece = PieceAt(zs[i]) is { } pa && PieceAt(zs[i + 1]) == pa ? pa : null;
            void Panel(params (int Id, float Z, float Y)[] c) =>
                m.Textured(c.Select(p => p.Id).ToArray(), c.Select(p => (p.Z, p.Y + 60)).ToArray(), Tex.Panel, Vector3.UnitX);
            int a = 0, b = 0;
            while (a < L.Count - 1 || b < R.Count - 1)
            {
                if (a < L.Count - 1 && b < R.Count - 1 && Math.Abs(L[a + 1].Y - R[b + 1].Y) < 1)
                {
                    if (piece is { } k && L[a].Y == BankArtFoot && L[a + 1].Y == BankArtFoot + BankArtHigh)
                    {
                        var (pic, south, north) = (art[k].Art!, art[k].South, art[k].North);
                        float Col(double z) => 0.5f + (pic.W - 1) * (float)((south - z) / (south - north));
                        m.Art(new[] { L[a].Id, R[b].Id, R[b + 1].Id, L[a + 1].Id },
                            new[] { (Col(zs[i]), pic.H - 0.5f), (Col(zs[i + 1]), pic.H - 0.5f), (Col(zs[i + 1]), 0.5f), (Col(zs[i]), 0.5f) }, pic, Vector3.UnitX);
                    }
                    else
                        Panel((L[a].Id, za, L[a].Y), (R[b].Id, zb, R[b].Y), (R[b + 1].Id, zb, R[b + 1].Y), (L[a + 1].Id, za, L[a + 1].Y));
                    a++; b++;
                }
                else if (b == R.Count - 1 || (a < L.Count - 1 && L[a + 1].Y < R[b + 1].Y))
                {
                    Panel((L[a].Id, za, L[a].Y), (R[b].Id, zb, R[b].Y), (L[a + 1].Id, za, L[a + 1].Y));
                    a++;
                }
                else
                {
                    Panel((L[a].Id, za, L[a].Y), (R[b].Id, zb, R[b].Y), (R[b + 1].Id, zb, R[b + 1].Y));
                    b++;
                }
            }
        }
        Tube(m, zs.Select(z => new Vector3(512 - 8, H(z) + 6, (float)(z * 512))).ToList(), 22, 6, steel);
        var wall = m.Body();
        pieces.Add(Place("the long bank's retaining wall", wall, x0, floor, 0, 0, west: true));
        // (the skate engine: the top a run of plane banks over the wall's cell, the edge a ledge)
        for (var k = 0; k < BankPhysics; k++)
        {
            double za = zTop + (zFoot - zTop) * k / BankPhysics, zb = zTop + (zFoot - zTop) * (k + 1) / BankPhysics;
            lines.Add($"skate_bank={x0:0} {za * 512:0} {x1:0} {zb * 512:0} {floor + H(za):0} {floor + H(zb):0} 1");
            lines.Add($"skate_rail={x1 - 8:0} {floor + H(za):0} {za * 512:0} {x1 - 8:0} {floor + H(zb):0} {zb * 512:0} 1");
        }
        log.Add($"the long bank's retaining wall: {wall.Vertices.Count} points, {wall.Faces.Count} faces, from cell {zTop} ({H(zTop):0} over the floor) to {zFoot}; " +
                $"{BankPhysics} skate banks over it and its edge a ledge");
    }

    // ---- the Temple Steps (ParkDesign.TempleSteps, the street side): down from the temple landing to the plaza, a handrail down each
    // side -- kinked flat over the landing and past the foot, on posts with base plates -- and a hubba ledge down the middle, its two
    // top edges steel; the rails and the hubba's edges the skate engine's grind lines. (The steps themselves are the ground: a straight
    // slope the board rides.)
    // (the rails and the hubba low enough to ollie onto: the engine's ollie tops out about 0.6 m, 430 units (0.44 m from a roll at walking pace) -- a real handrail's 0.85 m is out of
    // reach)
    private const float RailHigh = 280, RailRadius = 30, RailRun = 420, HubbaHigh = 260, HubbaHalf = 260;
    private static void TempleSteps(Dictionary<Tex, (int X, int Y)> place, int steel, List<Piece> pieces, List<string> lines, List<string> log)
    {
        var st = ParkDesign.TempleSteps;
        float z0 = (float)(ParkDesign.TempleLanding.Z1 * 512), z1 = (float)(st.Z1 * 512), floor = (float)ParkDesign.Floor, drop = (float)(ParkDesign.Upper - ParkDesign.Floor);
        float run = z1 - z0;
        lines.Add($"skate_scene={ParkIsland.West}");
        var rail = Handrail(place, steel, run, drop);
        foreach (var cells in new[] { st.X0 + 0.6, st.X1 - 0.6 })
        {
            var x = (float)(cells * 512);
            pieces.Add(Place($"the Temple Steps' handrail at cell {cells}", rail, x, floor, z0, 0, west: true));
            float top = floor + drop + RailHigh, foot = floor + RailHigh;
            lines.Add($"skate_rail={x:0} {top:0} {z0 - RailRun:0} {x:0} {top:0} {z0:0} 0");
            lines.Add($"skate_rail={x:0} {top:0} {z0:0} {x:0} {foot:0} {z1:0} 0");
            lines.Add($"skate_rail={x:0} {foot:0} {z1:0} {x:0} {foot:0} {z1 + RailRun:0} 0");
        }
        var hx = (float)((st.X0 + st.X1) / 2 * 512);
        var hubba = Hubba(place, steel, run, drop);
        pieces.Add(Place("the Temple Steps' hubba", hubba, hx, floor, z0, 0, west: true));
        foreach (var side in new[] { -1f, 1f })
            lines.Add($"skate_rail={hx + side * HubbaHalf:0} {floor + drop + HubbaHigh:0} {z0:0} {hx + side * HubbaHalf:0} {floor + HubbaHigh:0} {z1:0} 1");
        log.Add($"the Temple Steps: two handrails ({rail.Vertices.Count} points, {rail.Faces.Count} faces) {RailHigh:0} over the steps, kinked flat {RailRun:0} " +
                $"past each end, and a hubba ({hubba.Vertices.Count} points) {HubbaHigh:0} high down the middle -- their grind lines in scene {ParkIsland.West}");
    }

    // A tube along a path (a ring of `sides` points at each of its points, shared by the faces either side: smooth), plain `colour`
    private static void Tube(Mesh m, IReadOnlyList<Vector3> path, float r, int sides, int colour, bool caps = true)
    {
        var rings = new List<int[]>();
        for (var i = 0; i < path.Count; i++)
        {
            var d = Vector3.Normalize((i + 1 < path.Count ? path[i + 1] - path[i] : Vector3.Zero) + (i > 0 ? path[i] - path[i - 1] : Vector3.Zero));
            var u = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
            var w = Vector3.Cross(d, u);
            rings.Add(Enumerable.Range(0, sides).Select(k => m.P(path[i] + (u * MathF.Cos(MathF.Tau * k / sides) + w * MathF.Sin(MathF.Tau * k / sides)) * r)).ToArray());
        }
        for (var i = 0; i + 1 < rings.Count; i++)
            for (var k = 0; k < sides; k++)
            {
                int k1 = (k + 1) % sides;
                var mid = (m.Points[rings[i][k]] + m.Points[rings[i][k1]] + m.Points[rings[i + 1][k]] + m.Points[rings[i + 1][k1]]) / 4;
                var axisMid = (path[i] + path[i + 1]) / 2;
                m.Plain(new[] { rings[i][k], rings[i + 1][k], rings[i + 1][k1], rings[i][k1] }, colour, mid - axisMid);
            }
        if (!caps) return;
        foreach (var (ring, at, out_) in new[] { (rings[0], path[0], path[0] - path[1]), (rings[^1], path[^1], path[^1] - path[^2]) })
        {
            var tip = m.P(at + Vector3.Normalize(out_) * r * 0.6f);
            for (var k = 0; k < sides; k++) m.Plain(new[] { ring[k], ring[(k + 1) % sides], tip }, colour, out_);
        }
    }

    // A handrail down a flight of steps, its own frame: z along the flight from its top (0) to its foot (`run`), y over the floor
    // (the steps' surface `drop` at the top, 0 at the foot): the rail RailHigh over them, flat RailRun past each end; posts with base
    // plates every third of the flight and on each flat
    private static Body Handrail(Dictionary<Tex, (int X, int Y)> place, int steel, float run, float drop)
    {
        var m = new Mesh(place);
        float Surface(float z) => drop * (1 - Math.Clamp(z / run, 0, 1));
        var path = new[] { new Vector3(0, drop + RailHigh, -RailRun), new Vector3(0, drop + RailHigh, 0), new Vector3(0, RailHigh, run), new Vector3(0, RailHigh, run + RailRun) };
        Tube(m, path, RailRadius, 8, steel);
        foreach (var z in new[] { -RailRun + 90, run * 0.18f, run * 0.5f, run * 0.82f, run + RailRun - 90 })
        {
            var foot = Surface(z);
            var top = (z <= 0 ? drop : z >= run ? 0 : Surface(z)) + RailHigh - RailRadius;
            Tube(m, new[] { new Vector3(0, foot - 40, z), new Vector3(0, top, z) }, 24, 6, steel, caps: false);
            // (its base plate: a flat hexagon on the step)
            Tube(m, new[] { new Vector3(0, foot - 6, z), new Vector3(0, foot + 14, z) }, 80, 6, steel);
        }
        return m.Body();
    }

    // A hubba ledge down a flight of steps, its own frame as the handrail's: a concrete block HubbaHigh over the steps, HubbaHalf each
    // side of its middle, sunk a little into them, its two top edges steel angle
    private static Body Hubba(Dictionary<Tex, (int X, int Y)> place, int steel, float run, float drop)
    {
        var m = new Mesh(place);
        const float Sunk = 160;
        float h = HubbaHalf, slope = MathF.Sqrt(run * run + drop * drop);
        Vector3 At(float x, float z, bool top) => new(x, (z <= 0 ? drop : drop * (1 - z / run)) + (top ? HubbaHigh : -Sunk), z);
        // (each face its own corners: crisp edges)
        int[] Q(params Vector3[] c) => c.Select(m.P).ToArray();
        m.Textured(Q(At(-h, 0, true), At(h, 0, true), At(h, run, true), At(-h, run, true)), new[] { (0f, 0f), (2 * h, 0f), (2 * h, slope), (0f, slope) },
            Tex.Smooth, Vector3.Normalize(new Vector3(0, run, drop)));
        foreach (var side in new[] { -1f, 1f })
        {
            var x = side * h;
            m.Textured(Q(At(x, 0, false), At(x, 0, true), At(x, run, true), At(x, run, false)),
                new[] { (0f, 0f), (0f, HubbaHigh + Sunk), (slope, HubbaHigh + Sunk), (slope, 0f) }, Tex.Panel, new Vector3(side, 0, 0));
        }
        foreach (var (z, n) in new[] { (0f, -Vector3.UnitZ), (run, Vector3.UnitZ) })
            m.Textured(Q(At(-h, z, false), At(h, z, false), At(h, z, true), At(-h, z, true)),
                new[] { (0f, 0f), (2 * h, 0f), (2 * h, HubbaHigh + Sunk), (0f, HubbaHigh + Sunk) }, Tex.Panel, n);
        // (the steel angle along the top's edges)
        foreach (var side in new[] { -1f, 1f })
            Tube(m, new[] { At(side * (h - 6), 0, true) + new Vector3(0, 4, 0), At(side * (h - 6), run, true) + new Vector3(0, 4, 0) }, 22, 6, steel);
        return m.Body();
    }

    private static Piece Place(string name, Body body, float x, float y, float z, int beta, bool west = false)
    {
        // (its box from its points turned as the decor turns it: x across, z along the facing -- (sin, cos) of beta is its +z)
        var a = beta * MathF.PI * 2 / 4096;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        var world = body.Vertices.Select(v => new Vector2(x + v.X * c + v.Z * s, z - v.X * s + v.Z * c)).ToList();
        return new Piece(name, body, (int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(z), beta,
            (int)MathF.Floor(world.Min(p => p.X)), (int)MathF.Ceiling(world.Max(p => p.X)), (int)MathF.Floor(world.Min(p => p.Y)), (int)MathF.Ceiling(world.Max(p => p.Y)),
            (int)MathF.Floor(y), west);
    }

    // A mesh of textured and plain faces, each wound to face the way it's meant to (the engine: (p1 - p0) x (p2 - p0) out)
    private sealed class Mesh
    {
        public readonly List<Vector3> Points = new();
        public readonly List<Face> Faces = new();
        public readonly List<uint> Textures = new();
        private readonly Dictionary<Tex, int> handles = new();
        private readonly Dictionary<Tex, (int X, int Y)> place;
        // (its textures' page of the island's object pages: the one going as it is made -- OnPage)
        public readonly int Page = currentPage;
        public readonly HashSet<int> Glowing = new();
        public Mesh(Dictionary<Tex, (int X, int Y)> place) { this.place = place; }

        public int P(Vector3 v) { Points.Add(v); return Points.Count - 1; }

        // a face over points (ids) with each corner's texture coordinates in world units (u, v), facing `normal`
        public void Textured(int[] ids, (float U, float V)[] uv, Tex tex, Vector3 normal)
        {
            if (!handles.TryGetValue(tex, out var handle))
            {
                var (tx, ty) = atlas!.Tile(tex, Page);
                handle = handles[tex] = Textures.Count;
                Textures.Add(0x1F1F0000u | (uint)(ty * 256 + tx));
            }
            // (each corner's texel, 8.8 fixed: kept within the page's 256 by the smallest of each axis made the first tile's)
            float u0 = uv.Min(t => t.U), v0 = uv.Min(t => t.V);
            float ou = MathF.Floor(u0 / TexelUnits / 32) * 32, ov = MathF.Floor(v0 / TexelUnits / 32) * 32;
            var coords = uv.SelectMany(t => new[] { (int)MathF.Round((t.U / TexelUnits - ou) * 256), (int)MathF.Round((t.V / TexelUnits - ov) * 256) }).ToArray();
            Add(new Face(ids, 0, Texture: new FaceTexture(handle, coords)), normal);
        }

        // a face of one colour: a textured one all the same, its texture a swatch of the colour (four texels square on the page) -- the
        // engine shades a texture through the palette's light table, dark to bright as the palette has colours for it; a plain face's
        // colour it moves up its ramp of sixteen, which in the park's palette runs through other hues
        public void Plain(int[] ids, int colour, Vector3 normal)
        {
            var (tx, ty, sx, sy) = atlas!.Swatch(colour, Page);
            var entry = 0x1F1F0000u | (uint)(ty * 256 + tx);
            if (!arts.TryGetValue(entry, out var handle)) { handle = arts[entry] = Textures.Count; Textures.Add(entry); }
            var corner = new[] { (1.2f, 1.2f), (2.8f, 1.2f), (2.8f, 2.8f), (1.2f, 2.8f) };
            var coords = ids.SelectMany((_, k) => new[] { (int)MathF.Round((sx + corner[k % 4].Item1) * 256), (int)MathF.Round((sy + corner[k % 4].Item2) * 256) }).ToArray();
            Add(new Face(ids, 0, Texture: new FaceTexture(handle, coords)), normal);
        }
        // ... one that glows (a neon tube, a lamp's glass): its points the brightest wherever they are (ParkLight.Glow)
        public void Glow(int[] ids, int colour, Vector3 normal) { foreach (var i in ids) Glowing.Add(i); Plain(ids, colour, normal); }

        // a face of a picture of its own (the graffiti: a texture entry of its own, its repeat mask the picture's), each corner's texel in it
        public void Art(int[] ids, (float U, float V)[] texels, Art art, Vector3 normal)
        {
            if (!arts.TryGetValue(art.Entry, out var handle)) { handle = arts[art.Entry] = Textures.Count; Textures.Add(art.Entry); }
            var coords = texels.SelectMany(t => new[] { (int)MathF.Round(t.U * 256), (int)MathF.Round(t.V * 256) }).ToArray();
            Add(new Face(ids, 0, Texture: new FaceTexture(handle, coords)), normal);
        }
        private readonly Dictionary<uint, int> arts = new();

        private void Add(Face f, Vector3 normal)
        {
            var p = f.Points.Select(i => Points[i]).ToArray();
            var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
            if (Vector3.Dot(n, normal) < 0)
            {
                var uv = f.Texture?.UV;
                f = f with
                {
                    Points = f.Points.Reverse().ToArray(),
                    Texture = uv is null ? null : f.Texture! with { UV = Enumerable.Range(0, f.Points.Length).Reverse().SelectMany(i => new[] { uv[i * 2], uv[i * 2 + 1] }).ToArray() },
                };
            }
            Faces.Add(f);
        }

        public Body Body()
        {
            var header = new byte[96];
            header[0] = 0x10;
            var body = new Body
            {
                Game = 2, Static = true, Lit = true, Header = header, Vertices = Points,
                Bones = new List<Bone> { new(0, Points.Count, 0, -1, new byte[8]) },
                Faces = Faces, Textures = Textures.ToArray(),
            };
            pageOf[body] = Page;
            if (Glowing.Count > 0) ParkLight.Glow[body] = Glowing;
            return body;
        }
    }

    // A flat slab of smooth concrete, `w` across (x) and `d` deep (z) round its middle, its top at y 0: quads of a cell or so each
    private static Body Slab(Dictionary<Tex, (int X, int Y)> place, float w, float d)
    {
        var m = new Mesh(place);
        // (a quad a ground cell, on the cells' own lines: the ground just under it was drawn through it in steps where the two were cut
        // differently)
        int nx = (int)MathF.Ceiling(w / 512), nz = (int)MathF.Ceiling(d / 512);
        var ids = new int[nx + 1, nz + 1];
        for (var i = 0; i <= nx; i++)
            for (var j = 0; j <= nz; j++)
                ids[i, j] = m.P(new(-w / 2 + w * i / nx, 0, -d / 2 + d * j / nz));
        for (var i = 0; i < nx; i++)
            for (var j = 0; j < nz; j++)
            {
                float u0 = w * i / nx, u1 = w * (i + 1) / nx, v0 = d * j / nz, v1 = d * (j + 1) / nz;
                m.Textured(new[] { ids[i, j], ids[i + 1, j], ids[i + 1, j + 1], ids[i, j + 1] }, new[] { (u0, v0), (u1, v0), (u1, v1), (u0, v1) }, Tex.Smooth, Vector3.UnitY);
            }
        return m.Body();
    }

    // One segment of a vert wall, its own frame: x across (-Segment/2 .. +Segment/2), y up from the floor, z out from the wall's line
    // (z 0: the upright part and the coping) towards the flat it faces (+z); the deck behind it to z -DeckDepth. `caps`: side panels at
    // its -x end (1), its +x end (2).
    private static Body VertWall(Dictionary<Tex, (int X, int Y)> place, int steel, int caps, WallSpec spec, Art? back = null)
    {
        var m = new Mesh(place);
        float Segment = spec.Length, DeckDepth = spec.Deck, VertStraight = spec.Straight;
        int Facets = spec.Facets;
        float h = Segment / 2, R = spec.Radius, top = R + VertStraight;
        // the riding surface: round the circle from the floor (z R) up to vertical (z 0, y R), then straight up to the coping -- one row
        // of points at each end of the segment, shared by the facets either side of it (smooth); u along the wall, v up its face
        var profile = new List<(float Z, float Y, Vector3 N, float S)>();
        for (var k = 0; k <= Facets; k++)
        {
            var t = MathF.PI / 2 * k / Facets;
            profile.Add((R - R * MathF.Sin(t), R - R * MathF.Cos(t), new Vector3(0, MathF.Cos(t), MathF.Sin(t)), R * t));
        }
        profile.Add((0, top, Vector3.UnitZ, R * MathF.PI / 2 + VertStraight));
        // (and across its length every WallPiece or so: a face as long as the segment had its depth drawn straight across the screen, and
        // the ground under the wall showed through the middle of each in blobs -- the Big Wall, 2026-12-02)
        var pieces = (int)MathF.Ceiling(Segment / WallPiece);
        var rows = Enumerable.Range(0, pieces + 1).Select(i => profile.Select(p => m.P(new Vector3(-h + Segment * i / pieces, p.Y, p.Z))).ToArray()).ToArray();
        for (var i = 0; i < pieces; i++)
        {
            float u0 = Segment * i / pieces, u1 = Segment * (i + 1) / pieces;
            for (var k = 0; k + 1 < profile.Count; k++)
            {
                var n = Vector3.Normalize(profile[k].N + profile[k + 1].N);
                m.Textured(new[] { rows[i][k], rows[i + 1][k], rows[i + 1][k + 1], rows[i][k + 1] },
                    new[] { (u0, profile[k].S), (u1, profile[k].S), (u1, profile[k + 1].S), (u0, profile[k + 1].S) }, Tex.Smooth, n);
            }
        }
        // the deck: its boards from the coping back, its own corners (a crisp edge at the back)
        {
            float z0 = -DeckDepth, z1 = -CopingRadius * 0.6f;
            var ids = new[] { m.P(new(-h, top, z0)), m.P(new(h, top, z0)), m.P(new(h, top, z1)), m.P(new(-h, top, z1)) };
            m.Textured(ids, new[] { (0f, 0f), (Segment, 0f), (Segment, z1 - z0), (0f, z1 - z0) }, Tex.Planks, Vector3.UnitY);
            // (its back, down to the floor: the panel the pit's far side sees -- none where the deck is the ground's, behind the Big Wall)
            if (spec.Back)
            {
                var panel = new[] { m.P(new(-h, 0, z0)), m.P(new(h, 0, z0)), m.P(new(h, top, z0)), m.P(new(-h, top, z0)) };
                // (a picture over the whole panel: its left edge at the panel's +x end, as one behind it sees it -- its top row at the top)
                if (back is { } art)
                    m.Art(panel, new[] { (art.W - 0.5f, art.H - 0.5f), (0.5f, art.H - 0.5f), (0.5f, 0.5f), (art.W - 0.5f, 0.5f) }, art, -Vector3.UnitZ);
                else
                    m.Textured(panel, new[] { (0f, 0f), (Segment, 0f), (Segment, top), (0f, top) }, Tex.Panel, -Vector3.UnitZ);
            }
        }
        // the coping: a steel pipe along the top edge, a third of it proud of the face, a little over the deck
        {
            float cz = -CopingRadius * 0.35f, cy = top + CopingRadius * 0.25f;
            var a = new int[CopingSides]; var b = new int[CopingSides];
            for (var k = 0; k < CopingSides; k++)
            {
                var t = MathF.PI * 2 * k / CopingSides;
                a[k] = m.P(new(-h, cy + CopingRadius * MathF.Sin(t), cz + CopingRadius * MathF.Cos(t)));
                b[k] = m.P(new(h, cy + CopingRadius * MathF.Sin(t), cz + CopingRadius * MathF.Cos(t)));
            }
            for (var k = 0; k < CopingSides; k++)
            {
                int k1 = (k + 1) % CopingSides;
                var t = MathF.PI * 2 * (k + 0.5f) / CopingSides;
                m.Plain(new[] { a[k], b[k], b[k1], a[k1] }, steel, new Vector3(0, MathF.Sin(t), MathF.Cos(t)));
            }
        }
        // the side panels: the wall's profile filled, from the floor under the deck's back
        foreach (var (bit, x, n) in new[] { (1, -h, -Vector3.UnitX), (2, h, Vector3.UnitX) })
        {
            if ((caps & bit) == 0) continue;
            var chain = profile.Select(p => (Z: p.Z, Y: p.Y)).Append((Z: -DeckDepth, Y: top)).ToList();
            var corner = m.P(new(x, 0, -DeckDepth));
            var ids = chain.Select(p => m.P(new(x, p.Y, p.Z))).ToArray();
            for (var k = 0; k + 1 < ids.Length; k++)
                m.Textured(new[] { corner, ids[k], ids[k + 1] }, new[] { (DeckDepth, 0f), (chain[k].Z + DeckDepth, chain[k].Y), (chain[k + 1].Z + DeckDepth, chain[k + 1].Y) }, Tex.Panel, n);
        }
        return m.Body();
    }
}

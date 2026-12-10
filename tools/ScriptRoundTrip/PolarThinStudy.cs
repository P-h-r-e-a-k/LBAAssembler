using LBAAssembler.Lba1;
using LBAAssembler.Terrain.Polar;

namespace ScriptRoundTrip;

// polarthin <LBA1 folder> <out.png> [scene]: the island's objects by the library block they are part of (scene, block): the block's size, how many
// object cells of it the island has, in how many columns, how many of its bricks fill only part of their cell (PolarTextures.Sprite.Footprint:
// the thin ones, pieces of a post split among the bricks it crosses on LBA1's screen), what its columns stand on (land, water, nothing) -- and a
// sheet of the blocks that have thin bricks, each drawn alone as LBA1 draws it, in the order printed (a row of 10).
internal static class PolarThinStudy
{
    public static int Run(string[] args)
    {
        var game = new Lba1Game(args[1]);
        var layout = PolarLayout.Build(game);
        var columns = PolarTerrain.Columns(game, layout);
        var only = args.Length > 3 ? int.Parse(args[3]) : -1;
        var cells = layout.Cells.Where(c => !PolarTerrain.IsGround(game, c.Value) && (!columns.TryGetValue((c.Key.X, c.Key.Z), out var col) || c.Key.Y > col.Top))
            .ToDictionary(c => c.Key, c => c.Value);
        var thin = new Dictionary<int, bool>();
        bool Thin(int brick) => thin.TryGetValue(brick, out var t) ? t : thin[brick] = !PolarTextures.Sprite.Decode(game.ReadBrick(brick)).Footprint().IsFull;
        var sheet = new List<(int Scene, int Block)>();
        foreach (var g in cells.GroupBy(c => (c.Value.Scene, c.Value.Block)).OrderBy(g => g.Key.Scene).ThenBy(g => g.Key.Block))
        {
            if (g.Key.Scene < 0 || only >= 0 && g.Key.Scene != only) continue;
            var bricks = g.Select(c => c.Value.Brick).Distinct().ToList();
            var thinBricks = bricks.Count(Thin);
            if (thinBricks == 0) continue;
            var (dx, dy, dz) = PolarProps.Size(game.ReadBlocks(g.Key.Scene), g.Key.Block);
            var cols = g.GroupBy(c => (c.Key.X, c.Key.Z)).ToList();
            int land = 0, water = 0, none = 0, onObject = 0;
            foreach (var col in cols)
            {
                var low = col.Min(c => c.Key.Y);
                if (cells.ContainsKey((col.Key.X, low - 1, col.Key.Z))) onObject++;
                else if (!columns.TryGetValue(col.Key, out var ground)) none++;
                else if (ground.Water) water++;
                else land++;
            }
            var codes = string.Join(",", g.Select(c => c.Value.Code.ToString("X2")).Distinct());
            var first = g.OrderBy(c => c.Key.Z).ThenBy(c => c.Key.X).First().Key;
            Console.WriteLine($"{sheet.Count,3}: scene {g.Key.Scene} block {g.Key.Block} ({dx} x {dy} x {dz}): {g.Count()} cells in {cols.Count} columns, {thinBricks} of {bricks.Count} bricks thin, codes {codes}; stands on land {land}, water {water}, nothing {none}, another object {onObject}; first at ({first.X},{first.Y},{first.Z}); bricks {string.Join(" ", bricks.Take(12))}");
            sheet.Add(g.Key);
        }
        // the sheet
        const int PerRow = 10, K = 2;
        var pictures = sheet.Select(s => PolarProps.Draw(game, game.ReadBlocks(s.Scene), s.Block)).ToList();
        int cw = pictures.Max(p => p.Width) * K + 8, ch = pictures.Max(p => p.Height) * K + 8;
        int w = cw * PerRow, h = ch * ((sheet.Count + PerRow - 1) / PerRow);
        var px = new byte[w * h * 4];
        for (var i = 0; i < w * h; i++) { var odd = (i % w / cw + i / w / ch) % 2 == 0; px[i * 4] = (byte)(odd ? 70 : 90); px[i * 4 + 1] = (byte)(odd ? 50 : 60); px[i * 4 + 2] = (byte)(odd ? 50 : 60); px[i * 4 + 3] = 255; }
        var scale = game.Palette.Take(768).Max() <= 63 ? 4 : 1;
        for (var n = 0; n < pictures.Count; n++)
        {
            var p = pictures[n];
            int ox = n % PerRow * cw + 4, oy = n / PerRow * ch + 4;
            for (var y = 0; y < p.Height * K; y++)
                for (var x = 0; x < p.Width * K; x++)
                {
                    var c = p.Pixels[y / K * p.Width + x / K];
                    if (c < 0) continue;
                    var i = ((oy + y) * w + ox + x) * 4;
                    px[i] = (byte)(game.Palette[c * 3 + 2] * scale); px[i + 1] = (byte)(game.Palette[c * 3 + 1] * scale); px[i + 2] = (byte)(game.Palette[c * 3] * scale);
                }
        }
        PngWriter.Write(args[2], px, w, h);
        Console.WriteLine($"{args[2]}: {sheet.Count} blocks, {PerRow} a row, each cell {cw} x {ch}");
        return 0;
    }
    // polarroute <game folder> <path file (x z y ... a line a point, island-wide)> <every n points> <out plan.txt> [alpha distance lift]: a plan for the engine
    // (--exec-at-file lines, `$d` the pictures' folder) that looks along the road from behind each n-th point of it, as a car's driver sees the island go by:
    // the scene of the point's cube, then the console's isoview there and a screenshot r<point>.png
    public static int Route(string[] args)
    {
        var store = new LBAAssembler.Scenes.SceneStore(LBAAssembler.Scenes.SceneGame.Lba2, args[1]);
        var scenes = new Dictionary<(int, int), int>();
        for (var n = 233; n < store.SceneCount; n++)
        {
            if (!store.SceneExists(n)) continue;
            try { var m = store.Load(n); if (m.Island == PolarIsland.IslandByte && !scenes.ContainsKey((m.CubeX, m.CubeY))) scenes[(m.CubeX, m.CubeY)] = n; }
            catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentException) { }
        }
        var points = File.ReadAllLines(args[2]).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(p => p.Length >= 3)
            .Select(p => (X: double.Parse(p[0]), Z: double.Parse(p[1]), Y: double.Parse(p[2]))).ToList();
        var step = int.Parse(args[3]);
        int alpha = args.Length > 5 ? int.Parse(args[5]) : 230, distance = args.Length > 6 ? int.Parse(args[6]) : 3200, lift = args.Length > 7 ? int.Parse(args[7]) : 500;
        var plan = new List<string>();
        var tick = 40; var current = -1;
        for (var i = 0; i + 4 < points.Count; i += step)
        {
            var p = points[i]; var q = points[Math.Min(points.Count - 1, i + 4)];
            int cx = (int)Math.Floor(p.X / 32768), cz = (int)Math.Floor(p.Z / 32768);
            if (!scenes.TryGetValue((cx, cz), out var scene)) { Console.WriteLine($"point {i}: cube ({cx},{cz}) has no scene"); continue; }
            if (scene != current) { plan.Add($"{tick} cube {scene}"); tick += 70; current = scene; }
            // (the way the road runs: 0 south, 1024 east; the camera's beta looks 0 north, 1024 east)
            var heading = Math.Atan2(q.X - p.X, q.Z - p.Z) * 2048 / Math.PI;
            var beta = ((int)Math.Round(2048 - heading) % 4096 + 4096) % 4096;
            plan.Add($"{tick} isoview {p.X - cx * 32768:0} {p.Y + lift:0} {p.Z - cz * 32768:0} {alpha} {beta} {distance}");
            plan.Add($"{tick + 8} screenshot $d\\r{i:D4}.png");
            tick += 14;
        }
        plan.Add($"{tick + 10} exit");
        File.WriteAllLines(args[4], plan);
        Console.WriteLine($"{args[4]}: {plan.Count} lines, to tick {tick + 10}; scenes {string.Join(" ", scenes.OrderBy(s => s.Value).Select(s => $"{s.Value}=({s.Key.Item1},{s.Key.Item2})"))}");
        return 0;
    }
    // polarrocks <LBA1 folder>: the rocks in the water (PolarTerrain's: pieces of land of RockCells cells and fewer, the sea all round) -- each piece's columns,
    // its layers, the blocks and bricks it is made of
    public static int Rocks(string[] args)
    {
        var game = new Lba1Game(args[1]);
        var layout = PolarLayout.Build(game);
        var built = PolarTerrain.Build(game, layout, args[2]);
        var rocks = built.Rocks;
        var seen = new HashSet<(int, int)>();
        foreach (var start in rocks.OrderBy(r => r.Z).ThenBy(r => r.X))
        {
            if (!seen.Add(start)) continue;
            var piece = new List<(int X, int Z)>(); var queue = new Queue<(int X, int Z)>(); queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue(); piece.Add(c);
                for (var dz = -1; dz <= 1; dz++) for (var dx = -1; dx <= 1; dx++) if (rocks.Contains((c.X + dx, c.Z + dz)) && seen.Add((c.X + dx, c.Z + dz))) queue.Enqueue((c.X + dx, c.Z + dz));
            }
            var cells = layout.Cells.Where(c => piece.Contains((c.Key.X, c.Key.Z)) && !c.Value.Water && c.Key.Y >= 1).ToList();
            var blocks = string.Join(" ", cells.GroupBy(c => (c.Value.Scene, c.Value.Block)).Select(g => $"{g.Key.Scene}/{g.Key.Block}x{g.Count()}"));
            Console.WriteLine($"rock at ({piece.Min(c => c.X)}..{piece.Max(c => c.X)}, {piece.Min(c => c.Z)}..{piece.Max(c => c.Z)}): {piece.Count} columns, {cells.Count} cells, layers {cells.Min(c => c.Key.Y)}..{cells.Max(c => c.Key.Y)}, codes {string.Join(",", cells.Select(c => c.Value.Code.ToString("X2")).Distinct())}; blocks {blocks}; bricks {string.Join(" ", cells.Select(c => c.Value.Brick).Distinct().OrderBy(b => b).Take(16))}");
        }
        return 0;
    }

    // polarmodels <palette.rgb (768 bytes)> <out folder> [drop]: each of the island's modelled things (PolarModels.Kinds) drawn alone from four sides, lit the engine's
    // way (HotelPreview) -- on flat ground, and where the ground is `drop` units (1024) below its foot: over a slope's foot, or the sea -- with its points and polygons
    public static int Models(string[] args)
    {
        var raw = File.ReadAllBytes(args[1]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var drop = args.Length > 3 ? float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 1024;
        for (var k = 0; k < PolarModels.Kinds.Length; k++)
        {
            var kind = PolarModels.Kinds[k];
            foreach (var (name, site) in new[] { ("flat", PolarModels.Site.Flat), ("drop", new PolarModels.Site((_, _) => -drop, (_, _) => true, 7 + k)), ("other", new PolarModels.Site((_, _) => 0, (_, _) => false, 1234 + k)) })
            {
                var body = PolarModels.Make(kind, site).ToBody(new byte[96]);
                var path = Path.Combine(args[2], $"kind{k}_{name}.png");
                HotelPreview.Draw(body, palette, path, 0.16f);
                Console.WriteLine($"{kind.Name} ({name}): {body.Vertices.Count} points, {body.Faces.Count} polygons, y {body.Vertices.Min(v => v.Y):0}..{body.Vertices.Max(v => v.Y):0} -> {path}");
            }
        }
        return 0;
    }
}

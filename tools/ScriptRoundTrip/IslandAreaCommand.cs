using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// islandarea <game folder> <ISLAND.ILE> <cell x0> <cell z0> <cell x1> <cell z1> <out.png> [scale] [mark x z (island units)]...: a piece
// of an island from above -- its ground as the map renderer draws it, the cubes' edges (red), the ground cells that block (Col: a dark
// cross), each decor's collision box outlined in a colour of its own (listed on the console with its body, cube and box), and marks
// (yellow) -- to see what stands where before changing it (the user, 2026-12-11, Otringal by the casino: "remove whatever is currently
// blocking twinsen from walking at this point").
internal static class IslandAreaCommand
{
    private static readonly (byte R, byte G, byte B)[] Colours =
    {
        (255, 64, 64), (64, 160, 255), (64, 255, 64), (255, 160, 0), (255, 64, 255), (0, 255, 255), (255, 255, 255), (160, 96, 255),
        (255, 128, 128), (128, 255, 192), (192, 192, 64), (64, 96, 192),
    };

    public static int Run(string[] args)
    {
        var dir = args[1];
        var island = IslandFile.Load(Path.Combine(dir, args[2]));
        int x0 = int.Parse(args[3]), z0 = int.Parse(args[4]), x1 = int.Parse(args[5]), z1 = int.Parse(args[6]);
        var output = args[7];
        var scale = args.Length > 8 ? int.Parse(args[8]) : 12;
        var marks = new List<(double X, double Z)>();
        for (var i = 9; i + 1 < args.Length; i += 2) marks.Add((double.Parse(args[i]), double.Parse(args[i + 1])));

        // (ISLANDAREA_DROP="cx,cz,x,z;...": those decors taken away first, their painted shadow lifted as the build's DropShadows does --
        // a preview, nothing written)
        foreach (var spec in (Environment.GetEnvironmentVariable("ISLANDAREA_DROP") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = spec.Split(',').Select(int.Parse).ToArray();
            if (island.CubeAt(p[0], p[1]) is not { } dropCube) continue;
            foreach (var d in dropCube.Decors.Where(d => d.X == p[2] && d.Z == p[3]).ToList())
            {
                Console.WriteLine($"  dropped body {d.Body & 0xFFFF} at ({d.X},{d.Z}) in cube ({p[0]},{p[1]}): " +
                                  $"{IslandBake.LiftFootprintShadow(island, p[0], p[1], d, BakeOptions.For(dropCube))} vertices lifted");
                dropCube.Decors.Remove(d);
            }
        }
        // (ISLANDAREA_MOVE="cx,cz,x,z,tx,tz;...": those decors moved with their painted shadows as the build's MoveDecorsShaded does --
        // a preview, nothing written)
        foreach (var spec in (Environment.GetEnvironmentVariable("ISLANDAREA_MOVE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = spec.Split(',').Select(int.Parse).ToArray();
            if (island.CubeAt(p[0], p[1]) is not { } moveCube) continue;
            foreach (var d in moveCube.Decors.Where(d => d.X == p[2] && d.Z == p[3]).ToList())
            {
                var (depth, lifted, painted) = IslandBake.MoveDecorShaded(island, p[0], p[1], d, p[4], p[5], BakeOptions.For(moveCube));
                Console.WriteLine($"  moved body {d.Body & 0xFFFF} from ({p[2]},{p[3]}) to ({p[4]},{p[5]}) in cube ({p[0]},{p[1]}): shadow depth {depth}, " +
                                  $"{lifted} vertices lifted, {painted} painted");
            }
        }
        // (ISLANDAREA_CASINO=1: Otringal's way down beside the casino laid as the build lays it, OtringalCasinoWay.Apply -- a preview)
        if (Environment.GetEnvironmentVariable("ISLANDAREA_CASINO") == "1")
        {
            var report = new RaceTrackReport();
            OtringalCasinoWay.Apply(island, report);
            foreach (var note in report.Notes) Console.WriteLine("  " + note);
        }
        var renderer = new IslandMapRenderer(island, IslandMapRenderer.LoadPalette(dir, Path.GetFileNameWithoutExtension(args[2])), scale);
        renderer.Render(MapView.Terrain, x0, z0, x1, z1);
        int w = (x1 - x0 + 1) * scale, h = (z1 - z0 + 1) * scale;
        var px = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
        {
            var sy = (z0 - renderer.OriginZ) * scale + y;
            Array.Copy(renderer.Pixels, (sy * renderer.PixelWidth + (x0 - renderer.OriginX) * scale) * 4, px, y * w * 4, w * 4);
        }

        void Dot(int x, int y, (byte R, byte G, byte B) c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            var k = (y * w + x) * 4;
            px[k] = c.B; px[k + 1] = c.G; px[k + 2] = c.R; px[k + 3] = 255;
        }
        // island units to the picture's pixels
        int Px(double ux) => (int)Math.Floor((ux / 512.0 - x0) * scale);
        int Py(double uz) => (int)Math.Floor((uz / 512.0 - z0) * scale);

        // blocking ground cells: a dark cross
        for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
            {
                var cube = island.CubeAt(x / IslandCube.Cells, z / IslandCube.Cells);
                if (cube is null) continue;
                var col = false;
                for (var half = 0; half < 2; half++) col |= new IslandPolygon(cube.Polygon(x % IslandCube.Cells, z % IslandCube.Cells, half)).Col;
                if (!col) continue;
                for (var t = 0; t < scale; t++) { Dot((x - x0) * scale + t, (z - z0) * scale + t, (40, 0, 0)); Dot((x - x0) * scale + scale - 1 - t, (z - z0) * scale + t, (40, 0, 0)); }
            }
        // the cubes' edges
        for (var x = x0; x <= x1 + 1; x++)
            if (x % IslandCube.Cells == 0) for (var y = 0; y < h; y++) Dot((x - x0) * scale, y, (255, 0, 0));
        for (var z = z0; z <= z1 + 1; z++)
            if (z % IslandCube.Cells == 0) for (var x = 0; x < w; x++) Dot(x, (z - z0) * scale, (255, 0, 0));

        // the decors' boxes
        var n = 0;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            for (var i = 0; i < cube.Decors.Count; i++)
            {
                var d = cube.Decors[i];
                double ox = cx * 32768.0, oz = cz * 32768.0;
                double bx0 = ox + d.XMin, bx1 = ox + d.XMax, bz0 = oz + d.ZMin, bz1 = oz + d.ZMax;
                if (bx1 < x0 * 512 || bx0 > (x1 + 1) * 512 || bz1 < z0 * 512 || bz0 > (z1 + 1) * 512) continue;
                // (the road's own pieces: boxes wider than the area -- listed, not drawn)
                var huge = bx1 - bx0 > (x1 - x0 + 1) * 512 && bz1 - bz0 > (z1 - z0 + 1) * 512;
                var c = Colours[n % Colours.Length];
                Console.WriteLine($"{(huge ? "  (not drawn) " : $"  colour {n % Colours.Length,2}  ")}cube ({cx},{cz}) decor {i,3}: body {d.Body & 0xFFFF,4} at ({d.X},{d.Y},{d.Z}) beta {d.Beta & 0xFFFF,4}" +
                                  $" box x {bx0 / 512:0.0}..{bx1 / 512:0.0} z {bz0 / 512:0.0}..{bz1 / 512:0.0} (cells) y {d.YMin}..{d.YMax}");
                if (huge) continue;
                n++;
                int a = Px(bx0), b = Px(bx1), p = Py(bz0), q = Py(bz1);
                for (var x = a; x <= b; x++) { Dot(x, p, c); Dot(x, q, c); }
                for (var y = p; y <= q; y++) { Dot(a, y, c); Dot(b, y, c); }
            }
        foreach (var (mx, mz) in marks)
        {
            int a = Px(mx), b = Py(mz);
            for (var t = -scale; t <= scale; t++) { Dot(a + t, b, (255, 255, 0)); Dot(a, b + t, (255, 255, 0)); Dot(a + t, b + 1, (255, 255, 0)); Dot(a + 1, b + t, (255, 255, 0)); }
        }
        PngWriter.Write(output, px, w, h);
        Console.WriteLine($"{output}: cells x {x0}..{x1}, z {z0}..{z1}, {scale} px a cell ({w} x {h}); top = north (-z), right = east (+x)");
        // the ground's heights, a vertex each cell (each 2 on a wide area)
        var step = x1 - x0 <= 30 ? 1 : 2;
        Console.Write("heights (/10) x:");
        for (var x = x0; x <= x1 + 1; x += step) Console.Write($"{x,5}");
        Console.WriteLine();
        for (var z = z0; z <= z1 + 1; z += step)
        {
            Console.Write($"  z {z,4}:     ");
            for (var x = x0; x <= x1 + 1; x += step) Console.Write($"{(island.HeightAt(x, z) is { } y ? (y / 10).ToString() : "-"),5}");
            Console.WriteLine();
        }
        // ... and with ISLANDAREA_LIGHT=1 its light, each vertex "now/plain" (plain: the bake's own lighting there, no shadow) -- a
        // decor's baked footprint shadow shows as now under plain
        if (Environment.GetEnvironmentVariable("ISLANDAREA_LIGHT") == "1" && island.CubeAt(x0 / IslandCube.Cells, z0 / IslandCube.Cells) is { } first)
        {
            var field = new IslandHeightField(island);
            var bake = BakeOptions.For(first);
            Console.Write("light now/plain x:");
            for (var x = x0; x <= x1 + 1; x += step) Console.Write($"{x,6}");
            Console.WriteLine();
            for (var z = z0; z <= z1 + 1; z += step)
            {
                Console.Write($"  z {z,4}:        ");
                for (var x = x0; x <= x1 + 1; x += step)
                    Console.Write($"{(island.LightAt(x, z) is { } l ? $"{l}/{Math.Round(IslandBake.Lit(field, x, z, bake))}" : "-"),6}");
                Console.WriteLine();
            }
        }
        return 0;
    }
}

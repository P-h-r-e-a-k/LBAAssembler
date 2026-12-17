using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// beacon tiles <ILE>: the island's ground tiles as its cells use them -- for each atlas tile (its top-left pixel), how many cells, their
// mean height and slope, their banks, and one cell's place -- to pick Beacon Head's ground from (the user, 2026-12-17: the new area on
// the island of the Mosquibees).
internal static partial class BeaconCommand
{
    public static int Run(string[] args)
    {
        switch (args.Length > 1 ? args[1] : "")
        {
            case "tiles": return Tiles(args[2]);
            case "heights": return HeightsAround(args.Length > 3 ? int.Parse(args[2]) : -1, args.Length > 3 ? int.Parse(args[3]) : -1);
            // beacon install <game folder>: Beacon Head's scenes into a story build whose Mosquibees' track is made (BeaconInstall: the
            // Hall of Queens, the clock tower, Beacon Head's people) -- on a fresh copy of the build's files each time
            case "install":
                foreach (var line in LBAAssembler.Terrain.Beacon.BeaconInstall.Install(args[2])) Console.WriteLine(line);
                return 0;
            default:
                Console.Error.WriteLine("beacon tiles <ILE> | beacon heights [cellX cellZ] | beacon install <game folder>");
                return 1;
        }
    }

    // beacon heights [cellX cellZ]: Beacon Head's ground (BeaconDesign.Heights) in hundreds, every vertex of the cube -- or 13 x 13 round
    // the vertex given, each to the unit
    private static int HeightsAround(int cx, int cz)
    {
        var h = LBAAssembler.Terrain.Beacon.BeaconDesign.Heights();
        if (cx < 0)
        {
            Console.Write("    "); for (var x = 0; x <= 64; x += 2) Console.Write($"{x,3}"); Console.WriteLine();
            for (var z = 0; z <= 64; z++) { Console.Write($"{z,3} "); for (var x = 0; x <= 64; x += 2) Console.Write($"{h[x, z] / 100,3}"); Console.WriteLine(); }
            return 0;
        }
        Console.Write("     "); for (var x = cx - 6; x <= cx + 6; x++) Console.Write($"{x,6}"); Console.WriteLine();
        for (var z = cz - 6; z <= cz + 6; z++)
        {
            Console.Write($"{z,4} ");
            for (var x = cx - 6; x <= cx + 6; x++) Console.Write(x is >= 0 and <= 64 && z is >= 0 and <= 64 ? $"{h[x, z],6}" : "     -");
            Console.WriteLine();
        }
        return 0;
    }

    private static int Tiles(string ile)
    {
        var island = IslandFile.Load(ile);
        var stats = new Dictionary<(int X, int Y, int TexFlag), (int N, double H, double S, Dictionary<int, int> Banks, (int Gx, int Gz) At)>();
        foreach (var (cx, cz, c) in IslandOps.CubeCells(island))
            for (var z = 0; z < IslandCube.Cells; z++)
            for (var x = 0; x < IslandCube.Cells; x++)
            {
                var p = new IslandPolygon(c.Polygon(x, z, 0));
                var i = p.TextureIndex;
                if (i * 6 + 6 > c.TextureDefs.Length) continue;
                var u = c.TextureDefs[i * 6] / 256; var v = c.TextureDefs[i * 6 + 1] / 256;
                var key = (u / 32 * 32, v / 32 * 32, p.TexFlag);
                var hs = new[] { c.Height(x, z), c.Height(x + 1, z), c.Height(x, z + 1), c.Height(x + 1, z + 1) };
                var rise = Math.Max(Math.Abs(hs[0] - hs[3]), Math.Abs(hs[1] - hs[2])) / (512.0 * Math.Sqrt(2));
                var slope = Math.Atan(rise) * 180 / Math.PI;
                var h = hs.Average(q => (double)q);
                if (!stats.TryGetValue(key, out var s)) s = (0, 0, 0, new Dictionary<int, int>(), (cx * 64 + x, cz * 64 + z));
                s.Banks[p.Bank] = s.Banks.GetValueOrDefault(p.Bank) + 1;
                stats[key] = (s.N + 1, s.H + h, s.S + slope, s.Banks, s.At);
            }
        Console.WriteLine("tile (x,y) texflag: cells, mean height, mean slope, banks, a cell");
        foreach (var (k, s) in stats.OrderByDescending(kv => kv.Value.N))
            Console.WriteLine($"({k.X,3},{k.Y,3}) tf{k.TexFlag}: {s.N,5} cells, h {s.H / s.N,6:0}, slope {s.S / s.N,5:0.0}, banks {string.Join(" ", s.Banks.OrderByDescending(b => b.Value).Take(4).Select(b => $"{b.Key}x{b.Value}"))}, at ({s.At.Gx},{s.At.Gz})");
        return 0;
    }
}

using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// groundcells <ILE> <cube x> <cube z> <x0> <x1> <z0> <z1>: each ground cell's texture (IndexTex, bits 19-31 of its first triangle) and height
// in a cube, as a grid -- where a pattern painted on the ground lies (Otringal's square platform by the prison exit, 2026-11-15)
// groundcells <ILE> csv <out.csv>: every cell of every cube, "x,z,half,texFlag,polyFlag,code,col,texture" (island cells) -- where the
// ground is lava (code 9), sea, or blocks (col): what a car can be driven over (Volcano Island's way round, 2026-12-13)
internal static class GroundCellsCommand
{
    public static int Run(string[] args)
    {
        var island = IslandFile.Load(args[1]);
        if (args.Length > 3 && args[2] == "csv")
        {
            using var w = new StreamWriter(args[3]);
            w.WriteLine("x,z,half,texFlag,polyFlag,code,col,texture");
            foreach (var (cx, cz, c) in IslandOps.CubeCells(island))
                for (var z = 0; z < IslandCube.Cells; z++)
                for (var x = 0; x < IslandCube.Cells; x++)
                for (var h = 0; h < 2; h++)
                {
                    var p = new IslandPolygon(c.Polygon(x, z, h));
                    w.WriteLine($"{cx * IslandCube.Cells + x},{cz * IslandCube.Cells + z},{h},{p.TexFlag},{p.PolyFlag},{p.CodeJeu},{(p.Col ? 1 : 0)},{p.TextureIndex}");
                }
            return 0;
        }
        var cube = island.CubeAt(int.Parse(args[2]), int.Parse(args[3])) ?? throw new InvalidOperationException("no such cube");
        int x0 = int.Parse(args[4]), x1 = int.Parse(args[5]), z0 = int.Parse(args[6]), z1 = int.Parse(args[7]);
        Console.WriteLine("      " + string.Concat(Enumerable.Range(x0, x1 - x0 + 1).Select(x => $"{x,5}")));
        for (var z = z0; z <= z1; z++)
            Console.WriteLine($"z{z,3}: " + string.Concat(Enumerable.Range(x0, x1 - x0 + 1).Select(x => $"{(int)(cube.Polygon(x, z, 0) >> 19),5}")));
        return 0;
    }
}

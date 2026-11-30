using LBAAssembler;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// Where does a scene's hero stand relative to the island's terrain and decor boxes? (read only)
//   decorprobe <island file> <scene>
internal static class DecorProbe
{
    public static int Run(string[] args)
    {
        var dir = Environment.GetEnvironmentVariable("LBA2_DIR") ?? @"E:\GOG Games\Little Big Adventure 2 - Level viewer";
        var island = IslandFile.Load(Path.Combine(dir, args.Length > 1 ? args[1] : "DESERT.ILE"));
        var scene = new SceneStore(SceneGame.Lba2, dir).Load(args.Length > 2 ? int.Parse(args[2]) : 61);
        var hero = scene.Hero;
        double wx = scene.CubeX * 32768.0 + hero.X, wz = scene.CubeY * 32768.0 + hero.Z;
        Console.WriteLine($"scene cube ({scene.CubeX},{scene.CubeY}) hero local ({hero.X},{hero.Y},{hero.Z}) world ({wx},{wz})");
        Console.WriteLine($"terrain altitude there: {IslandOps.Altitude(island, wx, wz)}");
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                double ox = cx * 32768.0, oz = cz * 32768.0;
                if (wx >= ox + d.XMin && wx <= ox + d.XMax && wz >= oz + d.ZMin && wz <= oz + d.ZMax)
                    Console.WriteLine($"  decor body {d.Body & 0xFFFF} at ({d.X},{d.Y},{d.Z}) ZV x {d.XMin}..{d.XMax} y {d.YMin}..{d.YMax} z {d.ZMin}..{d.ZMax}");
            }
        return 0;
    }

    // decornear <game folder> <island file> <scene> <x0> <x1> <z0> <z1>: the island's decor boxes over that rectangle of the scene's cube (its
    // own coordinates), and the terrain's height down its middle in x
    public static int Near(string[] args)
    {
        var island = IslandFile.Load(Path.Combine(args[1], args[2]));
        var scene = new SceneStore(SceneGame.Lba2, args[1]).Load(int.Parse(args[3]));
        int x0 = int.Parse(args[4]), x1 = int.Parse(args[5]), z0 = int.Parse(args[6]), z1 = int.Parse(args[7]);
        double bx = scene.CubeX * 32768.0, bz = scene.CubeY * 32768.0;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                double ox = cx * 32768.0 - bx, oz = cz * 32768.0 - bz;
                if (ox + d.XMax < x0 || ox + d.XMin > x1 || oz + d.ZMax < z0 || oz + d.ZMin > z1) continue;
                Console.WriteLine($"  decor body {d.Body & 0xFFFF} box x {ox + d.XMin:0}..{ox + d.XMax:0} y {d.YMin}..{d.YMax} z {oz + d.ZMin:0}..{oz + d.ZMax:0}");
            }
        for (var z = z0; z <= z1; z += 256)
            Console.WriteLine($"  ground at x {(x0 + x1) / 2}, z {z}: {IslandOps.Altitude(island, bx + (x0 + x1) / 2, bz + z):0}");
        return 0;
    }
}

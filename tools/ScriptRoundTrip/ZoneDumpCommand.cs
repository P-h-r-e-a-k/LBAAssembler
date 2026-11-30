namespace ScriptRoundTrip;

// zonedump <game folder> <scene> [type]: a scene's zones with every field (box, number, info words), for copying a retail zone's shape.
internal static class ZoneDumpCommand
{
    public static int Run(string[] args)
    {
        var model = new LBAAssembler.Lba2Interiors(args[1]).LoadScene(int.Parse(args[2]))!;
        int? type = args.Length > 3 ? int.Parse(args[3]) : null;
        Console.WriteLine($"scene {args[2]}: cube ({model.CubeX},{model.CubeY}), {model.Zones.Count} zones");
        for (var i = 0; i < model.Zones.Count; i++)
        {
            var z = model.Zones[i];
            if (type is { } t && z.Type != t) continue;
            Console.WriteLine($"  {i}: type {z.Type} num {z.Num} box ({z.X0},{z.Y0},{z.Z0})-({z.X1},{z.Y1},{z.Z1}) info [{string.Join(",", z.Info)}]");
        }
        return 0;
    }

    // zoneon <game folder> <scene> <zone>: a scene's zone switched on from the start (its info word 7's bit 1) -- a test folder's, to come
    // through a door a script would open
    // zoneinfo <game folder> <scene> <zone num> <type> <i>=<value>...: set the info values of the scene's zones of that type and number (a camera
    // zone's angles tried in a built game without a rebuild)
    public static int Info(string[] args)
    {
        var store = new LBAAssembler.Scenes.SceneStore(LBAAssembler.Scenes.SceneGame.Lba2, args[1]);
        var scene = int.Parse(args[2]);
        int num = int.Parse(args[3]), type = int.Parse(args[4]);
        var model = store.Load(scene);
        var n = 0;
        foreach (var z in model.Zones.Where(z => z.Num == num && z.Type == type))
        {
            foreach (var kv in args.Skip(5).Select(a => a.Split('=')))
                z.Info[int.Parse(kv[0])] = int.Parse(kv[1]);
            Console.WriteLine($"scene {scene} zone type {type} num {num}: ({string.Join(",", z.Info)})");
            n++;
        }
        if (n > 0) store.Save(scene, model, allowErrors: true);
        return n > 0 ? 0 : 1;
    }

    public static int On(string[] args)
    {
        var store = new LBAAssembler.Scenes.SceneStore(LBAAssembler.Scenes.SceneGame.Lba2, args[1]);
        var scene = int.Parse(args[2]);
        var model = store.Load(scene);
        var z = model.Zones[int.Parse(args[3])];
        z.Info[7] |= 1;
        store.Save(scene, model, allowErrors: true);
        Console.WriteLine($"scene {scene} zone {args[3]}: on ({string.Join(",", z.Info)})");
        return 0;
    }
}

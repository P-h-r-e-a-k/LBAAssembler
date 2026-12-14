using LBAAssembler;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// The Francos' tunnels (FrancoTunnels, scene 394), rebuilt on their own:
//   tunnelsinstall <game folder> [--replace]              the tunnels' scene into a built game folder (a story build's: its island's
//                                                         scenes already have the lifts and the buildings' ways out), with the lifts'
//                                                         places the story's build gives (RaceTrackStory.FrancoTunnelPads) -- the outside
//                                                         scenes aren't touched but for the buildings' ways out into the tunnels, set
//                                                         to the tunnels' places for them. --replace: the scene's slot emptied first. Start from
//                                                         fresh copies of SCENE.HQR, LBA_BKG.HQR, BODY.HQR and RESS.HQR each time (every
//                                                         install adds a grid, a library and bodies): E:\dump\TEMP\dec08\farm\reset.sh
//   tunnelspreview <game folder> <out folder> [first-last] the tunnels' props (TunnelProps), each from four sides, lit, in the interiors'
//                                                         palette -> <out>/<generic>.png
internal static class TunnelsCommand
{
    public static int Install(string[] args)
    {
        if (args.Contains("--replace"))
        {
            var path = Path.Combine(args[1], "SCENE.HQR");
            var scenes = HqrFile.Parse(File.ReadAllBytes(path));
            if (FrancoTunnels.Scene + 1 < scenes.Count) { scenes.Clear(FrancoTunnels.Scene + 1); File.WriteAllBytes(path, scenes.ToBytes()); }
        }
        var log = new List<string>();
        if (RaceTrackStory.FrancoTunnelPads(new LBAAssembler.Scenes.SceneStore(LBAAssembler.Scenes.SceneGame.Lba2, args[1]), log) is { } pads) log.AddRange(FrancoTunnels.Install(args[1], pads));
        foreach (var line in log) Console.WriteLine(line);
        foreach (var line in FrancoTunnels.SetExits(args[1])) Console.WriteLine(line);
        return 0;
    }

    public static int Preview(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        int first = 0, last = 255;
        if (args.Length > 3 && args[3].Split('-') is [var a, var b]) { first = int.Parse(a); last = int.Parse(b); }
        foreach (var (generic, name, build) in TunnelProps.AllBodies)
        {
            if (generic < first || generic > last) continue;
            Body body;
            try { body = build(header); }
            catch (InvalidDataException e) { Console.WriteLine($"{generic} {name}: NOT BUILT -- {e.Message}"); continue; }
            var path = Path.Combine(outDir, $"{generic}.png");
            HotelPreview.Draw(body, palette, path);
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons -> {path}");
        }
        return 0;
    }
}

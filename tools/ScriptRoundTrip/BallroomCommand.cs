using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Ballroom;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// The secret ballroom under Celebration Island's statue (BallroomRoom, scene 405; its way in BallroomDoor, scene 93):
//   ballroompreview <game folder> <out folder> [first-last]   its props (BallroomProps), each from four sides as the iso camera sees it, lit
//                                                             the engine's way, in the interiors' palette (RESS.HQR 42) -> <out>/<generic>.png
//   ballroominstall <game folder> [--replace]                 the ballroom installed into a game folder on its own, for testing without a
//                                                             whole story build (--replace: its scene's slot emptied first). Start from fresh
//                                                             copies of SCENE.HQR, LBA_BKG.HQR, BODY.HQR, ANIM.HQR, RESS.HQR and TEXT.HQR each
//                                                             time: every install adds a grid, a library and bodies, and cuts the temple's wall
internal static class BallroomCommand
{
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
        foreach (var (generic, name, build) in BallroomProps.AllBodies)
        {
            if (generic < first || generic > last) continue;
            Body body;
            try { body = build(header); }
            catch (InvalidDataException e) { Console.WriteLine($"{generic} {name}: {e.Message}"); continue; }
            var path = Path.Combine(outDir, $"{generic}.png");
            HotelPreview.Draw(body, palette, path);
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons -> {path}");
        }
        return 0;
    }

    public static int Install(string[] args)
    {
        if (args.Contains("--replace"))
        {
            var path = Path.Combine(args[1], "SCENE.HQR");
            var scenes = HqrFile.Parse(File.ReadAllBytes(path));
            if (BallroomRoom.Scene + 1 < scenes.Count) scenes.Clear(BallroomRoom.Scene + 1);
            File.WriteAllBytes(path, scenes.ToBytes());
        }
        foreach (var line in BallroomRoom.Install(args[1])) Console.WriteLine(line);
        return 0;
    }
}

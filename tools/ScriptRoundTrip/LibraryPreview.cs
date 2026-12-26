using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Library;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// librarypreview <game folder> <out folder> <scale> [generic[:beta,beta...]]...: Dottie's Reading Room's bodies (LibraryProps) as the
// build makes them, each drawn as the game's camera sees it (HotelPreview.Draw: lit the engine's way, in the interiors' palette, RESS.HQR
// 42, at `scale` pixels a unit, turned by the betas given -- all four when none) into <out>/l_<generic>.png, with its points and polygons
internal static class LibraryPreview
{
    public static int Run(string[] args)
    {
        var game = args[1];
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        Directory.CreateDirectory(args[2]);
        var scale = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var asked = args.Skip(4).Select(a => a.Split(':')).ToDictionary(a => a[0], a => a.Length > 1 ? a[1].Split(',').Select(int.Parse).ToArray() : null);
        foreach (var (generic, name, build) in LibraryProps.AllBodies)
        {
            if (asked.Count > 0 && !asked.ContainsKey(generic.ToString())) continue;
            Body body;
            try { body = build(header); }
            catch (Exception ex) { Console.WriteLine($"{generic} {name}: {ex.Message}"); continue; }
            var path = Path.Combine(args[2], $"l_{generic}.png");
            HotelPreview.Draw(body, palette, path, scale, asked.GetValueOrDefault(generic.ToString()));
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons -> {path}");
        }
        return 0;
    }

    // libraryroom <game folder>: the room alone laid into a scratch copy of the game
    public static int Room(string[] args)
    {
        foreach (var line in DottieLibrary.Install(args[1])) Console.WriteLine(line);
        return 0;
    }
}

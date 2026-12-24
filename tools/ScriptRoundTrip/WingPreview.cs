using LBAAssembler;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// wingpreview <game folder> <out folder> <scale> [generic[:beta,beta...]] ...: Stella Entities' corridors' bodies (StellaWingProps) as
// the build makes them from the game folder (a built one: the posters want the performers' sources), each drawn as the game's camera
// sees it (HotelPreview.Draw: lit the engine's way, at `scale` pixels a unit, turned by the betas given -- all four when none) into
// <out>/w<generic>.png, with its points and polygons. A look at a thing before a build. (The booths' drawn curtain is clubpreview's 184.)
internal static class WingPreview
{
    public static int Run(string[] args)
    {
        var game = args[1];
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(0);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var scale = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var asked = args.Skip(4).Select(a => a.Split(':')).ToDictionary(a => int.Parse(a[0]), a => a.Length > 1 ? a[1].Split(',').Select(int.Parse).ToArray() : null);
        // (WING_SET=cx: Island CX's bench, CxProps)
        foreach (var (generic, name, build) in Environment.GetEnvironmentVariable("WING_SET") == "cx" ? CxProps.Bodies : StellaWingProps.Bodies(game))
        {
            if (asked.Count > 0 && !asked.ContainsKey(generic)) continue;
            Body body;
            try { body = build(header); }
            catch (Exception ex) { Console.WriteLine($"{generic} {name}: {ex.Message}"); continue; }
            var path = Path.Combine(args[2], $"w{generic}.png");
            HotelPreview.Draw(body, palette, path, scale, asked.GetValueOrDefault(generic));
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Lines.Count} lines, {body.Spheres.Count} spheres -> {path}");
        }
        return 0;
    }
}

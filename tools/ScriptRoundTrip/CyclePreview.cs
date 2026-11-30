using LBAAssembler;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// cyclepreview <game folder> <palette.bin> <out folder> [generic...]: each of Citadel Cycles' bodies (CitadelProps.CycleShopBodies) drawn as
// the game's iso camera sees it from four sides (HotelPreview.Draw), into <out>/<generic>.png -- a look at a prop before a build
internal static class CyclePreview
{
    public static int Run(string[] args)
    {
        var header = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        var only = args.Skip(4).Select(int.Parse).ToHashSet();
        foreach (var (generic, name, build) in LBAAssembler.Terrain.Citadel.CitadelProps.CycleShopBodies())
        {
            if (only.Count > 0 && !only.Contains(generic)) continue;
            var body = build(header);
            var path = Path.Combine(args[3], $"{generic}.png");
            HotelPreview.Draw(body, palette, path);
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Lines.Count} lines -> {path}");
        }
        return 0;
    }
}

using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.DottieCave;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// dottiepreview <game folder> <out folder> [generic...|all] [scale=<s>] [betas=<b,b,...>]: Dottie's caves' bodies (DottieCaveProps: the islet's wedge,
// valves and wheels, the boiler, the grate, the camp's chest and furniture), each from four sides as the game's iso
// camera sees it, lit the engine's way, in the interiors' palette (RESS.HQR 42) -- <out>/dottie_<generic>.png; points and polygons on the
// console, and any over the engine's 2,000.
internal static class DottiePreview
{
    public static int Run(string[] args)
    {
        if (args.Length < 3) { Console.WriteLine("dottiepreview <game folder> <out folder> [generic...|all] [scale=<s>] [betas=<b,...>] [nodraw]"); return 1; }
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var scale = args.Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..])).DefaultIfEmpty(4 * 24f / 512).First();
        var betas = args.Where(a => a.StartsWith("betas=")).Select(a => a[6..].Split(',').Select(int.Parse).ToArray()).FirstOrDefault();
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var wanted = args.Skip(3).Where(a => !a.Contains('=') && a != "all" && a != "nodraw").Select(int.Parse).ToHashSet();
        var over = 0;
        foreach (var (generic, name, build) in DottieCaveProps.AllBodies)
        {
            if (wanted.Count > 0 && !wanted.Contains(generic)) continue;
            var body = build(header);
            body.Lit = true;
            var bytes = body.Write();
            var xs = body.Vertices.Select(v => v.X); var ys = body.Vertices.Select(v => v.Y); var zs = body.Vertices.Select(v => v.Z);
            var flag = body.Vertices.Count > Body.RacingLimit || body.Faces.Count > Body.RacingLimit ? "  OVER THE LIMIT" : "";
            if (flag.Length > 0) over++;
            Console.WriteLine($"{generic,3} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {bytes.Length} bytes; x {xs.Min():0}..{xs.Max():0} y {ys.Min():0}..{ys.Max():0} z {zs.Min():0}..{zs.Max():0}{flag}");
            if (args.Contains("nodraw")) continue;
            HotelPreview.Draw(body, palette, Path.Combine(outDir, $"dottie_{generic}.png"), scale, betas);
        }
        return over;
    }
}

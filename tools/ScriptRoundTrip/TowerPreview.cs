using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Beacon;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// towerpreview <game folder> <out folder> <scale> [name[:beta,beta...]]...: Old Tock's clock tower's bodies (TowerProps, TowerWorks, and the
// clockwork wings at a few spreads: wings0, wings50, wings100, unwound) as the build makes them, each drawn as the game's camera sees it
// (HotelPreview.Draw: lit the engine's way, in the interiors' palette, RESS.HQR 42, at `scale` pixels a unit, turned by the betas given --
// all four when none) into <out>/t_<name>.png, with its points and polygons. A look at a thing before a build.
internal static class TowerPreview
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
        foreach (var (name, build) in Bodies())
        {
            if (asked.Count > 0 && !asked.ContainsKey(name)) continue;
            Body body;
            try { body = build(header); }
            catch (Exception ex) { Console.WriteLine($"{name}: {ex.Message}"); continue; }
            var path = Path.Combine(args[2], $"t_{name}.png");
            HotelPreview.Draw(body, palette, path, scale, asked.GetValueOrDefault(name));
            Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones -> {path}");
        }
        return 0;
    }

    private static IEnumerable<(string Name, Func<byte[], Body> Build)> Bodies()
    {
        Body Wings(byte[] h, float spread, bool wound)
        {
            var m = new CarMesh("the clockwork wings", new[] { -1 }) { Limit = 2000 };
            if (wound) ClockworkWings.Add(m, new System.Numerics.Vector3(0, 900, 0), spread); else ClockworkWings.Unwound(m, new System.Numerics.Vector3(0, 900, 0), spread);
            return m.ToBody(h);
        }
        yield return ("wings0", h => Wings(h, 0, true));
        yield return ("wings50", h => Wings(h, 0.5f, true));
        yield return ("wings100", h => Wings(h, 1, true));
        yield return ("unwound", h => Wings(h, 0.5f, false));
        foreach (var (generic, name, build) in TowerProps.AllBodies) yield return ($"p{generic}", build);
        foreach (var (generic, name, build) in TowerWorks.AllBodies) yield return ($"w{generic}", build);
    }
}

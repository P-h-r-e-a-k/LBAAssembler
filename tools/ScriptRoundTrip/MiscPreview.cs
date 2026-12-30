using LBAAssembler;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// miscpreview <game folder> <out folder> [name...] [scale=<s>] [pal=<RESS.HQR entry>] [betas=a,b,...] [under=1]: the bodies of the quality sweep's
// mixed bag (2026-12-09: the LBA1 rooms' props, the Tralu's tankard, Celebration Island's slabs, the volcano's roof, the flag marshals'
// plinth, the hair dryer salesman, the balloons, the steam jets' signals, the temple's lane lights, the ninth portrait's cover) drawn
// straight from the code as the game's camera sees them -- <out>/<name>.png -- with each one's points and polygons on the console.
// palswatch <game folder> <RESS.HQR entry> <out.png>: a palette's 256 colours, sixteen to a row (a row a ramp), for picking finishes.
internal static class MiscPreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var scaleArg = args.Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..], System.Globalization.CultureInfo.InvariantCulture)).Cast<float?>().FirstOrDefault();
        var pal = args.Where(a => a.StartsWith("pal=")).Select(a => int.Parse(a[4..])).DefaultIfEmpty(42).First();
        var betas = args.Where(a => a.StartsWith("betas=")).Select(a => a[6..].Split(',').Select(int.Parse).ToArray()).FirstOrDefault() ?? new[] { 0, 1024, 2048, 3072 };
        var only = args.Skip(3).Where(a => !a.Contains('=')).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var palette = Palette(game, pal);
        foreach (var (name, build) in SweepMiscBodies.All(game))
        {
            if (only.Count > 0 && !only.Contains(name)) continue;
            Body body;
            try { body = build(); }
            catch (Exception e) when (e is InvalidDataException or InvalidOperationException or FileNotFoundException) { Console.WriteLine($"{name}: NOT BUILT -- {e.Message}"); continue; }
            body.Lit = true;
            var w = body.World();
            float sx = w.Max(v => v.X) - w.Min(v => v.X), sy = w.Max(v => v.Y) - w.Min(v => v.Y), sz = w.Max(v => v.Z) - w.Min(v => v.Z);
            var reach = MathF.Max(sx + sz, 1.25f * sy + 0.5f * (sx + sz));
            var path = Path.Combine(outDir, $"{name}.png");
            // (under: turned over about its x axis, to look at it from underneath -- a thing hung overhead)
            if (args.Contains("under=1")) { body.SetWorld(w.Select(v => new System.Numerics.Vector3(v.X, -v.Y, -v.Z)).ToArray()); path = Path.Combine(outDir, $"{name}-under.png"); }
            HotelPreview.Draw(body, palette, path, scaleArg ?? 420f / MathF.Max(1, reach), betas);
            int unlit = body.Faces.Count(f => f.Material == 0), see = body.Faces.Count(f => f.Material is 2 or 3);
            Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Bones.Count} bones, {body.Faces.Count} polygons ({unlit} unlit, {see} see-through, {body.Faces.Count - unlit - see} lit), " +
                              $"{body.Lines.Count} lines, {body.Spheres.Count} spheres; {sx:0} x {sy:0} x {sz:0} (x {w.Min(v => v.X):0}..{w.Max(v => v.X):0}, y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0}, z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0}) -> {path}");
        }
        return 0;
    }

    // spurgatepreview <game folder> <out folder> [scale=<s>] [pal=<RESS.HQR entry>] [half=<half the road's width>]: the Francos' island's spur's boom barrier
    // (RaceTrackSpurGate), shut and open, in the island's palette (RESS 35) -- <out>/spurgate_shut.png, spurgate_open.png -- with each
    // one's points, polygons and the highest step any lit polygon's colour can reach up its ramp
    public static int SpurGate(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var scaleArg = args.Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..], System.Globalization.CultureInfo.InvariantCulture)).Cast<float?>().FirstOrDefault();
        var palette = Palette(game, args.Where(a => a.StartsWith("pal=")).Select(a => int.Parse(a[4..])).DefaultIfEmpty(35).First());
        var half = args.Where(a => a.StartsWith("half=")).Select(a => int.Parse(a[5..])).DefaultIfEmpty(RaceTrackSpurGate.FullHalf).First();
        foreach (var shut in new[] { true, false })
        {
            var body = RaceTrackSpurGate.Build(shut, half);
            var w = body.World();
            var path = Path.Combine(outDir, shut ? "spurgate_shut.png" : "spurgate_open.png");
            HotelPreview.Draw(body, palette, path, scaleArg ?? 0.16f, new[] { 0, 512, 1024, 2560 });
            var top = body.Faces.Where(f => f.Material == -1).Max(f => f.Colour % 16 + f.Points.Max(i => (body.LightScale is { } ls ? ls[i] : 1) * 9.4f));
            Console.WriteLine($"{(shut ? "shut" : "open")}: {body.Vertices.Count} points, {body.Faces.Count} polygons ({body.Faces.Count(f => f.Material == 0)} unlit), colours {string.Join(",", body.Faces.Select(f => f.Colour).Distinct().OrderBy(c => c))}, " +
                              $"highest ramp step {top:0.0}; x {w.Min(v => v.X):0}..{w.Max(v => v.X):0}, y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0}, z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0} -> {path}");
        }
        return 0;
    }

    public static int Swatch(string[] args)
    {
        var palette = Palette(args[1], int.Parse(args[2]));
        const int Cell = 28;
        int width = 16 * Cell, height = 16 * Cell;
        var px = new byte[width * height * 4];
        for (var i = 0; i < 256; i++)
        {
            var (r, g, b) = palette[i];
            for (var y = 0; y < Cell - 1; y++)
                for (var x = 0; x < Cell - 1; x++)
                {
                    var k = ((i / 16 * Cell + y) * width + i % 16 * Cell + x) * 4;
                    px[k] = b; px[k + 1] = g; px[k + 2] = r; px[k + 3] = 255;
                }
        }
        PngWriter.Write(args[3], px, width, height);
        for (var row = 0; row < 16; row++)
            Console.WriteLine($"{row,2} ({row * 16,3}): {string.Join(" ", Enumerable.Range(0, 16).Select(k => { var (r, g, b) = palette[row * 16 + k]; return $"{r:X2}{g:X2}{b:X2}"; }))}");
        return 0;
    }

    // bodyprims <game folder> <BODY.HQR entry>: a body's lines and spheres, where each is as the body stands
    public static int Prims(string[] args)
    {
        var body = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(int.Parse(args[2])), 2, allowStatic: true);
        var w = body.World();
        foreach (var l in body.Lines) Console.WriteLine($"line {l.A} ({w[l.A].X:0}, {w[l.A].Y:0}, {w[l.A].Z:0}) - {l.B} ({w[l.B].X:0}, {w[l.B].Y:0}, {w[l.B].Z:0}) colour {l.Colour}");
        foreach (var sp in body.Spheres) Console.WriteLine($"sphere at {sp.Point} ({w[sp.Point].X:0}, {w[sp.Point].Y:0}, {w[sp.Point].Z:0}) radius {sp.Radius} colour {sp.Colour}");
        return 0;
    }

    internal static (byte R, byte G, byte B)[] Palette(string game, int entry)
    {
        var raw = IslandMapRenderer.LoadPaletteEntry(game, entry);
        var six = raw.Take(768).Max() <= 63;
        return Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
    }
}

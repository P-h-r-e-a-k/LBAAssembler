using LBAAssembler;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// bodyshot <game folder> <out folder> <BODY.HQR entry>... [scale=<s>] [pal=<n>]: each body from four sides as the game's iso camera sees
// it ([without=<bones>]: but for those bones' polygons), lit the engine's way, in the interior palette (RESS.HQR 42, or entry <n>) -- <out>/body_<n>.png; its size, points, bones and polygons on the console.
internal static class BodyShot
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var scale = args.Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..])).DefaultIfEmpty(4 * 24f / 512).First();
        // (pal=<RESS.HQR entry>: another palette -- 0, the game's own, that the islands' outside scenes draw bodies in)
        var pal = args.Where(a => a.StartsWith("pal=")).Select(a => int.Parse(a[4..])).DefaultIfEmpty(42).First();
        // (an XPL entry -- 42's -- or a bare palette's 768 bytes -- 0's)
        var entry = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(pal);
        var raw = entry.Length == 768 ? entry : IslandMapRenderer.LoadPaletteEntry(game, pal);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        var hqr = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        foreach (var n in args.Skip(3).Where(a => !a.Contains('=')).Select(int.Parse))
        {
            var body = Body.Read(hqr.Read(n), 2, allowStatic: true);
            body.Lit = true;
            var xs = body.Vertices.Select(v => v.X); var ys = body.Vertices.Select(v => v.Y); var zs = body.Vertices.Select(v => v.Z);
            Console.WriteLine($"BODY.HQR {n}: {body.Vertices.Count} points, {body.Bones.Count} bones, {body.Faces.Count} polygons, {body.Lines.Count} lines, {body.Spheres.Count} spheres; " +
                              $"x {xs.Min():0}..{xs.Max():0} y {ys.Min():0}..{ys.Max():0} z {zs.Min():0}..{zs.Max():0}; colours {string.Join(" ", body.Faces.GroupBy(f => f.Colour).OrderByDescending(g => g.Count()).Take(12).Select(g => $"{g.Key}x{g.Count()}"))}");
            // (without=<bone>,<bone>...: the polygons with a point on one of those bones left out -- a look at what stands inside a cab)
            if (args.FirstOrDefault(x => x.StartsWith("without=")) is { } without)
            {
                var bones = without[8..].Split(',').Select(int.Parse).ToHashSet();
                bool On(int p) => bones.Contains(body.Bones.FindIndex(x => p >= x.Start && p < x.Start + x.Count));
                body.Faces.RemoveAll(f => f.Points.Any(On));
                body.Lines.RemoveAll(l => On(l.A) || On(l.B));
            }
            HotelPreview.Draw(body, palette, Path.Combine(outDir, $"body_{n}.png"), scale);
        }
        return 0;
    }
}

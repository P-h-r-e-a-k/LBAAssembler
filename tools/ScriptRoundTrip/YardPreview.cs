using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.FrancoTrail;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// yardpreview <game folder> <out folder> [name part...] [scale=<s>] [pal=<RESS.HQR entry>] [betas=a,b,...]: the bodies of the Francos' refinery's
// gate, yard and office, and the yard key, drawn straight from the code as the game's camera sees them -- <out>/<name>.png -- with each one's
// points and polygons, the highest step any lit colour can reach up its ramp and its box on the console
internal static class YardPreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var scale = args.Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..], System.Globalization.CultureInfo.InvariantCulture)).Cast<float?>().FirstOrDefault();
        var palette = MiscPreview.Palette(game, args.Where(a => a.StartsWith("pal=")).Select(a => int.Parse(a[4..])).DefaultIfEmpty(35).First());
        var betas = args.Where(a => a.StartsWith("betas=")).Select(a => a[6..].Split(',').Select(int.Parse).ToArray()).FirstOrDefault() ?? new[] { 0, 1024, 2048, 3072 };
        var only = args.Skip(3).Where(a => !a.Contains('=')).ToArray();
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        foreach (var (name, build, box) in YardProps.AllBodies.Select(b => (b.Name, b.Build, YardProps.Box(b.Generic))).Append(("yard key", RaceTrackStory.YardKeyBody, null))
                     .Concat(TrailPeople.Looks(game).Select(p => (p.Name, (Func<byte[], Body>)(_ => p.Build()), (short[]?)null))))
        {
            if (only.Length > 0 && !only.Any(o => name.Contains(o, StringComparison.OrdinalIgnoreCase))) continue;
            Body body;
            try { body = build(header); }
            catch (Exception e) when (e is InvalidDataException or InvalidOperationException) { Console.WriteLine($"{name}: NOT BUILT -- {e.Message}"); continue; }
            body.Lit = true;
            var w = body.World();
            float sx = w.Max(v => v.X) - w.Min(v => v.X), sy = w.Max(v => v.Y) - w.Min(v => v.Y), sz = w.Max(v => v.Z) - w.Min(v => v.Z);
            HotelPreview.Draw(body, palette, Path.Combine(outDir, name.Replace(' ', '_').Replace("'", "") + ".png"), scale ?? 560f / MathF.Max(sx + sz, 1.25f * sy + 0.5f * (sx + sz)), betas);
            var top = body.Faces.Where(f => f.Material == -1).GroupBy(f => f.Colour).Select(g => (g.Key, Step: g.Max(f => f.Colour % 16 + f.Points.Max(i => (body.LightScale is { } ls ? ls[i] : 1) * 9.4f)))).OrderByDescending(g => g.Step).FirstOrDefault();
            Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, highest ramp step {top.Step:0.0} (colour {top.Key}); x {w.Min(v => v.X):0}..{w.Max(v => v.X):0}, y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0}, z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0}" +
                              (box is { } b ? $"; box {string.Join(",", b)}" : ""));
        }
        return 0;
    }
}

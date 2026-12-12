using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Heaven;
using LbaBodyStudio;

namespace ScriptRoundTrip;

internal static partial class HeavenCommand
{
    // heavenpalette <game folder> <out folder>: the cloud's palette (and the platform's it is made from) as 16 x 16 swatches, a ramp a row;
    // the ramps Twinsen's bodies use
    public static int Palette(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var source = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(HeavenPalette.Source);
        var at = BitConverter.ToInt32(source, 4);
        Swatch(source.AsSpan(at, 768).ToArray(), Path.Combine(outDir, "palette_source.png"));
        var built = HeavenPalette.Build(source);
        Swatch(built.Palette, Path.Combine(outDir, "palette_heaven.png"));
        foreach (var l in built.Log) Console.WriteLine(l);
        var table = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(44);
        var hero = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == 0);
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var uses = new SortedDictionary<int, int>();
        foreach (var b in hero.Bodies.Select(b => b.Body).Distinct())
        {
            Body body;
            try { body = Body.Read(bodies.Read(b), 2, allowStatic: true); } catch { continue; }
            foreach (var f in body.Faces) uses[f.Colour / 16] = uses.GetValueOrDefault(f.Colour / 16) + 1;
            foreach (var s in body.Spheres) uses[s.Colour / 16] = uses.GetValueOrDefault(s.Colour / 16) + 1;
            foreach (var s in body.Lines) uses[s.Colour / 16] = uses.GetValueOrDefault(s.Colour / 16) + 1;
        }
        Console.WriteLine("Twinsen's ramps: " + string.Join(", ", uses.Select(u => $"{u.Key}: {u.Value}")));
        var p = built.Palette;
        for (var r = 0; r < 16; r++)
            Console.WriteLine($"ramp {r,2}: " + string.Join(" ", Enumerable.Range(0, 16).Select(i => $"{p[(r * 16 + i) * 3]:X2}{p[(r * 16 + i) * 3 + 1]:X2}{p[(r * 16 + i) * 3 + 2]:X2}")));
        return 0;
    }

    private static void Swatch(byte[] palette, string path)
    {
        const int S = 24;
        var px = new byte[16 * S * 16 * S * 4];
        for (var y = 0; y < 16 * S; y++)
            for (var x = 0; x < 16 * S; x++)
            {
                var c = (y / S) * 16 + x / S;
                var k = (y * 16 * S + x) * 4;
                px[k] = palette[c * 3 + 2]; px[k + 1] = palette[c * 3 + 1]; px[k + 2] = palette[c * 3]; px[k + 3] = 255;
            }
        PngWriter.Write(path, px, 16 * S, 16 * S);
    }
}

using System.Numerics;
using System.Reflection;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// housepreview <game folder> <out folder> <scale> [pal=<RESS.HQR entry>] <name>[:beta,beta...] ...: the prop entity's older bodies
// (CitadelProps' builders: Stool for BuildStool, Mop0-Mop4 for the mop's five tilts) drawn as HotelPreview draws the hotel's -- the
// game's iso camera, lit the engine's way, at `scale` pixels a unit (0: fitted to 330 pixels), turned by the betas given (0 and 2048
// when none) -- into <out>/<name>.png, with the body's figures: its points, its polygons and how many of them are lit, and how many
// lit polygons could run past their ramp's end (colour % 16 + light * 9 > 15: the brightest come out dark or in the next ramp's colour).
// The quality sweep's remodel of the house's and the chamber's props, 2026-12-09.
internal static class HousePreview
{
    public static int Run(string[] args)
    {
        var header = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        Directory.CreateDirectory(args[2]);
        var scale = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var entry = 42;
        foreach (var spec in args.Skip(4))
        {
            if (spec.StartsWith("pal=")) { entry = int.Parse(spec[4..]); continue; }
            var raw = IslandMapRenderer.LoadPaletteEntry(args[1], entry);
            var six = raw.Take(768).Max() <= 63;
            var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
            if (spec == "swatch")
            {
                // (the palette itself: 16 colours a row, each 24 pixels square -- its ramps)
                const int Cell = 24;
                var sw = new byte[16 * Cell * 16 * Cell * 4];
                for (var y = 0; y < 16 * Cell; y++)
                    for (var x = 0; x < 16 * Cell; x++)
                    {
                        var (r, g, b) = palette[y / Cell * 16 + x / Cell];
                        var k = (y * 16 * Cell + x) * 4;
                        sw[k] = b; sw[k + 1] = g; sw[k + 2] = r; sw[k + 3] = 255;
                    }
                PngWriter.Write(Path.Combine(args[2], $"palette{entry}.png"), sw, 16 * Cell, 16 * Cell);
                continue;
            }
            var head = spec.Split(':');
            var name = head[0];
            int[] betas = head.Length > 1 ? head[1].Split(',').Select(int.Parse).ToArray() : new[] { 0, 2048 };
            Body body;
            try { body = Build(name, header); }
            catch (Exception ex) { Console.WriteLine($"{name}: {(ex.InnerException ?? ex).Message}"); continue; }
            var world = body.World();
            var reach = world.Max(v => MathF.Max(MathF.Abs(v.X), MathF.Max(MathF.Abs(v.Y), MathF.Abs(v.Z))));
            var path = Path.Combine(args[2], $"{name}.png");
            HotelPreview.Draw(body, palette, path, scale > 0 ? scale : 165f / MathF.Max(1, reach), betas);
            var lit = body.Faces.Count(f => f.Material != 0 && f.Material != 2 && f.Material != 3);
            var scales = body.LightScale;
            var over = body.Faces.Count(f => f.Material is not (0 or 2 or 3) && f.Texture is null
                                             && f.Points.Any(i => f.Colour % 16 + 9 * (scales is { } ls && i < ls.Length ? ls[i] : 1) > 15.01f));
            float x0 = world.Min(v => v.X), x1 = world.Max(v => v.X), y0 = world.Min(v => v.Y), y1 = world.Max(v => v.Y), z0 = world.Min(v => v.Z), z1 = world.Max(v => v.Z);
            Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Faces.Count} polygons ({lit} lit), {body.Spheres.Count} spheres, {body.Lines.Count} lines;" +
                              $" x {x0:0}..{x1:0}, y {y0:0}..{y1:0}, z {z0:0}..{z1:0}{(over > 0 ? $"; {over} POLYGONS PAST THEIR RAMP" : "")} -> {path}");
        }
        return 0;
    }

    private static Body Build(string name, byte[] header)
    {
        if (name.StartsWith("Mop") && name.Length == 4 && char.IsDigit(name[3])) return CitadelProps.BuildMop(header, name[3] - '0');
        var method = typeof(CitadelProps).GetMethod("Build" + name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(byte[]) }, null)
                     ?? throw new InvalidOperationException($"no CitadelProps.Build{name}(header)");
        return (Body)method.Invoke(null, new object[] { header })!;
    }
}

using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// casualdriver probe <BODY.HQR> <entry>: a body bone by bone -- each point where it stands, each polygon (its colour, material, texture,
// and the bones of its points), the spheres and the lines -- for modelling on top of one of the game's bodies.
// casualdriver preview <game folder> <out folder> [scale=<s>]: Twinsen at the wheel of his buggy in his everyday clothes
// (CitadelEverydayDriver, from the folder's BODY.HQR 14, 22 and 0) beside the buggy's own driver, from four sides, and close up.
internal static class CasualDriverCommand
{
    public static int Run(string[] args)
    {
        if (args.Length >= 4 && args[1] == "probe") return Probe(args[2], int.Parse(args[3]));
        if (args.Length >= 4 && args[1] == "preview") return Preview(args[2], args[3], args.Skip(4).ToArray());
        Console.Error.WriteLine("casualdriver probe <BODY.HQR> <entry> | preview <game folder> <out folder> [scale=<s>]");
        return 2;
    }

    private static int Probe(string hqr, int entry)
    {
        var body = Body.Read(HqrArchive.Open(hqr).Read(entry), 2, allowStatic: true);
        var world = body.World();
        int BoneOf(int p) => body.Bones.FindIndex(b => p >= b.Start && p < b.Start + b.Count);
        Console.WriteLine($"BODY.HQR {entry}: {world.Length} points, {body.Bones.Count} bones, {body.Faces.Count} polygons, {body.Lines.Count} lines, {body.Spheres.Count} spheres, lit {body.Lit}");
        for (var b = 0; b < body.Bones.Count; b++)
        {
            var bone = body.Bones[b];
            Console.WriteLine($"bone {b}: parent {bone.Parent}, pivot p{bone.Pivot} ({world[bone.Pivot].X:0},{world[bone.Pivot].Y:0},{world[bone.Pivot].Z:0}), points {bone.Start}..{bone.Start + bone.Count - 1}");
            for (var p = bone.Start; p < bone.Start + bone.Count; p++) Console.WriteLine($"  p{p}: ({world[p].X:0},{world[p].Y:0},{world[p].Z:0})");
            for (var i = 0; i < body.Faces.Count; i++)
            {
                var f = body.Faces[i];
                if (BoneOf(f.Points[0]) != b) continue;
                Console.WriteLine($"  #{i} colour {f.Colour} mat {f.Material} type {f.Lba2Type}{(f.Texture is null ? "" : " tex")}: " +
                                  string.Join(" ", f.Points.Select(p => $"p{p}/b{BoneOf(p)}")));
            }
        }
        foreach (var s in body.Spheres) Console.WriteLine($"sphere p{s.Point}/b{BoneOf(s.Point)} ({world[s.Point].X:0},{world[s.Point].Y:0},{world[s.Point].Z:0}) radius {s.Radius} colour {s.Colour}");
        foreach (var l in body.Lines) Console.WriteLine($"line p{l.A}/b{BoneOf(l.A)} - p{l.B}/b{BoneOf(l.B)} colour {l.Colour}");
        if (body.LightScale is { } ls) Console.WriteLine($"light scale: {string.Join(" ", ls.Select(x => x.ToString("0.##")))}");
        return 0;
    }

    // From its right side, straight on (front to the right, up up), everything past x = cut nearer the eye taken away: a look inside
    private static void Side(Body body, (byte R, byte G, byte B)[] palette, string path, float scale, float cut)
    {
        var w = body.World();
        var normals = body.VertexNormals();
        float x0 = -800, x1 = 900, y0 = -150, y1 = 1000;
        int width = (int)((x1 - x0) * scale), height = (int)((y1 - y0) * scale);
        var px = new byte[width * height * 4];
        for (var i = 0; i < px.Length; i += 4) { px[i] = 90; px[i + 1] = 70; px[i + 2] = 60; px[i + 3] = 255; }
        var depth = Enumerable.Repeat(float.PositiveInfinity, width * height).ToArray();
        var light = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(0.6f, 1f, 0.3f));
        foreach (var f in body.Faces)
        {
            var ps = f.Points.Select(i => w[i]).ToArray();
            if (ps.Average(v => v.X) > cut) continue;
            for (var t = 1; t + 1 < ps.Length; t++)
            {
                var tri = new[] { 0, t, t + 1 };
                var sx = tri.Select(k => (ps[k].Z - x0) * scale).ToArray();
                var sy = tri.Select(k => (y1 - ps[k].Y) * scale).ToArray();
                var dz = tri.Select(k => cut - ps[k].X).ToArray();
                var lit = tri.Select(k => MathF.Abs(System.Numerics.Vector3.Dot(normals[f.Points[k]], light)) * 9f).ToArray();
                var area = (sx[1] - sx[0]) * (sy[2] - sy[0]) - (sy[1] - sy[0]) * (sx[2] - sx[0]);
                if (MathF.Abs(area) < 1e-3f) continue;
                int bx0 = Math.Max(0, (int)sx.Min()), bx1 = Math.Min(width - 1, (int)sx.Max() + 1), by0 = Math.Max(0, (int)sy.Min()), by1 = Math.Min(height - 1, (int)sy.Max() + 1);
                for (var y = by0; y <= by1; y++)
                    for (var x = bx0; x <= bx1; x++)
                    {
                        float qx = x + 0.5f, qy = y + 0.5f;
                        var a0 = ((sx[1] - qx) * (sy[2] - qy) - (sy[1] - qy) * (sx[2] - qx)) / area;
                        var a1 = ((sx[2] - qx) * (sy[0] - qy) - (sy[2] - qy) * (sx[0] - qx)) / area;
                        var a2 = 1 - a0 - a1;
                        if (a0 < 0 || a1 < 0 || a2 < 0) continue;
                        var d = a0 * dz[0] + a1 * dz[1] + a2 * dz[2];
                        var k = y * width + x;
                        if (d > depth[k]) continue;
                        depth[k] = d;
                        var (r, g, b) = palette[Math.Clamp(f.Colour + (int)(a0 * lit[0] + a1 * lit[1] + a2 * lit[2]), 0, 255)];
                        px[k * 4] = b; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
                    }
            }
        }
        // (the ground, y 0, and every 100 a tick along it)
        var gy = (int)((y1 - 0) * scale);
        for (var x = 0; x < width; x++) { var k = gy * width + x; px[k * 4] = px[k * 4 + 1] = px[k * 4 + 2] = (byte)((int)(x / scale + x0) % 100 == 0 ? 255 : 160); }
        PngWriter.Write(path, px, width, height);
    }

    private static int Preview(string game, string outDir, string[] rest)
    {
        Directory.CreateDirectory(outDir);
        var scale = rest.Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..])).DefaultIfEmpty(4 * 24f / 512).First();
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        var palette = Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
        var hqr = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var everyday = hqr.Read(0);
        foreach (var (entry, name) in new[] { (14, "driving"), (22, "firing") })
        {
            var made = CitadelEverydayDriver.Build(hqr.Read(entry), everyday);
            var body = Body.Read(made, 2, allowStatic: true);
            body.Lit = true;
            Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Bones.Count} bones, {body.Faces.Count} polygons, {body.Lines.Count} lines, {body.Spheres.Count} spheres ({made.Length} bytes)");
            HotelPreview.Draw(body, palette, Path.Combine(outDir, $"{name}.png"), scale);
            HotelPreview.Draw(body, palette, Path.Combine(outDir, $"{name}_close.png"), scale * 2.2f);
            // (cut down the middle: its right half, from the left and from the right -- the legs in the car's body)
            HotelPreview.Draw(body, palette, Path.Combine(outDir, $"{name}_cut.png"), scale * 2.2f, new[] { 3072, 1024 }, v => v.X > 30);
            Side(body, palette, Path.Combine(outDir, $"{name}_side.png"), 0.5f, 200);
            Side(body, palette, Path.Combine(outDir, $"{name}_side_mid.png"), 0.5f, 60);
            // (the clothes' extent, colour by colour)
            var w = body.World();
            foreach (var g in body.Faces.Where(f => f.Colour is 224 or 194 or 176 or 97 or 80).GroupBy(f => f.Colour))
            {
                var ps = g.SelectMany(f => f.Points).Distinct().Select(i => w[i]).ToList();
                Console.WriteLine($"  colour {g.Key}: {g.Count()} polygons, x {ps.Min(v => v.X):0}..{ps.Max(v => v.X):0} y {ps.Min(v => v.Y):0}..{ps.Max(v => v.Y):0} z {ps.Min(v => v.Z):0}..{ps.Max(v => v.Z):0}");
            }
            Console.WriteLine($"  {CitadelEverydayDriver.LastLog}");
        }
        return 0;
    }
}

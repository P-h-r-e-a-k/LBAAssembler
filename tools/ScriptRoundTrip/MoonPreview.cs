using System.Numerics;
using LBAAssembler;
using LBAAssembler.Characters;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Moon;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// moonpeople <game folder> <out folder> [beta=N] [frames=N] [zoom=F] [number...]: the moon base's people (Terrain/Moon/MoonPeople) before they
// go into a game: each of their animations as a row of pictures evenly spaced in time over its loop, posed between its keyframes as the
// engine poses them, lit and coloured as the iso camera sees them, into <out>/<number>.png. It says too what an eye misses: a bone the
// engine would blend the wrong way round (more than half a turn between two keyframes), a bone moved two ways in one body's animations.
// moonprops <game folder> <out folder> [zoom=F] [number...]: the things they work at (MoonBaseProps), from four sides.
internal static class MoonPreview
{
    private static (byte R, byte G, byte B)[] Palette(string game)
    {
        var raw = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(0);
        return Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
    }

    public static int People(string[] args)
    {
        var game = args[1];
        Directory.CreateDirectory(args[2]);
        var beta = 0; var frames = 12; var zoom = 0.115f;
        var only = new HashSet<int>();
        foreach (var a in args.Skip(3))
            if (a.StartsWith("beta=")) beta = int.Parse(a[5..]);
            else if (a.StartsWith("frames=")) frames = int.Parse(a[7..]);
            else if (a.StartsWith("zoom=")) zoom = float.Parse(a[5..], System.Globalization.CultureInfo.InvariantCulture);
            else only.Add(int.Parse(a));
        var palette = Palette(game);
        var all = MoonPeople.Make(HqrArchive.Open(Path.Combine(game, "BODY.HQR")), HqrArchive.Open(Path.Combine(game, "ANIM.HQR")), Console.WriteLine);
        List<CharacterAnim> last = new();
        foreach (var one in all)
        {
            var anims = one.Anims.Count > 0 ? one.Anims : last;
            last = anims;
            if (only.Count > 0 && !only.Contains(one.Generic)) continue;
            var body = one.Body;
            if (body.Vertices.Count > body.Limit || body.Faces.Count + body.Lines.Count + body.Spheres.Count > body.Limit) { Console.WriteLine($"{one.Generic} {one.Name}: TOO BIG, {body.Vertices.Count} points, {body.Faces.Count} polygons"); continue; }
            var bytes = body.Write();
            var w = body.World();
            Console.WriteLine($"{one.Generic} {one.Name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones, {bytes.Length} bytes; x {w.Min(p => p.X):0}..{w.Max(p => p.X):0} y {w.Min(p => p.Y):0}..{w.Max(p => p.Y):0} z {w.Min(p => p.Z):0}..{w.Max(p => p.Z):0}; box {string.Join(",", one.Box)}");
            var types = new Dictionary<int, int>();
            var rows = new List<List<Vector3[]>>();
            foreach (var a in anims)
            {
                var data = a.Write(body.Bones.Count);
                var keys = PalaceTorturers.ReadFrames(data, body.Bones.Count);
                var worst = (Bone: 0, Key: 0, By: 0.0);
                for (var k = 0; k < keys.Count; k++)
                {
                    var before = keys[k == 0 ? keys.Count - 1 : k - 1];
                    for (var b = 1; b < body.Bones.Count; b++)
                    {
                        var (t, x, y, z) = keys[k].Bones[b];
                        if (types.TryGetValue(b, out var was) && was != t && (keys[k].Bones[b] != (t, 0.0, 0.0, 0.0))) Console.WriteLine($"   ! {a.Name}: bone {b} moved as {t}, elsewhere as {was}");
                        types[b] = t;
                        if (t != 0) continue;
                        double D(double p, double q) { var d = Math.Abs(p - q) * 180 / Math.PI % 360; return Math.Min(d, 360 - d); }
                        var by = Math.Max(D(x, before.Bones[b].A), Math.Max(D(y, before.Bones[b].B), D(z, before.Bones[b].C)));
                        if (by > worst.By) worst = (b, k, by);
                    }
                }
                Console.WriteLine($"   {a.Generic} {a.Name}: {a.Keys.Count} keyframes from {a.LoopFrame}, {a.Keys.Skip(a.LoopFrame).Sum(k => k.Milliseconds)} ms round, {a.Keys.Skip(a.LoopFrame).Sum(k => k.Step.Z):0} units along; largest turn in one {worst.By:0} (bone {worst.Bone}, keyframe {worst.Key}), {data.Length} bytes");
                rows.Add(Poses(body, a, keys, frames));
            }
            Sheet(body, palette, rows, beta, zoom, Path.Combine(args[2], $"{one.Generic}.png"));
        }
        return 0;
    }

    public static int Props(string[] args)
    {
        var game = args[1];
        Directory.CreateDirectory(args[2]);
        var zoom = 0.13f; var only = new HashSet<int>();
        foreach (var a in args.Skip(3)) if (a.StartsWith("zoom=")) zoom = float.Parse(a[5..], System.Globalization.CultureInfo.InvariantCulture); else only.Add(int.Parse(a));
        var palette = Palette(game);
        MoonBaseProps.From(game);
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        foreach (var (generic, name, build, _) in MoonBaseProps.Bodies.Concat(FlightBoard.Bodies))
        {
            if (only.Count > 0 && !only.Contains(generic)) continue;
            Body body;
            try { body = build(header); } catch (Exception e) { Console.WriteLine($"{generic} {name}: {e.Message}"); continue; }
            var w = body.World();
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones; x {w.Min(p => p.X):0}..{w.Max(p => p.X):0} y {w.Min(p => p.Y):0}..{w.Max(p => p.Y):0} z {w.Min(p => p.Z):0}..{w.Max(p => p.Z):0}");
            var rows = new List<List<Vector3[]>> { new[] { 0, 1024, 2048, 3072 }.Select(b => { var a = b * MathF.Tau / 4096; float c = MathF.Cos(a), s = MathF.Sin(a); return w.Select(v => new Vector3(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s)).ToArray(); }).ToList() };
            Sheet(body, palette, rows, 0, zoom, Path.Combine(args[2], $"{generic}.png"));
        }
        return 0;
    }

    // the body `count` times over the animation's loop, blended between keyframes the way the engine does
    private static List<Vector3[]> Poses(Body body, CharacterAnim a, List<(int Time, (int Type, double A, double B, double C)[] Bones)> keys, int count)
    {
        int loop = a.LoopFrame, n = keys.Count - loop;
        double total = 0; for (var k = loop; k < keys.Count; k++) total += Math.Max(1, keys[k].Time);
        var list = new List<Vector3[]>();
        for (var i = 0; i < count; i++)
        {
            var left = total * i / count; var k = 0;
            while (left >= Math.Max(1, keys[loop + (k + 1) % n].Time)) { left -= Math.Max(1, keys[loop + (k + 1) % n].Time); k++; }
            var from = keys[loop + k % n]; var to = keys[loop + (k + 1) % n];
            var f = left / Math.Max(1, to.Time);
            var mid = Enumerable.Range(0, body.Bones.Count).Select(b =>
            {
                var (t, x, y, z) = from.Bones[b]; var (_, x2, y2, z2) = to.Bones[b];
                double L(double p, double q) { var d = q - p; if (t == 0) { d %= Math.Tau; if (d > Math.PI) d -= Math.Tau; if (d < -Math.PI) d += Math.Tau; } return p + d * f; }
                return (t, L(x, x2), L(y, y2), L(z, z2));
            }).ToArray();
            list.Add(PalaceTorturers.Posed(body, mid).Points);
        }
        return list;
    }

    // rows of poses drawn at one size, each picture as wide as the widest of them
    private static void Sheet(Body body, (byte R, byte G, byte B)[] palette, List<List<Vector3[]>> rows, int beta, float scale, string path)
    {
        var a = beta * MathF.Tau / 4096; float c = MathF.Cos(a), s = MathF.Sin(a);
        Vector3 Turn(Vector3 v) => new(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s);
        (float X, float Y) Screen(Vector3 v) => (scale * (v.X - v.Z), scale * 0.5f * (v.X + v.Z) - scale * 1.25f * v.Y);
        var used = body.Faces.SelectMany(f => f.Points).Distinct().ToArray();
        var everywhere = rows.SelectMany(r => r).SelectMany(p => used.Select(i => Screen(Turn(p[i])))).ToArray();
        float x0 = everywhere.Min(q => q.X) - 6, x1 = everywhere.Max(q => q.X) + 6, y0 = everywhere.Min(q => q.Y) - 6, y1 = everywhere.Max(q => q.Y) + 6;
        int w = (int)(x1 - x0) + 1, h = (int)(y1 - y0) + 1, columns = rows.Max(r => r.Count);
        var px = new byte[w * columns * h * rows.Count * 4];
        for (var i = 0; i < px.Length; i += 4) { px[i] = 96; px[i + 1] = 84; px[i + 2] = 80; px[i + 3] = 255; }
        var rest = body.World();
        for (var r = 0; r < rows.Count; r++)
            for (var k = 0; k < rows[r].Count; k++)
            {
                body.SetWorld(rows[r][k]);
                var tile = Tile(body, palette, Turn, Screen, x0, y0, w, h);
                for (var y = 0; y < h; y++) Array.Copy(tile, y * w * 4, px, ((r * h + y) * w * columns + k * w) * 4, w * 4);
            }
        body.SetWorld(rest);
        PngWriter.Write(path, px, w * columns, h * rows.Count);
    }

    private static byte[] Tile(Body body, (byte R, byte G, byte B)[] palette, Func<Vector3, Vector3> turn, Func<Vector3, (float X, float Y)> screen, float x0, float y0, int w, int h)
    {
        var p = body.World().Select(turn).ToArray();
        var normals = body.VertexNormals().Select(turn).ToArray();
        var light = Vector3.Normalize(new Vector3(-0.3f, 1f, 0.6f));
        float Depth(Vector3 v) => (v.X + v.Z) * 0.615f + v.Y * 0.492f;
        var px = new byte[w * h * 4];
        for (var i = 0; i < px.Length; i += 4) { px[i] = 96; px[i + 1] = 84; px[i + 2] = 80; px[i + 3] = 255; }
        // (the cell he stands in)
        void Dot(Vector3 v) { var (x, y) = screen(v); int o = ((int)(y - y0) * w + (int)(x - x0)) * 4; if (x >= x0 && x < x0 + w && y >= y0 && y < y0 + h && o >= 0 && o + 3 < px.Length) { px[o] = 130; px[o + 1] = 120; px[o + 2] = 110; } }
        for (var k = -256; k <= 256; k += 4) { Dot(new(k, 0, -256)); Dot(new(k, 0, 256)); Dot(new(-256, 0, k)); Dot(new(256, 0, k)); }
        var depth = Enumerable.Repeat(float.NegativeInfinity, w * h).ToArray();
        var ls = body.LightScale;
        float Steps(int i) => Math.Max(0, Vector3.Dot(normals[i], light)) * 9.4f * (ls is not null && i < ls.Length ? ls[i] : 1);
        foreach (var f in body.Faces.OrderBy(f => f.Material == 2 ? 1 : 0))
            for (var t = 1; t + 1 < f.Points.Length; t++)
            {
                int ia = f.Points[0], ib = f.Points[t], ic = f.Points[t + 1];
                var (ax, ay) = screen(p[ia]); var (bx, by) = screen(p[ib]); var (cx, cy) = screen(p[ic]);
                ax -= x0; bx -= x0; cx -= x0; ay -= y0; by -= y0; cy -= y0;
                var area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                if (area >= 0) continue;
                float la = f.Material == 0 ? 0 : Steps(ia), lb = f.Material == 0 ? 0 : Steps(ib), lc = f.Material == 0 ? 0 : Steps(ic), da = Depth(p[ia]), db = Depth(p[ib]), dc = Depth(p[ic]);
                for (var y = Math.Max(0, (int)MathF.Min(ay, MathF.Min(by, cy))); y <= Math.Min(h - 1, (int)MathF.Max(ay, MathF.Max(by, cy)) + 1); y++)
                    for (var x = Math.Max(0, (int)MathF.Min(ax, MathF.Min(bx, cx))); x <= Math.Min(w - 1, (int)MathF.Max(ax, MathF.Max(bx, cx)) + 1); x++)
                    {
                        float qx = x + 0.5f, qy = y + 0.5f;
                        var w0 = ((bx - qx) * (cy - qy) - (by - qy) * (cx - qx)) / area; var w1 = ((cx - qx) * (ay - qy) - (cy - qy) * (ax - qx)) / area; var w2 = 1 - w0 - w1;
                        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                        var d = w0 * da + w1 * db + w2 * dc; var k = y * w + x;
                        if (d < depth[k]) continue;
                        var (r, g, b) = palette[Math.Clamp(f.Colour + (int)(f.Material == 2 ? 0 : w0 * la + w1 * lb + w2 * lc), 0, 255)];
                        if (f.Material == 2) { px[k * 4] = (byte)((px[k * 4] + b) / 2); px[k * 4 + 1] = (byte)((px[k * 4 + 1] + g) / 2); px[k * 4 + 2] = (byte)((px[k * 4 + 2] + r) / 2); continue; }
                        depth[k] = d; px[k * 4] = b; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
                    }
            }
        foreach (var sp in body.Spheres)
        {
            var (sx, sy) = screen(p[sp.Point]); sx -= x0; sy -= y0;
            var (ex, _) = screen(new(1, 0, 0)); var rr = sp.Radius * ex * 1.2f; var sd = Depth(p[sp.Point]) + sp.Radius * 0.5f;
            for (var y = Math.Max(0, (int)(sy - rr)); y <= Math.Min(h - 1, sy + rr); y++)
                for (var x = Math.Max(0, (int)(sx - rr)); x <= Math.Min(w - 1, sx + rr); x++)
                {
                    var k = y * w + x;
                    if ((x - sx) * (x - sx) + (y - sy) * (y - sy) > rr * rr || sd < depth[k]) continue;
                    var (r, g, b) = palette[sp.Colour]; px[k * 4] = b; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
                }
        }
        foreach (var l in body.Lines)
        {
            var (ax, ay) = screen(p[l.A]); var (bx, by) = screen(p[l.B]);
            var steps = (int)MathF.Max(MathF.Abs(bx - ax), MathF.Abs(by - ay)) + 1;
            for (var s = 0; s <= steps; s++)
            {
                int x = (int)(ax - x0 + (bx - ax) * s / steps), y = (int)(ay - y0 + (by - ay) * s / steps);
                if (x < 0 || y < 0 || x >= w || y >= h || Depth(Vector3.Lerp(p[l.A], p[l.B], (float)s / steps)) + 12 < depth[y * w + x]) continue;
                var (r, g, b) = palette[l.Colour]; var k = y * w + x; px[k * 4] = b; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
            }
        }
        return px;
    }
}

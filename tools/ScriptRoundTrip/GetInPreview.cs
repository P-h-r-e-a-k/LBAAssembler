using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;
using PalaceParts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts;

namespace ScriptRoundTrip;

// getin <game folder> joints: Twinsen's and Zoe's bones, standing and sitting up in bed -- what HouseDuvet.GetIn's climb is worked out from
internal static class GetInPreview
{
    public static int Run(string[] args)
    {
        var game = args[1];
        if (args.Length > 3 && args[2] == "sheet") return Sheet(args);
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var ress = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(44);
        var table = Lba2EntityTable.Parse(ress);
        var (asleep, sitUp, her) = HouseDuvet.ZoeSources(game);
        foreach (var (who, id, body, sit) in new[] { ("him", 0, bodies.Read(0), anims.Read(34)), ("her", HouseDuvet.ZoeEntity, her, sitUp) })
        {
            var e = table.Entities.First(q => q.Id == id);
            byte[] Of(int g) => anims.Read(e.Anims.First(a => a.Generic == g).Anim);
            var parts = PalaceParts.Read(body);
            var rest = parts.World();
            var starts = new int[parts.Bones.Count];
            for (var b = 1; b < starts.Length; b++) starts[b] = starts[b - 1] + parts.Bones[b - 1].Count;
            var poses = new (string Name, byte[] Anim, int Frame)[] { ("stand", Of(0), 0), ("sit", sit, 11), ("lying", sit, 0) };
            Console.WriteLine($"== {who}, entity {id}: {parts.Bones.Count} bones");
            for (var b = 0; b < parts.Bones.Count; b++)
            {
                var q = parts.Bones[b];
                var t = $"  {b,2} parent {q.Parent,2} n {q.Count,3} rest ({rest[q.Pivot].X:0},{rest[q.Pivot].Y:0},{rest[q.Pivot].Z:0})";
                foreach (var (name, anim, frame) in poses)
                {
                    var w = CitadelHoverboard.Pose(parts, rest, anim, frame);
                    var m = q.Count == 0 ? Vector3.Zero : Enumerable.Range(starts[b], q.Count).Aggregate(Vector3.Zero, (s, i) => s + w[i]) / q.Count;
                    var at = 8 + frame * (8 + BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2)) * 8) + 8 + b * 8;
                    var r = Enumerable.Range(0, 4).Select(k => (int)BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + k * 2)));
                    t += $" | {name} p({w[q.Pivot].X:0},{w[q.Pivot].Y:0},{w[q.Pivot].Z:0}) m({m.X:0},{m.Y:0},{m.Z:0}) [{string.Join(' ', r)}]";
                }
                Console.WriteLine(t);
            }
            foreach (var g in new[] { 0, 1 })
            {
                var a = Of(g);
                int n = BinaryPrimitives.ReadUInt16LittleEndian(a), nb = BinaryPrimitives.ReadUInt16LittleEndian(a.AsSpan(2));
                Console.WriteLine($"  anim {g}: {n} frames, loop {BinaryPrimitives.ReadUInt16LittleEndian(a.AsSpan(4))}: " + string.Join(" ", Enumerable.Range(0, n).Select(f =>
                {
                    var at = 8 + f * (8 + nb * 8);
                    var v = Enumerable.Range(0, 8).Select(k => (int)BinaryPrimitives.ReadInt16LittleEndian(a.AsSpan(at + k * 2))).ToArray();
                    return $"[{v[0]}ms {v[1]},{v[2]},{v[3]} m{v[4]}]";
                })));
            }
        }
        return 0;
    }

    // getin <game folder> sheet <folder> [which=house,corner,zoe,classic,suite] [every=2] [beta=0] [scale=0.11] [from=0] [to=9]: each getting-in's keyframes
    // side by side as the room's camera sees them (beta: the camera taken round), the bed a plain box, the duvet as its phase has it
    private static int Sheet(string[] args)
    {
        var game = args[1];
        string Of(string key, string or) => args.Skip(4).Where(a => a.StartsWith(key + "=")).Select(a => a[(key.Length + 1)..]).DefaultIfEmpty(or).First();
        float Num(string key, float or) => float.Parse(Of(key, or.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        int every = (int)Num("every", 2), beta = (int)Num("beta", 0);
        float scale = Num("scale", 0.11f), from = Num("from", 0), to = Num("to", 99);
        var palette = BallroomPeoplePreview.Palette(game);
        var header = Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        foreach (var name in Of("which", "house").Split(','))
        {
            var report = new List<string>();
            var (who, side, duvet) = HouseDuvet.ClimbFor(game, header, name);
            var made = HouseDuvet.GetInAnim(who, side, report, name.EndsWith("-out"));
            report.ForEach(Console.WriteLine);
            var world = HouseDuvet.LastWorld;
            var picks = Enumerable.Range(0, world.Count).Where(f => (f % every == 0 || f == world.Count - 1) && f * 0.07f >= from && f * 0.07f <= to).ToArray();
            var cells = new List<List<(Body Body, Vector3[] World)>>();
            foreach (var f in picks)
            {
                var parts = new List<(Body Body, Vector3[] World)> { Box(side) };
                if (duvet is not null)
                {
                    var phase = made.Phases.Length > 0 ? made.Phases[f] : HouseDuvet.Stages;
                    parts.Add(duvet(phase));
                }
                parts.Add((Body.Read(who.Body, 2), world[f]));
                cells.Add(parts);
            }
            Raster(cells, picks.Select(f => $"{f}").ToArray(), palette, beta, scale, Path.Combine(args[3], $"getin_{name}_{beta}.png"));
        }
        return 0;
    }

    // (the bed: a mattress from the edge at their side to 1,130 across, its head 640 north of where they lie, its foot 830 south)
    private static (Body Body, Vector3[] World) Box(HouseDuvet.BedSide side)
    {
        float x0 = 0, x1 = 1130, z0 = -700, z1 = 830, y = side.High - 4;
        var v = new List<Vector3> { new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1), new(x0, 0, z1), new(x0, y, z0), new(x1, y, z0), new(x1, y, z1), new(x0, y, z1) };
        if (side.East) v = v.Select(q => new Vector3(-q.X, q.Y, q.Z)).ToList();
        var b = new Body { Game = 2, Lit = true };
        b.Vertices.AddRange(v);
        foreach (var (f, c) in new (int[], int)[] { (new[] { 4, 5, 6, 7 }, 3 * 16 + 9), (new[] { 0, 4, 7, 3 }, 2 * 16 + 5), (new[] { 3, 7, 6, 2 }, 2 * 16 + 4), (new[] { 2, 6, 5, 1 }, 2 * 16 + 5), (new[] { 1, 5, 4, 0 }, 2 * 16 + 4) }) b.Faces.Add(new Face(f, c));
        return (b, v.ToArray());
    }

    // Cells side by side, all to one scale and one place: flat-shaded, both sides of a face drawn (the box's and a folded cloth's order
    // round is not the point here), the floor a grid of 500
    private static void Raster(List<List<(Body Body, Vector3[] World)>> cells, string[] names, (byte R, byte G, byte B)[] palette, int beta, float scale, string path)
    {
        const int Columns = 6;
        float a = beta * MathF.Tau / 4096, c = MathF.Cos(a), s = MathF.Sin(a);
        Vector3 Seen(Vector3 v) => new(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s);
        (float X, float Y) Screen(Vector3 v) => (scale * (v.X - v.Z), scale * (0.5f * (v.X + v.Z)) - scale * 1.25f * v.Y);
        var all = cells.SelectMany(q => q.SelectMany(p => p.World)).Select(v => Screen(Seen(v))).ToArray();
        float mx = all.Min(q => q.X) - 6, my = all.Min(q => q.Y) - 6;
        int w = (int)(all.Max(q => q.X) - mx) + 8, h = (int)(all.Max(q => q.Y) - my) + 8, rows = (cells.Count + Columns - 1) / Columns, W = w * Math.Min(Columns, cells.Count), H = h * rows;
        var px = new byte[W * H * 4];
        for (var i = 0; i < W * H; i++) { var edge = i % W % w == 0 || i / W % h == 0; px[i * 4] = (byte)(edge ? 30 : 90); px[i * 4 + 1] = (byte)(edge ? 30 : 74); px[i * 4 + 2] = (byte)(edge ? 30 : 66); px[i * 4 + 3] = 255; }
        var depth = Enumerable.Repeat(float.NegativeInfinity, W * H).ToArray();
        var light = Vector3.Normalize(new Vector3(-0.3f, 1f, 0.6f));
        for (var n = 0; n < cells.Count; n++)
        {
            float ox = n % Columns * w - mx, oy = n / Columns * h - my;
            foreach (var (body, world) in cells[n])
            {
                var p = world.Select(Seen).ToArray();
                foreach (var f in body.Faces)
                    for (var t = 1; t + 1 < f.Points.Length; t++)
                    {
                        Vector3 A = p[f.Points[0]], B = p[f.Points[t]], C = p[f.Points[t + 1]];
                        var normal = Vector3.Cross(B - A, C - A);
                        if (normal.LengthSquared() < 1e-6f) continue;
                        normal = Vector3.Normalize(normal);
                        if (Vector3.Dot(normal, new Vector3(1, 0.8f, 1)) < 0) normal = -normal;
                        var colour = palette[Math.Clamp(f.Colour + (f.Material == 0 ? 0 : (int)(MathF.Max(0, Vector3.Dot(normal, light)) * 7)), f.Colour, f.Colour | 15)];
                        (float X, float Y) q0 = Screen(A), q1 = Screen(B), q2 = Screen(C);
                        float ax = q0.X + ox, ay = q0.Y + oy, bx = q1.X + ox, by = q1.Y + oy, cx = q2.X + ox, cy = q2.Y + oy, area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                        if (MathF.Abs(area) < 1e-3f) continue;
                        static float Depth(Vector3 v) => (v.X + v.Z) * 0.615f + v.Y * 0.492f;
                        for (var y = Math.Max(0, (int)MathF.Min(ay, MathF.Min(by, cy))); y <= Math.Min(H - 1, (int)MathF.Max(ay, MathF.Max(by, cy)) + 1); y++)
                            for (var x = Math.Max(0, (int)MathF.Min(ax, MathF.Min(bx, cx))); x <= Math.Min(W - 1, (int)MathF.Max(ax, MathF.Max(bx, cx)) + 1); x++)
                            {
                                float X = x + 0.5f, Y = y + 0.5f, w0 = ((bx - X) * (cy - Y) - (by - Y) * (cx - X)) / area, w1 = ((cx - X) * (ay - Y) - (cy - Y) * (ax - X)) / area, w2 = 1 - w0 - w1;
                                if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                                var d = w0 * Depth(A) + w1 * Depth(B) + w2 * Depth(C);
                                var k = y * W + x;
                                if (d < depth[k]) continue;
                                depth[k] = d; px[k * 4] = colour.B; px[k * 4 + 1] = colour.G; px[k * 4 + 2] = colour.R;
                            }
                    }
                foreach (var sp in body.Spheres)
                {
                    var (sx, sy) = Screen(p[sp.Point]); sx += ox; sy += oy;
                    float r = sp.Radius * scale * 1.1f, d = (p[sp.Point].X + p[sp.Point].Z) * 0.615f + p[sp.Point].Y * 0.492f;
                    var colour = palette[Math.Clamp(sp.Colour + 4, 0, 255)];
                    for (var y = Math.Max(0, (int)(sy - r)); y <= Math.Min(H - 1, sy + r); y++)
                        for (var x = Math.Max(0, (int)(sx - r)); x <= Math.Min(W - 1, sx + r); x++)
                            if ((x - sx) * (x - sx) + (y - sy) * (y - sy) <= r * r && d >= depth[y * W + x]) { var k = y * W + x; depth[k] = d; px[k * 4] = colour.B; px[k * 4 + 1] = colour.G; px[k * 4 + 2] = colour.R; }
                }
            }
        }
        PngWriter.Write(path, px, W, H);
        Console.WriteLine($"{path}: {W}x{H}, keyframes {string.Join(" ", names)}");
    }
}

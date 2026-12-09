using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// bowlpreview <game folder> <out folder> <scale> <generic>[:beta,beta...] ...: the bowling alley's and the Tavern's darts' bodies
// (CitadelProps.Bowling*.cs, CitadelProps.Darts.cs) drawn as HotelPreview draws the hotel's -- the game's iso camera, lit the engine's
// way, at `scale` pixels a unit (0: fitted to about 360 pixels), turned by the betas given (0 alone when none: the alley's props stand
// unturned) -- into <out>/<generic>.png with the game's palette; and again into <out>/<generic>_sw.png as the engine's software
// renderer orders a body's polygons: no depth test, each polygon drawn whole in the order of its farthest corner, the farthest first
// (LIB386 AFF_OBJ.CPP's sorted list) -- where a part shows through another there, it does in the game without OpenGL.
internal static class BowlPreview
{
    public static readonly Dictionary<int, (string Name, Func<byte[], Body> Build)> Bodies = new()
    {
        [CitadelProps.ChainLink] = ("a chain's link", CitadelProps.BuildChainLink),
        [CitadelProps.PinHelmet] = ("a pin's helmet", CitadelProps.BuildPinHelmet),
        [CitadelProps.LeverUp] = ("the giant lever", CitadelProps.BuildLeverUp),
        [CitadelProps.LeverDown] = ("the giant lever, pulled", CitadelProps.BuildLeverDown),
        [CitadelProps.PokerTable] = ("the poker table", CitadelProps.BuildPokerTable),
        [CitadelProps.BarFront] = ("the bar's front", CitadelProps.BuildBarFront),
        [CitadelProps.BarWest] = ("the bar's west arm", CitadelProps.BuildBarWest),
        [CitadelProps.BarEast] = ("the bar's east arm", CitadelProps.BuildBarEast),
        [CitadelProps.BarShelf] = ("the bottles", CitadelProps.BuildBarShelf),
        [CitadelProps.PoolTable] = ("the pool table", CitadelProps.BuildPoolTable),
        [CitadelProps.PoolCue] = ("a cue", CitadelProps.BuildPoolCue),
        [CitadelProps.PoolCueLaid] = ("the pool player's cue", CitadelProps.BuildPoolCueLaid),
        [CitadelProps.PoolWhite] = ("the white ball", h => CitadelProps.BuildPoolBall(h, 3 * 16 + 14)),
        [CitadelProps.PoolRed] = ("a red ball", h => CitadelProps.BuildPoolBall(h, 4 * 16 + 7)),
        [CitadelProps.NeonPin] = ("the neon pin", CitadelProps.BuildNeonPin),
        [CitadelProps.NeonBar] = ("the neon BAR", CitadelProps.BuildNeonBar),
        [CitadelProps.HangingLamp] = ("a hanging lamp", CitadelProps.BuildHangingLamp),
        [CitadelProps.LaneLamps] = ("the lamps over the lanes", CitadelProps.BuildLaneLamps),
        [CitadelProps.BowlSlot] = ("the fruit machine", CitadelProps.BuildBowlSlot),
        [CitadelProps.Scoreboard] = ("a lane's scoreboard", CitadelProps.BuildScoreboard),
        [CitadelProps.Keg] = ("a keg", CitadelProps.BuildKeg),
        [CitadelProps.Crate] = ("a crate", CitadelProps.BuildCrate),
        [CitadelProps.BallReturn] = ("a ball return", CitadelProps.BuildBallReturn),
        [CitadelProps.Dartboard] = ("the dartboard", CitadelProps.BuildDartboard),
        [CitadelProps.DartScoreBoard] = ("the darts blackboard", CitadelProps.BuildDartScoreBoard),
        [CitadelProps.DartOche] = ("the oche", CitadelProps.BuildDartOche),
    };

    // bowlboxes <game folder> [entity]: every body of the props' entity (17) in a built game with the box it stands in -- its own in
    // the entity table (F_ZV), or the one the engine makes from the body's extent (FICHE.CPP InitBodyZV) -- a line each, to compare
    // two builds: a remodel must leave every box as it was
    public static int Boxes(string[] args)
    {
        var entity = args.Length > 2 ? int.Parse(args[2]) : CitadelProps.Prop;
        var table = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(44);
        var bodies = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        foreach (var (at, command, generic, size) in Lba2EntityTable.Records(table, entity))
        {
            if (command != 1) continue;
            var index = table[at + 3] | table[at + 4] << 8;
            string box;
            if (size >= 19 && table[at + 5] == 1 && table[at + 6] == 14)
                box = "own " + string.Join(' ', Enumerable.Range(0, 6).Select(k => (short)(table[at + 7 + k * 2] | table[at + 8 + k * 2] << 8)));
            else
            {
                var h = bodies.Read(index);
                int I(int o) => BitConverter.ToInt32(h, o);
                // (the body's header: its flags, then x, y and z's least and most)
                int x0 = I(8), x1 = I(12), y0 = I(16), y1 = I(20), z0 = I(24), z1 = I(28);
                var half = (x1 - x0 + z1 - z0) / 4;
                box = $"body's {-half} {y0} {-half} {half} {y1} {half}";
            }
            Console.WriteLine($"{generic}: {box}");
        }
        return 0;
    }

    public static int Run(string[] args)
    {
        var header = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(0);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var scale = float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        foreach (var spec in args.Skip(4))
        {
            var head = spec.Split(':');
            var generic = int.Parse(head[0]);
            if (!Bodies.TryGetValue(generic, out var b)) { Console.WriteLine($"{generic}: not one of the alley's bodies"); continue; }
            var betas = head.Length > 1 ? head[1].Split(',').Select(int.Parse).ToArray() : new[] { 0 };
            Body body;
            try { body = b.Build(header); }
            catch (Exception ex) { Console.WriteLine($"{generic} {b.Name}: {ex.Message}"); continue; }
            var world = body.World();
            var reach = world.Length == 0 ? 1 : MathF.Max(world.Max(v => v.X) - world.Min(v => v.X), MathF.Max(world.Max(v => v.Y) - world.Min(v => v.Y), world.Max(v => v.Z) - world.Min(v => v.Z)));
            var s = scale > 0 ? scale : 360f / MathF.Max(1, reach);
            var path = Path.Combine(args[2], $"{generic}.png");
            HotelPreview.Draw(body, palette, path, s, betas);
            var wrong = Painter(body, palette, Path.Combine(args[2], $"{generic}_sw.png"), s, betas);
            var lit = body.Faces.Count(f => f.Material != 0 && f.Material != 2);
            // (the box the engine gives a body with none of its own -- FICHE.CPP InitBodyZV: a square of a quarter of its width and depth
            // together round its origin, its height the body's own)
            int Lo(Func<Vector3, float> axis) => (int)Math.Floor(world.Min(axis));
            int Hi(Func<Vector3, float> axis) => (int)Math.Ceiling(world.Max(axis));
            var size = (Hi(v => v.X) - Lo(v => v.X) + Hi(v => v.Z) - Lo(v => v.Z)) / 4;
            Console.WriteLine($"{generic} {b.Name}: {body.Vertices.Count} points, {body.Faces.Count} polygons ({lit} lit), {body.Spheres.Count} spheres, {body.Lines.Count} lines; " +
                              $"x {Lo(v => v.X)}..{Hi(v => v.X)} y {Lo(v => v.Y)}..{Hi(v => v.Y)} z {Lo(v => v.Z)}..{Hi(v => v.Z)}; own box {{ {-size}, {Lo(v => v.Y)}, {-size}, {size}, {Hi(v => v.Y)}, {size} }}; " +
                              $"order against depth: {wrong.Wrong} of {wrong.Drawn} pixels differ ({100.0 * wrong.Wrong / Math.Max(1, wrong.Drawn):0.0}%) -> {path}");
        }
        return 0;
    }

    // The body as the software renderer orders it: each front-facing polygon, and each sphere, by its farthest point from the camera,
    // the farthest drawn first, each drawn whole over what is there
    // (and how many of its pixels differ from the same picture drawn with a depth test: the polygons the order puts wrongly)
    private static (int Wrong, int Drawn) Painter(Body body, (byte R, byte G, byte B)[] palette, string path, float scale, int[] views)
    {
        var (ordered, width, height) = Render(body, palette, scale, views, false);
        var (tested, _, _) = Render(body, palette, scale, views, true);
        int wrong = 0, drawn = 0;
        // (the differing pixels marked in the picture's lower half: the ordered picture above, the same below with them in magenta)
        var px = new byte[width * height * 2 * 4];
        Array.Copy(ordered, px, ordered.Length);
        Array.Copy(ordered, 0, px, ordered.Length, ordered.Length);
        for (var k = 0; k < width * height; k++)
        {
            var same = ordered[k * 4] == tested[k * 4] && ordered[k * 4 + 1] == tested[k * 4 + 1] && ordered[k * 4 + 2] == tested[k * 4 + 2];
            if (!(tested[k * 4] == 90 && tested[k * 4 + 1] == 70 && tested[k * 4 + 2] == 60)) drawn++;
            if (same) continue;
            wrong++;
            var o = ordered.Length + k * 4;
            px[o] = 255; px[o + 1] = 0; px[o + 2] = 255;
        }
        PngWriter.Write(path, px, width, height * 2);
        return (wrong, drawn);
    }

    private static (byte[] Pixels, int Width, int Height) Render(Body body, (byte R, byte G, byte B)[] palette, float scale, int[] views, bool depthTest)
    {
        var world = body.World();
        var normals = body.VertexNormals();
        var light = Vector3.Normalize(new Vector3(-0.3f, 1f, 0.6f));
        Vector3 Turn(Vector3 v, int beta) { var a = beta * MathF.Tau / 4096; float c = MathF.Cos(a), s = MathF.Sin(a); return new Vector3(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s); }
        (float X, float Y) Screen(Vector3 v) => (scale * (v.X - v.Z), scale * (0.5f * (v.X + v.Z)) - scale * 1.25f * v.Y);
        float Depth(Vector3 v) => (v.X + v.Z) * 0.615f + v.Y * 0.492f;
        var pts = views.Select(beta => world.Select(v => Turn(v, beta)).ToArray()).ToArray();
        var nrm = views.Select(beta => normals.Select(v => Turn(v, beta)).ToArray()).ToArray();
        var bounds = pts.Select(p => p.Select(Screen).ToArray()).Select(p => (X0: p.Min(q => q.X), X1: p.Max(q => q.X), Y0: p.Min(q => q.Y), Y1: p.Max(q => q.Y))).ToArray();
        var cellW = (int)bounds.Max(b => b.X1 - b.X0) + 20;
        var height = (int)bounds.Max(b => b.Y1 - b.Y0) + 20;
        var width = cellW * views.Length;
        var px = new byte[width * height * 4];
        for (var i = 0; i < px.Length; i += 4) { px[i] = 90; px[i + 1] = 70; px[i + 2] = 60; px[i + 3] = 255; }
        var scales = body.LightScale;
        var zbuf = depthTest ? Enumerable.Repeat(float.NegativeInfinity, width * height).ToArray() : null;
        for (var v = 0; v < views.Length; v++)
        {
            var p = pts[v];
            var ox = v * cellW + 10 - bounds[v].X0; var oy = 10 - bounds[v].Y0;
            float Steps(int i) => body.Lit ? Math.Max(0, Vector3.Dot(nrm[v][i], light)) * 9.4f * (scales is { } ls && i < ls.Length ? ls[i] : 1) : 0;
            // (the sorted list: a polygon's key its farthest corner, a sphere's its middle; the order they were made in breaks a tie)
            var order = body.Faces.Select((f, i) => (Far: f.Points.Min(q => Depth(p[q])), Index: i, Face: (Face?)f, Sphere: (BodySphere?)null))
                .Concat(body.Spheres.Select((sp, i) => (Far: Depth(p[sp.Point]), Index: body.Faces.Count + i, Face: (Face?)null, Sphere: (BodySphere?)sp)))
                .OrderBy(e => e.Far).ThenBy(e => e.Index);
            foreach (var e in order)
            {
                if (e.Sphere is { } sp)
                {
                    var (sx, sy) = Screen(p[sp.Point]);
                    sx += ox; sy += oy;
                    var rr = sp.Radius * scale * 1.1f;
                    for (var y = (int)(sy - rr); y <= (int)(sy + rr); y++)
                        for (var x = (int)(sx - rr); x <= (int)(sx + rr); x++)
                        {
                            if (x < 0 || y < 0 || x >= width || y >= height || (x - sx) * (x - sx) + (y - sy) * (y - sy) > rr * rr) continue;
                            var (r, g, bb) = palette[sp.Colour];
                            var k = y * width + x;
                            if (zbuf is not null) { if (e.Far < zbuf[k]) continue; zbuf[k] = e.Far; }
                            px[k * 4] = bb; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
                        }
                    continue;
                }
                var f = e.Face!;
                var unlit = f.Material == 0;
                var seeThrough = f.Material == 2;
                for (var t = 1; t + 1 < f.Points.Length; t++)
                {
                    int ia = f.Points[0], ib = f.Points[t], ic = f.Points[t + 1];
                    var (ax, ay) = Screen(p[ia]); var (bx, by) = Screen(p[ib]); var (cx, cy) = Screen(p[ic]);
                    ax += ox; bx += ox; cx += ox; ay += oy; by += oy; cy += oy;
                    var area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                    if (area >= 0) continue;
                    float la = unlit ? 0 : Steps(ia), lb = unlit ? 0 : Steps(ib), lc = unlit ? 0 : Steps(ic);
                    float da = Depth(p[ia]), db = Depth(p[ib]), dc = Depth(p[ic]);
                    int x0 = (int)MathF.Floor(MathF.Min(ax, MathF.Min(bx, cx))), x1 = (int)MathF.Ceiling(MathF.Max(ax, MathF.Max(bx, cx)));
                    int y0 = (int)MathF.Floor(MathF.Min(ay, MathF.Min(by, cy))), y1 = (int)MathF.Ceiling(MathF.Max(ay, MathF.Max(by, cy)));
                    for (var y = Math.Max(0, y0); y <= Math.Min(height - 1, y1); y++)
                        for (var x = Math.Max(0, x0); x <= Math.Min(width - 1, x1); x++)
                        {
                            float qx = x + 0.5f, qy = y + 0.5f;
                            var w0 = ((bx - qx) * (cy - qy) - (by - qy) * (cx - qx)) / area;
                            var w1 = ((cx - qx) * (ay - qy) - (cy - qy) * (ax - qx)) / area;
                            var w2 = 1 - w0 - w1;
                            if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                            var colour = Math.Clamp(f.Colour + (int)(w0 * la + w1 * lb + w2 * lc), 0, 255);
                            var (r, g, b) = palette[colour];
                            var k = y * width + x;
                            // (with the depth test: a pixel behind what is drawn there stays hidden -- a hair's slack, so a part laid
                            // on a face, a hair proud of it, counts as before it)
                            if (zbuf is not null && !seeThrough) { var dq = w0 * da + w1 * db + w2 * dc; if (dq < zbuf[k] - 0.01f) continue; zbuf[k] = MathF.Max(zbuf[k], dq); }
                            if (seeThrough) { px[k * 4] = (byte)((px[k * 4] + b) / 2); px[k * 4 + 1] = (byte)((px[k * 4 + 1] + g) / 2); px[k * 4 + 2] = (byte)((px[k * 4 + 2] + r) / 2); continue; }
                            px[k * 4] = b; px[k * 4 + 1] = g; px[k * 4 + 2] = r;
                        }
                }
            }
        }
        return (px, width, height);
    }
}

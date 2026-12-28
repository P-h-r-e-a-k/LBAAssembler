using LBAAssembler;
using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace ScriptRoundTrip;

// animsheet <game folder> <BODY.HQR entry> <out.png> <ANIM.HQR entry>...: each animation's keyframes posed on the body, a row each (up to 12
// frames, evenly picked), flat-shaded from in front and a little to the side -- to see what an entity's animations do (the bowlers' throws,
// cheers and shrugs, 2026-11-15)
internal static class AnimSheetCommand
{
    public static int Run(string[] args)
    {
        var dir = args[1];
        var body = LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(dir, "BODY.HQR")).Read(int.Parse(args[2])), 2);
        var datas = args.Skip(4).Select(a => HqrArchive.Open(Path.Combine(dir, "ANIM.HQR")).Read(int.Parse(a))).ToList();
        Render(body, datas, args[3]);
        return 0;
    }

    // moonmarshal <game folder> <out.png> <ANIM.HQR entry>...: the Emerald Moon's flag marshal in her spacesuit (Moon/MoonMarshal), no flags
    public static int MoonMarshal(string[] args)
    {
        var retail = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(LBAAssembler.Terrain.GridGirl.Retail);
        var plain = LbaBodyStudio.Body.Read(LBAAssembler.Terrain.GridGirl.Remodel(retail), 2, allowStatic: true);
        var head = plain.World().Skip(plain.Bones[4].Start).Take(plain.Bones[4].Count).ToArray();
        Console.WriteLine($"her head: x {head.Min(v => v.X):0}..{head.Max(v => v.X):0}, y {head.Min(v => v.Y):0}..{head.Max(v => v.Y):0}, z {head.Min(v => v.Z):0}..{head.Max(v => v.Z):0}");
        var body = LbaBodyStudio.Body.Read(LBAAssembler.Terrain.Moon.MoonMarshal.Remodel(retail), 2, allowStatic: true);
        Console.WriteLine($"in her suit: {body.Vertices.Count} points, {body.Faces.Count} polygons");
        Render(body, args.Skip(3).Select(a => HqrArchive.Open(Path.Combine(args[1], "ANIM.HQR")).Read(int.Parse(a))).ToList(), args[2]);
        return 0;
    }

    // boxanims <game folder> <out folder>: the boxing's animations drawn before they go into a game -- Bruno's (the kangaroo in his gloves
    // and shorts: bruno.png) and Twinsen's (twinsen.png)
    public static int Boxers(string[] args)
    {
        Directory.CreateDirectory(args[2]);
        var r = LBAAssembler.Terrain.BoxingAnims.Rig;
        var bodies = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        var anims = HqrArchive.Open(Path.Combine(args[1], "ANIM.HQR"));
        var bruno = LBAAssembler.Terrain.BoxingAnims.MakeBrunoBody(bodies.Read(r.Body));
        Render(bruno, LBAAssembler.Terrain.BoxingAnims.MakeBruno(anims.Read(r.Stand)).Select(a => a.Write(r.Bones)).ToList(), Path.Combine(args[2], "bruno.png"));
        var twinsen = LbaBodyStudio.Body.Read(bodies.Read(0), 2);
        Render(twinsen, LBAAssembler.Terrain.BoxingAnims.MakeHero().Select(a => a.Write(19)).ToList(), Path.Combine(args[2], "twinsen.png"));
        RopeFlip(twinsen, Path.Combine(args[2], "flip.png"));
        return 0;
    }

    // Twinsen's flip over the ring's ropes, in and out: every 20 ms of the way the engine carries him (RACEMOD.CPP BoxFlip), the nearest any
    // of him comes to a rope -- and flip.png, him from the side at twelve moments of it, the ropes' three dots and the platform's line drawn
    private static void RopeFlip(LbaBodyStudio.Body body, string output)
    {
        const int Crouch = LBAAssembler.Terrain.BoxingAnims.FlipCrouchMs, Air = LBAAssembler.Terrain.BoxingAnims.FlipAirMs, High = LBAAssembler.Terrain.BoxingAnims.FlipHeight;
        const int Out = LBAAssembler.Terrain.RaceTrackStory.FlipOutside, In = LBAAssembler.Terrain.RaceTrackStory.FlipInside;
        var ropes = LBAAssembler.Terrain.RingProps.RopeY;
        var flip = LBAAssembler.Terrain.BoxingAnims.MakeHero().First(a => a.Generic == LBAAssembler.Terrain.BoxingAnims.TFlip);
        // (his points `ms` into it: Z the way he goes, 0 the ropes; Y over the platform)
        Vector3[] At(double ms, bool goingIn)
        {
            double from = goingIn ? -Out : -In, to = goingIn ? In : Out, t = Math.Clamp((ms - Crouch) / Air, 0, 1);
            var i = 0; var left = ms;
            while (i + 1 < flip.Keys.Count && left >= Math.Max(1, flip.Keys[i + 1].Milliseconds)) { left -= Math.Max(1, flip.Keys[i + 1].Milliseconds); i++; }
            var a = flip.Keys[i]; var b = flip.Keys[Math.Min(i + 1, flip.Keys.Count - 1)];
            var f = (float)Math.Clamp(left / Math.Max(1, b.Milliseconds), 0, 1);
            var mid = a.Copy(); mid.Milliseconds = 1;
            float L(float x, float y, bool turn) { var d = y - x; if (turn) d = (d + 540) % 360 - 180; return x + d * f; }
            for (var k = 0; k < mid.Bones.Count; k++)
            {
                var (type, va) = a.Bones[k]; var vb = b.Bones[k].Value;
                mid.Bones[k] = (type, new Vector3(L(va.X, vb.X, type == 0), L(va.Y, vb.Y, type == 0), L(va.Z, vb.Z, type == 0)));
            }
            var one = new LBAAssembler.Characters.CharacterAnim { Generic = 1, Name = "one", LoopFrame = 0 };
            one.Keys.Add(mid);
            var pts = PalaceTorturers.Posed(body, PalaceTorturers.ReadFrames(one.Write(19), body.Bones.Count)[0].Bones).Points;
            var shift = new Vector3(0, (float)(4 * High * t * (1 - t)), (float)(from + (to - from) * t));
            return pts.Select(p => p + shift).ToArray();
        }
        var total = flip.Keys.Sum(k => Math.Max(1, k.Milliseconds));
        foreach (var goingIn in new[] { true, false })
        {
            float near = 1e9f; var when = 0; var floor = 1e9f; var at = Vector3.Zero; var bone = -1;
            for (var ms = 0; ms <= total; ms += 20)
            {
                var pts = At(ms, goingIn);
                floor = Math.Min(floor, pts.Min(p => p.Y));
                foreach (var f in body.Faces)
                    for (var k = 0; k < f.Points.Length; k++)
                    {
                        Vector3 a = pts[f.Points[k]], b = pts[f.Points[(k + 1) % f.Points.Length]];
                        for (var s = 0; s <= 4; s++)
                        {
                            var p = Vector3.Lerp(a, b, s / 4f);
                            foreach (var y in ropes) { var d = MathF.Sqrt((p.Y - y) * (p.Y - y) + p.Z * p.Z) - 21; if (d < near) { near = d; when = ms; at = p; bone = body.Bones.FindIndex(x => f.Points[k] >= x.Start && f.Points[k] < x.Start + x.Count); } }
                        }
                    }
            }
            Console.WriteLine($"the flip {(goingIn ? "in" : "out")}: {total} ms; the nearest he comes to a rope {near:0} units, {when} ms in (his bone {bone}, {at.Y:0} up, {at.Z:0} past them); the lowest of him {floor:0} from the platform");
        }
        const int W = 260, H = 420, N = 12; const float Scale = 0.17f;
        var sheet = new byte[W * N * H * 2 * 4];
        for (var i = 0; i < sheet.Length; i += 4) { sheet[i] = 40; sheet[i + 1] = 40; sheet[i + 2] = 48; sheet[i + 3] = 255; }
        var light = Vector3.Normalize(new Vector3(-0.8f, -0.6f, -0.3f));
        for (var r = 0; r < 2; r++)
            for (var c = 0; c < N; c++)
            {
                var pts = At(total * c / (N - 1.0), r == 0);
                int ox = c * W + W / 2, oy = r * H + H - 40;
                for (var x = c * W + 2; x < (c + 1) * W - 2; x++) { var o = (oy * W * N + x) * 4; sheet[o] = 90; sheet[o + 1] = 160; sheet[o + 2] = 90; }
                foreach (var f in body.Faces.Where(f => f.Points.Length >= 3).OrderBy(f => f.Points.Average(i => pts[i].X)))
                {
                    var n = Vector3.Cross(pts[f.Points[1]] - pts[f.Points[0]], pts[f.Points[2]] - pts[f.Points[0]]);
                    var shade = n.LengthSquared() < 1e-6f ? 0.6f : 0.35f + 0.65f * Math.Abs(Vector3.Dot(Vector3.Normalize(n), light));
                    var col = (byte)(60 + 180 * shade);
                    Fill(sheet, W * N, H * 2, f.Points.Select(i => (X: ox + pts[i].Z * Scale, Y: oy - pts[i].Y * Scale)).ToArray(), (byte)(col * ((f.Colour * 37) % 100 + 155) / 255), col,
                        (byte)(col * ((f.Colour * 59) % 100 + 155) / 255), c * W, (c + 1) * W, r * H, (r + 1) * H);
                }
                foreach (var y in ropes)
                    for (var dy = -3; dy <= 3; dy++)
                        for (var dx = -3; dx <= 3; dx++) { var o = ((oy - (int)(y * Scale) + dy) * W * N + ox + dx) * 4; sheet[o] = 40; sheet[o + 1] = 40; sheet[o + 2] = 255; }
            }
        PngWriter.Write(output, sheet, W * N, H * 2);
    }

    // cowtail <game folder> <out.png>: Rosa the cow with her tail modelled (Citadel/CitadelCowTail), her standing and her talking drawn
    public static int CowTail(string[] args)
    {
        var body = LBAAssembler.Terrain.Citadel.CitadelCowTail.Make(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(LBAAssembler.Terrain.Citadel.CitadelCowTail.CowBody), out var note);
        Console.WriteLine(note);
        var anims = HqrArchive.Open(Path.Combine(args[1], "ANIM.HQR"));
        Render(body, new List<byte[]> { anims.Read(884), anims.Read(885) }, args[2]);
        return 0;
    }

    // gianttaxi <game folder> <out.png>: the giant taxi (Citadel/CitadelProps.GiantTaxi), its ramps down, half up and up (the car ferry's turns, RACEMOD.CPP
    // FerryRamps: the inner half +90 about z on the +x side, the outer folded -170 back down outside it; the -x side the mirror)
    public static int GiantTaxi(string[] args)
    {
        var body = LBAAssembler.Terrain.Citadel.CitadelProps.BuildGiantTaxi(new byte[96], args[1]);
        Console.WriteLine($"{body.Vertices.Count} points, {body.Faces.Count} polygons");
        // (and as the iso camera sees it, its texture on: Otringal's palette, RESS.HQR 31)
        body.TexturePage = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(6);
        var raw = LBAAssembler.Terrain.IslandMapRenderer.LoadPaletteEntry(args[1], 31);
        HotelPreview.Draw(body, Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray(), Path.ChangeExtension(args[2], null) + "_views.png");
        var a = new LBAAssembler.Characters.CharacterAnim { Generic = 0, Name = "ramps", LoopFrame = 0 };
        foreach (var t in new[] { 0f, 0.5f, 1f })
        {
            var k = new LBAAssembler.Characters.CharacterAnim.Key { Milliseconds = 300, Bones = Enumerable.Range(0, 5).Select(_ => (0, Vector3.Zero)).ToList() };
            k.Bones[1] = (0, new Vector3(0, 0, 90 * t)); k.Bones[2] = (0, new Vector3(0, 0, -170 * t));
            k.Bones[3] = (0, new Vector3(0, 0, -90 * t)); k.Bones[4] = (0, new Vector3(0, 0, 170 * t));
            a.Keys.Add(k);
        }
        Render(body, new List<byte[]> { a.Write(5) }, args[2]);
        return 0;
    }

    // gasship <game folder> <out.png>: De La Fontaine's airship with its car deck (Terrain/GasShip) from four sides in the islands' palette (RESS.HQR 0's),
    // and its ramps down, half up and up as gianttaxi draws the taxi's
    public static int GasShip(string[] args)
    {
        var body = LBAAssembler.Terrain.GasShip.Build(new byte[96], args[1]);
        var world = body.World();
        Console.WriteLine($"{body.Vertices.Count} points, {body.Faces.Count} polygons; x {world.Min(p => p.X):0}..{world.Max(p => p.X):0} y {world.Min(p => p.Y):0}..{world.Max(p => p.Y):0} z {world.Min(p => p.Z):0}..{world.Max(p => p.Z):0}");
        body.Lit = true;
        var raw = LBAAssembler.Terrain.IslandMapRenderer.LoadPaletteEntry(args[1], 31);
        HotelPreview.Draw(body, Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray(), Path.ChangeExtension(args[2], null) + "_views.png", args.Length > 3 ? float.Parse(args[3]) : 0.09f);
        return 0;
    }

    // bowlanims <game folder> <out folder>: the bowlers' own reactions (Terrain/BowlingAnims) drawn, a sheet each -- before they go into a game
    public static int Bowlers(string[] args)
    {
        Directory.CreateDirectory(args[2]);
        foreach (var r in LBAAssembler.Terrain.BowlingAnims.Rigs)
        {
            var body = LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(r.Body), 2);
            var (c, s, m) = LBAAssembler.Terrain.BowlingAnims.Make(r, HqrArchive.Open(Path.Combine(args[1], "ANIM.HQR")).Read(r.Stand));
            Render(body, new List<byte[]> { c.Write(r.Bones), s.Write(r.Bones), m.Write(r.Bones) }, Path.Combine(args[2], $"{r.Entity}.png"));
        }
        return 0;
    }

    // nursepram <game folder> <out.png>: the Franco nurse's pram put into a game folder (a copy: its BODY.HQR, ANIM.HQR and RESS.HQR are
    // changed) -- her body with it, its two animations drawn (standing and rocking it; pushing it), the parked one's entity; and in each
    // keyframe how far her palms are from the bar, and the furthest between two keyframes as the engine blends them
    public static int NursePram(string[] args)
    {
        var log = new List<string>();
        if (!LBAAssembler.Terrain.NursePram.InstallPushed(args[1], 324, log)) { log.ForEach(Console.WriteLine); return 1; }
        log.Add(LBAAssembler.Terrain.NursePram.InstallParked(args[1]).Log);
        log.ForEach(Console.WriteLine);
        var entity = LBAAssembler.Lba2EntityTable.Parse(HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(44)).Entities[324];
        var body = LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(entity.Bodies.First(b => b.Generic == LBAAssembler.Terrain.NursePram.PushBody).Body), 2);
        var anims = HqrArchive.Open(Path.Combine(args[1], "ANIM.HQR"));
        var datas = new[] { LBAAssembler.Terrain.NursePram.AnimRock, LBAAssembler.Terrain.NursePram.AnimPush }.Select(g => anims.Read(entity.Anims.First(a => a.Generic == g).Anim)).ToList();
        Render(body, datas, args[2]);
        foreach (var data in datas)
        {
            var anim = LBAAssembler.Characters.CharacterAnim.Read(data, body.Bones.Count, 0, "");
            double worst = 0; var total = anim.TotalMilliseconds * 2;
            for (var ms = 0; ms < total; ms += 20)
            {
                var pts = LBAAssembler.Lba1.Lba1Pose.World(body, anim.PoseAt(ms).ToArray(), out _);
                var bar = pts[body.Bones[8].Pivot] - new Vector3(0, 184, 560) + new Vector3(0, 695, 322);
                foreach (var hand in new[] { 12, 15 })
                {
                    var palm = Enumerable.Range(body.Bones[hand].Start, body.Bones[hand].Count).Aggregate(Vector3.Zero, (s, i) => s + pts[i]) / body.Bones[hand].Count;
                    var off = palm - bar; off.X = 0;
                    worst = Math.Max(worst, off.Length());
                }
            }
            Console.WriteLine($"{anim.Keys.Count} keyframes, {anim.TotalMilliseconds} ms: her palms at most {worst:0} from the bar");
        }
        return 0;
    }

    public static void Render(LbaBodyStudio.Body body, List<byte[]> datas, string output)
    {
        var anims = datas;
        // (ANIMSHEET_ZOOM=<n>: cells n times as big; ANIMSHEET_YAW / ANIMSHEET_PITCH=<degrees>: the camera round him and above him -- 35, 0
        // by default; ANIMSHEET_GROUND=1: the ground's line, y 0, in each cell)
        static float Env(string name, float or) => float.TryParse(Environment.GetEnvironmentVariable(name), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : or;
        var zoom = Math.Max(1, (int)Env("ANIMSHEET_ZOOM", 1));
        int W = 140 * zoom, H = 180 * zoom; const int Most = 12;
        var pitch = Env("ANIMSHEET_PITCH", 0) * Math.PI / 180;
        var ground = Env("ANIMSHEET_GROUND", 0) != 0;
        var sheet = new byte[W * Most * H * anims.Count * 4];
        int sw = W * Most, sh = H * anims.Count;
        for (var i = 0; i < sheet.Length; i += 4) { sheet[i] = 40; sheet[i + 1] = 40; sheet[i + 2] = 48; sheet[i + 3] = 255; }
        var yaw = Env("ANIMSHEET_YAW", 35) * Math.PI / 180;
        var light = Vector3.Normalize(new Vector3(-0.4f, -0.7f, -0.6f));
        for (var r = 0; r < anims.Count; r++)
        {
            var frames = PalaceTorturers.ReadFrames(anims[r], body.Bones.Count);
            var pick = Enumerable.Range(0, Math.Min(Most, frames.Count)).Select(k => frames.Count <= Most ? k : k * (frames.Count - 1) / (Most - 1)).ToList();
            // (one scale for the row: the body's height at rest)
            var rest = PalaceTorturers.Posed(body, frames[0].Bones).Points;
            var tall = Math.Max(1, rest.Max(p => p.Y) - rest.Min(p => p.Y));
            var scale = (H - 30) / (tall * 1.6f);
            for (var c = 0; c < pick.Count; c++)
            {
                var pts = PalaceTorturers.Posed(body, frames[pick[c]].Bones).Points;
                var proj = pts.Select(p =>
                {
                    var d = p.X * Math.Sin(yaw) + p.Z * Math.Cos(yaw);
                    return (X: (float)(p.X * Math.Cos(yaw) - p.Z * Math.Sin(yaw)), Y: (float)(p.Y * Math.Cos(pitch) + d * Math.Sin(pitch)), D: (float)(d * Math.Cos(pitch) - p.Y * Math.Sin(pitch)));
                }).ToArray();
                var faces = body.Faces.Where(f => f.Points.Length >= 3).Select(f => (F: f, D: f.Points.Average(i => proj[i].D))).OrderByDescending(f => f.D).ToList();
                int ox = c * W + W / 2, oy = r * H + H - 20 * zoom;
                if (ground) for (var x = c * W + 4; x < (c + 1) * W - 4; x++) { var o = (oy * sw + x) * 4; sheet[o] = 90; sheet[o + 1] = 160; sheet[o + 2] = 90; }
                foreach (var (f, _) in faces)
                {
                    var a = pts[f.Points[0]]; var b = pts[f.Points[1]]; var cc = pts[f.Points[2]];
                    var n = Vector3.Cross(b - a, cc - a);
                    var shade = n.LengthSquared() < 1e-6f ? 0.6f : 0.35f + 0.65f * Math.Abs(Vector3.Dot(Vector3.Normalize(n), light));
                    var col = (byte)(60 + 180 * shade);
                    var poly = f.Points.Select(i => (X: ox + proj[i].X * scale, Y: oy - proj[i].Y * scale)).ToArray();
                    Fill(sheet, sw, sh, poly, (byte)(col * ((f.Colour * 37) % 100 + 155) / 255), col, (byte)(col * ((f.Colour * 59) % 100 + 155) / 255), c * W, (c + 1) * W, r * H, (r + 1) * H);
                }
            }
            Console.WriteLine($"row {r}: {frames.Count} keyframes, shown {string.Join(",", pick)}");
        }
        PngWriter.Write(output, sheet, sw, sh);
    }

    private static void Fill(byte[] img, int w, int h, (float X, float Y)[] poly, byte rr, byte gg, byte bb, int x0, int x1, int y0, int y1)
    {
        var minY = Math.Max(y0, (int)Math.Floor(poly.Min(p => p.Y))); var maxY = Math.Min(y1 - 1, (int)Math.Ceiling(poly.Max(p => p.Y)));
        for (var y = minY; y <= maxY; y++)
        {
            var xs = new List<float>();
            for (var i = 0; i < poly.Length; i++)
            {
                var p = poly[i]; var q = poly[(i + 1) % poly.Length];
                if ((p.Y <= y + 0.5f && q.Y > y + 0.5f) || (q.Y <= y + 0.5f && p.Y > y + 0.5f)) xs.Add(p.X + (y + 0.5f - p.Y) / (q.Y - p.Y) * (q.X - p.X));
            }
            xs.Sort();
            for (var k = 0; k + 1 < xs.Count; k += 2)
                for (var x = Math.Max(x0, (int)Math.Ceiling(xs[k])); x <= Math.Min(x1 - 1, (int)Math.Floor(xs[k + 1])); x++)
                { var o = (y * w + x) * 4; img[o] = bb; img[o + 1] = gg; img[o + 2] = rr; img[o + 3] = 255; }
        }
    }
}

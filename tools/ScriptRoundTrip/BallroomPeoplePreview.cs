using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Ballroom;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// The secret ballroom's people (BallroomDancers) for a close look before a build:
//   ballpeople dump <game> <BODY>...                 each body's bones (parent, pivot, points' box) and its polygons' colours bone by bone
//   ballpeople raw <game> <out> <scale> <BODY>...    the game's bodies as they are, from four sides, in the interiors' palette -> <out>/b<BODY>.png
//   ballpeople rig <game> <BODY>...                  what each bone of each body is (BallroomDancers.FindRig)
//   ballpeople couple <game> <out> <scale> <pair> [key...]   a couple (BallroomDancers.Pairs' number) dressed, each posed at its waltz's keys
//                                                    given (none: as they stand), Hold apart facing each other, from four sides ->
//                                                    <out>/pair<n>_k<key>.png; and a sheet of the leader's view of every key
//   ballpeople cast <game> <out> <scale>             everyone dressed as they stand (the couples, the band, the guests) -> <out>/cast_*.png
internal static class BallroomPeoplePreview
{
    public static int Run(string[] args)
    {
        var what = args[1];
        var game = args[2];
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var palette = Palette(game);
        switch (what)
        {
            case "dump":
                foreach (var n in args.Skip(3).Select(int.Parse)) Dump(n, PalaceTorturers.Parts.Read(bodies.Read(n)));
                return 0;
            case "pal":
                for (var r = 0; r < 16; r++)
                    Console.WriteLine($"{r * 16,3}: " + string.Join(" ", Enumerable.Range(r * 16, 16).Select(i => $"{palette[i].R:x2}{palette[i].G:x2}{palette[i].B:x2}")));
                return 0;
            case "polys":
            {
                // ballpeople polys <game> <BODY> <bone>...: each polygon on the bones given (by its first point's bone): its colour, type, its
                // middle and the angle round the body's middle line (0: its front, +z; 90: +x), its heights
                var n = int.Parse(args[3]);
                var p = PalaceTorturers.Parts.Read(bodies.Read(n));
                var w = p.World();
                var want = args.Skip(4).Select(int.Parse).ToHashSet();
                foreach (var (type, records) in p.Blocks)
                {
                    var k = (type & 0x8000) != 0 ? 4 : 3;
                    foreach (var r in records)
                    {
                        var pts = Enumerable.Range(0, k).Select(j => (int)BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(j * 2))).ToArray();
                        if (!want.Contains(p.Points[pts[0]].Bone)) continue;
                        var at = pts.Select(i => w[i]).ToArray();
                        var mid = at.Aggregate(Vector3.Zero, (a, b) => a + b) / k;
                        var deg = MathF.Atan2(mid.X, mid.Z) * 180 / MathF.PI;
                        Console.WriteLine($"  bone {p.Points[pts[0]].Bone,2} c{BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(8)) & 0xFF,3} type 0x{type:X} mid ({mid.X:0},{mid.Y:0},{mid.Z:0}) {deg,5:0} deg  y {at.Min(v => v.Y):0}..{at.Max(v => v.Y):0}");
                    }
                }
                return 0;
            }
            case "points":
            {
                // ballpeople points <game> <BODY> <bone>...: each point on the bones given, as the body stands
                var n = int.Parse(args[3]);
                var p = PalaceTorturers.Parts.Read(bodies.Read(n));
                var w = p.World();
                var want = args.Skip(4).Select(int.Parse).ToHashSet();
                for (var i = 0; i < p.Points.Count; i++)
                    if (want.Contains(p.Points[i].Bone)) Console.WriteLine($"  {i,4} bone {p.Points[i].Bone,2} ({w[i].X:0},{w[i].Y:0},{w[i].Z:0})");
                return 0;
            }
            case "rig":
                foreach (var n in args.Skip(3).Select(int.Parse))
                {
                    try { Console.WriteLine($"BODY {n}: {BallroomDancers.FindRig(PalaceTorturers.Parts.Read(bodies.Read(n)))}"); }
                    catch (InvalidDataException e) { Console.WriteLine($"BODY {n}: {e.Message}"); }
                }
                return 0;
            case "couple":
            {
                var outDir = args[3];
                Directory.CreateDirectory(outDir);
                var scale = float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture);
                var n = int.Parse(args[5]);
                var keys = args.Skip(6).Select(int.Parse).ToList();
                var pair = BallroomDancers.Pairs[n];
                var c = BallroomDancers.MakeCouple(bodies, pair);
                Console.WriteLine($"pair {n}: {pair.Leader.Name} + {pair.Follower.Name}: hold {c.Hold.Hold}, step {c.Hold.Step:0}, down {c.Hold.Down:0} up {c.Hold.Up:0}; joined {c.Hold.Joined}, back {c.Hold.OnBack}, shoulder {c.Hold.OnShoulder}; points {Body.Read(c.Leader, 2).Vertices.Count} / {Body.Read(c.Follower, 2).Vertices.Count}");
                if (keys.Count == 0) keys.Add(-1);
                Hands(bodies, pair, c);
                foreach (var key in keys)
                {
                    var merged = Merge(new[] { (c.Leader, key < 0 ? null : c.LeaderWaltz.Keys[key].Bones, new Vector3(0, 0, -c.Hold.Hold), 0f), (c.Follower, key < 0 ? null : c.FollowerWaltz.Keys[key].Bones, new Vector3(0, 0, c.Hold.Hold), MathF.PI) });
                    var path = Path.Combine(outDir, $"pair{n}_k{key}.png");
                    HotelPreview.Draw(merged, palette, path, scale);
                    Console.WriteLine($"  -> {path}");
                    // (each alone too, posed the same)
                    HotelPreview.Draw(Merge(new[] { (c.Follower, key < 0 ? null : c.FollowerWaltz.Keys[key].Bones, Vector3.Zero, 0f) }), palette, Path.Combine(outDir, $"pair{n}_k{key}_F.png"), scale);
                    HotelPreview.Draw(Merge(new[] { (c.Leader, key < 0 ? null : c.LeaderWaltz.Keys[key].Bones, Vector3.Zero, 0f) }), palette, Path.Combine(outDir, $"pair{n}_k{key}_L.png"), scale);
                }
                return 0;
            }
            case "cast":
            {
                var outDir = args[3];
                Directory.CreateDirectory(outDir);
                var scale = float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture);
                var only = args.Skip(5).ToHashSet();
                var all = new List<(string Name, Func<byte[]> Make)>();
                for (var k = 0; k < BallroomDancers.Pairs.Length; k++)
                {
                    var pair = BallroomDancers.Pairs[k];
                    all.Add(($"d{k}L", () => BallroomDancers.Body(bodies.Read(pair.Leader.Source), pair.Leader)));
                    all.Add(($"d{k}F", () => BallroomDancers.Body(bodies.Read(pair.Follower.Source), pair.Follower)));
                }
                for (var k = 0; k < BallroomDancers.Band.Length; k++)
                {
                    var who = BallroomDancers.Band[k]; var seat = k;
                    all.Add(($"m{k}", () => BallroomDancers.MakeMusician(bodies, who, LBAAssembler.Terrain.Ballroom.BallroomRoom.BandSeats[seat].What).Body));
                }
                for (var k = 0; k < BallroomDancers.Guests.Length; k++)
                {
                    var g = BallroomDancers.Guests[k];
                    all.Add(($"g{k}", () => BallroomDancers.MakeGuest(bodies, g).Body));
                }
                for (var k = 0; k < BallroomDancers.Horns.Length; k++)
                {
                    var who = BallroomDancers.Horns[k]; var seat = k;
                    all.Add(($"h{k}", () => BallroomDancers.MakeMusician(bodies, who, LBAAssembler.Terrain.Ballroom.BallroomRoom.GallerySeats[seat].What).Body));
                }
                foreach (var (name, make) in all)
                {
                    if (only.Count > 0 && !only.Contains(name)) continue;
                    try
                    {
                        var body = Body.Read(make(), 2);
                        var path = Path.Combine(outDir, $"cast_{name}.png");
                        HotelPreview.Draw(body, palette, path, scale);
                        Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Faces.Count} polygons -> {path}");
                    }
                    catch (Exception e) { Console.WriteLine($"{name}: {e.GetType().Name} {e.Message}"); }
                }
                return 0;
            }
            case "pose":
            {
                // ballpeople pose <game> <out> <scale> <m3|g5|h1> [key...]: a musician, guest or gallery horn player posed at its animation's keys
                var outDir = args[3];
                Directory.CreateDirectory(outDir);
                var scale = float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture);
                var name = args[5];
                var keys = args.Skip(6).Select(int.Parse).ToList();
                var n = int.Parse(name[1..]);
                var (body, anim) = name[0] switch
                {
                    'm' => BallroomDancers.MakeMusician(bodies, BallroomDancers.Band[n], LBAAssembler.Terrain.Ballroom.BallroomRoom.BandSeats[n].What),
                    'h' => BallroomDancers.MakeMusician(bodies, BallroomDancers.Horns[n], LBAAssembler.Terrain.Ballroom.BallroomRoom.GallerySeats[n].What),
                    _ => BallroomDancers.MakeGuest(bodies, BallroomDancers.Guests[n]),
                };
                Console.WriteLine($"{name}: {Body.Read(body, 2).Vertices.Count} points, {anim.Keys.Count} keys, {anim.TotalMilliseconds} ms");
                if (keys.Count == 0) keys.Add(0);
                foreach (var key in keys)
                {
                    var path = Path.Combine(outDir, $"pose_{name}_k{key}.png");
                    // (the floor's line drawn in: a flat plate at y 0 under the feet, a seat's top at SeatTop)
                    HotelPreview.Draw(Merge(new[] { (body, (List<(int Type, Vector3 Value)>?)anim.Keys[key].Bones, Vector3.Zero, 0f) }), palette, path, scale);
                    Console.WriteLine($"  -> {path}");
                }
                return 0;
            }
            case "seat":
            {
                // ballpeople seat <game>: each sitter's lowest point of its hips and thighs over its feet' level (the seat's top is SeatTop), its
                // feet's lowest, at its first key
                var who = new List<(string Name, Func<(byte[], LBAAssembler.Characters.CharacterAnim)> Make)>();
                for (var n = 0; n < BallroomDancers.Band.Length; n++)
                {
                    var i = n;
                    if (!LBAAssembler.Terrain.Ballroom.BallroomRoom.Stands(LBAAssembler.Terrain.Ballroom.BallroomRoom.BandSeats[i].What))
                        who.Add(($"m{i} {BallroomDancers.Band[i].Name}", () => BallroomDancers.MakeMusician(bodies, BallroomDancers.Band[i], LBAAssembler.Terrain.Ballroom.BallroomRoom.BandSeats[i].What)));
                }
                for (var n = 0; n < BallroomDancers.Guests.Length; n++)
                {
                    var i = n;
                    if (BallroomDancers.SpotOf(BallroomDancers.Guests[i]).Sitting) who.Add(($"g{i} {BallroomDancers.Guests[i].Who.Name}", () => BallroomDancers.MakeGuest(bodies, BallroomDancers.Guests[i])));
                }
                foreach (var (name, make) in who)
                {
                    var (body, anim) = make();
                    var parts = PalaceTorturers.Parts.Read(body);
                    var src = name[0] == 'm' ? BallroomDancers.Band[int.Parse(name[1..name.IndexOf(' ')])] : BallroomDancers.Guests[int.Parse(name[1..name.IndexOf(' ')])].Who;
                    var rig = BallroomDancers.FindRig(PalaceTorturers.Parts.Read(BallroomDancers.Source(bodies.Read(src.Source), src).Bytes));
                    var k = new BallroomDancers.Skeleton(parts);
                    var s0 = k.Pose(anim.Keys[0].Bones);
                    var seatBones = new HashSet<int> { rig.Hips, rig.LegL[0], rig.LegR[0] };
                    // (only the body's own points: the first ones of each bone, as many as the source had -- the clothes come after)
                    var srcParts = PalaceTorturers.Parts.Read(BallroomDancers.Source(bodies.Read(src.Source), src).Bytes);
                    var low = float.MaxValue; var feet = float.MaxValue;
                    for (var b = 0; b < parts.Bones.Count; b++)
                    {
                        var start = parts.StartOf(b);
                        for (var j = 0; j < Math.Min(parts.Bones[b].Count, srcParts.Bones[b].Count); j++)
                        {
                            var v = k.PointAt(s0, start + j);
                            if (seatBones.Contains(b)) low = MathF.Min(low, v.Y);
                            if (b == rig.LegL[^1] || b == rig.LegR[^1] || (rig.LegL[2] < 0 && b == rig.LegL[1])) feet = MathF.Min(feet, v.Y);
                        }
                    }
                    Console.WriteLine($"{name}: seat at {low:0} (SeatTop {LBAAssembler.Terrain.Ballroom.BallroomRoom.SeatTop}), feet {feet:0}");
                }
                return 0;
            }
            case "raw":
            {
                var outDir = args[3];
                Directory.CreateDirectory(outDir);
                var scale = float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture);
                foreach (var n in args.Skip(5).Select(int.Parse))
                {
                    var body = Body.Read(bodies.Read(n), 2);
                    var path = Path.Combine(outDir, $"b{n}.png");
                    HotelPreview.Draw(body, palette, path, scale);
                    var w = body.World();
                    var ls = (body.LightScale ?? Array.Empty<float>()).OrderBy(v => v).ToArray();
                    if (ls.Length > 0) Console.Write($"light share {ls[0]:0.00}..{ls[ls.Length / 2]:0.00}..{ls[^1]:0.00}; colours {string.Join(",", body.Faces.Select(f => f.Colour).Distinct().OrderBy(c => c))}; ");
                    Console.WriteLine($"b{n}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Bones.Count} bones; x {w.Min(v => v.X):0}..{w.Max(v => v.X):0} y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0} z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0}");
                }
                return 0;
            }
        }
        Console.WriteLine("ballpeople dump|raw ...");
        return 1;
    }

    // How near the couple's hands come to where they belong at each keyframe (couple's places, units): his left and her right hand (the
    // joined hands, or both pairs held between them), his right hand to her body's nearest point, her left to his
    private static void Hands(HqrArchive bodies, BallroomDancers.Pair pair, (byte[] Leader, byte[] Follower, LBAAssembler.Characters.CharacterAnim LeaderWaltz, LBAAssembler.Characters.CharacterAnim FollowerWaltz, BallroomDancers.CoupleHold Hold) c)
    {
        var lp = PalaceTorturers.Parts.Read(c.Leader); var fp = PalaceTorturers.Parts.Read(c.Follower);
        var lr = BallroomDancers.FindRig(PalaceTorturers.Parts.Read(BallroomDancers.Source(bodies.Read(pair.Leader.Source), pair.Leader).Bytes));
        var fr = BallroomDancers.FindRig(PalaceTorturers.Parts.Read(BallroomDancers.Source(bodies.Read(pair.Follower.Source), pair.Follower).Bytes));
        var lk = new BallroomDancers.Skeleton(lp); var fk = new BallroomDancers.Skeleton(fp);
        var h = c.Hold.Hold;
        Vector3 L(Vector3 v) => v + new Vector3(0, 0, -h);
        Vector3 F(Vector3 v) => new Vector3(-v.X, v.Y, -v.Z) + new Vector3(0, 0, h);
        for (var key = 0; key < c.LeaderWaltz.Keys.Count; key++)
        {
            var ls = lk.Pose(c.LeaderWaltz.Keys[key].Bones); var fs = fk.Pose(c.FollowerWaltz.Keys[key].Bones);
            Vector3 Hand(BallroomDancers.Skeleton k, BallroomDancers.Skeleton.Posed s, int[] arm) => arm.Length == 3 && arm[1] >= 0 ? k.Place(s, BallroomDancers.GripBone(arm), BallroomDancers.Grip(k, arm)) : new Vector3(float.NaN);
            var lL = L(Hand(lk, ls, lr.ArmL)); var lR = L(Hand(lk, ls, lr.ArmR));
            var fL = F(Hand(fk, fs, fr.ArmL)); var fR = F(Hand(fk, fs, fr.ArmR));
            var lAll = lk.All(ls).Select(L).ToArray(); var fAll = fk.All(fs).Select(F).ToArray();
            bool Arm(int bone, BallroomDancers.Rig r) => r.ArmL.Contains(bone) || r.ArmR.Contains(bone);
            float Near(Vector3 v, Vector3[] all, PalaceTorturers.Parts p, BallroomDancers.Rig r) => Enumerable.Range(0, all.Length).Where(i => !Arm(p.Points[i].Bone, r)).Select(i => Vector3.Distance(all[i], v)).DefaultIfEmpty(-1).Min();
            // (the deepest any of his points goes into her: the nearest of hers to each, by z -- a rough look: his points in front of her front)
            Console.WriteLine($"  k{key}: joined {Vector3.Distance(lL, fR):0} (his L {lL.X:0},{lL.Y:0},{lL.Z:0} her R {fR.X:0},{fR.Y:0},{fR.Z:0}); " +
                (pair.Hold == BallroomDancers.Hold.Closed ? $"his R to her {Near(lR, fAll, fp, fr):0}; her L to him {Near(fL, lAll, lp, lr):0}" : $"other {Vector3.Distance(lR, fL):0}"));
        }
    }

    // Bodies posed (each its keyframe's bones, or as it stands) and placed (turned by beta about y, moved to `at`), as one still body
    internal static Body Merge(IEnumerable<(byte[] Bytes, List<(int Type, Vector3 Value)>? Pose, Vector3 At, float Beta)> parts)
    {
        var m = new Body { Game = 2, Lit = true };
        var scales = new List<float>();
        foreach (var (bytes, pose, at, beta) in parts)
        {
            var b = Body.Read(bytes, 2);
            var k = new BallroomDancers.Skeleton(PalaceTorturers.Parts.Read(bytes));
            var pts = pose is null ? k.Rest : k.All(k.Pose(pose));
            float c = MathF.Cos(beta), s = MathF.Sin(beta);
            var first = m.Vertices.Count;
            m.Vertices.AddRange(pts.Select(v => new Vector3(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s) + at));
            m.Faces.AddRange(b.Faces.Select(f => f with { Points = f.Points.Select(i => i + first).ToArray(), PointNormals = null, Texture = null }));
            m.Spheres.AddRange(b.Spheres.Select(x => x with { Point = x.Point + first }));
            m.Lines.AddRange(b.Lines.Select(x => x with { A = x.A + first, B = x.B + first }));
            scales.AddRange(b.LightScale ?? Enumerable.Repeat(1f, b.Vertices.Count).ToArray());
        }
        m.LightScale = scales.ToArray();
        m.Bones.Add(new Bone(0, m.Vertices.Count, 0, -1, new byte[38]));
        return m;
    }

    // The interiors' palette (RESS.HQR 42), as the ballroom's props' preview takes it
    internal static (byte R, byte G, byte B)[] Palette(string game)
    {
        var raw = IslandMapRenderer.LoadPaletteEntry(game, 42);
        var six = raw.Take(768).Max() <= 63;
        return Enumerable.Range(0, 256).Select(i => ((byte)(raw[i * 3] * (six ? 4 : 1)), (byte)(raw[i * 3 + 1] * (six ? 4 : 1)), (byte)(raw[i * 3 + 2] * (six ? 4 : 1)))).ToArray();
    }

    private static void Dump(int n, PalaceTorturers.Parts p)
    {
        var w = p.World();
        Console.WriteLine($"==== BODY {n}: {p.Points.Count} points, {p.Bones.Count} bones, {p.Blocks.Sum(b => b.Records.Count)} polygons, {p.SphereCount} spheres, {p.LineCount} lines; height {w.Max(v => v.Y):0}");
        var polys = new List<(int[] Pts, int Colour, int Type)>();
        foreach (var (type, records) in p.Blocks)
        {
            var k = (type & 0x8000) != 0 ? 4 : 3;
            foreach (var r in records) polys.Add((Enumerable.Range(0, k).Select(j => (int)BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(j * 2))).ToArray(), BinaryPrimitives.ReadUInt16LittleEndian(r.AsSpan(8)), type));
        }
        string F(Vector3 v) => $"({v.X:0},{v.Y:0},{v.Z:0})";
        for (var b = 0; b < p.Bones.Count; b++)
        {
            var pts = Enumerable.Range(p.StartOf(b), p.Bones[b].Count).Select(i => w[i]).ToList();
            var box = pts.Count == 0 ? "" : $"x {pts.Min(v => v.X):0}..{pts.Max(v => v.X):0} y {pts.Min(v => v.Y):0}..{pts.Max(v => v.Y):0} z {pts.Min(v => v.Z):0}..{pts.Max(v => v.Z):0}";
            var mine = polys.Where(q => p.Points[q.Pts[0]].Bone == b).ToList();
            var cols = string.Join(" ", mine.GroupBy(q => q.Colour & 0xFF).OrderBy(g => g.Key).Select(g =>
            {
                var ys = g.Select(q => q.Pts.Average(i => w[i].Y)).ToList();
                return $"c{g.Key}x{g.Count()}@{ys.Min():0}-{ys.Max():0}";
            }));
            Console.WriteLine($"  bone {b,2} parent {p.Bones[b].Parent,2} pivot {F(w[p.Bones[b].Pivot])} {pts.Count,3} pts {box}  {cols}");
        }
        for (var r = 0; r + 8 <= p.Spheres.Length; r += 8)
        {
            var c = BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 2));
            var at = BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 4));
            var size = BinaryPrimitives.ReadUInt16LittleEndian(p.Spheres.AsSpan(r + 6));
            Console.WriteLine($"  sphere bone {p.Points[at].Bone} colour {c & 0xFF} at {F(w[at])} r {size}");
        }
        Console.WriteLine($"  polygon types {string.Join(",", p.Blocks.Select(bk => $"0x{bk.Type:X}x{bk.Records.Count}"))}");
    }
}

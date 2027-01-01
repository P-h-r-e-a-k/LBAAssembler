using System.Buffers.Binary;
using System.Numerics;
using LBAAssembler;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.Citadel;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// duvetpreview <game folder> <out folder> [measure]: Twinsen in his bed's animations (entity 0's Asleep, SitUp, GetUp: ANIM.HQR 33-35, and
// HouseDuvet's reversed ones) posed at the bed's spot with the duvet over him (HouseDuvet's body, its flap turned by the fold= the
// animation's time stands for), drawn as the game's iso camera draws them -- each keyframe its own picture <out>/<anim>_<frame>.png.
// `measure`: only the posed body's extent, each keyframe's, from his place; `install` <folder> install: HouseDuvet's install, its keys. The duvet trial, the user 2026-12-11: "let's do Twinsen in
// bed under the duvet, and Twinsen getting out of bed, and Twinsen getting into bed under the duvet, we'll evaluate how it looks".
// For the duvet's modelling (2026-12-12): `fit` prints HouseDuvet.Over laid over him anew; `check` the body's size, how far over him its
// top lies and the polygons whose facing the engine would take wrongly.
// The pictures' options: fold=<0..1> the flap's turn whatever the keyframe, scale=<n>, beta=<turn> (another side), only=<anim>_<frame>
// (several), tag=<added to the file's name>, alone (no Twinsen), after (the duvet over him wherever they meet, as the software
// renderer draws it while it covers him).
internal static class DuvetPreview
{
    public static int Run(string[] args)
    {
        var game = args[1];
        // (`install`: HouseDuvet's install into the folder -- a scratch copy -- its log and the race file's keys)
        if (args.Skip(2).Contains("install"))
        {
            foreach (var line in HouseDuvet.Install(game)) Console.WriteLine(line);
            Console.Write(HouseDuvet.Keys(game));
            return 0;
        }
        // (`reinstall <entity>`: the bodies built anew onto the entity a built folder's scenes already place -- a scratch copy, for
        // looking at a change of the model in the game without building the folder again)
        if (args.Length > 3 && args[2] == "reinstall")
        {
            var entity = int.Parse(args[3]);
            string bodyPath = Path.Combine(game, "BODY.HQR"), ressPath = Path.Combine(game, "RESS.HQR");
            var head = Body.Read(HqrArchive.Open(bodyPath).Read(30), 2, allowStatic: true).Header;
            var table = HqrArchive.Open(ressPath).Read(44);
            // (`his`, `hers`: the couple's duvet's side -- the entity its own)
            var own = args.Contains("his") ? HouseDuvet.CornerOwn(false) : args.Contains("hers") ? HouseDuvet.CornerOwn(true) : HouseDuvet.Own;
            foreach (var (generic, name, build, box) in own)
            {
                var at = HqrArchive.CountEntries(bodyPath);
                File.WriteAllBytes(bodyPath, HqrWriter.AppendEntry(File.ReadAllBytes(bodyPath), HqrWriter.StoredEntry(build(head).Write())));
                table = CitadelProps.WithBodyBox(table, entity, generic, at, box!);
                Console.WriteLine($"{name}: BODY.HQR {at}, entity {entity}'s body {generic}");
            }
            HqrWriter.ReplaceInFile(ressPath, 44, table);
            // (and his two animations of the duvet's, made anew in their places in ANIM.HQR)
            var animPath = Path.Combine(game, "ANIM.HQR");
            var heroAnims = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == 0).Anims;
            var sitUp = HouseDuvet.SitUpAnim(HqrArchive.Open(animPath).Read(HouseDuvet.SitUpAnimEntry), HqrArchive.Open(bodyPath).Read(0), head);
            var held = HouseDuvet.SitUpAnim(HqrArchive.Open(animPath).Read(HouseDuvet.SitUpAnimEntry), HqrArchive.Open(bodyPath).Read(0), head, null, false);
            foreach (var (generic, bytes) in new[] { (HouseDuvet.BedSitUp, sitUp), (HouseDuvet.BedLieDown, HouseDuvet.LieDownAnim(held)) })
            {
                if (heroAnims.Where(x => x.Generic == generic).Select(x => (int?)x.Anim).FirstOrDefault() is not { } at) { Console.WriteLine($"animation {generic}: not in this folder"); continue; }
                File.WriteAllBytes(animPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(animPath), at, HqrWriter.StoredEntry(bytes)));
                Console.WriteLine($"animation {generic}: ANIM.HQR {at}");
            }
            Console.Write(HouseDuvet.Keys(game));
            return 0;
        }
        Directory.CreateDirectory(args[2]);
        if (args.Skip(3).Contains("corner")) return Corner(args);
        if (args.Skip(3).Contains("couple")) return Couple(args);
        var measure = args.Skip(3).Contains("measure") || args.Skip(3).Contains("profile");
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var him = bodies.Read(0);
        var palette = BallroomPeoplePreview.Palette(game);
        var header = Body.Read(bodies.Read(30), 2, allowStatic: true).Header;
        // (the duvet's bodies, a stage each, and the duvet at a phase: its stage's body, its strips turned -- RACEMOD.CPP pull=)
        var stages = new byte[HouseDuvet.Stages][];
        // (bed=hotel|suite: the Imperial Hotel's duvets, HouseDuvet.Hotel.cs -- fitted, checked and drawn as the house's)
        HouseDuvet.Shape? bedShape = args.Skip(3).Where(a => a.StartsWith("bed=")).Select(a => a[4..]).FirstOrDefault() switch { "hotel" => HouseDuvet.HotelShape, "suite" => HouseDuvet.SuiteShape, _ => null };
        (Body Body, Vector3[] World) DuvetAt(float phase, Vector3 at)
        {
            var k = Math.Clamp((int)MathF.Floor(phase), 0, HouseDuvet.Stages - 1);
            var st = HouseDuvet.StageList[k];
            var part = Math.Clamp(phase - k, 0, 1);
            return Posed(stages[k] ??= (bedShape is null ? HouseDuvet.Build(header, HouseDuvet.Over, st) : HouseDuvet.Build(header, bedShape, st)).Write(), Turn(Enumerable.Range(0, 3).Select(b => st.From[b] + (st.To[b] - st.From[b]) * part).ToArray()), 0, at);
        }
        var report = new List<string>();
        var fitting = args.Skip(3).Contains("fit");
        var sets = new List<(string Name, byte[] Anim)> { ("asleep", anims.Read(33)), ("situp", anims.Read(34)), ("getup", anims.Read(35)), ("sitdown", HouseDuvet.Reversed(anims.Read(35))) };
        if (!fitting)
        {
            var wake = HouseDuvet.SitUpAnim(anims.Read(HouseDuvet.SitUpAnimEntry), him, header, report);
            sets.Add(("wake", wake));
            sets.Add(("night", HouseDuvet.LieDownAnim(HouseDuvet.SitUpAnim(anims.Read(HouseDuvet.SitUpAnimEntry), him, header, null, false))));
        }
        if (args.Skip(3).Contains("hands")) { foreach (var line in report) Console.WriteLine(line); return 0; }
        if (args.Skip(3).Contains("bones"))
        {
            var parts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts.Read(him);
            for (var i = 0; i < 16; i++) { try { var q = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts.Read(bodies.Read(i)); Console.WriteLine($"BODY.HQR {i}: {q.Bones.Count} bones, {q.Points.Count} points, height {q.World().Max(v => v.Y):0}"); } catch (Exception e) { Console.WriteLine($"BODY.HQR {i}: {e.Message}"); } }
            Console.WriteLine($"body 0: {parts.Bones.Count} bones, parents {string.Join(",", parts.Bones.Select(b => b.Parent))}");
            {
                var rest = parts.World();
                var at0 = 0;
                for (var b = 0; b < parts.Bones.Count; b++)
                {
                    var (parent, pivot, count, _) = parts.Bones[b];
                    var pts = rest.Skip(at0).Take(count).ToList();
                    Console.WriteLine($"  bone {b}: parent {parent}, pivot ({rest[pivot].X:0},{rest[pivot].Y:0},{rest[pivot].Z:0}), {count} points x {pts.Min(v => v.X):0}..{pts.Max(v => v.X):0} y {pts.Min(v => v.Y):0}..{pts.Max(v => v.Y):0} z {pts.Min(v => v.Z):0}..{pts.Max(v => v.Z):0}");
                    at0 += count;
                }
                var su = sets[1].Anim;
                int sb = BinaryPrimitives.ReadUInt16LittleEndian(su.AsSpan(2));
                foreach (var f in new[] { 7, 8, 11 })
                    Console.WriteLine($"situp frame {f}: " + string.Join(" ", Enumerable.Range(0, sb).Select(b => { var r = 8 + f * (8 + sb * 8) + 8 + b * 8; return $"[{b}:{BinaryPrimitives.ReadInt16LittleEndian(su.AsSpan(r))} {BinaryPrimitives.ReadInt16LittleEndian(su.AsSpan(r + 2))},{BinaryPrimitives.ReadInt16LittleEndian(su.AsSpan(r + 4))},{BinaryPrimitives.ReadInt16LittleEndian(su.AsSpan(r + 6))}]"; })));
            }
            foreach (var (name, anim) in sets.Take(3))
            {
                int bn = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
                Console.WriteLine($"{name} frame 0: " + string.Join(" ", Enumerable.Range(0, bn).Select(b => { var r = 16 + b * 8; return $"[{b}:{BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(r))} {BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(r + 2))},{BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(r + 4))},{BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(r + 6))}]"; })));
            }
            return 0;
        }
        // (`fit`: his half's top's heights laid over him; `check`: how far over him the duvet's top lies)
        if (args.Skip(3).Contains("fit") || args.Skip(3).Contains("check"))
        {
            var lying = new List<Vector3>();
            foreach (var (name, anim, f) in new[] { ("asleep", sets[0].Anim, 0), ("asleep", sets[0].Anim, 1), ("asleep", sets[0].Anim, 2), ("asleep", sets[0].Anim, 3), ("asleep", sets[0].Anim, 4), ("situp", sets[1].Anim, 0) })
                lying.AddRange(Samples(Posed(him, anim, f, new Vector3(HouseDuvet.Bed.X - HouseDuvet.Place.X, HouseDuvet.Bed.Y - HouseDuvet.Place.Y, HouseDuvet.Bed.Z - HouseDuvet.Place.Z))));
            // (a polygon whose first three points face the camera when the whole of it doesn't, or the other way: the engine would draw
            // one it should leave, or leave a hole -- over him, at each quarter of the turn, thrown back)
            // (each stage's size, against the limit)
            if (args.Skip(3).Contains("check") && bedShape is not null)
                foreach (var (generic, _, build, _) in HouseDuvet.OwnOf(bedShape))
                {
                    var body = build(header);
                    Console.WriteLine($"body {generic}: {body.Vertices.Count} points, {body.Faces.Count} polygons of {body.Limit}");
                }
            if (args.Skip(3).Contains("check"))
                for (var q = 0; q <= 4; q++)
                {
                    var turned = DuvetAt(HouseDuvet.Stages * q / 4f, Vector3.Zero);
                    var cam = bedShape?.Bed.Camera ?? new Vector3(1, 0.8f, 1);
                    var wrong = turned.Body.Faces.Select(f => f.Points.Select(k => turned.World[k]).ToArray())
                        .Where(p => Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), cam) * Vector3.Dot(LBAAssembler.Terrain.Palace.PalaceTorturers.Newell(p), cam) < 0).ToList();
                    Console.WriteLine($"drawn back {q}/4: {wrong.Count} polygons whose first three points face the other way than the whole" + string.Concat(wrong.Take(4).Select(p => "\n   " + string.Join(" ", p.Select(v => $"({v.X:0},{v.Y:0},{v.Z:0})")))));
                }
            if (args.Skip(3).Contains("fit")) Fit(lying, header, bedShape);
            else
            {
                Check(lying, DuvetAt(0, Vector3.Zero));
                // (and were it still over him as he stirs before sitting up -- sitting up's keyframes 1 to 6, his arm stretched: not fitted)
                Console.WriteLine("stirring (sitting up's keyframes 1-6), if the duvet were still over him:");
                Check(Enumerable.Range(1, 6).SelectMany(f => Samples(Posed(him, sets[1].Anim, f, new Vector3(HouseDuvet.Bed.X - HouseDuvet.Place.X, HouseDuvet.Bed.Y - HouseDuvet.Place.Y, HouseDuvet.Bed.Z - HouseDuvet.Place.Z)))).ToList(), DuvetAt(0, Vector3.Zero), brief: true);
            }
            return 0;
        }
        // (fold=<0..1>: the flap's turn whatever the keyframe; scale=<pixels a cell>; beta=<turn>: seen from another side; only=<anim>_<frame>)
        float? foldArg = args.Skip(3).Where(a => a.StartsWith("fold=")).Select(a => (float?)float.Parse(a[5..], System.Globalization.CultureInfo.InvariantCulture)).FirstOrDefault();
        var zoom = args.Skip(3).Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..], System.Globalization.CultureInfo.InvariantCulture)).DefaultIfEmpty(3).First();
        var beta = args.Skip(3).Where(a => a.StartsWith("beta=")).Select(a => int.Parse(a[5..])).DefaultIfEmpty(0).First();
        var only = args.Skip(3).Where(a => a.StartsWith("only=")).Select(a => a[5..]).ToHashSet();
        var tag = args.Skip(3).Where(a => a.StartsWith("tag=")).Select(a => a[4..]).FirstOrDefault() ?? "";
        var alone = args.Skip(3).Contains("alone");
        var after = args.Skip(3).Contains("after");
        foreach (var (name, anim) in sets)
        {
            int frames = BinaryPrimitives.ReadUInt16LittleEndian(anim), bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
            var size = 8 + bones * 8;
            // (an animation played backwards starts where its original ended: the steps carry him back to the bed)
            var step = -Enumerable.Range(0, frames).Aggregate(Vector3.Zero, (s, f) => s + new Vector3(BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(8 + f * size + 2)), BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(8 + f * size + 4)), BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(8 + f * size + 6))));
            if (!name.EndsWith("down")) step = Vector3.Zero;
            for (var f = 0; f < frames; f++)
            {
                var at = 8 + f * size;
                // (the root's step into this keyframe: the actor carried by it, turned by his heading -- here 0)
                step += new Vector3(BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 2)), BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 4)), BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(at + 6)));
                var place = new Vector3(HouseDuvet.Bed.X, HouseDuvet.Bed.Y, HouseDuvet.Bed.Z) + step;
                var his = Posed(him, anim, f, place);
                var w = his.World;
                Console.WriteLine($"{name} {f}: t {BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(at))} step ({step.X:0},{step.Y:0},{step.Z:0}) x {w.Min(v => v.X):0}..{w.Max(v => v.X):0} y {w.Min(v => v.Y):0}..{w.Max(v => v.Y):0} z {w.Min(v => v.Z):0}..{w.Max(v => v.Z):0}");
                if (args.Skip(3).Contains("profile") && name is "asleep")
                    for (var z0 = 1200; z0 < 2800; z0 += 100)
                    {
                        var sl = w.Where(v => v.Z >= z0 && v.Z < z0 + 100).ToList();
                        if (sl.Count > 0) Console.WriteLine($"   z {z0}: x {sl.Min(v => v.X):0}..{sl.Max(v => v.X):0} y {sl.Min(v => v.Y):0}..{sl.Max(v => v.Y):0}");
                    }
                if (measure) continue;
                if (only.Count > 0 && !only.Contains($"{name}_{f}")) continue;
                // (the duvet as it is at this keyframe: its phase his animation's keyframe's; over him asleep, thrown back else)
                var open = name switch { "asleep" => 0f, "wake" => HouseDuvet.SitUpPhases[f], "night" => HouseDuvet.LieDownPhases[f], _ => HouseDuvet.Stages };
                var phase = foldArg is { } fa ? fa * HouseDuvet.Stages : open;
                var laid = DuvetAt(phase, new Vector3(HouseDuvet.Place.X, HouseDuvet.Place.Y, HouseDuvet.Place.Z));
                // (drawn about the duvet's place, so another beta turns the bed where it stands)
                var about = new Vector3(HouseDuvet.Place.X, HouseDuvet.Place.Y, HouseDuvet.Place.Z);
                his = (his.Body, his.World.Select(v => v - about).ToArray());
                laid = (laid.Body, laid.World.Select(v => v - about).ToArray());
                // (`after`: as the software renderer draws them while the duvet isn't thrown all the way back -- the duvet after him, over
                // him wherever the two meet on the screen (RACEMOD.CPP cover=): he is moved away along the camera's line, behind all of it)
                // -- but his arms, while they reach over it: drawn again over it)
                if (after)
                {
                    var over = HouseDuvet.StageList[Math.Clamp((int)MathF.Floor(phase), 0, HouseDuvet.Stages - 1)].ArmsOver && name is "wake" or "night";
                    var hisBones = his.Body.Bones;
                    his = (his.Body, his.World.Select((v, i) =>
                    {
                        var bone = hisBones.FindIndex(b => i >= b.Start && i < b.Start + b.Count);
                        return v + new Vector3(1, 0.8f, 1) * (over && (HouseDuvet.ArmBones >> bone & 1) != 0 ? 4000 : -4000);
                    }).ToArray());
                }
                var all = alone ? Merge(laid) : Merge(his, laid);
                HotelPreview.Draw(all, palette, Path.Combine(args[2], $"{name}_{f}{tag}.png"), zoom * 24f / 512, new[] { beta });
            }
        }
        return 0;
    }

    // `corner`: the couple's duvet in one piece (HouseDuvet.Corner.cs): corner_<his phase>_<her phase>_<his in><her in>.png -- the two
    // sides at phases his=<0..14> her=<0..14> (several: his=0,7,14), hisin=0|1 herin=0|1 whether each is in the bed (in it: asleep at
    // phase 0, else sitting up as their animation has them at that phase), `bare` without the sleepers, `stats` every body's size
    private static int Corner(string[] args)
    {
        var game = args[1];
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var header = Body.Read(bodies.Read(30), 2, allowStatic: true).Header;
        if (args.Skip(3).Contains("stats"))
        {
            foreach (var hers in new[] { false, true })
                foreach (var (generic, name, build, _) in HouseDuvet.CornerOwn(hers))
                {
                    var b = build(header);
                    Console.WriteLine($"{generic,3} {name}: {b.Vertices.Count} points, {b.Faces.Count} polygons, bones {string.Join("/", b.Bones.Select(q => q.Count))}, {b.Write().Length} bytes");
                }
            return 0;
        }
        // (`pops`: how far a stage's end is from the next one's start -- each body's points turned by its stage's turns (CornerTurns,
        // about the pivot's upright as pull= turns them), then every point that is in both bodies, by its place on the quilt: the
        // furthest apart, a side and a case; the last stage's end against the body left turned back. Told apart: the points the
        // crease takes up during the stage (lying over the bed as it starts, turned over as the next starts), and the rest)
        if (args.Skip(3).Contains("pops"))
        {
            var cases = new (string Name, bool Hers, Func<int, HouseDuvet.CornerBody> Of)[]
            {
                ("his side, she out of the bed", false, k => new(false, k, k >= HouseDuvet.Stages ? (0, 0) : HouseDuvet.CornerKept(k), false)),
                ("his side, she in the bed", false, k => new(false, k, k >= HouseDuvet.Stages ? (0, 0) : HouseDuvet.CornerKept(k), true)),
                ("her side, she in the bed", true, k => new(true, k, k >= HouseDuvet.Stages ? (0, 0) : (1, 1), k < HouseDuvet.Stages)),
            };
            foreach (var (name, hers, of) in cases)
            {
                var pivot = new Vector3(HouseDuvet.CornerPivot.X, 0, HouseDuvet.CornerPivot.Y);
                int edge = hers ? HouseDuvet.AcrossX.Length - 1 : 0;
                float dir = hers ? 1 : -1, outer = MathF.Abs(HouseDuvet.AcrossX[edge] - pivot.X);
                static Vector3 About(Vector3 v, Vector3 c, float a) { float s = MathF.Sin(a), co = MathF.Cos(a); var d = v - c; return c + new Vector3(d.X * co + d.Z * s, d.Y, -d.X * s + d.Z * co); }
                foreach (var way in new[] { 1, -1 })
                {
                    float worstTaken = 0, worstRest = 0; int atTaken = -1, atRest = -1, both = 0;
                    var perStage = new List<string>();
                    float[] byBone = new float[4], upBone = new float[4];
                    for (var k = 0; k < HouseDuvet.Stages; k++)
                    {
                        var from = new List<(Vector3 On, bool Over, int Bone, Vector3 At)>();
                        var to = new List<(Vector3 On, bool Over, int Bone, Vector3 At)>();
                        HouseDuvet.BuildCorner(header, of(k), from);
                        HouseDuvet.BuildCorner(header, of(k + 1), to);
                        var turns = HouseDuvet.CornerTurns(hers, k).Select(t => way * t * MathF.Tau / 4096).ToArray();
                        var slide = new Vector3(HouseDuvet.AcrossX[edge] - dir * 1500, 0, pivot.Z + outer * MathF.Tan(HouseDuvet.CreaseAt(k) * MathF.PI / 180));
                        Vector3 End((Vector3 On, bool Over, int Bone, Vector3 At) q) => q.Bone switch { 1 => About(q.At, pivot, turns[0]), 2 => About(q.At, pivot, turns[0] + turns[1]), 3 => About(q.At, slide, turns[2]), _ => q.At };
                        static (int, int, int) Key(Vector3 v) => ((int)MathF.Round(v.X * 10), (int)MathF.Round(v.Y * 10), (int)MathF.Round(v.Z * 10));
                        var ends = from.GroupBy(q => Key(q.On)).ToDictionary(g => g.Key, g => g.ToList());
                        float taken = 0, rest = 0;
                        foreach (var q in to)
                        {
                            if (!ends.TryGetValue(Key(q.On), out var had)) continue;
                            both++;
                            var same = had.Where(h => h.Over == q.Over).ToList();
                            var near = (same.Count > 0 ? same : had).MinBy(h => Vector3.Distance(End(h), q.At));
                            var d = Vector3.Distance(End(near), q.At);
                            if (d > byBone[near.Bone]) { byBone[near.Bone] = d; upBone[near.Bone] = MathF.Abs(End(near).Y - q.At.Y); }
                            if (same.Count == 0 && q.Over) taken = MathF.Max(taken, d); else rest = MathF.Max(rest, d);
                        }
                        if (taken > worstTaken) { worstTaken = taken; atTaken = k; }
                        if (rest > worstRest) { worstRest = rest; atRest = k; }
                        perStage.Add(FormattableString.Invariant($"{k}>{(k + 1 < HouseDuvet.Stages ? (k + 1).ToString() : "left")}: {rest:0.0}/{taken:0.0}"));
                    }
                    Console.WriteLine(FormattableString.Invariant($"{name}, turns {(way > 0 ? "as given" : "the other way")}: the furthest a point jumps {worstRest:0.0} (stage {atRest}); of those the crease takes up during the stage {worstTaken:0.0} (stage {atTaken}); {both} points compared"));
                    Console.WriteLine("   " + string.Join("  ", perStage));
                    Console.WriteLine(FormattableString.Invariant($"   by the bone a point is on as its stage ends (0 still, 1 the roll, 2 the corner, 3 the side by the crease), and how much of it is height: {string.Join("  ", Enumerable.Range(0, 4).Select(i => FormattableString.Invariant($"{i}: {byBone[i]:0.0} ({upBone[i]:0.0})")))}"));
                }
            }
            return 0;
        }
        var him = bodies.Read(0);
        var (asleep, sitUp, her) = HouseDuvet.ZoeSources(game);
        var place = new Vector3(HouseDuvet.Place.X, HouseDuvet.Place.Y, HouseDuvet.Place.Z);
        var hisBed = new Vector3(HouseDuvet.Bed.X, HouseDuvet.Bed.Y, HouseDuvet.Bed.Z) - place;
        var herBed = new Vector3(HouseDuvet.ZoeBed.X, HouseDuvet.ZoeBed.Y, HouseDuvet.ZoeBed.Z) - place;
        var palette = BallroomPeoplePreview.Palette(game);
        var zoom = args.Skip(3).Where(a => a.StartsWith("scale=")).Select(a => float.Parse(a[6..], System.Globalization.CultureInfo.InvariantCulture)).DefaultIfEmpty(3).First();
        float[] Phases(string key) => args.Skip(3).Where(a => a.StartsWith(key + "=")).SelectMany(a => a[(key.Length + 1)..].Split(',')).Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).DefaultIfEmpty(0).ToArray();
        bool hisIn = Phases("hisin")[0] != 0, herIn = Phases("herin")[0] != 0, bare = args.Skip(3).Contains("bare");
        var report = new List<string>();
        var hisUp = HouseDuvet.CornerAnim(anims.Read(HouseDuvet.SitUpAnimEntry), him, header, false, !args.Skip(3).Contains("held"), herIn, report);
        var herUp = HouseDuvet.CornerAnim(sitUp, her, header, true, !args.Skip(3).Contains("held"), true, report);
        if (args.Skip(3).Contains("hands")) report.ForEach(Console.WriteLine);
        var hisAsleep = anims.Read(HouseDuvet.AsleepAnimEntry);
        (Body Body, Vector3[] World) Side(bool hers, float phase, int hisStage)
        {
            var ownIn = hers ? herIn : hisIn;
            var stage = !ownIn && phase <= 0 ? -1 : !ownIn && phase >= HouseDuvet.Stages ? HouseDuvet.Stages : Math.Clamp((int)MathF.Floor(phase), 0, HouseDuvet.Stages - 1);
            var hisKept = hers ? (herIn ? (1f, 1f) : HouseDuvet.CornerKept(hisStage)) : HouseDuvet.CornerKept(stage >= HouseDuvet.Stages ? -1 : stage);
            var bytes = HouseDuvet.BuildCorner(header, new HouseDuvet.CornerBody(hers, stage, hisKept, herIn)).Write();
            var part = stage < 0 || stage >= HouseDuvet.Stages ? 0 : Math.Clamp(phase - stage, 0, 1);
            var turns = stage < 0 || stage >= HouseDuvet.Stages ? new[] { 0, 0, 0 } : HouseDuvet.CornerTurns(hers, stage);
            var a = new byte[8 + 8 + 4 * 8];
            BinaryPrimitives.WriteUInt16LittleEndian(a, 1);
            BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), 4);
            for (var b = 0; b < 3; b++) BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(8 + 8 + (b + 1) * 8 + 2 + 2 * HouseDuvet.CornerAxis), (short)MathF.Round(turns[b] * part));
            return Posed(bytes, a, 0, Vector3.Zero);
        }
        var cam = new Vector3(1, 0.8f, 1);
        foreach (var hp in Phases("his"))
            foreach (var zp in Phases("her"))
            {
                // (his stage as her side out of the bed has it: the bed made's -- none of his shape -- with him out of it)
                var hisStage = !hisIn ? -1 : Math.Clamp((int)MathF.Floor(hp), 0, HouseDuvet.Stages - 1);
                var parts = new List<(Body Body, Vector3[] World)>();
                void Sleeper(byte[] body, byte[] lying, byte[] up, float phase, Vector3 bed, int over)
                {
                    var p = phase <= 0 ? Posed(body, lying, 0, bed) : Posed(body, up, Math.Min(1 + (int)MathF.Round(phase), BinaryPrimitives.ReadUInt16LittleEndian(up) - 1), bed);
                    // (what of them is drawn again over their side: moved toward the camera, in front of it)
                    if (phase > 0 && HouseDuvet.CornerSat((MathF.Floor(Math.Min(phase, HouseDuvet.Stages - 1)) + 0.5f) / HouseDuvet.Stages) > 0.3f)
                        p = (p.Body, p.World.Select((v, i) => (over >> p.Body.Bones.FindIndex(b => i >= b.Start && i < b.Start + b.Count) & 1) != 0 ? v + cam * 3000 : v).ToArray());
                    parts.Add(p);
                }
                if (hisIn && !bare) Sleeper(him, hisAsleep, hisUp, hp, hisBed, HouseDuvet.HisOverBones);
                else parts.Add((new Body { Game = 2 }, Array.Empty<Vector3>()));
                parts.Add(Side(false, hp, hisStage));
                if (herIn && !bare) Sleeper(her, asleep, herUp, zp, herBed, HouseDuvet.ZoeArmBones);
                else parts.Add((new Body { Game = 2 }, Array.Empty<Vector3>()));
                parts.Add(Side(true, zp, hisStage));
                if (!args.Skip(3).Contains("round")) for (var k = 0; k < parts.Count; k++) parts[k] = (parts[k].Body, parts[k].World.Select(v => v + cam * (k - parts.Count) * 3000).ToArray());
                HotelPreview.Draw(Merge(parts.ToArray()), palette, Path.Combine(args[2], FormattableString.Invariant($"corner_{hp:00.00}_{zp:00.00}_{(hisIn ? 1 : 0)}{(herIn ? 1 : 0)}.png")), zoom * 24f / 512, args.Skip(3).Contains("round") ? new[] { 0, 1024, 2048, 3072 } : new[] { 0 });
            }
        return 0;
    }

    // `couple`: Twinsen and Zoe in the bed together (HouseDuvet.Couple.cs). Whether the whole duvet's bodies and the couple's two sides'
    // are still the folder's (built as their entities have them); each one's place lying; `joints` a body's bones, `profile` how high
    // one lies along the bed, `fit` the top laid over the two of them (CoupleOver's rows). The pictures: `corner`
    private static int Couple(string[] args)
    {
        var game = args[1];
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        var anims = HqrArchive.Open(Path.Combine(game, "ANIM.HQR"));
        var header = Body.Read(bodies.Read(30), 2, allowStatic: true).Header;
        var table = HqrArchive.Open(Path.Combine(game, "RESS.HQR")).Read(44);
        var entity = HouseDuvet.Entity(game);
        if (entity >= 0)
        {
            var have = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == entity).Bodies.ToDictionary(b => b.Generic, b => b.Body);
            var differ = HouseDuvet.Own.Where(o => !have.TryGetValue(o.Item1, out var at) || !bodies.Read(at).AsSpan().SequenceEqual(o.Item3(header).Write())).Select(o => o.Item1).ToList();
            Console.WriteLine($"the whole duvet (entity {entity}): {(differ.Count == 0 ? "every body as the folder's" : "bodies not the folder's: " + string.Join(", ", differ))}");
        }
        else Console.WriteLine("the whole duvet: not in this folder as built now");
        // (and the couple's duvet's sides, each its entity's bodies as the folder has them)
        foreach (var (name, hers, of) in new[] { ("his side", false, HouseDuvet.HisEntity(game, true)), ("her side", true, HouseDuvet.HerEntity(game, true)) })
        {
            if (of < 0) { Console.WriteLine($"{name}: not in this folder"); continue; }
            var have = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == of).Bodies.ToDictionary(b => b.Generic, b => b.Body);
            var differ = HouseDuvet.CornerOwn(hers).Where(o => !have.TryGetValue(o.Item1, out var at) || !bodies.Read(at).AsSpan().SequenceEqual(o.Item3(header).Write())).Select(o => o.Item1).ToList();
            Console.WriteLine($"{name} (entity {of}): {(differ.Count == 0 ? "every body as the folder's" : "bodies not the folder's: " + string.Join(", ", differ))}");
        }
        var him = bodies.Read(0);
        var (asleep, sitUp, her) = HouseDuvet.ZoeSources(game);
        var place = new Vector3(HouseDuvet.Place.X, HouseDuvet.Place.Y, HouseDuvet.Place.Z);
        var hisBed = new Vector3(HouseDuvet.Bed.X, HouseDuvet.Bed.Y, HouseDuvet.Bed.Z);
        var herBed = new Vector3(HouseDuvet.ZoeBed.X, HouseDuvet.ZoeBed.Y, HouseDuvet.ZoeBed.Z);
        void Extent(string name, (Body Body, Vector3[] World) p) => Console.WriteLine($"{name}: x {p.World.Min(v => v.X):0}..{p.World.Max(v => v.X):0} y {p.World.Min(v => v.Y):0}..{p.World.Max(v => v.Y):0} z {p.World.Min(v => v.Z):0}..{p.World.Max(v => v.Z):0}");
        var hisAsleep = anims.Read(HouseDuvet.AsleepAnimEntry);
        Extent("him asleep", Posed(him, hisAsleep, 0, hisBed));
        Extent("her asleep", Posed(her, asleep, 0, herBed));
        if (args.Skip(3).Contains("joints"))
        {
            var who = args.Skip(3).Contains("his") ? him : her;
            var hp = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts.Read(who);
            var posedHer = CitadelHoverboard.Pose(hp, hp.World(), who == him ? hisAsleep : asleep, 0);
            var restW = hp.World();
            var starts = new int[hp.Bones.Count];
            for (var b = 1; b < starts.Length; b++) starts[b] = starts[b - 1] + hp.Bones[b - 1].Count;
            for (var b = 0; b < hp.Bones.Count; b++)
            {
                var vs = Enumerable.Range(starts[b], hp.Bones[b].Count).Select(i => restW[i]).ToList();
                var ext = vs.Count == 0 ? "" : $" x {vs.Min(v => v.X):0}..{vs.Max(v => v.X):0} y {vs.Min(v => v.Y):0}..{vs.Max(v => v.Y):0} z {vs.Min(v => v.Z):0}..{vs.Max(v => v.Z):0}";
                Console.WriteLine($"  rest bone {b} (parent {hp.Bones[b].Parent}, {hp.Bones[b].Count} points): pivot ({restW[hp.Bones[b].Pivot].X:0},{restW[hp.Bones[b].Pivot].Y:0},{restW[hp.Bones[b].Pivot].Z:0}){ext}");
            }
            for (var b = 0; b < hp.Bones.Count; b++)
            {
                var c = Enumerable.Range(starts[b], hp.Bones[b].Count).Aggregate(Vector3.Zero, (a, i) => a + posedHer[i]) / Math.Max(1, hp.Bones[b].Count);
                var pv = posedHer[hp.Bones[b].Pivot];
                Console.WriteLine($"  her bone {b}: pivot ({pv.X:0},{pv.Y:0},{pv.Z:0}) middle ({c.X:0},{c.Y:0},{c.Z:0})");
            }
        }
        Console.WriteLine($"his half: x {HouseDuvet.AcrossX[0] + place.X:0}..{HouseDuvet.AcrossX[HouseDuvet.SeamLine] + place.X:0}; hers: ..{HouseDuvet.AcrossX[^1] + place.X:0}");
        var lying = new List<Vector3>();
        for (var f = 0; f < BinaryPrimitives.ReadUInt16LittleEndian(asleep); f++) lying.AddRange(Samples(Posed(her, asleep, f, herBed - place)));
        lying.AddRange(Samples(Posed(her, sitUp, 0, herBed - place)));
        if (args.Skip(3).Contains("profile"))
        {
            // (`his`: his, lying; `sat`: sitting up -- the sit-up's last keyframe, hers or his)
            var sitAnim = anims.Read(HouseDuvet.SitUpAnimEntry);
            var whose = args.Skip(3).Contains("his");
            if (args.Skip(3).Contains("sat"))
                lying = Samples(whose ? Posed(him, sitAnim, BinaryPrimitives.ReadUInt16LittleEndian(sitAnim) - 1, hisBed - place) : Posed(her, sitUp, BinaryPrimitives.ReadUInt16LittleEndian(sitUp) - 1, herBed - place)).ToList();
            else if (whose) lying = Samples(Posed(him, hisAsleep, 0, hisBed - place)).ToList();
            var x00 = whose ? HouseDuvet.AcrossX[9] : HouseDuvet.AcrossX[HouseDuvet.SeamLine - 1];
            for (var z0 = -800; z0 < 700; z0 += 100)
            {
                var sl = lying.Where(v => v.Z >= z0 && v.Z < z0 + 100).ToList();
                if (sl.Count == 0) continue;
                var cols = Enumerable.Range(0, 8).Select(c => { var x0 = x00 + c * 45; var q = sl.Where(v => v.X >= x0 && v.X < x0 + 45).ToList(); return q.Count == 0 ? "  -" : $"{q.Max(v => v.Y),4:0}"; });
                Console.WriteLine($"   z {z0 + place.Z:0}: x {sl.Min(v => v.X) + place.X:0}..{sl.Max(v => v.X) + place.X:0} top {sl.Max(v => v.Y):0} | {string.Join(" ", cols)}");
            }
            return 0;
        }
        // (`fit`: the whole duvet's top laid over the two of them -- its lines east of his east hand only (HouseDuvet.CoupleFrom on), the
        // rest as Over has them, its east edge free to rise over her side: printed as CoupleOver's rows)
        if (args.Skip(3).Contains("fit"))
        {
            for (var f = 0; f < BinaryPrimitives.ReadUInt16LittleEndian(hisAsleep); f++) lying.AddRange(Samples(Posed(him, hisAsleep, f, hisBed - place)));
            lying.AddRange(Samples(Posed(him, anims.Read(HouseDuvet.SitUpAnimEntry), 0, hisBed - place)));
            Fit(lying, header, null, HouseDuvet.CoupleFrom);
            return 0;
        }
        // (the two under the duvet, in pictures: `corner`)
        Console.WriteLine("pictures: duvetpreview <game> <folder> corner his=<phases> her=<phases> hisin=0|1 herin=0|1 hands");
        return 0;
    }

    // a body posed by an animation's keyframe as the engine poses it (CitadelHoverboard.Pose), moved to `at`
    private static (Body Body, Vector3[] World) Posed(byte[] bytes, byte[] anim, int frame, Vector3 at)
    {
        var parts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts.Read(bytes);
        var posed = CitadelHoverboard.Pose(parts, parts.World(), anim, frame);
        return (Body.Read(bytes, 2), posed.Select(v => v + at).ToArray());
    }
    // the duvet's one keyframe: its three strips turned (degrees, each from the bed), each bone's turn from the one before it, as
    // RACEMOD.CPP pull= turns them
    private static byte[] Turn(float[] turn)
    {
        var a = new byte[8 + 8 + 4 * 8];
        BinaryPrimitives.WriteUInt16LittleEndian(a, 1);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), 4);
        for (var b = 0; b < 3; b++)
            BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(8 + 8 + (b + 1) * 8 + 2 + 2 * HouseDuvet.FoldAxis), (short)MathF.Round((turn[b] - (b > 0 ? turn[b - 1] : 0)) * 4096 / 360));
        return a;
    }
    // posed bodies as one still body (as BallroomPeoplePreview.Merge)
    private static Body Merge(params (Body Body, Vector3[] World)[] parts)
    {
        var m = new Body { Game = 2, Lit = true };
        var scales = new List<float>();
        foreach (var (b, world) in parts)
        {
            var first = m.Vertices.Count;
            m.Vertices.AddRange(world);
            m.Faces.AddRange(b.Faces.Select(f => f with { Points = f.Points.Select(i => i + first).ToArray(), PointNormals = null, Texture = null }));
            m.Spheres.AddRange(b.Spheres.Select(x => x with { Point = x.Point + first }));
            m.Lines.AddRange(b.Lines.Select(x => x with { A = x.A + first, B = x.B + first }));
            scales.AddRange(b.LightScale ?? Enumerable.Repeat(1f, b.Vertices.Count).ToArray());
        }
        m.LightScale = scales.ToArray();
        m.Bones.Add(new Bone(0, m.Vertices.Count, 0, -1, new byte[38]));
        return m;
    }
    // Points all over a posed body: its polygons' corners and points across each (a sixth of a side apart), its spheres' tops
    private static List<Vector3> Samples((Body Body, Vector3[] World) posed)
    {
        var at = new List<Vector3>();
        foreach (var f in posed.Body.Faces)
            for (var t = 1; t + 1 < f.Points.Length; t++)
            {
                Vector3 a = posed.World[f.Points[0]], b = posed.World[f.Points[t]], c = posed.World[f.Points[t + 1]];
                const int n = 6;
                for (var i = 0; i <= n; i++)
                    for (var j = 0; i + j <= n; j++)
                        at.Add(a + (b - a) * i / n + (c - a) * j / n);
            }
        foreach (var s in posed.Body.Spheres)
            for (var k = 0; k < 9; k++)
                at.Add(posed.World[s.Point] + (k == 0 ? new Vector3(0, s.Radius, 0) : new Vector3(MathF.Cos(k * MathF.Tau / 8), 1, MathF.Sin(k * MathF.Tau / 8)) * s.Radius * 0.707f));
        return at;
    }
    // a triangle's height at (x, z), if it is over or under it
    private static float? HeightAt(Vector3 a, Vector3 b, Vector3 c, float x, float z, out (float A, float B, float C) w)
    {
        w = default;
        var d = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
        if (MathF.Abs(d) < 1e-4f) return null;
        var wa = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / d;
        var wb = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / d;
        var wc = 1 - wa - wb;
        if (wa < -1e-3f || wb < -1e-3f || wc < -1e-3f) return null;
        w = (wa, wb, wc);
        return wa * a.Y + wb * b.Y + wc * c.Y;
    }
    // `fit`: HouseDuvet.Over made anew. The duvet is built with each of the table's numbers changed in turn, to learn which of its
    // points each one moves and by how much; then every point of him lying (asleep, stirring, lain down) under a polygon of his half's
    // top -- under either way a square is cut in two -- holds that polygon HouseDuvet.OverMargin over it. From high over all of him the
    // numbers are let down a little at a time, as far as what they hold up lets them, none more than a slope's worth under the ones
    // beside it; then smoothed -- each drawn toward those beside it -- and raised again wherever that let the top down onto him, a few
    // times over: a soft shape over him, not his own. The hinge's line stays where the west half's top is. Printed as the table's rows.
    // (`couple`: the lines from that one to the east edge fitted -- the east edge's too -- the rest as Over has them; printed as those
    // lines' rows)
    private static void Fit(List<Vector3> lying, byte[] header, HouseDuvet.Shape? shape = null, int couple = 0)
    {
        float[] xs = shape?.Bed.AcrossX ?? HouseDuvet.AcrossX, zs = shape?.Bed.RowZ ?? HouseDuvet.RowZ;
        const float High = 400;
        float[][] Table(float v) => zs.Select(_ => xs.Select(_ => v).ToArray()).ToArray();
        (Body Body, Vector3[] World) Laid(float[][] t) => Posed((shape is null ? HouseDuvet.Build(header, t) : HouseDuvet.Build(header, shape with { Over = t })).Write(), Turn(new float[3]), 0, Vector3.Zero);
        var high = Laid(Table(High));
        // (each number's points: how much of its change each takes)
        var takes = high.World.Select(_ => new List<(int Node, float Share)>()).ToArray();
        for (var j = 0; j < zs.Length; j++)
            for (var i = 0; i < xs.Length; i++)
            {
                var t = Table(High);
                t[j][i] += 100;
                var moved = Laid(t).World;
                for (var v = 0; v < moved.Length; v++)
                    if (MathF.Abs(moved[v].Y - high.World[v].Y) > 0.5f) takes[v].Add((j * xs.Length + i, (moved[v].Y - high.World[v].Y) / 100));
            }
        var used = takes.SelectMany(t => t.Select(q => q.Node)).ToHashSet();
        bool Free(int node) => couple > 0 ? used.Contains(node) && node % xs.Length >= couple : used.Contains(node) && node % xs.Length != (shape?.From ?? 0);
        var h = Enumerable.Range(0, xs.Length * zs.Length).Select(n => Free(n) ? High : couple > 0 ? HouseDuvet.Over[n / xs.Length][n % xs.Length] : HouseDuvet.Base).ToArray();
        // (what holds the top up: a point of him under a triangle of it -- the numbers' shares of the top's height there, the rest of it)
        var holds = new List<((int Node, float Share)[] Of, float Else, float Need)>();
        var beside = new Dictionary<int, HashSet<int>>();
        foreach (var f in high.Body.Faces)
        {
            var p = f.Points.Select(k => high.World[k]).ToArray();
            if (LBAAssembler.Terrain.Palace.PalaceTorturers.Newell(p).Y <= 0 || f.Points.All(k => takes[k].Count == 0)) continue;
            var nodes = f.Points.SelectMany(k => takes[k].Select(q => q.Node)).Distinct().ToArray();
            var tris = p.Length == 4 ? new[] { (0, 1, 2), (0, 2, 3), (1, 2, 3), (1, 3, 0) } : new[] { (0, 1, 2) };
            float x0 = p.Min(v => v.X), x1 = p.Max(v => v.X), z0 = p.Min(v => v.Z), z1 = p.Max(v => v.Z);
            foreach (var s in lying)
            {
                if (s.X < x0 || s.X > x1 || s.Z < z0 || s.Z > z1) continue;
                foreach (var (a, b, c) in tris)
                {
                    if (HeightAt(p[a], p[b], p[c], s.X, s.Z, out var w) is not { } top) continue;
                    var of = new[] { (a, w.A), (b, w.B), (c, w.C) }.SelectMany(q => takes[f.Points[q.Item1]].Select(t => (t.Node, Share: t.Share * q.Item2))).GroupBy(q => q.Node).Select(g => (g.Key, g.Sum(q => q.Share))).ToArray();
                    // (the top there with every number High: less each number's share of it, the rest)
                    holds.Add((of, top - of.Sum(q => q.Item2) * High, s.Y + HouseDuvet.OverMargin));
                }
            }
        }
        Console.WriteLine($"// {holds.Count} holds; {used.Count} numbers used; the highest of him {lying.Max(v => v.Y):0}");
        float Top(((int Node, float Share)[] Of, float Else, float Need) hold) => hold.Else + hold.Of.Sum(q => q.Share * h[q.Node]);
        (float X, float Z) At(int node) => (xs[node % xs.Length], zs[node / xs.Length]);
        // (the numbers beside a number: those whose points stand within a tuft's raised square's width or so of its own)
        foreach (var a in used)
            beside[a] = used.Where(b => b != a && MathF.Sqrt(Dist2(a, b)) <= Near).ToHashSet();
        float Dist2(int a, int b) => (At(a).X - At(b).X) * (At(a).X - At(b).X) + (At(a).Z - At(b).Z) * (At(a).Z - At(b).Z);
        var mine = holds.SelectMany(hold => hold.Of.Select(q => (q.Node, q.Share, hold))).ToLookup(q => q.Node);
        const float Fall = 1.1f;
        for (var pass = 0; pass < 300; pass++)
        {
            var moved = 0f;
            for (var n = 0; n < h.Length; n++)
            {
                if (!Free(n)) continue;
                var least = HouseDuvet.Base;
                foreach (var (_, share, hold) in mine[n])
                    if (share >= 0.02f) least = MathF.Max(least, h[n] + (hold.Need - Top(hold)) / share);
                if (beside.TryGetValue(n, out var near))
                    foreach (var o in near)
                        least = MathF.Max(least, h[o] - Fall * MathF.Sqrt(Dist2(o, n)));
                var to = MathF.Max(MathF.Min(h[n], least), h[n] - 4);
                moved += h[n] - to;
                h[n] = to;
            }
            if (moved < 0.5f) break;
        }
        void Raise()
        {
            for (var pass = 0; pass < 400; pass++)
            {
                var worst = 0f;
                foreach (var hold in holds)
                {
                    var gap = Top(hold) - hold.Need;
                    if (gap >= 0) continue;
                    var free = hold.Of.Where(q => Free(q.Node)).Sum(q => q.Share);
                    if (free < 0.05f) continue;
                    worst = MathF.Max(worst, -gap);
                    foreach (var q in hold.Of) if (Free(q.Node)) h[q.Node] -= gap * 0.7f / free;
                }
                if (worst < 0.2f) break;
            }
        }
        Raise();
        for (var round = 0; round < SmoothRounds; round++)
        {
            var was = h.ToArray();
            for (var n = 0; n < h.Length; n++)
                if (Free(n) && beside.TryGetValue(n, out var near))
                {
                    // (the east edge's drawn down toward the quilt's own thickness too: a shoulder falling to the bed's edge, not a wall)
                    // (and, fitting the couple's, the foot: a top rounding off past her feet)
                    var edge = n % xs.Length == (shape?.To ?? xs.Length - 1) || couple > 0 && n / xs.Length == zs.Length - 1;
                    var toward = edge ? 0.5f * near.Average(o => was[o]) + 0.5f * HouseDuvet.Base : near.Average(o => was[o]);
                    h[n] = MathF.Max(HouseDuvet.Base, 0.5f * was[n] + 0.5f * toward);
                }
            Raise();
        }
        Console.WriteLine($"// the least over him {holds.Min(hold => Top(hold) - hold.Need) + HouseDuvet.OverMargin:0.0}");
        int colFrom = couple > 0 ? couple : shape?.From ?? 0, colTo = shape?.To ?? xs.Length - 1;
        string Num(float v) => MathF.Abs(v - HouseDuvet.Base) < 0.01f ? "Base" : MathF.Ceiling(v).ToString("0");
        for (var j = 0; j < zs.Length; j++) Console.WriteLine("        new float[] { " + string.Join(", ", Enumerable.Range(colFrom, colTo - colFrom + 1).Select(i => shape is null && couple == 0 ? MathF.Ceiling(h[j * xs.Length + i]).ToString("0") : Num(h[j * xs.Length + i]))) + " },");
    }
    private const int SmoothRounds = 30;
    private const float Near = 125;
    // `check`: every point of him lying under the duvet's top (its polygons facing up, laid over him): how far under, the least; where
    // any is over it
    private static void Check(List<Vector3> lying, (Body Body, Vector3[] World) duvet, bool brief = false)
    {
        var tris = new List<(Vector3 A, Vector3 B, Vector3 C, int Face)>();
        for (var k = 0; k < duvet.Body.Faces.Count; k++)
        {
            var p = duvet.Body.Faces[k].Points.Select(i => duvet.World[i]).ToArray();
            if (LBAAssembler.Terrain.Palace.PalaceTorturers.Newell(p).Y <= 0) continue;
            tris.Add((p[0], p[1], p[2], k));
            if (p.Length == 4) { tris.Add((p[0], p[2], p[3], k)); tris.Add((p[1], p[2], p[3], k)); tris.Add((p[1], p[3], p[0], k)); }
        }
        var bones = duvet.Body.Bones;
        if (!brief) Console.WriteLine($"the duvet: {duvet.Body.Vertices.Count} points ({string.Join(" + ", bones.Select(b => b.Count))} a bone), {duvet.Body.Faces.Count} polygons ({string.Join(" + ", bones.Select(b => duvet.Body.Faces.Count(f => f.Points.All(i => i >= b.Start && i < b.Start + b.Count))))} a bone)");
        if (!brief) Console.WriteLine($"   x {duvet.World.Min(v => v.X):0}..{duvet.World.Max(v => v.X):0} y {duvet.World.Min(v => v.Y):0}..{duvet.World.Max(v => v.Y):0} z {duvet.World.Min(v => v.Z):0}..{duvet.World.Max(v => v.Z):0} from its place");
        var gaps = new List<(float Gap, Vector3 At)>();
        foreach (var v in lying)
        {
            // (the top over a point: the highest polygon over it -- a square's two ways of cutting, the lower)
            var byFace = new Dictionary<int, float>();
            foreach (var t in tris)
                if (HeightAt(t.A, t.B, t.C, v.X, v.Z, out _) is { } y) byFace[t.Face] = byFace.TryGetValue(t.Face, out var was) ? MathF.Min(was, y) : y;
            if (byFace.Count > 0) gaps.Add((byFace.Values.Max() - v.Y, v));
        }
        Console.WriteLine($"{gaps.Count} points of him under it (of {lying.Count}); the least gap {gaps.Min(g => g.Gap):0.0}; over it: {gaps.Count(g => g.Gap < 0)}");
        foreach (var g in gaps.OrderBy(g => g.Gap).Take(8)) Console.WriteLine($"   gap {g.Gap:0.0} at x {g.At.X:0} y {g.At.Y:0} z {g.At.Z:0}");
        for (var z0 = -500; z0 < 520 && !brief; z0 += 100)
        {
            var sl = gaps.Where(g => g.At.Z >= z0 && g.At.Z < z0 + 100).ToList();
            if (sl.Count > 0) Console.WriteLine($"   z {z0}..{z0 + 100}: least gap {sl.Min(g => g.Gap):0}, him up to {sl.Max(g => g.At.Y):0}");
        }
    }
}

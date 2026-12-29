using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LbaBodyStudio;
using PalaceParts = LBAAssembler.Terrain.Palace.PalaceTorturers.Parts;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen's hands on his duvet (the user, 2026-12-14: "we also need to make sure that the duvet is visibly pulled into position and
// doesn't just magically fold and unfold"): entity 0's two animations that move it, made here from his sitting up (ANIM.HQR 34).
//   BedSitUp, waking: lying, he takes the duvet's edge at his chest in both hands (its phase 0), sits up drawing it up and over, and
// leaning forward lays it down toward his feet (phase Stages) -- a keyframe a stage, each hand put where the edge is by then -- lets
// go, sits back on his hands as sitting up ends, and stays so (its loop). Played in sitting up's place.
//   BedLieDown, the night: the same backwards, from sitting -- he leans forward to the edge, takes it, lies back drawing it up over
// himself to his chest, and puts his hands down by his sides.
// The engine takes the duvet's phase from the keyframes he is between (RACEMOD.CPP pull_anim=: SitUpPhases, LieDownPhases).
internal static partial class HouseDuvet
{
    // entity 0's waking animation with the duvet (sitting up, the duvet thrown back by hand)
    public const int BedSitUp = 677;
    // Out of bed, the last of it: the game's own leap (ANIM.HQR 35) ends with him in the air by the bed's side, and he was put on the
    // floor from there, in one frame (the user, 2026-12-29, of the beds: "fully animate everything"). Now he comes down: LandMs to the
    // floor, the game's own landing's bent knees (ANIM.HQR 10), and up out of them. Down to where his scripts have him stand (OutOfBed)
    public const int LandByBed = 693;
    private const int LandMs = 220, LandingAnimEntry = 10;
    public static readonly (int X, int Y, int Z) OutOfBed = (4352, 2048, 2518);
    // (the leap's steps, keyframes 7 and 8: from where he lies to where it leaves him)
    private static readonly (int X, int Y, int Z) Leapt = (-1250, 55, 518);
    private static byte[] LandAnim(byte[] landing)
    {
        var o = landing.ToArray();
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(o), bones = BinaryPrimitives.ReadUInt16LittleEndian(o.AsSpan(2)), size = 8 + bones * 8;
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(4), (ushort)(frames - 1));
        for (var f = 0; f < frames; f++) BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(8 + f * size), (ushort)(f == 0 ? LandMs : 160 + 40 * f));
        BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(8 + 2), (short)(OutOfBed.X - Bed.X - Leapt.X));
        BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(8 + 4), (short)(OutOfBed.Y - Bed.Y - Leapt.Y));
        BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(8 + 6), (short)(OutOfBed.Z - Bed.Z - Leapt.Z));
        return o;
    }
    // ... and with the couple's duvet, his side's corner turned back and drawn up by one hand (HouseDuvet.Corner.cs): waking; lying down
    // on his own, Zoe not in the bed yet; lying down beside her
    public const int CornerSitUp = 683, CornerLieDown = 684, CornerLieDownBeside = 685;
    // his arms' bones (his body's 4 and 5, 6 and 7: an arm and its forearm and hand), as the engine's mask of a body's groups
    public const int ArmBones = 1 << 4 | 1 << 5 | 1 << 6 | 1 << 7;
    private static readonly int[][] Arms = { new[] { 4, 5 }, new[] { 6, 7 } };
    private const int Pelvis = 2, Chest = 3, Head = 14;
    // (sitting up's keyframes: 0 lying, 11 sitting, 12-14 sitting on)
    private const int Lying = 0, Sitting = 11;
    // The waking animation's keyframes: lying; the edge taken (phase 0); a keyframe a stage (phases 1 to Stages); let go; sitting;
    // sitting on (sitting up's 12-14)
    private const int Grip = 1, LetGo = Grip + Stages + 1, Sat = LetGo + 1, SitUpFrames = Sat + 4;
    internal static float[] SitUpPhases => Enumerable.Range(0, SitUpFrames).Select(f => (float)Math.Clamp(f - Grip, 0, Stages)).ToArray();
    // (the night's: the waking one's keyframes from sitting back to lying)
    internal static float[] LieDownPhases => Enumerable.Repeat((float)Stages, 1 + LeanFrames).Concat(SitUpPhases.Take(Sat + 1).Reverse().Skip(3)).ToArray();
    // (his lean from sitting to where the edge lies at his feet, in so many keyframes: slow off, slow to it. It was two, 0.8 s, and Zoe
    // was seen to drop onto the bed with them -- the user, 2026-12-29: "it looks like Zoe drops into the bed for a few frames")
    private const int LeanFrames = 10, LeanMs = 130;
    // (how long each keyframe takes to reach, ms: taking the edge; each stage -- slow as the edge leaves his chest, quickest over
    // the top, slow as it is laid down; letting go; sitting back)
    private const int GripMs = 520, LetGoMs = 380, SatMs = 420;
    private static int StageMs(int k) { var u = (k + 0.5f) / Stages; return (int)MathF.Round(165 - 75 * MathF.Sin(u * MathF.PI)); }
    // How far up he has sat by a phase (0 lying, 1 as sitting up leaves him): up while the edge rises. And he leans forward of
    // that (his chest's turn, 4,096 a turn) as far as his hands need to keep the edge -- his shoulders no further from it than
    // Reach of his arms' length -- as he lays it down toward his feet; no further than LeanMost
    private static float SatUp(float u) { var t = Math.Clamp(u / 0.5f, 0, 1); return t * t * (3 - 2 * t); }
    private const float Reach = 0.95f, LeanMost = 1500, LeanStep = 20;
    // (a hand's place by the edge: this far past it, this far over it; this far either side of his middle)
    private const float HandPast = 10, HandOver = 14, HandsApart = 118;
    // Waking he throws it: his hands keep the edge up and over to this phase -- sat up, his arms out before him, the head end
    // past upright over his knees -- and let it go; it falls the rest of the way to the foot as he sits back (held to the end he
    // would bow to his shins to lay it down). At night he does lean that far, to take it from where it lies
    private const int ThrowAt = 10;

    // A keyframe's bones: each its type and three numbers
    private static short[] Record(byte[] anim, int frame)
    {
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2));
        var r = new short[bones * 4];
        for (var k = 0; k < r.Length; k++) r[k] = BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(8 + frame * (8 + bones * 8) + 8 + k * 2));
        return r;
    }
    private static byte[] OneFrame(short[] record)
    {
        var a = new byte[16 + record.Length * 2];
        BinaryPrimitives.WriteUInt16LittleEndian(a, 1);
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(2), (ushort)(record.Length / 4));
        BinaryPrimitives.WriteUInt16LittleEndian(a.AsSpan(8), 100);
        for (var k = 0; k < record.Length; k++) BinaryPrimitives.WriteInt16LittleEndian(a.AsSpan(16 + k * 2), record[k]);
        return a;
    }
    private static int Wrapped(int a) => ((a % 4096) + 4096 + 2048) % 4096 - 2048;
    // (between two keyframes' bones: a turn the short way round, a move straight)
    private static short[] Between(short[] a, short[] b, float t)
    {
        var r = (short[])a.Clone();
        for (var bone = 0; bone < a.Length / 4; bone++)
        {
            var turn = (a[bone * 4] & 1) == 0 && (b[bone * 4] & 1) == 0;
            if (t >= 0.5f) r[bone * 4] = b[bone * 4];
            for (var k = 1; k < 4; k++)
            {
                int from = a[bone * 4 + k], to = b[bone * 4 + k];
                r[bone * 4 + k] = turn ? (short)((int)MathF.Round(from + Wrapped(to - from) * t) & 0xFFF) : (short)MathF.Round(from + (to - from) * t);
            }
        }
        return r;
    }

    // The duvet's edge at a phase where a hand holds it: `x` across (from the duvet's place), the stage's body as its strips are
    // turned -- at a stage's end and the next one's start the two bodies' edges, between them
    internal static Vector3 EdgeAt(byte[] header, float phase, float x, Dictionary<int, (PalaceParts Parts, Vector3[] Still)>? cache = null, Shape? shape = null)
    {
        cache ??= new();
        Vector3 Of(int stage, float part)
        {
            var st = StageList[stage];
            if (!cache.TryGetValue(stage, out var b)) { var p = PalaceParts.Read(Build(header, shape ?? Whole, st).Write()); cache[stage] = b = (p, p.World()); }
            var turn = Enumerable.Range(0, 3).Select(k => st.From[k] + (st.To[k] - st.From[k]) * part).ToArray();
            // (the head edge's points: the last strip's, on the edge's line; the two nearest across, the higher of each pair)
            var start = b.Parts.Bones.Take(HeadTufts).Sum(q => q.Count);
            var edge = Enumerable.Range(start, b.Parts.Bones[HeadTufts].Count).Where(i => MathF.Abs(b.Still[i].Z - RowZ[0]) < 2.5f).Select(i => b.Still[i]).ToList();
            var near = edge.GroupBy(v => MathF.Round(v.X)).Select(g => g.OrderByDescending(v => v.Y).First()).OrderBy(v => MathF.Abs(v.X - x)).Take(2).ToArray();
            var w = MathF.Abs(near[1].X - near[0].X) < 1 ? 0 : Math.Clamp((x - near[0].X) / (near[1].X - near[0].X), 0, 1);
            var rest = Vector3.Lerp(near[0], near[1], w);
            Vector3 at = Turned(HeadTufts, rest, turn), inward = Turned(HeadTufts, rest + new Vector3(0, 0, 40), turn);
            return at + Vector3.Normalize(at - inward) * HandPast + new Vector3(0, HandOver, 0);
        }
        var k = (int)MathF.Floor(phase);
        if (phase - k > 1e-3f) return Of(Math.Min(k, Stages - 1), phase - k);
        if (k <= 0) return Of(0, 0);
        if (k >= Stages) return Of(Stages - 1, 1);
        return (Of(k - 1, 1) + Of(k, 0)) / 2;
    }

    // Who lies in a bed, for the hands' animations: their arms' bones (upper arm, forearm: two of them), the bone each hand is a part
    // of, the chest's and the head's bones, where they lie (a bed spot), and the duvet over them
    internal sealed record Sleeper(int[][] Arms, int[] Hands, int Chest, int Head, Vector3 Bed, Shape? Duvet);
    internal static Sleeper Him => new(Arms, new[] { Arms[0][1], Arms[1][1] }, Chest, Head, new Vector3(Bed.X, Bed.Y, Bed.Z), Whole);

    // BedSitUp: `situp` ANIM.HQR 34, `hero` his body (BODY.HQR 0), `header` a prop's body's head (the duvet's bodies are built for
    // the edge's places). `report`: each keyframe's hands' reach, for duvetpreview
    // `thrown`: the waking one, the edge let go at ThrowAt; not: held all the way (the night's, played backwards)
    // `who`: him, or another sleeper (Zoe -- `situp` and `hero` hers: HouseDuvet.Couple.cs)
    // `held`: where each hand holds the edge at a phase, should it not be the whole duvet's head edge at their two sides -- none: that
    // hand is free, the arm as sitting up has it -- and `sat`: how far up they have sat by then (the couple's corner: HouseDuvet.Corner.cs)
    internal static byte[] SitUpAnim(byte[] situp, byte[] hero, byte[] header, List<string>? report = null, bool thrown = true, Sleeper? who = null,
        Func<float, Vector3?[]>? held = null, Func<float, float>? sat = null)
    {
        who ??= Him;
        var (arms2, hands, chest, head) = (who.Arms, who.Hands, who.Chest, who.Head);
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(situp.AsSpan(2)), size = 8 + bones * 8;
        short[] lying = Record(situp, Lying), sitting = Record(situp, Sitting);
        var parts = PalaceParts.Read(hero);
        var rest = parts.World();
        // (the sleeper's place from the duvet's)
        var bed = who.Bed - new Vector3(Place.X, Place.Y, Place.Z);
        var starts = new int[parts.Bones.Count];
        for (var b = 1; b < starts.Length; b++) starts[b] = starts[b - 1] + parts.Bones[b - 1].Count;
        Vector3[] Posed(short[] r) => CitadelHoverboard.Pose(parts, rest, OneFrame(r), 0);
        Vector3 HandOf(Vector3[] posed, int side) => Enumerable.Range(starts[hands[side]], parts.Bones[hands[side]].Count).Aggregate(Vector3.Zero, (s, i) => s + posed[i]) / parts.Bones[hands[side]].Count + bed;
        var cache = new Dictionary<int, (PalaceParts, Vector3[])>();
        var frames = new List<(int Ms, short[] Record)> { (BinaryPrimitives.ReadUInt16LittleEndian(situp.AsSpan(8)), lying) };
        var arms = (short[])lying.Clone();
        var armLong = Vector3.Distance(rest[parts.Bones[arms2[0][0]].Pivot], rest[parts.Bones[arms2[0][1]].Pivot]) + Vector3.Distance(rest[parts.Bones[arms2[0][1]].Pivot], HandOf(rest, 0) - bed);
        var lean = 0f;
        for (var k = 0; k <= Stages; k++)
        {
            var u = k / (float)Stages;
            if (thrown && k > ThrowAt)
            {
                // (let go: his arms and his lean on their way to sitting, as the duvet falls)
                var free = Between(frames[Grip + ThrowAt].Record, sitting, 0.7f * (k - ThrowAt) / (Stages - ThrowAt));
                frames.Add((StageMs(k - 1), free));
                continue;
            }
            var targets = held?.Invoke(k) ?? new Vector3?[] { EdgeAt(header, k, bed.X + HandsApart, cache, who.Duvet), EdgeAt(header, k, bed.X - HandsApart, cache, who.Duvet) };
            short[] Leant(float by)
            {
                var q = Between(lying, sitting, sat?.Invoke(u) ?? SatUp(u));
                q[chest * 4 + 1] = (short)((q[chest * 4 + 1] + (int)MathF.Round(by)) & 0xFFF);
                // (his head kept up as he leans: half the lean taken back)
                q[head * 4 + 1] = (short)((q[head * 4 + 1] - (int)MathF.Round(by * 0.5f)) & 0xFFF);
                return q;
            }
            bool Reached(float by)
            {
                var posed = Posed(Leant(by));
                return Enumerable.Range(0, 2).All(side => targets[side] is not { } to || Vector3.Distance(posed[parts.Bones[arms2[side][0]].Pivot] + bed, to) <= Reach * armLong);
            }
            while (lean < LeanMost && !Reached(lean)) lean += LeanStep;
            var r = Leant(lean);
            // (his arms: from where the keyframe before left them, each hand brought to the edge)
            for (var side = 0; side < 2; side++) if (targets[side] is not null) foreach (var b in arms2[side]) Array.Copy(arms, b * 4, r, b * 4, 4);
            for (var side = 0; side < 2; side++)
            {
                if (targets[side] is not { } target) continue;
                var arm = arms2[side];
                var was = (short[])r.Clone();
                float Cost(short[] q)
                {
                    var d = Vector3.DistanceSquared(HandOf(Posed(q), side), target);
                    foreach (var b in arm) for (var c = 1; c < 4; c++) { var turn = Wrapped(q[b * 4 + c] - was[b * 4 + c]); d += 0.0015f * turn * turn; }
                    return d;
                }
                var best = Cost(r);
                foreach (var step in new[] { 256, 128, 64, 32, 16, 8, 4, 2, 1 })
                    for (var sweep = 0; sweep < 8; sweep++)
                    {
                        var moved = false;
                        foreach (var b in arm)
                            for (var c = 1; c < 4; c++)
                                foreach (var sign in new[] { 1, -1 })
                                {
                                    var keep = r[b * 4 + c];
                                    r[b * 4 + c] = (short)((keep + sign * step) & 0xFFF);
                                    var cost = Cost(r);
                                    if (cost < best - 1e-3f) { best = cost; moved = true; } else r[b * 4 + c] = keep;
                                }
                        if (!moved) break;
                    }
                report?.Add($"phase {k}: hand {side} to ({target.X:0},{target.Y:0},{target.Z:0}), off by {Vector3.Distance(HandOf(Posed(r), side), target):0.0}; shoulder ({(Posed(r)[parts.Bones[arm[0]].Pivot] + bed).Y:0},{(Posed(r)[parts.Bones[arm[0]].Pivot] + bed).Z:0}), {Vector3.Distance(Posed(r)[parts.Bones[arm[0]].Pivot] + bed, target):0} from it; leaning {lean:0}");
            }
            arms = (short[])r.Clone();
            frames.Add((k == 0 ? GripMs : StageMs(k - 1), r));
        }
        var last = frames[^1].Record;
        frames.Add((LetGoMs, Between(last, sitting, thrown ? 0.6f : 0.5f)));
        frames.Add((SatMs, sitting));
        for (var f = Sitting + 1; f <= Sitting + 3; f++) frames.Add((BinaryPrimitives.ReadUInt16LittleEndian(situp.AsSpan(8 + f * size)), Record(situp, f)));
        if (frames.Count != SitUpFrames) throw new InvalidOperationException($"{What}: {frames.Count} keyframes, not {SitUpFrames}.");
        var o = new byte[8 + frames.Count * size];
        BinaryPrimitives.WriteUInt16LittleEndian(o, (ushort)frames.Count);
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(2), (ushort)bones);
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(4), (ushort)Sat);
        for (var f = 0; f < frames.Count; f++)
        {
            var at = 8 + f * size;
            BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(at), (ushort)frames[f].Ms);
            for (var k = 0; k < frames[f].Record.Length; k++) BinaryPrimitives.WriteInt16LittleEndian(o.AsSpan(at + 8 + k * 2), frames[f].Record[k]);
        }
        return o;
    }
    // Sitting up with the couple's duvet (HouseDuvet.Corner.cs): one hand on the head edge -- the one by the seam, CornerHold out from
    // it: his east hand across his chest, her west one -- carrying the corner over toward the middle of the bed; the other arm as
    // sitting up has it. They sit up a little later than under the whole duvet: the crease has passed their shoulder by then.
    // `beside`: the other lying in the bed (his: the corner comes down on the quilt over her side)
    internal static float CornerHold(bool hers) => hers ? 230 : 330;
    internal static float CornerSat(float u) { var t = Math.Clamp((u - 0.15f) / 0.5f, 0, 1); return t * t * (3 - 2 * t); }
    internal static byte[] CornerAnim(byte[] situp, byte[] body, byte[] header, bool hers, bool thrown, bool beside, List<string>? report = null)
        => SitUpAnim(situp, body, header, report, thrown, hers ? Her : Him,
            phase => hers ? new Vector3?[] { null, CornerEdgeAt(true, beside, phase, CornerHold(true)) } : new Vector3?[] { CornerEdgeAt(false, beside, phase, CornerHold(false)), null }, CornerSat);

    // BedLieDown: sitting up with the edge held all the way (SitUpAnim, not thrown), from sitting back to lying
    internal static byte[] LieDownAnim(byte[] sitUp)
    {
        int bones = BinaryPrimitives.ReadUInt16LittleEndian(sitUp.AsSpan(2)), size = 8 + bones * 8;
        var head = sitUp.AsSpan(0, 8 + (Sat + 1) * size).ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(head, (ushort)(Sat + 1));
        return LeanSlowly(Reversed(head));
    }
    // (keyframes 1 and 2 -- leaning toward the edge, at it -- as LeanFrames of LeanMs, eased in and out along the way through the two)
    private static byte[] LeanSlowly(byte[] anim)
    {
        int frames = BinaryPrimitives.ReadUInt16LittleEndian(anim), bones = BinaryPrimitives.ReadUInt16LittleEndian(anim.AsSpan(2)), size = 8 + bones * 8, more = LeanFrames - 2;
        short Get(int f, int at) => BinaryPrimitives.ReadInt16LittleEndian(anim.AsSpan(8 + f * size + at));
        var o = new byte[anim.Length + more * size];
        anim.AsSpan(0, 8 + size).CopyTo(o);
        BinaryPrimitives.WriteUInt16LittleEndian(o, (ushort)(frames + more));
        BinaryPrimitives.WriteUInt16LittleEndian(o.AsSpan(4), (ushort)(frames + more - 1));
        var was = new float[3];
        for (var i = 1; i <= LeanFrames; i++)
        {
            float t = i / (float)LeanFrames, way = 2 * t * t * (3 - 2 * t), part = way <= 1 ? way : way - 1;
            var from = way <= 1 ? 0 : 1;
            var to = o.AsSpan(8 + i * size, size);
            anim.AsSpan(8 + (from + 1) * size, size).CopyTo(to);
            BinaryPrimitives.WriteUInt16LittleEndian(to, LeanMs);
            for (var k = 0; k < 3; k++)
            {
                var at = (from > 0 ? Get(1, 2 + k * 2) : 0) + part * Get(from + 1, 2 + k * 2);
                BinaryPrimitives.WriteInt16LittleEndian(to[(2 + k * 2)..], (short)(MathF.Round(at) - MathF.Round(was[k])));
                was[k] = at;
            }
            for (var b = 1; b < bones; b++)
                for (var k = 0; k < 3; k++)
                {
                    int at = 8 + b * 8 + 2 + k * 2, a = Get(from, at), d = Get(from + 1, at) - a;
                    // (a turn the short way round, as the engine goes; a move as it is)
                    var turns = (Get(from + 1, 8 + b * 8) & 1) == 0;
                    if (turns) d = Wrapped(d);
                    var v = (int)MathF.Round(a + d * part);
                    BinaryPrimitives.WriteInt16LittleEndian(to[at..], (short)(turns ? v & 0xFFF : v));
                }
        }
        anim.AsSpan(8 + 3 * size).CopyTo(o.AsSpan(8 + (LeanFrames + 1) * size));
        return o;
    }

    // Entity 0's bed animations of the duvet's: BedLieDown, BedSitUp and LandByBed appended to ANIM.HQR (once: a build that has
    // them keeps them)
    private static string InstallAnims(string gameDirectory)
    {
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        if (!File.Exists(animPath) || !File.Exists(ressPath) || !File.Exists(bodyPath)) return "WARNING: getting into bed: no ANIM.HQR, RESS.HQR or BODY.HQR -- not made";
        var table = HqrArchive.Open(ressPath).Read(44);
        var hero = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == 0);
        if (hero is null) return "WARNING: getting into bed: no entity 0";
        var made = new List<string>();
        byte[] SitUp(bool thrown)
        {
            var bodies = HqrArchive.Open(bodyPath);
            return SitUpAnim(HqrArchive.Open(animPath).Read(SitUpAnimEntry), bodies.Read(0), Body.Read(bodies.Read(30), 2, allowStatic: true).Header, null, thrown);
        }
        byte[] Corner(bool thrown, bool beside)
        {
            var bodies = HqrArchive.Open(bodyPath);
            return CornerAnim(HqrArchive.Open(animPath).Read(SitUpAnimEntry), bodies.Read(0), Body.Read(bodies.Read(30), 2, allowStatic: true).Header, false, thrown, beside);
        }
        foreach (var (generic, name, build) in new (int, string, Func<byte[]>)[]
                 {
                     (BedSitUp, "sitting up, the duvet thrown back by hand", () => SitUp(true)),
                     (LandByBed, "down from the leap out of bed, onto the floor by it", () => LandAnim(HqrArchive.Open(animPath).Read(LandingAnimEntry))),
                     (BedLieDown, "lying down, the duvet drawn up by hand", () => LieDownAnim(SitUp(false))),
                     (CornerSitUp, "sitting up, his corner of the couple's duvet turned back by hand", () => Corner(true, false)),
                     (CornerLieDown, "lying down, his corner of the couple's duvet drawn up by hand", () => LieDownAnim(Corner(false, false))),
                     (CornerLieDownBeside, "lying down beside Zoe, his corner of the couple's duvet drawn up by hand", () => LieDownAnim(Corner(false, true))),
                 })
        {
            if (hero.Anims.Any(a => a.Generic == generic)) { made.Add($"{generic} kept"); continue; }
            var at = HqrArchive.CountEntries(animPath);
            File.WriteAllBytes(animPath, HqrWriter.AppendEntry(File.ReadAllBytes(animPath), HqrWriter.StoredEntry(build())));
            table = RaceTrackJumpAnim.WithAnim(table, 0, generic, at);
            made.Add($"{generic} {name} as ANIM.HQR {at}");
        }
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return $"getting into and out of bed, entity 0: {string.Join(", ", made)}";
    }
    internal const int SitUpAnimEntry = 34;
}

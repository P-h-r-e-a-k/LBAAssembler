using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Twinsen on a bike (the user, 2026-11-24: "Let's keep bikes unpurchasable for now, but let's do some work to allow Twinsen to cycle as
// this would fit in with the velodrome we've developed, we may look at allowing a bike to be purchased in the future"): a behaviour of
// the hero's of its own in the engine (C_VELO, COMMON.H), whose entity this makes -- his own entity's (0) records, each of his bodies
// with a track bike under him, and animations of his on it:
//   - a body: his own (each of entity 0's: his everyday clothes, his tunic, the racing suit, the pyjamas ...) with two more bones, the
//     bike's frame (from his root) and its cranks (from the frame, turning at the bottom bracket). The bike is the Citadel Comets'
//     riders' own (the user, 2026-12-14: "We also need to remodel Twinsen's bike so it's the same as the Comet's" -- their spare, in
//     their colours: CitadelProps.TrackBike, the one their bodies are built on -- the disc wheel behind, the deep rim and its spokes in
//     front, the fixed gear's chainring, the drop bars, no brakes), made for his build (Pose.Of: he is broad and his legs are short --
//     the riders' bike made simply smaller, till its saddle was under his hips, was a child's under him): its saddle under his hips
//     as he stands, so nothing of him but his limbs and his chest moves;
//   - the animations: pedalling (his walk's place, GEN_ANIM_MARCHE: the cranks a turn a cycle, each leg reaching its pedal -- thigh,
//     shin and foot turned about x alone, a two-bone reach -- his chest down over the bars as the riders', his hands on the drops (each
//     arm's and forearm's turns found for it: Hold), his head up, and the bike going forward); backing it up slowly (GEN_ANIM_RECULE);
//     still on it, the right pedal forward (everything else).
// One set of animations for all his bodies: their legs are the same bones and near enough the same shape (BODY.HQR 0's thigh and shin
// 200 + 266, 1's 166 + 220, 0.75 each) that the same angles reach each one's pedals, the bike being his legs' size.
// The engine (RACEMOD.CPP bike=) puts him on it when the story's BikeVar is 1 and off it at 0 (RaceTrackStory.Velodrome: the Citadel
// Comets' spare bike, lent by their coach in the Dome of the Slate).
internal static class TwinsenBike
{
    // (a story variable of its own: 280-292 are the reruns' disqualified cars, 293 the demo's -- reference_game_variables_wide)
    public const int BikeVar = 294;
    public const string FileName = "TWINBIKE.TXT";
    private const int HeroEntity = 0;
    // his bones (19, the same in each of his bodies), and the bike's two after them
    private const int Root = 0, Hips = 2, Chest = 3, RightArm = 4, LeftArm = 6, RightThigh = 8, RightShin = 9, RightFoot = 10,
                      LeftThigh = 11, LeftShin = 12, LeftFoot = 13, Head = 14, HisBones = 19, Frame = 19, Cranks = 20;
    // the pose: his chest's lean forward from his hips (a turn about x, + the top forward) -- as far as his arms need to come to the
    // drops, between these; his head's back up, that part of the lean; the pedalling's keyframes
    private const float LeanLeast = 0.35f, LeanMost = 1.05f, LeanStep = 0.02f, ArmsReach = 0.94f, HeadBack = 0.8f;
    private const int Steps = 8;
    // (his hands' place on the drops: the riders' -- the bars' lower bend -- and a little back along the grip, of the bike's own size)
    private static readonly Vector3 GripFromDrop = new(0, -5, -45);
    // the bike for his build, as shares of his leg's length: the wheels' radius, their middle ahead of his hips and the bracket's place
    // from them, the cranks' length, the seat tube's top and the saddle's under his hips, the drops up and ahead of his hips
    private const float WheelShare = 0.5f, MiddleAhead = 0.16f, BracketDown = 0.72f, BracketForward = 0.2f, CrankShare = 0.2f;
    private const float SeatDown = 0.13f, SeatBack = 0.12f, SaddleDown = 0.035f, SaddleBack = 0.05f, DropUp = 0.10f, DropAhead = 0.95f;
    // (the ball of his foot on the pedal: his ankle this part of the way from over the pedal's axle back to his foot's middle over it)
    private const float FootOver = 0.8f;
    // the reference leg (BODY.HQR 1, the tunic's): the angles worked out for it
    private const int ReferenceBody = 1;
    // its speed: his run's (2,965 units a second) and a half again -- the pedalling's cycle, the distance a cycle
    private const int CycleMs = 640;
    private const float CycleDistance = 2.9f;

    // Into the game folder after his other bodies (the overalls, the pyjamas: RaceTrackService) -- the entity's number in TWINBIKE.TXT
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        var hero = Lba2EntityTable.Parse(table).Entities.FirstOrDefault(e => e.Id == HeroEntity);
        if (hero is null) { log.Add("Twinsen's bike left out: no hero entity"); return log; }
        var bodies = HqrArchive.Open(bodyPath);
        var reference = Body.Read(bodies.Read(ReferenceBody), 2);
        if (!Fits(reference)) { log.Add("Twinsen's bike left out: his tunic's body isn't the game's"); return log; }
        var pose = Pose.Of(reference);
        var hold = Hold(bodies.Read(ReferenceBody), pose);
        // the animations: appended to ANIM.HQR
        var anims = new[] { ("still", Still(pose, hold)), ("pedalling", Pedalling(pose, hold)), ("backing", Backing(pose, hold)) };
        var animIndex = new int[anims.Length];
        var animBytes = File.ReadAllBytes(animPath);
        for (var k = 0; k < anims.Length; k++)
        {
            animIndex[k] = CountOf(animBytes);
            animBytes = HqrWriter.AppendEntry(animBytes, HqrWriter.StoredEntry(anims[k].Item2.Write()));
        }
        File.WriteAllBytes(animPath, animBytes);
        // the bodies: each of his a bike's, once (his generic numbers share bodies)
        var bodyBytes = File.ReadAllBytes(bodyPath);
        var made = new Dictionary<int, int>();
        // (the bike's reach from his middle -- its front tyre, its back one, a side -- the most of any of his bodies: the velodrome keeps all of
        // it inside the fence, RACEMOD.CPP VeloBike -- the user, 2026-11-26, a wheel through the rail)
        float front = 0, rear = 0, side = 0;
        foreach (var (_, index) in hero.Bodies)
        {
            if (made.ContainsKey(index)) continue;
            Body his;
            try { his = Body.Read(bodies.Read(index), 2); } catch (Exception bad) when (bad is InvalidDataException or IndexOutOfRangeException) { continue; }
            if (!Fits(his)) continue;
            var riding = OnBike(his);
            var (f, b, w) = Reach(his);
            front = Math.Max(front, f); rear = Math.Max(rear, b); side = Math.Max(side, w);
            made[index] = CountOf(bodyBytes);
            bodyBytes = HqrWriter.AppendEntry(bodyBytes, HqrWriter.StoredEntry(riding.Write()));
        }
        File.WriteAllBytes(bodyPath, bodyBytes);
        if (made.Count == 0) { log.Add("Twinsen's bike left out: none of his bodies is the game's shape"); return log; }
        var fallback = made.TryGetValue(ReferenceBody, out var r) ? r : made.Values.First();
        // the entity: entity 0's records -- each body record his bike's body, each animation still but the pedalling and the backing
        var e = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var records = new List<byte>();
        foreach (var rec in Lba2EntityTable.Records(table, HeroEntity))
        {
            var bytes = table.AsSpan(rec.At, rec.Size).ToArray();
            if (rec.Command == 1)
            {
                var index = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(3));
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(3), (short)(made.TryGetValue(index, out var b) ? b : fallback));
                records.AddRange(bytes);
            }
            else if (rec.Command == 3)
            {
                var anim = rec.Generic == 1 ? animIndex[1] : rec.Generic == 2 ? animIndex[2] : animIndex[0];
                // (no footsteps: the record's own, its sounds, left behind)
                records.AddRange(new byte[] { 3, (byte)rec.Generic, (byte)(rec.Generic >> 8), 4, (byte)anim, (byte)(anim >> 8), 0 });
            }
            else records.AddRange(bytes);
        }
        records.Add(255);
        table = AppendEntity(table, records.ToArray());
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        File.WriteAllText(Path.Combine(gameDirectory, FileName), $"# Twinsen on a bike: his riding behaviour's entity (LBA Assembler, Citadel/TwinsenBike.cs)\nentity {e}\n" +
            $"# the bike's reach from his middle: its front tyre, its back tyre, a side\nreach {(int)Math.Ceiling(front)} {(int)Math.Ceiling(rear)} {(int)Math.Ceiling(side)}\n");
        log.Add($"Twinsen's bike: entity {e} (his own entity's records), {made.Count} bodies of his on it ({string.Join(", ", made.Select(m => $"{m.Key} as {m.Value}"))}), animations {string.Join(", ", anims.Select((a, k) => $"{a.Item1} {animIndex[k]}"))}");
        return log;
    }

    // an HQR's entries (its offsets' table less its end's: HqrArchive.CountEntries)
    private static int CountOf(byte[] hqr) => hqr.Length < 4 ? 0 : Math.Max(0, (int)(BinaryPrimitives.ReadUInt32LittleEndian(hqr) / 4) - 1);

    // The entity's number TWINBIKE.TXT keeps (-1: none built)
    public static int EntityOf(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, FileName);
        if (!File.Exists(path)) return -1;
        foreach (var line in File.ReadAllLines(path))
            if (line.StartsWith("entity ") && int.TryParse(line[7..].Trim(), out var e)) return e;
        return -1;
    }

    // RESS.HQR 44 with one more entity, its records these
    private static byte[] AppendEntity(byte[] table, byte[] records)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var offsets = Enumerable.Range(0, count + 1).Select(i => BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(i * 4))).ToArray();
        var data = table.AsSpan(offsets[0], offsets[count] - offsets[0]).ToArray();
        var result = new byte[(count + 2) * 4 + data.Length + records.Length];
        for (var i = 0; i <= count; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(i * 4), offsets[i] + 4);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan((count + 1) * 4), offsets[count] + 4 + records.Length);
        data.CopyTo(result.AsSpan((count + 2) * 4));
        records.CopyTo(result.AsSpan((count + 2) * 4 + data.Length));
        return result;
    }

    // His bones as the game's: 19, the legs and arms where they are
    private static bool Fits(Body b) =>
        b.Bones.Count == HisBones && b.Bones[RightThigh].Parent == Hips && b.Bones[RightShin].Parent == RightThigh && b.Bones[RightFoot].Parent == RightShin
        && b.Bones[LeftThigh].Parent == Hips && b.Bones[LeftShin].Parent == LeftThigh && b.Bones[LeftFoot].Parent == LeftShin
        && b.Bones[Chest].Parent == Hips && b.Bones[RightArm].Parent == Chest && b.Bones[LeftArm].Parent == Chest && b.Bones[Head].Parent == Chest;

    // The pose's numbers, from a body: his hips and legs as he stands, and the bike for them -- the riders' (CitadelProps.TrackBike)
    // with measures of his: wheels half his leg's length high, the bracket and the saddle where his short legs turn the cranks from,
    // the drops where his arms come to them, its tubes and small parts as much thinner and smaller as its wheels are
    private sealed record Pose(Vector3 Hip, float Thigh, float Shin, float RestThigh, float RestShin, Vector3 Bracket, float Crank, float AnkleUp,
                               float FootAhead, float Leg, CitadelProps.BikeMeasures Bike)
    {
        public Vector3 Grip(float side) => (Bike.Drop + GripFromDrop * Bike.T) with { X = side * Bike.Drop.X };
        public static Pose Of(Body b)
        {
            var w = b.World();
            Vector3 Piv(int bone) => w[b.Bones[bone].Pivot];
            Vector3 hip = Piv(RightThigh), knee = Piv(RightShin), ankle = Piv(RightFoot);
            float thigh = Vector3.Distance(hip, knee), shin = Vector3.Distance(knee, ankle), leg = thigh + shin;
            var foot = Enumerable.Range(b.Bones[RightFoot].Start, b.Bones[RightFoot].Count).Select(i => w[i]).ToList();
            var sole = foot.Count > 0 ? foot.Min(v => v.Y) : 0;
            var footMiddle = foot.Count > 0 ? foot.Aggregate(Vector3.Zero, (s, v) => s + v) / foot.Count : ankle;
            float t = WheelShare * leg / CitadelProps.TrackWheel, wheel = WheelShare * leg, middle = hip.Z + MiddleAhead * leg;
            var bracket = new Vector3(0, hip.Y - BracketDown * leg, hip.Z + BracketForward * leg);
            var drop = new Vector3(CitadelProps.TrackDrop.X * t, hip.Y + DropUp * leg, hip.Z + DropAhead * leg);
            // (the stem and the head tube from the drops, as the riders' bike has them)
            var track = CitadelProps.BikeMeasures.Track;
            var stem = (drop + (track.Stem - track.Drop) * t) with { X = 0 };
            var head = stem - (track.Stem - track.Head) * t;
            var headLow = head + (track.HeadLow - track.Head) * t;
            var saddle = new Vector3(0, hip.Y - SaddleDown * leg - 15 * t, hip.Z - SaddleBack * leg);
            var bike = new CitadelProps.BikeMeasures(wheel, middle - CitadelProps.TrackBase * t, middle + CitadelProps.TrackBase * t, bracket,
                new Vector3(0, hip.Y - SeatDown * leg, hip.Z - SeatBack * leg), head, headLow, saddle, drop, CrankShare * leg,
                // (the pedals under his feet, where his legs -- turning about x alone -- bring them)
                MathF.Max(40 * t, MathF.Abs(footMiddle.X) - 25 * t), t);
            return new Pose(hip, thigh, shin, Phi(knee - hip), Phi(ankle - knee), bracket, bike.Crank, ankle.Y - sole, footMiddle.Z - ankle.Z, leg, bike);
        }
    }

    // the angle of a direction in (y, z) from +y towards +z: a turn about x of a adds a to it (the engine's: TempleMarshal's LiePitch)
    private static float Phi(Vector3 v) => MathF.Atan2(v.Z, v.Y);
    private static float Turns(float radians) => radians / MathF.Tau;

    // the pedal's place at a step of the cranks' turn, a side's (the right forward at step 0, going forward over the top -- the cranks
    // turning back about x as the wheels do going forward)
    private static float CrankAngle(int step) => -step * MathF.Tau / Steps;
    private static Vector3 Pedal(Pose p, float angle, float side) =>
        p.Bracket + new Vector3(0, p.Crank * MathF.Sin(angle + (side > 0 ? 0 : MathF.PI)), p.Crank * MathF.Cos(angle + (side > 0 ? 0 : MathF.PI)));

    // A leg's turns reaching a pedal: the thigh's (from his hips), the shin's (from the thigh), the foot's (kept level)
    private static (float Thigh, float Shin, float Foot) Reach(Pose p, Vector3 pedal)
    {
        // (the ankle over the pedal by the foot's height, the hip in its own plane: y and z alone)
        var target = new Vector2(pedal.Z - FootOver * p.FootAhead - p.Hip.Z, pedal.Y + p.AnkleUp - p.Hip.Y);
        var d = Math.Clamp(target.Length(), Math.Abs(p.Thigh - p.Shin) + 1, p.Thigh + p.Shin - 1);
        var u = Vector2.Normalize(target);
        var along = (p.Thigh * p.Thigh - p.Shin * p.Shin + d * d) / (2 * d);
        var h = MathF.Sqrt(MathF.Max(0, p.Thigh * p.Thigh - along * along));
        // (the knee forward: the perpendicular towards +z)
        var perp = new Vector2(-u.Y, u.X);
        if (perp.X < 0) perp = -perp;
        var knee = u * along + perp * h;
        var ankle = u * d;
        float thighPhi = MathF.Atan2(knee.X, knee.Y), shinPhi = MathF.Atan2(ankle.X - knee.X, ankle.Y - knee.Y);
        float dThigh = thighPhi - p.RestThigh, dShin = shinPhi - p.RestShin;
        return (Turns(dThigh), Turns(dShin - dThigh), Turns(-dShin));
    }

    // His chest's lean and his arms' turns with his hands on the drops (each bone's three turns, 4,096 a turn): found on his body as the
    // game poses it (CitadelHoverboard.Pose) -- the lean the least that brings his shoulders within his arms' reach of the grips, then
    // each arm and forearm turned, a step at a time, till the hand is on its grip (from an arm hanging forward and down: the elbow
    // stays near there, a little bent)
    private sealed record Holding(float Lean, int[][] Arms, float[] Off);
    private static readonly int[][] ArmBones = { new[] { RightArm, RightArm + 1 }, new[] { LeftArm, LeftArm + 1 } };

    private static Holding Hold(byte[] body, Pose p)
    {
        var parts = Palace.PalaceTorturers.Parts.Read(body);
        var rest = parts.World();
        var starts = new int[parts.Bones.Count];
        for (var b = 1; b < starts.Length; b++) starts[b] = starts[b - 1] + parts.Bones[b - 1].Count;
        // (a hand: the forearm's bone's points furthest from the elbow)
        int[] HandPoints(int fore)
        {
            var elbow = rest[parts.Bones[fore].Pivot];
            var own = Enumerable.Range(starts[fore], parts.Bones[fore].Count).ToArray();
            var far = own.Max(i => Vector3.Distance(rest[i], elbow));
            return own.Where(i => Vector3.Distance(rest[i], elbow) >= 0.72f * far).ToArray();
        }
        var hands = ArmBones.Select(a => HandPoints(a[1])).ToArray();
        Vector3 Hand(Vector3[] posed, int side) => hands[side].Aggregate(Vector3.Zero, (s, i) => s + posed[i]) / hands[side].Length;
        var grips = new[] { p.Grip(1), p.Grip(-1) };
        var armLong = Vector3.Distance(rest[parts.Bones[RightArm].Pivot], rest[parts.Bones[RightArm + 1].Pivot]) + Vector3.Distance(rest[parts.Bones[RightArm + 1].Pivot], Hand(rest, 0));
        Vector3[] Posed(float lean, int[][] arms) => CitadelHoverboard.Pose(parts, rest, new Anim { Game = 2, Frames = { new AnimFrame(100, 0, 0, 0, Bones(p, 0, new Holding(lean, arms, Array.Empty<float>()))) } }.Write(), 0);
        var none = new[] { new int[6], new int[6] };
        var lean = LeanLeast;
        for (; lean < LeanMost; lean += LeanStep)
        {
            var posed = Posed(lean, none);
            if (Enumerable.Range(0, 2).All(side => Vector3.Distance(posed[parts.Bones[ArmBones[side][0]].Pivot], grips[side]) <= ArmsReach * armLong)) break;
        }
        // (from hanging -- which the lean has turned back -- forward and down towards the grips)
        var arms = Enumerable.Range(0, 2).Select(_ => new[] { (int)MathF.Round(-(lean + 0.75f) * 4096 / MathF.Tau), 0, 0, 0, 0, 0 }).ToArray();
        var off = new float[2];
        for (var side = 0; side < 2; side++)
        {
            var was = (int[])arms[side].Clone();
            float Cost()
            {
                var d = Vector3.DistanceSquared(Hand(Posed(lean, arms), side), grips[side]);
                for (var c = 0; c < 6; c++) { var turn = arms[side][c] - was[c]; d += 0.0006f * turn * turn; }
                return d;
            }
            var best = Cost();
            foreach (var step in new[] { 256, 128, 64, 32, 16, 8, 4, 2, 1 })
                for (var sweep = 0; sweep < 8; sweep++)
                {
                    var moved = false;
                    for (var c = 0; c < 6; c++)
                        foreach (var sign in new[] { 1, -1 })
                        {
                            var keep = arms[side][c];
                            arms[side][c] = keep + sign * step;
                            var cost = Cost();
                            if (cost < best - 1e-3f) { best = cost; moved = true; } else arms[side][c] = keep;
                        }
                    if (!moved) break;
                }
            off[side] = Vector3.Distance(Hand(Posed(lean, arms), side), grips[side]);
        }
        return new Holding(lean, arms, off);
    }

    // A keyframe's bones: the legs to the pedals at a crank angle, the rest of the pose
    private static AnimBone[] Bones(Pose p, float crank, Holding hold)
    {
        var bones = Enumerable.Range(0, HisBones + 2).Select(_ => AnimBone.Neutral).ToArray();
        var right = Reach(p, Pedal(p, crank, 1));
        var left = Reach(p, Pedal(p, crank, -1));
        bones[RightThigh] = new AnimBone(0, right.Thigh, 0, 0);
        bones[RightShin] = new AnimBone(0, right.Shin, 0, 0);
        bones[RightFoot] = new AnimBone(0, right.Foot, 0, 0);
        bones[LeftThigh] = new AnimBone(0, left.Thigh, 0, 0);
        bones[LeftShin] = new AnimBone(0, left.Shin, 0, 0);
        bones[LeftFoot] = new AnimBone(0, left.Foot, 0, 0);
        bones[Chest] = new AnimBone(0, Turns(hold.Lean), 0, 0);
        bones[Head] = new AnimBone(0, Turns(-hold.Lean * HeadBack), 0, 0);
        for (var side = 0; side < 2; side++)
            for (var part = 0; part < 2; part++)
                bones[ArmBones[side][part]] = new AnimBone(0, hold.Arms[side][part * 3] / 4096f, hold.Arms[side][part * 3 + 1] / 4096f, hold.Arms[side][part * 3 + 2] / 4096f);
        // (the cranks: a turn about x from where the body has them -- the right pedal forward. A turn about x of a takes a direction's
        // angle from +y towards +z on by a: the pedal's own angle, from +z towards +y, back by it)
        bones[Cranks] = new AnimBone(0, Turns(-crank), 0, 0);
        return bones;
    }

    private static Anim Pedalling(Pose p, Holding hold)
    {
        var anim = new Anim { Game = 2, LoopFrame = 0 };
        var step = CycleDistance * CycleMs / Steps;
        for (var k = 0; k < Steps; k++) anim.Frames.Add(new AnimFrame(CycleMs / Steps, 0, 0, step, Bones(p, CrankAngle(k), hold)));
        return anim;
    }

    private static Anim Backing(Pose p, Holding hold)
    {
        // (walked back slowly, the pedals still, the feet on them)
        var anim = new Anim { Game = 2, LoopFrame = 0 };
        for (var k = 0; k < 4; k++) anim.Frames.Add(new AnimFrame(200, 0, 0, -160, Bones(p, 0, hold)));
        return anim;
    }

    private static Anim Still(Pose p, Holding hold)
    {
        var anim = new Anim { Game = 2, LoopFrame = 0 };
        anim.Frames.Add(new AnimFrame(500, 0, 0, 0, Bones(p, 0, hold)));
        anim.Frames.Add(new AnimFrame(500, 0, 0, 0, Bones(p, 0, hold)));
        return anim;
    }

    // The bike's reach from his middle (the body's origin): ahead to its front tyre's front, behind to its back tyre's back, and to a side (the
    // drops' outsides, or his feet's on the pedals)
    private static (float Front, float Rear, float Side) Reach(Body his)
    {
        var g = Pose.Of(his).Bike;
        var tyre = g.Wheel + CitadelProps.TrackTyre * g.T / 2;
        return (g.Front + tyre, -(g.Rear - tyre), MathF.Max(g.Drop.X + 14 * g.T, g.PedalOut + 60 * g.T));
    }

    // ---- the body: his, the bike's frame and cranks added as bones of their own -------------------------------------------------------

    private static Body OnBike(Body his) => Merge(his, BuildBike(his.Header, Pose.Of(his)));

    // The bike, its frame bone 0 and its cranks bone 1 (turning at the bracket, its pivot), in his body's coordinates: the riders' own
    // (CitadelProps.TrackBike) in the Comets' colours -- the white frame, the red disc and rim -- with his measures, its right pedal
    // forward
    private static Body BuildBike(byte[] header, Pose own)
    {
        var m = new CarMesh("Twinsen's track bike", new[] { -1, 0 }) { Rounded = true, Limit = Body.RacingLimit };
        m.Light = 1f;
        CitadelProps.TrackBike(m, CitadelProps.KitWhite, CitadelProps.KitRed, 0, Cranks - Frame, own.Bike);
        return m.ToBody(header);
    }

    // The reference body on its bike and the three animations, with what the pose came to (bikepreview)
    internal static (Body Riding, byte[] Still, byte[] Pedalling, byte[] Backing, List<string> Report) Preview(string gameDirectory, int bodyIndex)
    {
        var bodies = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR"));
        var pose = Pose.Of(Body.Read(bodies.Read(ReferenceBody), 2));
        var hold = Hold(bodies.Read(ReferenceBody), pose);
        var his = Body.Read(bodies.Read(bodyIndex), 2);
        var own = Pose.Of(his);
        var (front, rear, side) = Reach(his);
        var report = new List<string>
        {
            $"reference body {ReferenceBody}: hip ({pose.Hip.X:0},{pose.Hip.Y:0},{pose.Hip.Z:0}), leg {pose.Leg:0} (thigh {pose.Thigh:0}, shin {pose.Shin:0}), ankle up {pose.AnkleUp:0}, foot ahead {pose.FootAhead:0}",
            $"lean {hold.Lean:0.00} rad; arms right [{string.Join(" ", hold.Arms[0])}] off {hold.Off[0]:0.0}, left [{string.Join(" ", hold.Arms[1])}] off {hold.Off[1]:0.0}",
            $"body {bodyIndex}: hip ({own.Hip.X:0},{own.Hip.Y:0},{own.Hip.Z:0}), leg {own.Leg:0}; reach front {front:0} rear {rear:0} side {side:0}",
            $"its bike: {own.Bike}",
        };
        return (OnBike(his), Still(pose, hold).Write(), Pedalling(pose, hold).Write(), Backing(pose, hold).Write(), report);
    }

    // His body with the bike's bones after his: the frame's from his root (its pivot his root's own point), the cranks' from the frame
    private static Body Merge(Body his, Body bike)
    {
        var world = his.World().ToList();
        var bikeWorld = bike.World();
        var start = world.Count;
        var result = new Body
        {
            Game = 2, Lit = true, Header = (byte[])his.Header.Clone(), Textures = his.Textures, TexturePage = his.TexturePage,
            // (the engine's own limit for LBA Racing Adventure's bodies: 1,100 points where they fit, as before)
            LimitOverride = world.Count + bikeWorld.Length > 1100 ? Body.RacingLimit : 1100,
        };
        result.Bones.AddRange(his.Bones);
        result.Bones.Add(new Bone(start + bike.Bones[0].Start, bike.Bones[0].Count, his.Bones[Root].Pivot, Root, new byte[38]));
        result.Bones.Add(new Bone(start + bike.Bones[1].Start, bike.Bones[1].Count, start + bike.Bones[1].Pivot, Frame, new byte[38]));
        world.AddRange(bikeWorld);
        result.Faces.AddRange(his.Faces);
        result.Faces.AddRange(bike.Faces.Select(f => f with { Points = f.Points.Select(i => i + start).ToArray(), PointNormals = null }));
        result.Lines.AddRange(his.Lines);
        result.Lines.AddRange(bike.Lines.Select(l => l with { A = l.A + start, B = l.B + start }));
        result.Spheres.AddRange(his.Spheres);
        result.Spheres.AddRange(bike.Spheres.Select(s => s with { Point = s.Point + start }));
        var hisLight = his.LightScale ?? Enumerable.Repeat(1f, start).ToArray();
        var bikeLight = bike.LightScale ?? Enumerable.Repeat(1f, bikeWorld.Length).ToArray();
        result.LightScale = hisLight.Concat(bikeLight).ToArray();
        result.Vertices = Enumerable.Repeat(Vector3.Zero, world.Count).ToList();
        result.SetWorld(world.ToArray());
        result.Validate();
        return result;
    }
}

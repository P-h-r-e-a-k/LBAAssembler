using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Ballroom;

// The orchestra on the bandstand (BallroomRoom.BandSeats, in its order): the conductor on his podium, three violins and a viola, a cello, a
// flute and a clarinet, the double bass standing, the harpist at the harp and the pianist at the piano -- both worlds' kinds, in concert
// dress (the men in tails, the women in black gowns with sleeves). Each plays two bars of the waltz, looping (2,400 ms, its keyframes a
// half beat apart, as the dancers'):
//   - the strings bow -- a down-bow through the first bar, an up-bow back through the second -- the bow moving along its own line across
//     the strings (the hand's turn kept as it holds it), the left hand on the neck; the violins and viola under the chin, the cello between
//     the knees, the double bass standing by its player;
//   - the flute held out to the right from the lips, the clarinet down from them, both hands on it, the body swaying with the bar;
//   - the conductor beats three: down on one, out on two, up on three, the baton in his right hand, his left a little raised;
//   - the harpist's hands pluck in turn, the pianist's play the keys before him;
//   - on the musicians' gallery (BallroomRoom.GallerySeats), the two horn players stand at the balustrade -- a Grobo of Twinsun and a Wannie
//     of Zeelich -- each on a low riser, the horn's mouthpiece at the lips (the Grobo's trunk curled up out of its way), its coil high
//     before the chest, the right hand's fingers on the valves' levers and the left hand in the bell, the bell raised, out to the left
//     (clear of the music stand on their right) -- from the floor far below, over the balustrade, the horns are seen; the horn lifting a
//     little on each bar's strong beat, a breath taken at the end of the two bars.
// Sitting, their hips are on the chair's seat (SeatTop over the bandstand), thighs along it, feet on the boards -- or hanging, a short one's.
internal static partial class BallroomDancers
{
    private static Look Concert() => Gown(Black, sleeves: true);

    // One for each of BandSeats, in its order
    public static readonly Who[] Band =
    {
        new("the conductor, a Sup", 46, Tails()),
        new("a violinist, a Quetch", 180, Tails()),
        new("a violinist, a Franco", 446, Tails(), Drop: new[] { 27 }),
        new("a violinist, a Rabbibunny", 133, Tails(), Drop: new[] { 22 }),
        new("the violist, a Sup", 85, Tails()),
        new("the cellist, a Quetch", 61, Tails()),
        new("the flautist, a Rabbibunny", 199, Concert()),
        new("the clarinettist, a Wannie", 324, Tails(barefoot: true)),
        new("the double bass player, a Franco", 445, Tails(), Drop: new[] { 25 }),
        new("the harpist, a Quetch", 172, Concert(), Drop: new[] { 21 }),
        new("the pianist, a Sphero", 42, Tails(noShirt: true) with { Swap = new[] { (130, Black) } }),
    };

    // One for each of BallroomRoom.GallerySeats, in its order: the horn players (of the kinds the ball has fewest of on each world; the
    // Grobo's pencil behind his ear put away)
    public static readonly Who[] Horns =
    {
        new("a horn player, a Grobo", 99, Tails(barefoot: true) with { Hide = new[] { 33, 65 } }),
        new("a horn player, a Wannie", 325, Tails(barefoot: true)),
    };

    // (the horn players stand -- at the gallery's balustrade -- whatever BallroomRoom.Stands says of the bandstand's seats)
    private static bool Standing(BallroomRoom.Instrument what) => what == BallroomRoom.Instrument.Horn || BallroomRoom.Stands(what);
    // (the tallest a horn player may stand over the gallery's floor, his riser and all: much over 1,296 and his head shows above the wall's
    // top line on screen; the highest his riser goes)
    private const float GalleryTallest = 1280, RiserHighest = 120;

    // Where the pianist's hands find the keys (over the bandstand's top, in front of the pianist's spot: the piano's to match) and the
    // harpist's the strings (in front of her, between her hands)
    public const int KeysOver = BallroomRoom.SeatTop + 230, KeysFront = 330;
    public const int StringsFront = 230;

    internal static List<(int Type, Vector3 Value)> Zero(Skeleton k) => Enumerable.Range(0, k.Bones).Select(_ => (0, Vector3.Zero)).ToList();

    // The body sitting on a seat `seatTop` over its feet's level: its hips' joints over the seat's back half, a thigh's thickness over it,
    // thighs along it, its shins down to the floor (the knees rising if they're long) or hanging (a short one's), feet level
    internal static List<(int Type, Vector3 Value)> Seated(Skeleton k, Rig r, Frame me, float seatTop, bool onBody = false)
    {
        // (first the hips' joints a thigh's thickness over the seat; then, the thighs laid along it, the whole raised or lowered so their
        // undersides are on it -- a Grobo's legs hang from low on its body -- or, `onBody`, its body's own underside: a Wannie's round
        // body hangs below where its legs join it)
        var over = Math.Clamp(me.HipY * 0.1f, 30, 80);
        var bones = SeatedAt(k, r, seatTop + over - me.HipY);
        var s = k.Pose(bones);
        var on = onBody ? new[] { r.LegL[0], r.LegR[0], r.Hips } : new[] { r.LegL[0], r.LegR[0] };
        var under = on.SelectMany(k.PointsOf).Select(i => k.PointAt(s, i).Y).DefaultIfEmpty(seatTop).Min();
        return SeatedAt(k, r, bones[r.Root].Value.Y + seatTop + 4 - under);
    }

    private static List<(int Type, Vector3 Value)> SeatedAt(Skeleton k, Rig r, float lift)
    {
        var bones = Zero(k);
        var hipL = k.RestPivot(r.LegL[0]);
        var kneeBone = r.LegL[1];
        var thigh = Vector3.Distance(hipL, k.RestPivot(kneeBone));
        var back = -MathF.Min(thigh * 0.45f, 160);
        bones[r.Root] = (1, new Vector3(0, lift, back));
        foreach (var leg in new[] { r.LegL, r.LegR })
        {
            var s = k.Pose(bones);
            var hip = s.Origin[leg[0]];
            if (leg[2] >= 0)
            {
                var knee = k.RestPivot(leg[1]);
                var ankle = k.RestPivot(leg[2]);
                var t = Vector3.Distance(k.RestPivot(leg[0]), knee);
                var shin = Vector3.Distance(knee, ankle);
                // (the ankle under the knee if the shin's too short for the floor; else on the floor, a little before the knee)
                var floorY = ankle.Y;
                Vector3 target;
                if (hip.Y - shin > floorY) target = new Vector3(hip.X, hip.Y - shin * 0.97f, hip.Z + t * 0.97f);
                else target = new Vector3(hip.X, floorY, hip.Z + t * 0.97f + 20);
                Reach(k, bones, leg[0], leg[1], ankle, target, new Vector3(0, 1, 0.6f));
                s = k.Pose(bones);
                bones[leg[2]] = k.Frame(s, leg[2], new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 });
            }
            else if (leg[1] >= 0)
            {
                // (a leg of one bone and a foot: straight out along the seat, a little down)
                var foot = k.RestPivot(leg[1]);
                var len = Vector3.Distance(k.RestPivot(leg[0]), foot);
                bones[leg[0]] = k.Aim(s, leg[0], foot - k.RestPivot(leg[0]), new Vector3(0, -0.35f * len, len));
                s = k.Pose(bones);
                bones[leg[1]] = k.Frame(s, leg[1], new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 });
            }
        }
        return bones;
    }

    // A bone's turn so that its frame stays what it is (`rel`) in `parentLike`'s: a hand holding a bow kept turned as on the first key
    private static void Keep(Skeleton k, List<(int Type, Vector3 Value)> bones, int bone, int parentLike, double[] rel)
    {
        if (bone <= 0) return;
        var s = k.Pose(bones);
        var m = s.M[parentLike];
        var want = new double[9];
        for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) want[i * 3 + j] = m[i * 3] * rel[j] + m[i * 3 + 1] * rel[3 + j] + m[i * 3 + 2] * rel[6 + j];
        bones[bone] = k.Frame(s, bone, want);
    }

    // (a's frame in b's: b^T a)
    private static double[] Relative(double[] a, double[] b)
    {
        var r = new double[9];
        for (var i = 0; i < 3; i++) for (var j = 0; j < 3; j++) r[i * 3 + j] = b[i] * a[j] + b[3 + i] * a[3 + j] + b[6 + i] * a[6 + j];
        return r;
    }

    // A musician's playing: at each keyframe, where each hand goes (null: as it is), the elbows' sides; the body's sway; what's made on it
    private sealed class Playing
    {
        public Func<int, Skeleton.Posed, Vector3?> Left = (_, _) => null, Right = (_, _) => null;
        public Vector3 PoleL = new(1, -0.6f, -0.5f), PoleR = new(-1, -0.6f, -0.5f);
        public Action<int, List<(int Type, Vector3 Value)>> Body = (_, _) => { };
        public Action<Maker, Skeleton.Posed>? Things;
        // (a hand whose turn is kept on its first key's, in a bone's frame: the bow hand's, in the instrument's)
        public int KeepRightIn = -1;
    }

    internal static (byte[] Body, CharacterAnim Anim) MakeMusician(HqrArchive bodies, Who who, BallroomRoom.Instrument what)
    {
        var source = bodies.Read(who.Source);
        var (p, r, _) = Source(source, who);
        var k = new Skeleton(p);
        var me = FrameOf(k, r);
        var sits = !Standing(what);
        var basePose = sits ? Seated(k, r, me, BallroomRoom.SeatTop, who.Name.Contains("Wannie")) : Zero(k);
        var play = Plan(k, r, me, what, basePose);
        var keys = new List<List<(int Type, Vector3 Value)>>();
        double[]? keptRel = null;
        var gripL = r.ArmL.Length == 3 && r.ArmL[1] >= 0 ? Grip(k, r.ArmL) : Vector3.Zero;
        var gripR = r.ArmR.Length == 3 && r.ArmR[1] >= 0 ? Grip(k, r.ArmR) : Vector3.Zero;
        for (var key = 0; key < WaltzKeys; key++)
        {
            var bones = basePose.ToList();
            play.Body(key, bones);
            var s = k.Pose(bones);
            if (me.Arms)
            {
                if (play.Left(key, s) is { } l) Reach(k, bones, r.ArmL[0], r.ArmL[1], gripL, l, play.PoleL);
                if (play.Right(key, s) is { } rr) Reach(k, bones, r.ArmR[0], r.ArmR[1], gripR, rr, play.PoleR);
                if (play.KeepRightIn >= 0 && r.ArmR[2] >= 0)
                {
                    var sk = k.Pose(bones);
                    if (keptRel is null) keptRel = Relative(sk.M[r.ArmR[2]], sk.M[play.KeepRightIn]);
                    else Keep(k, bones, r.ArmR[2], play.KeepRightIn, keptRel);
                }
            }
            keys.Add(bones);
        }
        var anim = new CharacterAnim { Name = who.Name, LoopFrame = 0 };
        foreach (var b in keys) anim.Keys.Add(new CharacterAnim.Key { Milliseconds = WaltzKeyMs, Bones = b });
        var body = Body(source, who, sits ? _ => basePose : null, (parts, e, k2) =>
        {
            if (play.Things is null) return;
            var s0 = k2.Pose(keys[0]);
            play.Things(new Maker(e, k2, s0), s0);
        });
        return (body, anim);
    }

    // A rise and fall through a bar: 0 at its start, 1 at its middle, back (keys a half beat apart, six to a bar)
    private static float Swell(int key) => (1 - MathF.Cos(key * MathF.PI / 3)) / 2;
    // Across two bars: 0 to 1 through the first, back through the second
    private static float Across(int key) => key <= 6 ? key / 6f : (12 - key) / 6f;

    private static Playing Plan(Skeleton k, Rig r, Frame me, BallroomRoom.Instrument what, List<(int Type, Vector3 Value)> basePose)
    {
        var play = new Playing();
        var sBase = k.Pose(basePose);
        var sc = Math.Clamp(me.Height / 1600, 0.55f, 1f);
        var root = basePose[r.Root].Value;
        var front = me.ChestFront + root.Z;
        var shL = me.Arms ? sBase.Origin[r.ArmL[0]] : sBase.Origin[r.Head] + new Vector3(80, -60, 0);
        var shR = me.Arms ? sBase.Origin[r.ArmR[0]] : sBase.Origin[r.Head] + new Vector3(-80, -60, 0);
        var sh = r.Shoulders;
        var head = r.Head;
        // (the mouth: the head's front, a third of the way up it)
        var headPts = Subtree(k, r.Head).Where(b => !r.ArmL.Contains(b) && !r.ArmR.Contains(b)).SelectMany(k.PointsOf).Select(i => k.PointAt(sBase, i)).Where(v => v.Y > shL.Y - 40).ToList();
        var headLow = headPts.Count > 0 ? headPts.Min(v => v.Y) : shL.Y;
        var headHigh = headPts.Count > 0 ? headPts.Max(v => v.Y) : shL.Y + 200;
        var mouthY = headLow + (headHigh - headLow) * 0.3f;
        var mouthZ = headPts.Where(v => MathF.Abs(v.Y - mouthY) < 60 && MathF.Abs(v.X) < 80).Select(v => v.Z).DefaultIfEmpty(front).Max();
        var mouth = new Vector3(0, mouthY, mouthZ + 10);
        // (a place on a bone, as it is posed now: from where it is on the first key's pose)
        Func<int, Skeleton.Posed, Vector3> On(int bone, Vector3 posedAtBase)
        {
            var standing = k.Standing(sBase, bone, posedAtBase);
            return (_, s) => k.Place(s, bone, standing);
        }
        // the body: swaying a little with the bar, the head nodding on the beats
        void Sway(int key, List<(int Type, Vector3 Value)> bones, float amount)
        {
            var sway = MathF.Sin(key * MathF.PI / 6) * amount;
            if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(2 * Swell(key) * amount / 3, 0, sway));
            if (r.Head != r.Hips && r.Head != r.Torso) Set(bones, r.Head, new Vector3(key % 2 == 0 ? 0 : 2, 0, -sway * 0.5f));
        }
        switch (what)
        {
            case BallroomRoom.Instrument.Violin:
            case BallroomRoom.Instrument.Viola:
            {
                var length = (what == BallroomRoom.Instrument.Viola ? 680 : 600) * sc;
                var tail = new Vector3(shL.X * 0.5f, shL.Y + 10 * sc, front - 10 * sc);
                var along = Vector3.Normalize(new Vector3(0.62f, -0.1f, 0.78f));
                var up = Vector3.Normalize(new Vector3(-0.5f, 0.87f, 0));
                var (_, upA, across) = Axes(along, up);
                // (the instrument's places as the first key has them: the strings bowed, the neck held, the bow's line across them)
                var bowed = tail + along * (length * 0.3f) + upA * (length * 0.06f);
                var neck = tail + along * (length * 0.8f) - upA * 10;
                var line = across.X > 0 ? across : -across;
                var bowLen = 750 * sc;
                Vector3 FrogAt(Vector3 bowedNow, Vector3 lineNow, int key) => bowedNow - lineNow * (bowLen * (0.12f + 0.66f * Across(key))) + upA * 8;
                var bowedOn = On(sh, bowed); var neckOn = On(sh, neck); var tipOn = On(sh, bowed + line * 100);
                play.Left = (key, s) => neckOn(key, s);
                play.Right = (key, s) => { var b = bowedOn(key, s); return FrogAt(b, Vector3.Normalize(tipOn(key, s) - b), key); };
                play.PoleL = new Vector3(0.3f, -1, -0.3f); play.PoleR = new Vector3(-1, -0.5f, -0.3f);
                play.KeepRightIn = sh;
                play.Body = (key, bones) =>
                {
                    Sway(key, bones, 3);
                    // (the head down on the chin rest, turned to the violin)
                    if (r.Head != r.Hips && r.Head != r.Torso) Set(bones, r.Head, new Vector3(8, 18, 6));
                };
                play.Things = (m, s0) =>
                {
                    StringInstrument(m, sh, tail, along, up, length);
                    var frog = FrogAt(bowed, line, 0);
                    Bow(m, r.ArmR[2] >= 0 ? r.ArmR[2] : (r.ArmR.Length == 3 ? r.ArmR[1] : sh), frog, line, upA, bowLen);
                };
                break;
            }
            case BallroomRoom.Instrument.Cello:
            case BallroomRoom.Instrument.DoubleBass:
            {
                var bass = what == BallroomRoom.Instrument.DoubleBass;
                var length = (bass ? 1750 : 1200) * sc;
                var thigh = r.LegL[1] >= 0 ? Vector3.Distance(k.RestPivot(r.LegL[0]), k.RestPivot(r.LegL[1])) : 200;
                // (the cello stands between the knees, leaning back to the player, its neck by his left ear; the bass by the standing player's
                // left side, in front, its neck at his shoulder)
                var pin = bass ? new Vector3(160 * sc, 0, 280 * sc) : new Vector3(20 * sc, 0, root.Z + thigh * 0.9f + 90 * sc);
                var along = bass ? Vector3.Normalize(new Vector3(-0.1f, 1, -0.22f)) : Vector3.Normalize(new Vector3(0.12f, 1, -0.42f));
                var up = bass ? Vector3.Normalize(new Vector3(-0.35f, 0, 1)) : new Vector3(0, 0, 1);
                var (_, upA, across) = Axes(along, up);
                var tail = pin + along * (length * 0.1f);
                var bowed = tail + along * (length * 0.3f) + upA * (length * 0.06f);
                var neck = tail + along * (length * 0.8f) - upA * 10;
                var line = across.X > 0 ? across : -across;
                var bowLen = (bass ? 700 : 720) * sc;
                Vector3 FrogAt(int key) => bowed - line * (bowLen * (0.15f + 0.55f * Across(key))) + upA * 10;
                play.Left = (key, s) => neck;
                play.Right = (key, s) => FrogAt(key);
                play.PoleL = new Vector3(1, -0.3f, -0.4f); play.PoleR = new Vector3(-1, -0.6f, -0.2f);
                play.KeepRightIn = r.Root;
                play.Body = (key, bones) => Sway(key, bones, 2.5f);
                play.Things = (m, s0) =>
                {
                    StringInstrument(m, r.Root, tail, along, up, length, waist: 1.05f);
                    // (the endpin to the floor)
                    m.Stick(r.Root, pin, tail, MathF.Max(5, 8 * sc), Silver, upA);
                    Bow(m, r.ArmR[2] >= 0 ? r.ArmR[2] : (r.ArmR.Length == 3 ? r.ArmR[1] : r.Root), FrogAt(0), line, upA, bowLen);
                };
                break;
            }
            case BallroomRoom.Instrument.Flute:
            case BallroomRoom.Instrument.Clarinet:
            {
                var flute = what == BallroomRoom.Instrument.Flute;
                var length = (flute ? 640 : 620) * sc;
                var dir = flute ? Vector3.Normalize(new Vector3(-1, -0.12f, 0.22f)) : Vector3.Normalize(new Vector3(0, -0.8f, 0.6f));
                var up = flute ? Vector3.UnitY : Vector3.UnitZ;
                var start = flute ? mouth + new Vector3(0, -8, 0) : mouth;
                var left = start + dir * (length * (flute ? 0.22f : 0.33f));
                var right = start + dir * (length * (flute ? 0.55f : 0.66f));
                var leftOn = On(head, left); var rightOn = On(head, right);
                play.Left = (key, s) => leftOn(key, s);
                play.Right = (key, s) => rightOn(key, s);
                play.PoleL = new Vector3(1, -1, 0); play.PoleR = new Vector3(-1, -1, 0);
                play.Body = (key, bones) =>
                {
                    Sway(key, bones, 4);
                    // (the player leaning into the phrase with the first bar, back with the second)
                    if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(3 * MathF.Sin(key * MathF.PI / 6), 0, 0));
                };
                play.Things = (m, s0) =>
                {
                    if (flute) Flute(m, head, start, dir, up, length);
                    else Clarinet(m, head, start, dir, up, length);
                };
                break;
            }
            case BallroomRoom.Instrument.Conductor:
            {
                var reach = me.Reach;
                // (the beat's places for the right hand, before the shoulder: one at the bottom, two out to the right, three back up)
                var high = shR + new Vector3(90 * sc, reach * 0.25f, reach * 0.55f);
                var low = shR + new Vector3(70 * sc, -reach * 0.4f, reach * 0.55f);
                var outR = shR + new Vector3(-reach * 0.4f, -reach * 0.15f, reach * 0.45f);
                var rebound = shR + new Vector3(60 * sc, -reach * 0.15f, reach * 0.6f);
                var rising = shR + new Vector3(-reach * 0.1f, reach * 0.05f, reach * 0.55f);
                var path = new[] { high, low, rebound, outR, rising, high };
                play.Right = (key, s) => path[key % 6] + (key >= 6 ? new Vector3(0, reach * 0.04f, 0) : Vector3.Zero);
                play.Left = (key, s) => shL + new Vector3(reach * 0.2f, -reach * 0.15f + reach * 0.08f * Swell(key), reach * 0.5f);
                play.PoleR = new Vector3(-1, -0.4f, -0.3f); play.PoleL = new Vector3(1, -0.6f, -0.3f);
                play.Body = (key, bones) =>
                {
                    // (a little dip with each beat's ictus, the head up)
                    bones[r.Root] = (1, new Vector3(0, key % 2 == 1 ? -8 : 0, 0));
                    if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(key % 6 == 1 ? 4 : 1, 0, MathF.Sin(key * MathF.PI / 3) * 2));
                };
                play.Things = (m, s0) =>
                {
                    if (r.ArmR.Length < 3) return;
                    var hand = r.ArmR[2] >= 0 ? r.ArmR[2] : r.ArmR[1];
                    var grip = k.Place(s0, r.ArmR[1], Grip(k, r.ArmR));
                    var elbow = s0.Origin[r.ArmR[1]];
                    var dir = Vector3.Normalize(Vector3.Normalize(grip - elbow) + new Vector3(0.2f, 0.5f, 0.4f));
                    Baton(m, hand, grip, dir, 380 * sc);
                };
                break;
            }
            case BallroomRoom.Instrument.Harp:
            {
                var y = shL.Y - 160 * sc;
                var z = MathF.Max(front, root.Z) + StringsFront * sc;
                play.Left = (key, s) => new Vector3(70 * sc, y + (key % 4 < 2 ? 40 : -20) * sc, z - (key % 2 == 0 ? 0 : 40) * sc);
                play.Right = (key, s) => new Vector3(-70 * sc, y - (key % 4 < 2 ? 30 : -30) * sc, z - (key % 2 == 1 ? 0 : 40) * sc);
                play.PoleL = new Vector3(1, -0.5f, -0.2f); play.PoleR = new Vector3(-1, -0.5f, -0.2f);
                play.Body = (key, bones) => Sway(key, bones, 3);
                break;
            }
            case BallroomRoom.Instrument.Horn:
            {
                // the lips: a Grobo's under its trunk's root (the trunk curled up before its brow, out of the way), a snout's at its tip's
                // underside
                var trunk = TrunkOf(k, r);
                Vector3 lips;
                if (trunk.Length > 0)
                {
                    var root2 = sBase.Origin[trunk[0]];
                    var below = k.PointsOf(r.Head).Select(i => k.PointAt(sBase, i)).Where(v => MathF.Abs(v.X) < 70 && v.Y < root2.Y - 60).ToList();
                    lips = below.Count > 0 ? new Vector3(0, below.Average(v => v.Y), below.Max(v => v.Z) + 8) : mouth;
                }
                else
                {
                    var tip = headPts.Where(v => MathF.Abs(v.X) < 70).ToList();
                    var most = tip.Count > 0 ? tip.Max(v => v.Z) : mouth.Z;
                    var low = tip.Where(v => v.Z > most - 60).DefaultIfEmpty(mouth).MinBy(v => v.Y);
                    lips = new Vector3(0, low.Y - 5, low.Z - 8);
                }
                // the coil high before the chest, a little to the left -- from the floor below, the gallery's music stand, before the player on
                // his right, stands over his right side -- as near the body (and the face under the trunk) as clears it, even under a long
                // snout: the balustrade before the player hides what is low or out towards it. Facing out a little to the left and up; the
                // bell raised ("bells up"), its mouth up beside the coil on the left, forward a little. (Held the other way round from a
                // horn's usual: the stand is on the player's right.) Big enough to read from the floor far below
                var radius = Math.Clamp(me.Height * 0.1f, 70, 120);
                var tube = MathF.Max(7, radius * 0.12f);
                var cy = lips.Y - radius * 1.25f;
                var cx = radius * 0.35f;
                var body = new[] { r.Hips, r.Torso, r.Chest, r.Shoulders, r.Head }.Where(b => b >= 0).Distinct().SelectMany(k.PointsOf).Select(i => k.PointAt(sBase, i)).ToList();
                float FrontAt(float y, float x, float half) => body.Where(v => MathF.Abs(v.Y - y) < half && MathF.Abs(v.X - x) < half * 1.1f).Select(v => v.Z).DefaultIfEmpty(front).Max();
                var centre = new Vector3(cx, cy, MathF.Max(FrontAt(cy, cx, radius * 1.2f) + tube * 2 + 4, lips.Z - radius * 2.6f));
                var held = new HornPlan(lips, centre, new Vector3(0.35f, 0.15f, 1), Vector3.UnitX, radius, centre, Exit: 95);
                var horn = held with { BellMouth = centre + held.R * (radius * 1.3f) + held.Up * (radius * 0.95f) + held.N * (radius * 0.25f) };
                // (stood on a riser, as high as keeps the head under the wall's top line on screen: the horn over the balustrade)
                var riser = Math.Clamp(GalleryTallest - headHigh - 20, 0, RiserHighest);
                var soles = Enumerable.Range(0, k.Bones).SelectMany(k.PointsOf).Select(i => k.PointAt(sBase, i)).Where(v => v.Y < 60 * sc).ToList();
                var leversOn = On(head, horn.Levers); var bellOn = On(head, horn.InBell);
                play.Right = (key, s) => leversOn(key, s);
                play.Left = (key, s) => bellOn(key, s);
                play.PoleR = new Vector3(-1, -0.8f, -0.2f); play.PoleL = new Vector3(1, -0.3f, -0.6f);
                // (the trunk's tip up before the brow, a little to the right: clear of the horn and the bell, and no higher than the head --
                // the riser has the rest)
                var trunkTip = trunk.Length > 0 ? sBase.Origin[trunk[0]] + new Vector3(-radius * 0.8f, radius * 2.4f, -radius * 0.1f) : Vector3.Zero;
                play.Body = (key, bones) =>
                {
                    // (the horn lifted on each bar's strong beat -- keys 0 and 6 -- and down through the bar; a breath at the two bars' end,
                    // the chest up, held into the downbeat; a little sway with the bar)
                    var lift = 4 * (1 + MathF.Cos(key * MathF.PI / 3)) / 2;
                    var breath = key == 10 ? 0.6f : key == 11 ? 1f : key == 0 ? 0.4f : 0;
                    var sway = MathF.Sin(key * MathF.PI / 6) * 2.5f;
                    bones[r.Root] = (1, new Vector3(0, riser + 6 * sc * breath, 0));
                    if (r.Torso != r.Hips && r.Torso != r.Head) Set(bones, r.Torso, new Vector3(-2.5f * breath, 0, sway));
                    if (r.Chest >= 0 && r.Chest != r.Head && r.Chest != r.Torso) Set(bones, r.Chest, new Vector3(-1.5f * breath, 0, 0));
                    if (r.Head != r.Hips && r.Head != r.Torso) Set(bones, r.Head, new Vector3(-lift, 0, -sway * 0.4f));
                    if (trunk.Length > 0) Curl(k, bones, trunk, trunkTip + new Vector3(0, 20 * Swell(key), 15 * MathF.Sin(key * MathF.PI / 6)));
                };
                // (made where the body as it stands has it -- where the hands' places were worked out -- bound to the head, so it lifts with it;
                // the riser under the soles, bound to the root that lifts the player onto it)
                play.Things = (m, s0) =>
                {
                    FrenchHorn(m.At(sBase), head, horn);
                    if (riser > 0 && soles.Count > 0)
                        Riser(m.At(sBase), r.Root, new Vector3(soles.Min(v => v.X) - 50, -riser, soles.Min(v => v.Z) - 50),
                            new Vector3(soles.Max(v => v.X) + 50, 0, soles.Max(v => v.Z) + 50), 14);
                };
                break;
            }
            case BallroomRoom.Instrument.Piano:
            {
                var y = KeysOver + 15;
                float Spread(int key) => MathF.Sin(key * MathF.PI / 6);
                play.Left = (key, s) => new Vector3((170 + 60 * Spread(key)) * sc, y - (key % 2 == 0 ? 14 : 0), KeysFront);
                play.Right = (key, s) => new Vector3((-150 - 70 * Spread(key + 3)) * sc, y - (key % 3 == 0 ? 14 : 0), KeysFront);
                play.PoleL = new Vector3(1, -0.4f, -0.5f); play.PoleR = new Vector3(-1, -0.4f, -0.5f);
                play.Body = (key, bones) => Sway(key, bones, 3);
                break;
            }
        }
        return play;
    }
}

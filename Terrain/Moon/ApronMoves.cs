using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using Dancers = LBAAssembler.Terrain.Ballroom.BallroomDancers;

namespace LBAAssembler.Terrain.Moon;

// What the Moon's crew outside do (ApronSuit): the game's own stand, walk and bounding run for the suit, and animations of their own, made by
// putting hands and feet where the work is -- on a barrow's handles, on a crank's handle going round, on a broom -- and finding each bone's
// turn (Ballroom's Reach). A walk with something in the hands is the game's walk, its stride drawn in, the arms put to the thing.
internal static class ApronMoves
{
    // (the suit's own, ANIM.HQR)
    public const int StandEntry = 1179, WalkEntry = 1184, BoundEntry = 1185;
    public const int Stand = 0, Walk = 1, Bound = 2,
        CarryWalk = 401, CarryStand = 402, RiseEmpty = 404, BendEmpty = 405, CrateUp = 406, SetTwo = 407, SetThree = 408, LeaveTwo = 409, LeaveThree = 403,
        TapGauge = 410, AtPump = 411,
        BarrowWalk = 420, BarrowStand = 421, Stroll = 422,
        LampBend = 430, LampWalk = 431, LampStand = 432,
        Sight = 440, Notes = 441,
        Spanner = 450, SpannerRest = 451,
        CatchBreath = 460, OnHeels = 461,
        CrankTurn = 470, CrankLean = 471,
        Sweep = 480, SweepWalk = 481, BroomLean = 482,
        Polish = 490, FromKnee = 491, ToKnee = 492, WipeVisor = 493,
        LookUp = 500, ArmsFolded = 501,
        WaveOn = 510, WandSky = 511, WandsLow = 512;

    // the bones of every animation: the suit's and a thing's three
    public const int AnimBones = 24;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly int[] ArmR = { ApronSuit.UpperR, ApronSuit.ForeR, ApronSuit.HandR }, ArmL = { ApronSuit.UpperL, ApronSuit.ForeL, ApronSuit.HandL };

    // One pose being made: the keyframe's bones, posed as it goes
    private sealed class Poser(Dancers.Skeleton k, List<(int Type, Vector3 Value)> key)
    {
        public readonly List<(int Type, Vector3 Value)> Key = key;
        private readonly Vector3 gripR = Dancers.Grip(k, ArmR), gripL = Dancers.Grip(k, ArmL);
        // the whole body shifted (the feet are put where they belong after it)
        public Poser Shift(float x, float y, float z) { var v = Key[ApronSuit.Root].Value; Key[ApronSuit.Root] = (1, v + V(x, y, z)); return this; }
        // a bone turned on from where the pose has it (degrees: x nods it forward, y turns it to his left, z leans it to his right)
        public Poser Turn(int bone, float x, float y = 0, float z = 0) { var (t, v) = Key[bone]; Key[bone] = (t, v + V(x, y, z)); return this; }
        public Poser Lean(float x, float y = 0, float z = 0) => Turn(ApronSuit.Torso, x, y, z);
        public Poser Head(float x, float y = 0, float z = 0) => Turn(ApronSuit.Head, x, y, z);
        // both feet: each ankle this far from where it is as he stands, the foot flat or its heel up (`tip`, degrees)
        public Poser Feet(Vector3 right, Vector3 left, float tipR = 0, float tipL = 0)
        {
            Leg(ApronSuit.ThighR, ApronSuit.ShinR, ApronSuit.FootR, right, tipR); Leg(ApronSuit.ThighL, ApronSuit.ShinL, ApronSuit.FootL, left, tipL);
            return this;
        }
        private void Leg(int thigh, int shin, int foot, Vector3 off, float tip)
        {
            var ankle = k.RestPivot(foot);
            Dancers.Reach(k, Key, thigh, shin, ankle, ankle + off, V(thigh == ApronSuit.ThighR ? -0.25f : 0.25f, 0, 1));
            var (s, c) = MathF.SinCos(tip * MathF.PI / 180);
            Key[foot] = k.Frame(k.Pose(Key), foot, new double[] { 1, 0, 0, 0, c, -s, 0, s, c });
            Key[foot + 1] = (Key[foot + 1].Type, Vector3.Zero);
        }
        // a hand's palm to a place, its elbow bent towards `pole`; `along`: which way what hangs down out of the fist as he stands (a wand, a
        // spanner) points; none, the hand straight on from the forearm
        public Poser HandR(Vector3 to, Vector3 pole, Vector3? along = null) => Arm(ArmR, gripR, to, pole, along);
        public Poser HandL(Vector3 to, Vector3 pole, Vector3? along = null) => Arm(ArmL, gripL, to, pole, along);
        private Poser Arm(int[] arm, Vector3 grip, Vector3 to, Vector3 pole, Vector3? along)
        {
            Key[arm[2]] = (0, Vector3.Zero);
            // (twice: the hand turned on its wrist brings the palm off the place, so the forearm is aimed again for where the palm is on it)
            var wrist = k.RestPivot(arm[2]);
            var palm = grip;
            for (var pass = 0; pass < 3; pass++)
            {
                Dancers.Reach(k, Key, arm[0], arm[1], palm, to, pole);
                if (along is not { } way) break;
                Key[arm[2]] = k.Aim(k.Pose(Key), arm[2], -Y, way);
                var s = k.Pose(Key);
                palm = k.Standing(s, arm[1], k.Place(s, arm[2], grip));
            }
            return this;
        }
        // a thing of its own (its bones Slide and Tool): its pivot brought to `at`, turned (degrees)
        public Poser Thing(Vector3 at, float x = 0, float y = 0, float z = 0)
        {
            Key[ApronSuit.Slide] = (1, at - k.RestPivot(ApronSuit.Tool));
            Key[ApronSuit.Tool] = (0, V(x, y, z));
            return this;
        }
        public Vector3 Place(int bone, Vector3 standing) => k.Place(k.Pose(Key), bone, standing);
        public Poser Wheel(float x, float y, float z) { Key[ApronSuit.Wheel] = (0, V(Wrap(x), Wrap(y), Wrap(z))); return this; }
        private static float Wrap(float d) { d %= 360; return d > 180 ? d - 360 : d < -180 ? d + 360 : d; }
    }

    // A body's animations: what it plays, made on its own skeleton (a body with a thing of its own has more bones than the suit)
    internal static List<CharacterAnim> For(int who, Body body, Func<int, byte[]> entry)
    {
        var k = ApronSuit.Bones(body);
        // (every animation here has the same bones, whichever body plays it: going from one with fewer to one with more, the engine reads the
        // new ones' values out of the wrong place -- ANIM.CPP. A thing of its own keeps where it is made while the game's animations play)
        CharacterAnim Read(int e, int generic, string name) { var a = CharacterAnim.Read(entry(e), AnimBones, generic, name); foreach (var key in a.Keys) key.Bones[ApronSuit.Slide] = (1, Vector3.Zero); return a; }
        var stand = Read(StandEntry, Stand, "stand");
        var walk = Read(WalkEntry, Walk, "walk");
        List<(int, Vector3)> Rest() => new(stand.Keys[0].Bones);
        CharacterAnim Make(int generic, string name, int loop, params (int Ms, Action<Poser> Do)[] keys)
        {
            var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = loop };
            foreach (var (ms, pose) in keys) { var p = new Poser(k, Rest()); pose(p); a.Keys.Add(new CharacterAnim.Key { Milliseconds = ms, Bones = p.Key }); }
            return a;
        }
        // the game's walk with its stride drawn in to `stride` of itself and its time stretched, the arms and what they hold put on by `hold`
        // (`round`: how many times the walk goes round in the animation -- a wheel's turns come out whole)
        CharacterAnim Walking(int generic, string name, float stride, float time, Action<Poser, int>? hold = null, int round = 1)
        {
            var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = walk.LoopFrame };
            var order = Enumerable.Range(0, walk.LoopFrame).Concat(Enumerable.Range(0, round).SelectMany(_ => Enumerable.Range(walk.LoopFrame, walk.Keys.Count - walk.LoopFrame))).ToList();
            for (var i = 0; i < order.Count; i++)
            {
                var from = walk.Keys[order[i]];
                var bones = Rest();
                for (var b = 1; b < ApronSuit.SuitBones; b++)
                {
                    var (type, w) = from.Bones[b]; var (st, r) = bones[b];
                    float Near(float x, float y) { var d = y - x; if ((type & 1) == 0) d = (d + 540) % 360 - 180; return x + d * stride; }
                    if (st == type) bones[b] = (type, V(Near(r.X, w.X), Near(r.Y, w.Y), Near(r.Z, w.Z)));
                }
                var p = new Poser(k, bones);
                hold?.Invoke(p, i);
                a.Keys.Add(new CharacterAnim.Key { Milliseconds = (int)(from.Milliseconds * time), Step = from.Step * stride, Bones = p.Key });
            }
            return a;
        }
        // hanging arms swung a little
        Vector3 HangR(float x = 0, float y = 0, float z = 0) => V(-330 + x, 420 + y, 10 + z);
        Vector3 HangL(float x = 0, float y = 0, float z = 0) => V(330 + x, 420 + y, 10 + z);
        Vector3 BackR = V(-0.5f, 0, -1), BackL = V(0.5f, 0, -1), OutR = V(-1, -0.4f, 0), OutL = V(1, -0.4f, 0);

        var made = new List<CharacterAnim>();
        switch (who)
        {
            case ApronSuit.Loader:
            case ApronSuit.LoaderCrate:
            {
                // the crate where the chest has it, a hand under each side of it
                void Carry(Poser p, Vector3 at, float tilt = 0)
                {
                    p.Thing(at, tilt);
                    var under = V(ApronSuit.CrateSize.X / 2 + 22, -120, -10);
                    p.HandR(at + V(-under.X, under.Y, under.Z), V(-1, -0.6f, -0.6f)).HandL(at + under, V(1, -0.6f, -0.6f));
                }
                Vector3 Chest(Poser p) => p.Place(ApronSuit.Torso, ApronSuit.Carried);
                // bent to the lighter's lane with it (the crate at rest on its rollers): hips back and down, knees out, the arms straight to it
                void Low(Poser p, float t)
                {
                    p.Shift(0, -190 * t, -150 * t).Lean(34 * t).Head(-14 * t).Feet(V(-50 * t, 0, 0), V(50 * t, 0, 30 * t));
                    Carry(p, Vector3.Lerp(Chest(p), V(0, ApronThings.AtRest.Y, 560), t));
                }
                made.Add(Walking(CarryWalk, "carries a crate", 0.5f, 1.6f, (p, i) => { p.Lean(-5); Carry(p, Chest(p) + V(0, i % 2 == 0 ? 6 : -10, 0)); }));
                made.Add(Make(CarryStand, "stands with a crate", 0,
                    (900, p => { p.Lean(-5); Carry(p, Chest(p)); }), (1100, p => { p.Shift(0, -14, 0).Lean(-3, 3).Head(4, -14).Feet(default, default); Carry(p, Chest(p) - Y * 12); }),
                    (900, p => { p.Lean(-5); Carry(p, Chest(p)); }), (420, p => { p.Shift(0, -26, 0).Lean(-1).Feet(default, default); Carry(p, Chest(p) - Y * 40); }),
                    (260, p => { p.Lean(-8); Carry(p, Chest(p) + Y * 34); })));
                // up to the stack with it: on to its second course at the waist, on to its third a shove with straight arms; then the hands
                // come away from it (the stack has it by then) and he steps back on his heels
                void Set(Poser p, int course, float t)
                {
                    var (two, y) = (course == 2, (course - 0.5f) * ApronThings.Course);
                    p.Shift(0, two ? -60 * t : 10 * t, two ? -30 * t : 40 * t).Lean(-5 + (two ? 25 : 14) * t).Head(two ? 6 * t : -10 * t).Feet(V(0, 0, 40 * t), V(0, 0, -60 * t));
                    Carry(p, Vector3.Lerp(Chest(p), V(0, y, 560), t));
                }
                foreach (var course in new[] { 2, 3 })
                {
                    var c = course;
                    made.Add(Make(c == 2 ? SetTwo : SetThree, "sets a crate on the stack", 4, (180, p => Set(p, c, 0)), (300, p => { p.Lean(-9); Carry(p, Chest(p) + Y * (c == 3 ? 70 : 26)); }), (380, p => Set(p, c, 0.65f)), (260, p => Set(p, c, 1)), (200, p => Set(p, c, 1))));
                    made.Add(Make(c == 2 ? LeaveTwo : LeaveThree, "lets go of it", 3, (120, p => Set(p, c, 1)), (260, p => p.Lean(6).HandR(V(-330, (c - 0.5f) * ApronThings.Course - 60, 330), OutR).HandL(V(330, (c - 0.5f) * ApronThings.Course - 60, 330), OutL)),
                        (380, p => p.Lean(-6).HandR(HangR(-10, 40, 60), BackR).HandL(HangL(10, 40, 60), BackL)), (260, p => p.HandR(HangR(), BackR).HandL(HangL(), BackL))));
                }
                made.Add(Make(CrateUp, "lifts a crate", 3, (200, p => Low(p, 1)), (460, p => Low(p, 0.6f)), (420, p => { p.Lean(-9); Carry(p, Chest(p) + Y * 20); }), (300, p => { p.Lean(-5); Carry(p, Chest(p)); })));
                made.Add(Make(RiseEmpty, "straightens up", 3, (160, p => Low(p, 1)), (400, p => p.Shift(0, -70, -60).Lean(16).Feet(V(-20, 0, 0), V(20, 0, 0)).HandR(HangR(20, 60, 160), BackR).HandL(HangL(-20, 60, 160), BackL)),
                    (420, p => p.Lean(-9).Head(-8).HandR(V(-240, 640, -190), OutR).HandL(V(240, 640, -190), OutL)), (520, p => p.HandR(HangR(), BackR).HandL(HangL(), BackL))));
                made.Add(Make(BendEmpty, "bends to a crate", 2, (200, p => p.HandR(HangR(), BackR).HandL(HangL(), BackL)), (420, p => Low(p, 0.6f)), (360, p => Low(p, 1))));
                break;
            }
            case ApronSuit.FuelHand:
            {
                // a dead gauge on the bowser before him, at (0, 980, 470): three taps of the spanner's end, a look at it, a slump
                Vector3 tap = V(-60, 1010, 330), draw = V(-190, 1060, 170); var way = V(0.35f, 0.15f, 1);
                void At(Poser p, Vector3 r, float lean, float nod, float turn = 0) => p.Lean(lean, 6).Head(nod, turn).HandR(r, V(-1, -0.7f, 0), way).HandL(V(300, 900, 330), V(1, -0.6f, 0));
                made.Add(Make(TapGauge, "taps a dead gauge", 0,
                    (500, p => At(p, draw, 6, 4)), (150, p => At(p, tap, 9, 8)), (170, p => At(p, draw, 7, 8)), (150, p => At(p, tap, 9, 8)), (170, p => At(p, draw, 7, 8)), (150, p => At(p, tap, 10, 8)),
                    (520, p => At(p, tap, 20, 12, 10)), (900, p => At(p, tap, 21, 14, -12)),
                    (500, p => p.Lean(-3).Head(-10, 14).HandR(HangR(-10, 30, 40), BackR, V(0, -0.6f, 1)).HandL(V(300, 900, 330), V(1, -0.6f, 0))),
                    (420, p => p.Lean(-2).Head(-6, -18).HandR(HangR(-10, 30, 40), BackR, V(0, -0.6f, 1)).HandL(V(300, 900, 330), V(1, -0.6f, 0))),
                    (420, p => p.Lean(-2).Head(-6, 16).HandR(HangR(-10, 30, 40), BackR, V(0, -0.6f, 1)).HandL(V(300, 900, 330), V(1, -0.6f, 0)))));
                // at the pump while she fills: a hand on the bowser, the spanner on his shoulder, a look at the ship and back
                void Fill(Poser p, float turn, float lean, float up) => p.Shift(14, 0, 0).Lean(lean, 4, 3).Head(-4 + up, turn).Feet(default, V(20, 0, 60)).HandR(V(-250, 690, 30), V(-1, 0.1f, -0.5f), V(0.1f, -0.3f, 1)).HandL(V(300, 900, 330), V(1, -0.6f, 0));
                made.Add(Make(AtPump, "stands at the pump", 0, (900, p => Fill(p, 6, 2, 0)), (700, p => Fill(p, 44, 1, -4)), (1300, p => Fill(p, 46, 0, -6)), (700, p => Fill(p, 0, 4, 8)), (1200, p => Fill(p, -4, 5, 10))));
                break;
            }
            case ApronSuit.Barrow:
            {
                Vector3 pivot = V(0, 175, 1330);
                // (the barrow lifted by its handles on its wheel: `up` degrees off its legs)
                void Push(Poser p, float up, float roll)
                {
                    p.Thing(pivot, up).Wheel(roll, 0, 0);
                    p.HandR(p.Place(ApronSuit.Tool, ApronSuit.HandleR), V(-0.35f, -0.2f, -1), V(0, -0.35f, 1)).HandL(p.Place(ApronSuit.Tool, ApronSuit.HandleL), V(0.35f, -0.2f, -1), V(0, -0.35f, 1));
                }
                // (twice round the walk: eight keyframes of 135 degrees, three whole turns of the wheel)
                made.Add(Walking(BarrowWalk, "pushes a barrow", 0.55f, 1.25f, (p, i) => { p.Lean(8).Head(-6); Push(p, 5 + (i % 2 == 0 ? 0.6f : -0.6f), i * 135); }, 2));
                made.Add(Make(BarrowStand, "stands at the barrow", 0, (1000, p => { p.Lean(3); Push(p, 0, 0); }), (900, p => { p.Lean(1).Head(-6, 26); Push(p, 0, 0); }), (1300, p => { p.Lean(1).Head(-6, 28); Push(p, 0, 0); }), (900, p => { p.Lean(4).Head(4, -8); Push(p, 0, 0); })));
                break;
            }
            case ApronSuit.Driver:
                // beside the cart that drives itself: an easy walk, his head round to it now and then
                made.Add(Walking(Stroll, "walks beside the cart", 0.55f, 1.25f));
                break;
            case ApronSuit.LampLit:
            case ApronSuit.LampPole:
            {
                // the pole carried upright by his right hand; the lamp a lantern on a short post before him, the near side of its light at
                // (0, 300, 470): the pole brought down to it, over the hand it turns in (its own angles: nodded forward, then across)
                void Held(Poser p, Vector3 at, float down, float across = 0) { p.Thing(at, down, 0, across); p.HandR(p.Place(ApronSuit.Tool, Vector3.Zero), V(-1, -0.4f, -0.6f)); }
                void Upright(Poser p, float sway = 0) => Held(p, V(-330, 760 + sway, 190), 7);
                made.Add(Walking(LampWalk, "walks with the pole", 0.7f, 1.2f, (p, i) => Upright(p, i % 2 == 0 ? 8 : -8)));
                made.Add(Make(LampStand, "stands with the pole", 0, (900, p => { Upright(p); p.HandL(HangL(), BackL); }), (1100, p => { p.Shift(0, -12, 0).Head(-6, 14).Feet(default, default); Upright(p, -10); p.HandL(HangL(0, 10, 20), BackL); })));
                void Bend(Poser p, float t, float dab)
                {
                    p.Shift(0, -50 * t, -60 * t).Lean(18 * t, 6 * t).Head(4 * t).Feet(V(0, 0, -40 * t), V(20 * t, 0, 90 * t));
                    Held(p, Vector3.Lerp(V(-330, 760, 190), V(-225, 810, 110), t), 7 + 129 * t + dab, -18 * t);
                    p.HandL(Vector3.Lerp(HangL(), V(270, 600, 90), t), OutL);
                }
                made.Add(Make(LampBend, "bends to a lamp", 11, (200, p => Bend(p, 0, 0)), (260, p => Bend(p, 0.3f, 0)), (260, p => Bend(p, 0.65f, 0)), (300, p => Bend(p, 1, 0)), (300, p => Bend(p, 1, -7)), (260, p => Bend(p, 1, 3)), (300, p => Bend(p, 1, -5)), (700, p => Bend(p, 1, 0)),
                    (300, p => Bend(p, 0.65f, 0)), (300, p => Bend(p, 0.3f, 0)), (300, p => Bend(p, 0, 0)), (420, p => { Bend(p, 0, 0); p.Head(-8); })));
                break;
            }
            case ApronSuit.Surveyor:
            {
                // the tripod before him, its eyepiece at (0, 1130, 300) (ApronThings.Tripod): stooped to it, a hand on its knob, a turn of it now and then
                void Look(Poser p, float turn, float dip, float knob) => p.Shift(0, -40, -60).Lean(24 + dip, turn).Head(-8, -turn * 0.5f).Feet(V(-10, 0, -60), V(10, 0, 70)).HandR(V(-190, 1000 + knob, 330), V(-1, -0.8f, 0), V(0, 0.4f, 1)).HandL(V(300, 800, 170), V(1, -0.5f, -0.4f), V(-0.9f, 0.3f, 0.4f));
                made.Add(Make(Sight, "looks through the tripod", 0, (800, p => Look(p, 0, 0, 0)), (900, p => Look(p, 5, 2, 16)), (700, p => Look(p, 5, 3, -14)), (900, p => Look(p, -4, 2, 6)), (1300, p => Look(p, -4, 2, 6))));
                // upright, the notebook before his chest, the pencil across it
                void Note(Poser p, float x, float nod, float turn = 0) => p.Lean(4).Head(10 + nod, turn).HandL(V(120, 830, 360), V(1, -0.6f, -0.2f), V(-0.85f, 0.35f, 0.4f)).HandR(V(-60 + x, 930 - x * 0.12f, 430), V(-1, -0.5f, 0.1f), V(0.55f, -0.75f, 0.3f));
                made.Add(Make(Notes, "writes it down", 0, (500, p => Note(p, -40, 4)), (180, p => Note(p, -10, 5)), (160, p => Note(p, 10, 4)), (180, p => Note(p, 30, 5)), (260, p => Note(p, -40, 4)), (180, p => Note(p, -10, 5)), (180, p => Note(p, 20, 4)),
                    (500, p => Note(p, 26, -18, 12)), (900, p => Note(p, 26, -20, 14))));
                break;
            }
            case ApronSuit.Mechanic:
            {
                // on one knee by the rover, the spanner on a nut under its side at (0, 470, 470): pull after pull, then a peer under it
                void Kneel(Poser p, float turn, float lean, Vector3 r, Vector3 along, float nod = 0) => p.Shift(0, -285, -40).Lean(lean, turn).Head(nod, turn).Feet(V(10, 40, -250), V(20, 0, 170), 62).HandR(r, V(-1, 0.1f, -0.4f), along).HandL(V(230, 640, 420), V(1, -0.3f, -0.2f));
                made.Add(Make(Spanner, "works under the rover", 0, (420, p => Kneel(p, 0, 16, V(-230, 470, 400), V(0.8f, 0.1f, 0.6f))), (300, p => Kneel(p, -8, 14, V(-200, 660, 380), V(0.7f, -0.6f, 0.5f))), (420, p => Kneel(p, 0, 16, V(-230, 470, 400), V(0.8f, 0.1f, 0.6f))),
                    (300, p => Kneel(p, -8, 14, V(-200, 660, 380), V(0.7f, -0.6f, 0.5f))), (440, p => Kneel(p, 0, 16, V(-230, 470, 400), V(0.8f, 0.1f, 0.6f))),
                    (600, p => Kneel(p, 10, 34, V(-250, 420, 330), V(0.6f, -0.3f, 0.7f), 10)), (900, p => Kneel(p, 14, 36, V(-250, 420, 330), V(0.6f, -0.3f, 0.7f), 14)), (500, p => Kneel(p, 4, 14, V(-300, 420, 250), V(0.2f, -0.6f, 0.7f), -10))));
                made.Add(Make(SpannerRest, "leans on the rover", 0, (900, p => p.Lean(-2, 0, -5).HandL(V(330, 860, 230), OutL).HandR(HangR(10, 60, 80), BackR, V(0, -0.5f, 1))),
                    (1100, p => p.Lean(-3, 4, -5).Head(-6, 18).HandL(V(330, 860, 230), OutL).HandR(HangR(10, 40, 100), BackR, V(0, -0.3f, 1)))));
                break;
            }
            case ApronSuit.Runner:
            {
                // his breath back, bent with his hands on his knees; the chit held out at the door
                void Pant(Poser p, float t) => p.Shift(0, -60, -90).Lean(36 - 7 * t).Head(-20 + 5 * t).Feet(V(-40, 0, 0), V(40, 0, 30)).HandR(V(-150, 440 + 14 * t, 190), V(-1, 0.2f, -0.6f)).HandL(V(150, 440 + 14 * t, 220), V(1, 0.2f, -0.6f));
                made.Add(Make(CatchBreath, "catches his breath", 0, (330, p => Pant(p, 0)), (330, p => Pant(p, 1)), (330, p => Pant(p, 0)), (330, p => Pant(p, 1)), (330, p => Pant(p, 0)), (330, p => Pant(p, 1))));
                // up and down on his toes, hands behind him
                void Rock(Poser p, float t, float turn) => p.Shift(0, 34 * t, 20 * t).Lean(-4).Head(-4, turn).Feet(V(0, 34 * t, 0), V(0, 34 * t, 0), 16 * t, 16 * t).HandR(V(-90, 640, -330), V(-1, 0, -0.4f)).HandL(V(90, 620, -340), V(1, 0, -0.4f));
                made.Add(Make(OnHeels, "waits on his toes", 0, (700, p => Rock(p, 0, 0)), (420, p => Rock(p, 1, 6)), (420, p => Rock(p, 0, 10)), (420, p => Rock(p, 1, 0)), (600, p => Rock(p, 0, -14)), (1200, p => Rock(p, 0, -18))));
                break;
            }
            case ApronSuit.Keeper:
            {
                // both hands on the handle as the wheel goes round (45 degrees a keyframe, the way a right hand turns it), his back and knees with it
                void Turned(Poser p, float deg)
                {
                    var h = ApronSuit.CrankHandle(deg);
                    var low = (h.Y - ApronSuit.CrankAxle.Y) / ApronSuit.CrankRadius;
                    p.Shift(h.X * 0.16f, -46 + 34 * low, 10).Lean(15 - 11 * low, h.X * 0.05f, -h.X * 0.03f).Head(-6 - 5 * low).Feet(V(-60, 0, -30), V(60, 0, 70)).Wheel(0, 0, deg);
                    p.HandR(h + V(-34, -10, -34), V(-1, -0.9f, -0.3f)).HandL(h + V(34, 10, 34), V(1, -0.9f, -0.3f));
                }
                made.Add(Make(CrankTurn, "turns the crank", 0, Enumerable.Range(0, 8).Select(i => (i is >= 1 and <= 4 ? 210 : 260, (Action<Poser>)(p => Turned(p, -45 * i)))).ToArray()));
                // idle: an elbow on the wheel's rim, the other hand on his hip, a foot crossed, a slow look round
                void Easy(Poser p, float turn, float dip) => p.Shift(-40, -10, 40).Lean(9 + dip, 0, 9).Head(-4, turn, -7).Feet(V(150, 34, 60), V(0, 0, 0), 34).HandR(V(-80, 1165, 560), V(-1, 0.3f, -0.4f)).HandL(V(235, 700, -30), V(1, 0, -0.5f)).Wheel(0, 0, 0);
                made.Add(Make(CrankLean, "leans on the crank", 0, (1200, p => Easy(p, 8, 0)), (900, p => Easy(p, 34, 1)), (1500, p => Easy(p, 36, 1)), (900, p => Easy(p, -16, 0)), (1300, p => Easy(p, -18, 2))));
                break;
            }
            case ApronSuit.Sweeper:
            {
                // the broom held by its end and its middle, pushed from his right across to his left
                void Stroke(Poser p, float t, float lift = 0)
                {
                    // (its head at x from -330 to 330 before him, the handle back up to his hands at chest height)
                    Vector3 head = V(-300 + 620 * t, 26 + lift, 640 + 90 * MathF.Sin(t * MathF.PI)), grip = V(-90 + 150 * t, 860, 250);
                    var d = Vector3.Normalize(head - grip);
                    // (the handle, -y as it is made, along d; its head kept level across: x then z turns, as the engine makes them)
                    var gamma = MathF.Asin(Math.Clamp(d.X, -1, 1)); var alpha = MathF.Atan2(-d.Z, -d.Y);
                    p.Thing(head - d * ApronSuit.BroomLong, alpha * 180 / MathF.PI, 0, gamma * 180 / MathF.PI);
                    p.HandL(p.Place(ApronSuit.Tool, V(0, 170, 0)), V(1, -0.4f, -0.2f)).HandR(p.Place(ApronSuit.Tool, V(0, -260, 0)), V(-1, -0.4f, -0.2f));
                }
                void Body(Poser p, float t) => p.Lean(15, -16 + 32 * t).Head(2, 8 - 16 * t);
                void Swing(Poser p, float t, float lift = 0) { p.Shift(0, -34, -20); Body(p, t); p.Feet(V(-20, 0, -40), V(20, 0, 60)); Stroke(p, t, lift); }
                made.Add(Make(Sweep, "sweeps", 0, (260, p => Swing(p, 0)), (240, p => Swing(p, 0.5f)), (260, p => Swing(p, 1)), (260, p => Swing(p, 0.5f, 120))));
                made.Add(Walking(SweepWalk, "sweeps along", 0.4f, 1.35f, (p, i) => { var t = i % 2 == 0 ? 0 : 1; Body(p, t); Stroke(p, t, 0); }));
                // both hands on the end of the handle, his weight on it
                void Stop(Poser p, float turn, float dip)
                {
                    p.Shift(0, -10 - dip, 40).Lean(13).Head(-10, turn).Feet(default, V(0, 0, 60));
                    p.Thing(V(0, ApronSuit.BroomLong + 34, 400), 4);
                    p.HandR(p.Place(ApronSuit.Tool, V(-14, 250, 0)), OutR).HandL(p.Place(ApronSuit.Tool, V(14, 320, 0)), OutL);
                }
                made.Add(Make(BroomLean, "leans on the broom", 0, (1000, p => Stop(p, 0, 0)), (900, p => Stop(p, 22, 6)), (1400, p => Stop(p, 24, 6)), (900, p => Stop(p, -12, 0))));
                break;
            }
            case ApronSuit.PitCrew:
            {
                // on one knee, the rag going round on a wheel before him at (0, 420, 470)
                void Down(Poser p, float t) => p.Shift(0, -285 * t, -40 * t).Lean(20 * t).Head(4 * t).Feet(V(10 * t, 40 * t, -250 * t), V(20 * t, 0, 170 * t), 62 * t);
                void Rub(Poser p, float a) { var (s, c) = MathF.SinCos(a * MathF.PI / 180); Down(p, 1); p.Lean(3 * s, 3 * c).HandR(V(-60 + 105 * c, 430 + 105 * s, 450), V(-1, 0, -0.4f), V(0.1f, -0.5f, 1)).HandL(V(180, 420, 330), V(1, -0.2f, -0.3f)); }
                made.Add(Make(Polish, "polishes a wheel", 0, Enumerable.Range(0, 6).Select(i => (190, (Action<Poser>)(p => Rub(p, i * 60)))).ToArray()));
                made.Add(Make(FromKnee, "gets up off his knee", 2, (200, p => Rub(p, 0)), (420, p => { Down(p, 0.55f); p.HandR(HangR(20, 60, 90), BackR).HandL(V(150, 560, 260), V(1, -0.2f, -0.3f)); }), (460, p => p.HandR(HangR(), BackR).HandL(HangL(), BackL))));
                made.Add(Make(ToKnee, "kneels", 2, (200, p => p.HandR(HangR(), BackR).HandL(HangL(), BackL)), (420, p => { Down(p, 0.55f); p.HandR(HangR(20, 60, 90), BackR).HandL(V(150, 560, 260), V(1, -0.2f, -0.3f)); }), (440, p => Rub(p, 0))));
                // the rag across his visor and back, twice, then a look at the rag, and at the car
                void Wipe(Poser p, float x, float nod = 6) => p.Lean(-2).Head(nod, x * 0.03f).HandR(V(x, 1300, 330), V(-1, -0.6f, 0.1f), V(0.5f, 0.4f, 0.2f)).HandL(HangL(), BackL);
                made.Add(Make(WipeVisor, "wipes his visor", 8, (460, p => Wipe(p, -170)), (260, p => Wipe(p, 70)), (260, p => Wipe(p, -170)), (260, p => Wipe(p, 70)), (260, p => Wipe(p, -150)),
                    (460, p => p.Lean(2).Head(16, 10).HandR(V(-130, 900, 420), V(-1, -0.6f, 0), V(0.2f, -1, 0.3f)).HandL(HangL(), BackL)), (800, p => p.Lean(2).Head(18, 10).HandR(V(-130, 900, 420), V(-1, -0.6f, 0), V(0.2f, -1, 0.3f)).HandL(HangL(), BackL)),
                    (420, p => p.Head(-4, -10).HandR(HangR(), BackR).HandL(HangL(), BackL)), (700, p => p.HandR(HangR(), BackR).HandL(HangL(), BackL))));
                break;
            }
            case ApronSuit.Electrician:
            {
                // his head back to look up at the dark lights, a hand over his visor, and a shake of it
                void Up(Poser p, float turn, float hand) => p.Lean(-13).Head(-20, turn).HandR(Vector3.Lerp(HangR(), V(-140, 1420, 300), hand), V(-1, 0, -0.1f), hand > 0.5f ? V(1, 0.1f, 0.2f) : null).HandL(V(235, 700, -30), V(1, 0, -0.5f));
                void No(Poser p, float turn) => p.Lean(2).Head(8, turn).HandR(HangR(), BackR).HandL(V(235, 700, -30), V(1, 0, -0.5f));
                made.Add(Make(LookUp, "looks up at the lights", 0, (600, p => Up(p, 0, 0)), (500, p => Up(p, 0, 1)), (900, p => Up(p, 12, 1)), (900, p => Up(p, -14, 1)), (700, p => Up(p, 0, 1)), (600, p => No(p, 0)), (240, p => No(p, 24)), (280, p => No(p, -24)), (280, p => No(p, 24)), (280, p => No(p, -24)), (700, p => No(p, 0))));
                void Fold(Poser p, float nod, float turn, float dip = 0) => p.Shift(18, -dip, 0).Lean(-4, 0, 3).Head(nod, turn).Feet(default, V(30, 0, 90)).HandR(V(170, 900, 300), V(-1, -0.7f, 0.5f)).HandL(V(-170, 960, 320), V(1, -0.7f, 0.5f));
                made.Add(Make(ArmsFolded, "stands with his arms folded", 0, (1100, p => Fold(p, 0, 0)), (420, p => Fold(p, 12, 0)), (420, p => Fold(p, -4, 0)), (900, p => Fold(p, -12, 14, 6)), (1500, p => Fold(p, -13, 16, 6))));
                break;
            }
            case ApronSuit.Marshal:
            {
                // come on: both arms out and up, the forearms beckoning together; the wands straight on from his fists
                void On(Poser p, float t)
                {
                    // (t 0: forearms forward and level, 1: straight up)
                    var a = (12 + 78 * t) * MathF.PI / 180; var (s, c) = MathF.SinCos(a);
                    Vector3 fore = V(0, s, c);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        Vector3 elbow = V(side * 480, 1080, 120), hand = elbow + fore * 330 + V(-side * 40, 0, 0);
                        if (side < 0) p.HandR(hand, V(-1, -0.55f, 0), fore + V(0.12f, 0, 0)); else p.HandL(hand, V(1, -0.55f, 0), fore - V(0.12f, 0, 0));
                    }
                    p.Lean(-3 - 3 * t).Head(-4);
                }
                // (the arms are put on after the lean)
                void Beckon(Poser p, float t) { p.Lean(0); On(p, t); }
                made.Add(Make(WaveOn, "waves the car on", 0, (260, p => Beckon(p, 0)), (280, p => Beckon(p, 1)), (300, p => Beckon(p, 0.9f)), (240, p => Beckon(p, 0.3f))));
                // at the sky: one wand round and round over his head, his face up
                void Sky(Poser p, float a)
                {
                    var (s, c) = MathF.SinCos(a * MathF.PI / 180);
                    p.Lean(-9).Head(-22, 4 * s).HandL(HangL(40, 40, 60), BackL, V(0.25f, -1, 0.2f)).HandR(V(-240 + 90 * c, 1640, 60 + 90 * s), V(-1, 0, 0), V(-0.05f + 0.55f * c, 1, 0.1f + 0.55f * s));
                }
                made.Add(Make(WandSky, "waves at the sky", 0, Enumerable.Range(0, 8).Select(i => (170, (Action<Poser>)(p => Sky(p, i * 45)))).ToArray()));
                // at ease: the wands down before him, crossed, a look along the pad
                void Ease(Poser p, float turn, float dip) => p.Shift(0, -dip, 0).Lean(2).Head(0, turn).Feet(default, default).HandR(V(-190, 500 - dip, 250), V(-0.5f, 0, -1), V(0.42f, -1, 0.35f)).HandL(V(190, 500 - dip, 280), V(0.5f, 0, -1), V(-0.42f, -1, 0.35f));
                made.Add(Make(WandsLow, "stands with the wands down", 0, (1000, p => Ease(p, 0, 0)), (800, p => Ease(p, 28, 8)), (1200, p => Ease(p, 30, 8)), (800, p => Ease(p, -24, 0)), (1200, p => Ease(p, -26, 6))));
                break;
            }
        }
        return new[] { stand, walk, Read(BoundEntry, Bound, "bounds") }.Concat(made).ToList();
    }
}

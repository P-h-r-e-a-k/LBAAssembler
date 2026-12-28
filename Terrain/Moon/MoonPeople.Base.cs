using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Moon.MoonGear;

namespace LBAAssembler.Terrain.Moon;

// The base's other half: HAL's two acolytes, the cable layer and his drum, the storeman, the porter and his trolley (scene 23); the night
// porter and the cleaner (54); Dispatch's (31) -- the dispatcher, the one going home, the hostess with the Cup's case, the tea trolley
// (MoonPeople).
internal static partial class MoonPeople
{
    private static readonly int[] FrancoSpare = { 20, 21, 22, 23, 24, 26, 27 }, DissidentSpare = { 20, 21, 22, 23, 24, 25, 26, 27, 28 }, EsmerSpare = { 19, 20, 21, 22, 23, 24, 25, 26, 27 };

    // ---- 24, 25: HAL's acolytes at the foot of his stairs, a stole round their necks with a fuse sewn on each end, before the candle
    // (MoonBaseProps.Shrine): they bow to it, one after the other; one keeps his spanner upright before him as if it were a taper
    private static void MakeAcolytes(Cast c)
    {
        foreach (var tool in new[] { false, true })
        {
            var r = c.Rig(tool ? MoonRig.FrancoWithSpanner : MoonRig.GreyFranco, tool ? "the acolyte with a spanner" : "the acolyte");
            var stand = c.Anim(FrancoStand, r);
            var cloth = tool ? Sea : new Finish(68, 0.6f);
            r.Dress(r.Chest, m =>
            {
                foreach (var s in new[] { -1f, 1f })
                {
                    // (over the shoulder from behind the neck, down the front, over his round belly)
                    var line = new[] { V(s * 40, 1000, -128), V(s * 72, 1012, -40), V(s * 78, 990, 70), V(s * 74, 930, 128), V(s * 70, 800, 146), V(s * 72, 660, 150), V(s * 74, 545, 152) };
                    ModelKit.Loft(m, line.Select((p, i) => { var w = 27 + 1.6f * i; return new[] { p + V(-w, 0, i is > 0 and < 3 ? 0 : -2), p + V(0, 0, 5), p + V(w, 0, i is > 0 and < 3 ? 0 : -2) }; }).ToArray(), false, (_, _) => cloth, towards: i => line[i] + (i < 2 ? V(0, 900, i == 0 ? -300 : 0) : V(0, 60, 900)));
                    // (a fuse on the end of it: glass, two brass caps)
                    var f = line[^1] + V(0, 52, 10);
                    Round(m, f, Y, 11, 40, Glass, null, 6, 0.05f);
                    foreach (var e in new[] { -26f, 26f }) Round(m, f + V(0, e, 0), Y, 13, 14, Gold, null, 6);
                    Mark(m, 104, Z, line[^1] + V(-36, 4, 8), line[^1] + V(36, 4, 8), line[^1] + V(36, 12, 8), line[^1] + V(-36, 12, 8));
                }
            });
            MoonPose At(double t, bool awake)
            {
                // a bow, held; up, his hands lifted; the second acolyte's is slower and deeper
                var bow = awake ? Hold(t, 0.1, 0.2, 0.28, 0.4) * 0.45f : tool ? Hold(t, 0.08, 0.3, 0.5, 0.72) : Hold(t, 0.06, 0.2, 0.32, 0.46) + Hold(t, 0.5, 0.62, 0.72, 0.86);
                var p = Still(r, stand, FrancoSpare).Add(r.Hips, 2 + 44 * bow, 0, 0).Lift(-20 * bow, -30 * bow).Add(r.Head, (awake ? -8 : 4) + 16 * bow, awake ? 14 * S(t) : 0, 0).Add(r.Chest, 1.4 * S(t * 3), 0, 0);
                foreach (var side in new[] { 0, 1 }) p.Leg(side, V((side == 0 ? 1 : -1) * 0.1f, -1, 0.05f - 0.12f * bow), V(0, -1, 0));
                // hands: joined at the chest; the one with the spanner holds it up in both
                float a = bow * 44 * MathF.PI / 180, high = awake ? 760 : 700;
                Vector3 Before(float x, float y, float z) { var hip = V(0, 366 - 20 * bow, -30 * bow); var q = V(x, y - 366, z); return hip + V(q.X, q.Y * MathF.Cos(a) - q.Z * MathF.Sin(a), q.Y * MathF.Sin(a) + q.Z * MathF.Cos(a)); }
                Vector3 Dir(float x, float y, float z) => Vector3.Normalize(V(x, y * MathF.Cos(a) - z * MathF.Sin(a), y * MathF.Sin(a) + z * MathF.Cos(a)));
                if (tool)
                {
                    // (the spanner is the game's own, across his -x fist: the fist turned so that it stands up)
                    p.Arm(1, Before(-26, high - 30, 268), Dir(0.95f, 0.1f, 0.35f), Dir(-0.1f, 1, 0.1f), V(-1, -0.5f, -0.2f));
                    p.Arm(0, Before(34, high - 100, 262), Dir(-0.9f, 0.1f, 0.4f), Dir(0, 1, 0), V(1, -0.5f, -0.2f));
                }
                else p.BothArms(Before(26, high, 262), Dir(-0.34f, 0.8f, 0.5f), Dir(-1, 0, 0), V(1, -0.6f, -0.2f));
                return p;
            }
            var who = tool ? AcolyteTool : Acolyte;
            c.Add(who, tool ? "HAL's acolyte with a spanner" : "HAL's acolyte", r, Square(210, 1300), default,
                Cycle(Anim(who, 0), "bowing to the cabinet", tool ? 34 : 38, 230, t => At(t, false)), Cycle(Anim(who, 1), "standing by, his hands joined", 30, 330, t => At(t, true)));
        }
    }

    // ---- 26: the cable layer: he rolls a drum of cable before him, which turns, the cable it has paid out behind it on the floor; when the
    // job is done he stands by it, an arm on its rim
    private static void MakeCableLayer(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the cable layer");
        CharacterAnim stand = c.Anim(FrancoStand, r), walk = c.Anim(FrancoWalk, r);
        const float z = 2 * DrumBetween;
        // a coil of the thin stuff over his shoulder
        r.Dress(r.Chest, m =>
        {
            foreach (var k in new[] { 0, 1, 2 })
                Tube(m, 11, k == 1 ? Orange : Rubber, 5, Enumerable.Range(0, 15).Select(i =>
                {
                    var a = i * MathF.Tau / 14; var u = MathF.Cos(a); var v = MathF.Sin(a);
                    return V(-20 + 176 * u * 0.94f - 6 * k, 760 + 252 * u + 10 * k, (158 + 6 * k) * v);
                }).ToArray());
        });
        var drum = r.Prop(0, V(0, DrumR, z), m => Put(m, V(0, DrumR, z), () => CableDrum(m)));
        // (what it has just paid out, from its foot back between his feet)
        r.Dress(0, m => Tube(m, 17, Rubber, 5, Curve(2, V(0, 72, z - 36), V(0, 24, z - 110), V(6, 17, z - 260), V(-8, 17, 40), V(0, 17, -210))));
        void Hands(MoonPose p, double phase, float at)
        {
            // hand over hand on the rim, at the top of it and towards him
            foreach (var side in new[] { 0, 1 })
            {
                var s = side == 0 ? 1f : -1f;
                var a = (34 + 13 * S(phase * 2 + side * 0.5)) * MathF.PI / 180;
                var lift = MathF.Max(0, C(phase * 2 + side * 0.5)) * 30;
                p.Arm(side, V(s * 118, DrumR + (DrumR + 28 + lift) * MathF.Cos(a), at - (DrumR + 28 + lift) * MathF.Sin(a)), Vector3.Normalize(V(-s * 0.1f, 0.35f, 1)), V(0, -1, 0.3f), V(s, -0.4f, -0.4f));
            }
        }
        CharacterAnim Roll = Walk(Anim(CableLayer, 1), "rolling the drum", r, walk, 1.45, DrumR, 90, (p, t, turned) =>
        {
            p.Rest(FrancoSpare.Where(b => b != drum)).Add(r.Hips, 13, 0, 0).Add(r.Head, -10, 0, 0).Set(drum, turned, 0, 0);
            Hands(p, t, z);
        });
        MoonPose Wait(double t)
        {
            // one arm on the rim, the back of the other hand across his brow
            var wipe = Hold(t, 0.25, 0.36, 0.52, 0.62); var rub = wipe * 24 * S(t * 6);
            var p = Still(r, stand, FrancoSpare).Set(drum, 0, 0, 0).Add(r.Hips, 8, 0, 6).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 3 - 8 * wipe, 22 * Hold(t, 0.66, 0.74, 0.88, 0.96), 0);
            p.Arm(1, V(-104, 2 * DrumR + 26, z - 130), Vector3.Normalize(V(0.35f, 0.05f, 1)), V(0, -1, 0), V(-1, 0.3f, -0.2f));
            p.Arm(0, Mix(V(178, 470, 120), V(20 + rub, 1210, 236), wipe), Vector3.Normalize(Mix(V(-0.1f, -1, 0.2f), V(-1, 0.25f, 0.15f), wipe)), V(0, 0, 1), V(1, -0.1f, 0.1f));
            return p;
        }
        c.Add(CableLayer, "the cable layer and his drum", r, Square(570, 1300), V(0, 0, -DrumBetween), Cycle(Anim(CableLayer, 0), "resting on the drum", 26, 260, Wait), Roll);
    }

    // ---- 27: the storeman (the one in the bowler hat), a board in one hand and a pencil in the other: he points along the crates, one, two,
    // three, his lips going, and writes it down
    private static void MakeStoreman(Cast c)
    {
        var r = c.Rig(MoonRig.DissidentFranco, "the storeman");
        var stand = c.Anim(FrancoStand, r);
        var board = r.Prop(r.Arms[1].Hand, r.Middle(r.Arms[1].Hand), m =>
        {
            // (made upright, its face to -z: his)
            var p = r.Middle(r.Arms[1].Hand) + V(60, 40, 40);
            HotelKit.BevelBox(m, p, V(210, 280, 14), 4, Brown);
            HotelKit.Unlit(m, 60, -Z, p + V(-88, -122, -9), p + V(88, -122, -9), p + V(88, 104, -9), p + V(-88, 104, -9));
            for (var k = 0; k < 7; k++) Mark(m, Ink, -Z, p + V(-70, 80 - 28 * k, -11), p + V(k % 3 == 2 ? 10 : 64, 80 - 28 * k, -11), p + V(k % 3 == 2 ? 10 : 64, 73 - 28 * k, -11), p + V(-70, 73 - 28 * k, -11));
            HotelKit.HardBox(m, p + V(0, 122, -10), V(86, 30, 20), Chrome, bottom: true);
        });
        var pencil = r.Prop(r.Arms[0].Hand, r.Middle(r.Arms[0].Hand), m =>
        {
            var p = r.Middle(r.Arms[0].Hand);
            HotelKit.Lathe(m, p + V(0, 50, 0), -Y, X, Z, new[] { (0f, 0f), (10f, 0f), (10f, 20f), (10f, 20f), (10f, 150f), (0f, 182f) }, 6, k => k < 2 ? Red : k == 4 ? WoodPale : Yellow);
        });
        MoonPose Count(double t, bool slow)
        {
            // 0-0.5 pointing: three beats, each further round; 0.5-0.95 writing on the board
            var point = Hold(t, 0.04, 0.12, 0.44, 0.52); var beat = point > 0 ? MathF.Abs(S((t - 0.06) / 0.4 * 1.5)) : 0; var round = (float)Math.Clamp((t - 0.08) / 0.36, 0, 1); round = MathF.Floor(round * 2.99f) / 2;
            var write = Hold(t, 0.54, 0.62, 0.9, 0.97); var dash = write * S(t * 24);
            var p = Still(r, stand, DissidentSpare).Add(r.Hips, 2, 0, 0).Add(r.Chest, 0, 12 - 24 * round * point, 0).Add(r.Head, 16 * write - 2 + 7 * beat * point, point * (26 - 52 * round), 0);
            p.Arm(1, V(-92, 700, 268), Vector3.Normalize(V(0.4f, 0.2f, 1)), V(0, 1, 0), V(-1, -0.7f, -0.2f));
            p.Upright(board, Vector3.Normalize(V(0.04f, 0.8f, 0.62f)), Vector3.Normalize(V(0, -0.62f, 0.8f)));
            Vector3 onto = V(6 + 26 * dash, 812, 262 + 10 * C(t * 24) * write), away = V(190 - 210 * round, 960 + 30 * beat, 480);
            p.Arm(0, Mix(Mix(V(150, 720, 240), away, point), onto, write), Vector3.Normalize(Mix(V(-0.2f, 0.1f, 1), V(-0.8f, -0.4f, 0.6f), write)), V(0, -1, 0), V(1, -0.5f, -0.3f));
            p.Upright(pencil, Vector3.Normalize(Mix(V(-0.1f, 0.1f, -1), V(0.45f, 1, -0.25f), write)), V(0, 1, 0.2f));
            return p;
        }
        c.Add(Storeman, "the storeman", r, Square(220, 1340), default, Cycle(Anim(Storeman, 0), "counting stores", 42, 190, t => Count(t, false)));
    }

    // ---- 28: the porter behind one of the base's trolleys, loaded: its wheels turn, its load rattles. After the race a crate of bottles.
    private static void MakePorter(Cast c)
    {
        foreach (var fizz in new[] { false, true })
        {
            var r = c.Rig(MoonRig.GreyFranco, "the porter");
            CharacterAnim stand = c.Anim(FrancoStand, r), walk = c.Anim(FrancoWalk, r);
            const float z = 640;
            Cap(r, Sea);
            var trolley = r.Prop(0, V(0, 0, z), m =>
            {
                m.P(0, V(0, WheelR, z - AxleZ)); m.P(0, V(0, WheelR, z + AxleZ));
                Put(m, V(0, 0, z), () => Trolley(m));
            });
            var load = r.Prop(trolley, V(0, TrolleyDeck, z), m => Put(m, V(0, TrolleyDeck, z), () =>
            {
                if (fizz)
                {
                    // (an open crate of bottles, straw between, a word on its side that isn't what is in it; a barrel by it)
                    Put(m, V(-6, 0, -30), () => { FizzCrate(m); }, 4);
                }
                else
                {
                    Put(m, V(-8, 0, 120), () => Slatted(m, 340, 270, 280), 5);
                    Put(m, V(-70, 0, -170), () => Slatted(m, 220, 190, 230, 3), -8);
                    Put(m, V(112, 0, -180), () => { HotelKit.Turned(m, default, new[] { (72f, 0f), (78f, 14f), (78f, 70f), (84f, 74f), (84f, 88f), (78f, 92f), (78f, 150f), (84f, 154f), (84f, 168f), (78f, 172f), (78f, 226f), (72f, 240f), (62f, 240f), (62f, 232f), (0f, 232f) }, 10, Teal); });
                    Put(m, V(20, 270, 130), () => Parcel(m, 170, 110, 150, new Finish(36, 0.6f), 23, false), -16);
                }
            }));
            var near = r.Prop(trolley, V(0, WheelR, z - AxleZ), m => Axle(m, z - AxleZ));
            var far = r.Prop(trolley, V(0, WheelR, z + AxleZ), m => Axle(m, z + AxleZ));
            var others = FrancoSpare.Where(b => b != trolley && b != load && b != near && b != far).ToArray();
            void Grip(MoonPose p, float along) => p.BothArms(V(112, TrolleyBar + 8, z - 340 - 44 + along), Vector3.Normalize(V(-0.05f, 0.1f, 1)), V(0, -1, 0), V(1, -0.6f, -0.3f));
            CharacterAnim Push = Walk(Anim(Porter, 1), "pushing a trolley", r, walk, 1.2, WheelR, 120, (p, t, turned) =>
            {
                p.Rest(others).Add(r.Hips, 9, 0, 0).Add(r.Head, -8, 0, 0).Shift(trolley, 0, 0, 0).Set(near, turned, 0, 0).Set(far, turned, 0, 0);
                p.Shift(load, 2 * S(t * 3), 3 + 5 * MathF.Abs(S(t * 5)), 0);
                Grip(p, 0);
            });
            MoonPose Wait(double t)
            {
                // (a small push to and fro; he looks over the load)
                var rock = 26 * S(t * 2) * Hold(t, 0.1, 0.2, 0.5, 0.6);
                var look = Hold(t, 0.62, 0.7, 0.86, 0.95);
                var p = Still(r, stand, others).Add(r.Hips, 6, 0, 0).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 4 - 6 * look, 26 * look, 0);
                p.Shift(trolley, 0, 0, rock).Set(near, rock / WheelR * 180 / Math.PI, 0, 0).Set(far, rock / WheelR * 180 / Math.PI, 0, 0).Shift(load, 0, 3, 0);
                Grip(p, rock);
                return p;
            }
            var box = Square(560, 1300);
            if (fizz) c.Again(PorterFizz, "the porter with something fizzy", r, box, V(0, 0, -TrolleyBetween));
            else c.Add(Porter, "the porter and his trolley", r, box, V(0, 0, -TrolleyBetween), Cycle(Anim(Porter, 0), "resting on the trolley", 26, 260, Wait), Push);
        }
    }
    // a round porter's cap on a Franco's hood
    private static void Cap(MoonRig r, Finish f) => r.Dress(r.Head, m =>
    {
        HotelKit.Turned(m, V(0, 1270, -6), new[] { (118f, 0f), (124f, 8f), (124f, 74f), (112f, 86f), (0f, 90f) }, 14, f);
        HotelKit.Turned(m, V(0, 1276, -6), new[] { (127f, 0f), (128f, 4f), (128f, 18f), (126f, 22f) }, 14, Brass);
        Tube(m, 6, Black, 4, Curve(2, V(-122, 1284, 0), V(-116, 1180, 70), V(-60, 1052, 150), V(60, 1052, 150), V(116, 1180, 70), V(122, 1284, 0)));
    });
    private static void FizzCrate(CarMesh m)
    {
        const float w = 340, d = 440, h = 210;
        HotelKit.HardBox(m, V(0, 14, 0), V(w - 10, 28, d - 10), Wood, new Finish(98, 0.5f));
        foreach (var s in new[] { -1f, 1f })
        {
            foreach (var y in new[] { 45f, 110f, 175f })
            {
                HotelKit.HardBox(m, V(s * (w / 2 - 8), y, 0), V(16, 54, d), WoodPale);
                HotelKit.HardBox(m, V(0, y, s * (d / 2 - 8)), V(w - 32, 54, 16), WoodPale);
            }
            HotelKit.HardBox(m, V(s * (w / 2 + 6), h / 2, -d / 2 + 30), V(14, h, 44), Wood); HotelKit.HardBox(m, V(s * (w / 2 + 6), h / 2, d / 2 - 30), V(14, h, 44), Wood);
            // (a stencil: a snowflake, for coolant)
            for (var k = 0; k < 3; k++)
            {
                var a = k * MathF.PI / 3; var u = V(0, MathF.Sin(a), MathF.Cos(a)); var v = V(0, MathF.Cos(a), -MathF.Sin(a)); var o = V(s * (w / 2 + 2), 112, 0);
                Mark(m, 198, X * s, o + u * 62 + v * 6, o - u * 62 + v * 6, o - u * 62 - v * 6, o + u * 62 - v * 6);
            }
        }
        // (the bottles: their necks and shoulders over the rim, wax on their corks)
        for (var i = 0; i < 3; i++)
            for (var j = 0; j < 4; j++)
            {
                var at = V(-100 + 100 * i, 0, -150 + 100 * j);
                HotelKit.Turned(m, at, new[] { (42f, 150f), (30f, 192f), (14f, 220f), (14f, 262f) }, 6, new Finish(131, 0.8f));
                HotelKit.Turned(m, at, new[] { (18f, 256f), (18f, 300f), (0f, 306f) }, 6, (i + j) % 3 == 0 ? Gold : Red);
            }
    }

    // ---- 29: the night porter: a lantern in one hand, his keys at his belt; the music that comes up through the floor has got into his
    // foot, his head and by and by the rest of him. After the race he points up the stairs with his thumb.
    private static void MakeNightPorter(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the night porter");
        var stand = c.Anim(FrancoStand, r);
        Cap(r, Blue);
        r.Dress(r.Hips, m =>
        {
            // a ring of keys at his side
            var o = V(150, 452, 40);
            Tube(m, 6, Chrome, 4, Enumerable.Range(0, 11).Select(k => o + V(6, 42 * MathF.Cos(k * MathF.Tau / 10) - 42, 42 * MathF.Sin(k * MathF.Tau / 10))).ToArray());
            foreach (var (a, f) in new[] { (-0.5f, Brass), (0.05f, Chrome), (0.6f, Brass) })
            {
                var top = o + V(10, -84, 0); var d = V(0, -MathF.Cos(a), MathF.Sin(a)); var e = V(0, d.Z, -d.Y);
                Tube(m, 6, f, 4, top, top + d * 92);
                HotelKit.HardBox(m, top + d * 84 + e * 12, V(8, 16, 26), f, bottom: true);
            }
        });
        var lamp = r.Prop(r.Arms[1].Hand, r.Middle(r.Arms[1].Hand), m =>
        {
            var o = r.Middle(r.Arms[1].Hand) + V(0, -300, 0);
            Tube(m, 7, Black, 5, Curve(3, o + V(-58, 176, 0), o + V(-44, 258, 0), o + V(0, 300, 0), o + V(44, 258, 0), o + V(58, 176, 0)));
            HotelKit.Turned(m, o, new[] { (0f, 0f), (74f, 0f), (78f, 8f), (78f, 28f), (62f, 40f), (62f, 40f) }, 12, Green);
            HotelKit.Turned(m, o + V(0, 160, 0), new[] { (64f, 0f), (74f, 4f), (74f, 16f), (44f, 44f), (40f, 66f), (24f, 74f), (0f, 78f) }, 12, Green);
            // (the light in it, the glass round it, four bars)
            HotelKit.Turned(m, o + V(0, 42, 0), new[] { (0f, 0f), (18f, 0f), (18f, 26f), (0f, 30f) }, 6, Brass);
            Put(m, o + V(0, 70, 0), () => FlameDrop(m, 24, 78));
            const int n = 8;
            for (var k = 0; k < n; k++)
            {
                Vector3 G(int j, float y) => o + V(57 * MathF.Cos(j * MathF.Tau / n), y, 57 * MathF.Sin(j * MathF.Tau / n));
                Glassy(m, new[] { m.P(0, G(k, 40)), m.P(0, G(k + 1, 40)), m.P(0, G(k + 1, 160)), m.P(0, G(k, 160)) }, o + V(0, 100, 0), 107);
            }
            for (var k = 0; k < 4; k++) { var a = k * MathF.Tau / 4 + 0.39f; Tube(m, 5, Green, 4, o + V(63 * MathF.Cos(a), 38, 63 * MathF.Sin(a)), o + V(63 * MathF.Cos(a), 162, 63 * MathF.Sin(a))); }
        });
        // (eight beats round, at about two a second: the club's below)
        MoonPose Swing(double t, bool point)
        {
            var beat = t * 8; var on = MathF.Abs(S(beat / 2)); var into = point ? 0.35f : 0.35f + 0.65f * Hold(t, 0.35, 0.5, 0.85, 1);
            var up = point ? Hold(t, 0.2, 0.28, 0.6, 0.7) : 0; var thumb = up * 60 * MathF.Abs(S(beat / 2));
            var p = Still(r, stand, FrancoSpare).Add(r.Hips, 0, 0, 5 * into * S(beat / 2)).Lift(-14 * into * on).Add(r.Chest, 0, 9 * into * S(beat / 2), -4 * into * S(beat / 2)).Add(r.Head, 3 + 8 * on * into, 6 - 30 * up, 6 * into * S(beat / 2));
            p.Add(r.Legs[0].Foot, -20 * MathF.Abs(S(beat / 2 + 0.25)), 0, 0);
            // the lantern hangs straight whatever he does
            p.Arm(1, V(-250 - 12 * into * S(beat / 2), 640, 170), Vector3.Normalize(V(-0.1f, -0.75f, 0.65f)), V(0, 0, 1), V(-1, -0.3f, -0.3f));
            p.Upright(lamp, Vector3.Normalize(V(0.06f * S(beat / 2), 1, 0)), Z);
            // the free hand snaps its fingers, low; or points over his shoulder
            p.Arm(0, Mix(V(236, 610 + 40 * into * on, 170), V(300, 1050 + thumb * 0.5f, 60), up), Vector3.Normalize(Mix(V(0.2f, -0.2f, 1), V(0.75f, 0.55f, -0.3f), up)), V(0, 1, 0), V(1, -0.4f, -0.2f));
            return p;
        }
        c.Add(NightPorter, "the night porter", r, Square(230, 1370), default, Cycle(Anim(NightPorter, 0), "his foot going to the music", 64, 125, t => Swing(t, false)), Cycle(Anim(NightPorter, 1), "pointing up the stairs", 64, 125, t => Swing(t, true)));
    }

    // ---- 30: the cleaner: a mop pushed before him from side to side as he goes, both hands on it
    private static void MakeCleaner(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the cleaner");
        CharacterAnim stand = c.Anim(FrancoStand, r), walk = c.Anim(FrancoWalk, r);
        // overalls' braces and a cloth hanging from his pocket; a cap back to front
        r.Dress(r.Head, m =>
        {
            HotelKit.Turned(m, V(0, 1240, 0), new[] { (140f, 0f), (143f, 8f), (139f, 40f), (108f, 82f), (56f, 104f), (0f, 110f) }, 14, Blue);
            ModelKit.Plate(m, Curve(3, V(-86, 0, 0), V(-66, 70, 0), V(0, 96, 0), V(66, 70, 0), V(86, 0, 0)).Select(q => new Vector2(-q.X, q.Y)).ToArray(), V(0, 1246, -104), X, V(0, -0.2f, -0.98f), -7, 7, 3, Blue, Blue);
        });
        r.Dress(r.Hips, m => HotelKit.Drape(m, V(-150, 470, 60), V(-150, 470, -50), 190, 2, 22, -X, Yellow, new[] { 1f, 0.9f, 1.05f }, perPleat: 4));
        // the mop, on its foot: one bone carries it over the floor, the other leans it (the hands go along it: it isn't hung from them, so
        // that it stays down on the floor whatever he does)
        const float Long = 1120;
        var foot = V(0, 0, 420);
        var slid = r.Prop(0, foot, m => m.P(0, foot));
        var mop = r.Prop(slid, foot, m => Put(m, foot, () =>
        {
            Tube(m, 14, WoodPale, 6, V(0, 60, 0), V(0, Long, 0));
            HotelKit.Orb(m, V(0, Long, 0), 19, WoodPale, 6, 3);
            HotelKit.Turned(m, V(0, 44, 0), new[] { (0f, 0f), (46f, 0f), (54f, 10f), (40f, 34f), (20f, 62f), (15f, 78f) }, 8, Steel);
            // (its strands: ropes of cotton out and down from under the clamp, their ends spread)
            for (var k = 0; k < 14; k++)
            {
                float a = k * MathF.Tau / 14, l = 112 + 22 * ((k * 5) % 3);
                ModelKit.Tube(m, new[] { V(26 * MathF.Cos(a), 50, 26 * MathF.Sin(a)), V(74 * MathF.Cos(a), 34, 74 * MathF.Sin(a)), V(l * MathF.Cos(a + 0.12f), 12, l * MathF.Sin(a + 0.12f)) }, j => new[] { 15f, 17, 13 }[j], 5, _ => (k & 1) == 0 ? Linen : new Finish(57, 0.4f));
            }
        }));
        // its foot on the floor at `at`, its end towards `top`: the hands so far along it
        void Hold(MoonPose p, Vector3 at, Vector3 top, float low, float high, float turn)
        {
            var d = Vector3.Normalize(top - at);
            p.Shift(slid, at.X - foot.X, at.Y - foot.Y, at.Z - foot.Z).Upright(mop, d, V(MathF.Sin(turn), 0, MathF.Cos(turn)));
            p.Arm(0, at + d * low, Vector3.Normalize(V(-0.75f, -0.1f, 0.65f)), V(0, 1, 0), V(1, -0.4f, -0.5f));
            p.Arm(1, at + d * high, Vector3.Normalize(V(0.75f, 0, 0.65f)), V(0, 1, 0), V(-1, -0.3f, -0.4f));
        }
        var free = FrancoSpare.Where(b => b != mop && b != slid).ToArray();
        CharacterAnim Going = Walk(Anim(Cleaner, 1), "mopping as he goes", r, walk, 1.75, 0, 120, (p, t, _) =>
        {
            var x = 300 * S(t);
            p.Rest(free).Add(r.Hips, 15, 0, 0).Add(r.Chest, 0, 15 * S(t), 0).Add(r.Head, 6, 6 * S(t), 0);
            Hold(p, V(x, 0, 560 + 50 * C(t * 2)), V(-70 - x * 0.12f, 1010, 190), 430, 850, 0.5f * C(t));
        });
        MoonPose Rest(double t)
        {
            // stopped: both hands on the end of it, his chin nearly on them; a look round
            var p = Still(r, stand, free).Add(r.Hips, 8, 0, 0).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 6, 24 * S(t), 0);
            Hold(p, V(30, 0, 470), V(-14, 1000, 330), 760, 860, 0);
            return p;
        }
        c.Add(Cleaner, "the cleaner and his mop", r, Square(330, 1360), V(0, 0, -100), Cycle(Anim(Cleaner, 0), "leaning on the mop", 20, 300, Rest), Going);
    }

    // ---- 31: the dispatcher (the Esmer in orange): a headset, a board under his arm; he goes along the three pedestals and leans on each
    // one's button. Later he stands by and waves the flight in.
    private static void MakeDispatcher(Cast c)
    {
        var r = c.Rig(MoonRig.OrangeEsmer, "the dispatcher");
        CharacterAnim stand = c.Anim(EsmerStand, r), walk = c.Anim(EsmerWalk, r);
        r.Dress(r.Head, m =>
        {
            // the headset: a band over his head, a cup on each ear, a boom to his mouth
            var top = 1262f;
            Tube(m, 12, Black, 5, Enumerable.Range(0, 11).Select(k => { var a = k * MathF.PI / 10; return V(158 * MathF.Cos(a), top - 60 + 150 * MathF.Sin(a), 10); }).ToArray());
            foreach (var s in new[] { -1f, 1f }) { Round(m, V(s * 160, top - 80, 14), X, 50, 40, Black, Red, 10); }
            Tube(m, 7, Chrome, 4, Curve(3, V(164, top - 104, 30), V(168, top - 170, 90), V(120, top - 208, 176), V(52, top - 208, 212)));
            HotelKit.Orb(m, V(48, top - 208, 214), 17, Black, 6, 3);
        });
        r.Dress(r.Hips, m => { HotelKit.BevelBox(m, V(-128, 500, 10), V(46, 120, 80), 7, Black); foreach (var k in new[] { 0, 1 }) Mark(m, k == 0 ? GlowRed : 139, -X, V(-153, 530 - 30 * k, 30), V(-153, 530 - 30 * k, 14), V(-153, 514 - 30 * k, 14), V(-153, 514 - 30 * k, 30)); });
        CharacterAnim Going = Walk(Anim(Dispatcher, 1), "between the pedestals", r, walk, 1.0, 0, 120, (p, t, _) => p.Rest(EsmerSpare));
        MoonPose Press(double t)
        {
            // up on his toes, both hands on the button; nothing; an ear to it; pressed again
            var a = Hold(t, 0.06, 0.16, 0.26, 0.36); var b = Hold(t, 0.6, 0.68, 0.8, 0.9); var push = a + b; var listen = Hold(t, 0.36, 0.44, 0.52, 0.6);
            var p = Still(r, stand, EsmerSpare).Add(r.Hips, 6 + 15 * push + 10 * listen, 0, 0).Add(r.Head, 10 * push, 40 * listen, -14 * listen).Lift(18 * push);
            p.BothArms(Mix(V(96, 900, 300), V(46, 1062, 400), Math.Min(1, 0.25f + push)), Vector3.Normalize(V(-0.2f, -0.35f - 0.3f * push, 1)), V(0, -1, 0.2f), V(0.5f, -1, -0.1f));
            return p;
        }
        MoonPose Stand(double t)
        {
            var p = Still(r, stand, EsmerSpare).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 0, 22 * S(t), 0);
            foreach (var side in new[] { 0, 1 }) { var s = side == 0 ? 1f : -1f; p.Arm(side, V(s * 40, 560, -150), Vector3.Normalize(V(-s, -0.4f, -0.1f)), -Z, V(s, 0, -0.35f)); }
            return p;
        }
        MoonPose Wave(double t)
        {
            // a hand to his headset; the other arm out to the flight board's line and drawn in: come along
            var call = Hold(t, 0.3, 0.38, 0.86, 0.95); var beat = t > 0.36 && t < 0.88 ? 0.5f - 0.5f * C((t - 0.36) / 0.52 * 3) : 0; var ear = Hold(t, 0.02, 0.12, 0.24, 0.32);
            var p = Still(r, stand, EsmerSpare).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 6 * ear, -20 * ear + 16 * call, 0);
            p.Arm(0, Mix(V(228, 480, 60), V(205, 1150, 60), ear), Vector3.Normalize(Mix(V(0, -1, 0.1f), V(-0.35f, 1, 0.1f), ear)), Z, V(1, -0.2f, -0.1f));
            p.Arm(1, Mix(V(-228, 480, 60), Mix(V(-520, 1050, 260), V(-250, 1240, 160), beat), call), Vector3.Normalize(Mix(V(0, -1, 0.1f), Mix(V(-1, 0.1f, 0.4f), V(0.1f, 1, -0.2f), beat), call)), Z, V(-1, -0.5f, -0.1f));
            return p;
        }
        c.Add(Dispatcher, "the dispatcher", r, Square(220, 1420), default, Cycle(Anim(Dispatcher, 0), "waiting for a light", 18, 330, Stand), Going, Cycle(Anim(Dispatcher, 2), "pressing a button and hoping", 30, 170, Press), Cycle(Anim(Dispatcher, 3), "calling the flight", 34, 170, Wave));
    }

    // ---- 32: the one going home on leave (in his bowler hat), on Dispatch's bench, his suitcase by him: his feet don't reach the floor
    // and swing; he looks at the board, at his watch
    public const float BenchSeat = 440;
    private static void MakeGoingHome(Cast c)
    {
        var r = c.Rig(MoonRig.DissidentFranco, "the Franco going home");
        var stand = c.Anim(FrancoStand, r);
        r.Dress(0, m => Put(m, V(-370, BenchSeat, 10), () =>
        {
            // the suitcase, stood up: leather, two straps, brass corners, a handle; labels of where he has been
            HotelKit.BevelBox(m, V(0, 150, 0), V(330, 300, 130), 20, new Finish(20, 0.8f));
            foreach (var x in new[] { -92f, 92f })
            {
                foreach (var s in new[] { -1f, 1f }) HotelKit.HardBox(m, V(x, 150, s * 67), V(30, 290, 8), new Finish(17, 0.7f));
                HotelKit.HardBox(m, V(x, 302, 0), V(30, 8, 120), new Finish(17, 0.7f));
                HotelKit.HardBox(m, V(x, 210, 73), V(38, 26, 8), Brass, bottom: true);
            }
            foreach (var x in new[] { -146f, 146f }) foreach (var y in new[] { 20f, 280f }) HotelKit.BevelBox(m, V(x, y, 58), V(44, 44, 26), 6, Brass);
            Tube(m, 11, Leather, 5, Curve(2, V(-46, 300, 0), V(-40, 338, 0), V(40, 338, 0), V(46, 300, 0)));
            Put(m, V(-18, 168, 66), () => Mark(m, 156, Z, V(-52, -34, 0), V(48, -40, 0), V(52, 30, 0), V(-48, 36, 0)), 0, 0);
            Put(m, V(-18, 168, 67), () => Mark(m, 63, Z, V(-26, -16, 0), V(24, -18, 0), V(0, 22, 0)));
            Put(m, V(24, 78, 66), () => Mark(m, 107, Z, V(-44, -24, 0), V(46, -18, 0), V(42, 28, 0), V(-48, 22, 0)));
            Put(m, V(24, 78, 67), () => Mark(m, 70, Z, V(-30, -4, 0), V(30, 0, 0), V(30, 8, 0), V(-30, 4, 0)));
        }, -9));
        // a scarf for the voyage, a ticket in the band of his hat
        r.Dress(r.Head, m => Mark(m, 61, V(0.6f, 0.2f, 0.9f), V(66, 1196, 184), V(112, 1202, 162), V(120, 1270, 148), V(74, 1264, 172)));
        MoonPose Sit(double t, bool awake)
        {
            var kick = 34f; var watch = awake ? 0 : Hold(t, 0.5, 0.58, 0.74, 0.82); var board = Hold(t, 0.08, 0.18, 0.36, 0.46); var tilt = awake ? Hold(t, 0.52, 0.6, 0.7, 0.8) : 0;
            var p = Still(r, stand, DissidentSpare);
            SitFranco(p, BenchSeat, kick * S(t * 5), -kick * S(t * 5));
            p.Add(r.Hips, -3 + 5 * watch, 0, 0).Add(r.Chest, 1.5 * S(t * 2), 0, 0).Add(r.Head, 14 * watch - 12 * board, awake ? 30 * board : 36 * board, 0);
            var up = BenchSeat - 246;
            // a hand on the case; the other on his knee, up to look at his watch, or a wave
            p.Arm(1, V(-300, 590 + up, 60), Vector3.Normalize(V(-0.6f, -0.3f, 0.6f)), V(0, -1, 0.3f), V(-0.6f, 0.4f, -0.6f));
            var hand = Mix(Mix(V(120, 330 + up, 210), V(40, 700 + up, 260), watch), V(250 + 40 * S(t * 12) * tilt, 1060 + up, 150), tilt);
            p.Arm(0, hand, Vector3.Normalize(Mix(Mix(V(-0.1f, -0.4f, 1), V(-1, 0.1f, 0.3f), watch), V(0.1f, 1, 0.1f), tilt)), V(0, -1 + 2 * watch, 0.2f), V(1, -0.4f, -0.2f));
            return p;
        }
        c.Add(GoingHome, "the Franco going home on leave", r, new short[] { -260, 0, -560, 200, 1400, 0 }, V(0, 0, -SeatBehind), Cycle(Anim(GoingHome, 0), "waiting on the bench", 60, 150, t => Sit(t, false)), Cycle(Anim(GoingHome, 1), "going home", 60, 150, t => Sit(t, true)));
    }

    // ---- 33: the saucer's hostess with the Cup's own case (MoonBaseProps.CupCase, beside her): a cloth going round and round on it, a step
    // back to look, once more
    private static void MakeHostess(Cast c)
    {
        var r = c.Rig(MoonRig.SaucerHostess, "the hostess");
        var stand = c.Anim(HostessStand, r);
        r.Dress(r.Arms[0].Hand, m => HotelKit.Cushion(m, r.Middle(r.Arms[0].Hand) + V(0, -58, 8), V(66, 24, 58), 3, Yellow, 9, 5));
        MoonPose Polish(double t)
        {
            var on = Hold(t, 0.02, 0.1, 0.62, 0.7); var a = (float)(t * Math.Tau * 8); var look = Hold(t, 0.7, 0.78, 0.92, 0.99);
            var p = Still(r, stand, new[] { 19 }).Lift(-10, 0).Add(r.Hips, 5 + 13 * on - 5 * look, 0, 0).Add(r.Head, 14 * on, -18 * look, -10 * look);
            p.Arm(0, Mix(V(190, 520, 130), V(20 + 66 * MathF.Cos(a), CaseTop + 78, 370 + 46 * MathF.Sin(a)), on), Vector3.Normalize(Mix(V(-0.1f, -1, 0.4f), V(-0.2f, -0.65f, 1), on)), V(0, -1, 0), V(1, -0.2f, -0.4f));
            p.Arm(1, Mix(V(-120, 620, 160), V(-150, CaseTop + 50, 300), on), Vector3.Normalize(Mix(V(0.7f, -0.2f, 0.6f), V(0.1f, -0.3f, 1), on)), V(0, -1, 0), V(-1, -0.2f, -0.4f));
            return p;
        }
        MoonPose Won(double t)
        {
            // she claps, small and quick, looks from the case to him
            var clap = Hold(t, 0.05, 0.12, 0.5, 0.58); var beat = clap * MathF.Abs(S(t * 14)); var bow = Hold(t, 0.66, 0.74, 0.82, 0.92);
            var p = Still(r, stand, new[] { 19 }).Lift(-10, 0).Add(r.Hips, 3 + 16 * bow, 0, 0).Add(r.Head, 4 + 8 * bow, 12 * S(t), 5 * S(t * 2));
            p.BothArms(V(24 + 74 * beat * clap, 800, 250), Vector3.Normalize(V(-0.3f, 0.75f, 0.6f)), V(-1, 0, 0), V(1, -0.6f, -0.2f));
            return p;
        }
        c.Add(CupHostess, "the hostess with the Cup's case", r, Square(210, 1470), default, Cycle(Anim(CupHostess, 0), "polishing the Cup's case", 64, 120, Polish), Cycle(Anim(CupHostess, 1), "clapping", 56, 100, Won));
    }

    // ---- 34: the tea trolley and who pushes it: a waistcoat, a bow tie, a cloth over his arm; its wheels turn. Stopped, he draws a cup from
    // the urn and holds it out.
    private static void MakeTeaMan(Cast c)
    {
        var r = c.Rig(MoonRig.GreyFranco, "the tea trolley's");
        CharacterAnim stand = c.Anim(FrancoStand, r), walk = c.Anim(FrancoWalk, r);
        const float z = 610;
        Apron(r, new Finish(66, 0.6f), 270, 780);
        r.Dress(r.Chest, m => { foreach (var s in new[] { -1f, 1f }) HotelKit.Lathe(m, V(0, 905, 146), X * s, Y, Z, new[] { (0f, 0f), (12f, 6f), (30f, 56f), (24f, 62f), (0f, 58f) }, 7, _ => Black); HotelKit.Orb(m, V(0, 905, 150), 14, Black, 6, 3); });
        r.Dress(r.Arms[1].Fore, m => { ModelKit.Tube(m, new[] { V(-326, 724, 0), V(-322, 640, 0), V(-316, 560, 0) }, k => new[] { 44f, 52, 58 }[k], 8, _ => Linen); });
        var trolley = r.Prop(0, V(0, 0, z), m => { m.P(0, V(0, TeaWheel, z - TeaAxle)); m.P(0, V(0, TeaWheel, z + TeaAxle)); Put(m, V(0, 0, z), () => TeaTrolley(m)); });
        var near = r.Prop(trolley, V(0, TeaWheel, z - TeaAxle), m => TeaWheels(m, z - TeaAxle));
        var far = r.Prop(trolley, V(0, TeaWheel, z + TeaAxle), m => TeaWheels(m, z + TeaAxle));
        // the cup he offers: under the tray's edge till he draws it (a cup among the cups), then in his hand
        Vector3 cupAt = V(0, TeaTop + 8, z - 60);
        var cup = r.Prop(trolley, cupAt, m => Put(m, cupAt, () => Cup(m), 0));
        // (two wisps over the urn: they go up and are gone, one after the other)
        var steam = r.Prop(trolley, V(0, TeaTop + 330, z + 105), m => Wisp(m, V(0, TeaTop + 350, z + 105), 34));
        var others = FrancoSpare.Where(b => b != trolley && b != near && b != far && b != cup && b != steam).ToArray();
        Vector3 bar = V(104, TeaBar + 8, z - 285 - 56);
        void Vapour(MoonPose p, double t) { var u = t * 2 - Math.Floor(t * 2); p.Shift(steam, 16 * S(u), 190 * u - 60, 0); }
        CharacterAnim Push = Walk(Anim(TeaMan, 1), "pushing the tea trolley", r, walk, 1.35, TeaWheel, 120, (p, t, turned) =>
        {
            p.Rest(others).Add(r.Hips, 8, 0, 0).Add(r.Head, -7, 0, 0).Shift(trolley, 0, 0, 0).Set(near, turned, 0, 0).Set(far, turned, 0, 0).Shift(cup, 0, 0, 0);
            Vapour(p, t);
            p.BothArms(bar, Vector3.Normalize(V(-0.05f, 0.1f, 1)), V(0, -1, 0), V(1, -0.6f, -0.3f));
        });
        MoonPose Offer(double t)
        {
            // 0-0.2 to the cup, 0.2-0.36 under the tap; 0.42-0.8 held out to one side; back
            var take = Hold(t, 0.03, 0.14, 0.86, 0.96); var tap = Hold(t, 0.16, 0.26, 0.36, 0.44); var give = Hold(t, 0.4, 0.5, 0.74, 0.86);
            var p = Still(r, stand, others).Add(r.Hips, 5 + 14 * tap, 0, 0).Add(r.Chest, 1.5 * S(t * 2), -20 * give, 0).Add(r.Head, 10 * tap, -26 * give, 0);
            p.Shift(trolley, 0, 0, 0).Set(near, 0, 0, 0).Set(far, 0, 0, 0);
            Vapour(p, t);
            Vector3 there = cupAt + (V(60, 640 - TeaTop, 0) - V(0, 0, 60)) * 0 + (V(96, TeaTop + 60, z - 90) - cupAt) * tap + (V(300, 800, 330) - cupAt) * give;
            p.Shift(cup, there.X - cupAt.X, there.Y - cupAt.Y, there.Z - cupAt.Z);
            p.Arm(0, Mix(bar, there + V(34, 14, -34), take), Vector3.Normalize(Mix(V(-0.05f, 0.1f, 1), V(-0.45f, 0.1f, 1), take)), V(0, 1, 0), V(1, -0.6f, -0.3f));
            p.Arm(1, bar with { X = -bar.X }, Vector3.Normalize(V(0.05f, 0.1f, 1)), V(0, -1, 0), V(-1, -0.6f, -0.3f));
            return p;
        }
        c.Add(TeaMan, "the tea trolley", r, Square(540, 1300), V(0, 0, -TeaBetween), Cycle(Anim(TeaMan, 0), "a cup held out", 44, 170, Offer), Push);
    }
    // a wisp of steam: panes one sees through, wound about each other
    public static void Wisp(CarMesh m, Vector3 at, float r)
    {
        foreach (var (o, k) in new[] { (V(0, 0, 0), 1f), (V(r * 0.8f, r * 1.1f, r * 0.3f), 0.8f), (V(-r * 0.4f, r * 2f, 0), 0.6f) })
        {
            const int n = 6;
            var ring = Enumerable.Range(0, n).Select(j => m.P(0, at + o + V(r * k * MathF.Cos(j * MathF.Tau / n), 0, r * k * MathF.Sin(j * MathF.Tau / n)))).ToArray();
            int top = m.P(0, at + o + V(0, r * k, 0)), foot = m.P(0, at + o - V(0, r * k, 0));
            for (var j = 0; j < n; j++) { Glassy(m, new[] { ring[j], ring[(j + 1) % n], top }, at + o, 60); Glassy(m, new[] { ring[j], ring[(j + 1) % n], foot }, at + o, 60); }
        }
    }
    // how high the Cup's case is (MoonBaseProps.CupCase)
    public const float CaseTop = 640;
}

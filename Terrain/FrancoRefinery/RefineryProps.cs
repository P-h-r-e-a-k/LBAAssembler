using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoRefinery;

// What moves in the Francos' refinery, as bodies on an entity of their own (CitadelProps.InstallOwn): valve wheels, levers, the needles of
// the dials, the lamps by the joints, the steam lift, the pumps' flywheels, the belt's drums, the plank bridge, the Nose, the office's
// door. The halls themselves are bricks (Refinery).
internal static class RefineryProps
{
    // (a wheel's turn: four bodies, its five spokes a quarter of a gap on in each -- a wheel that faces the room can't be turned by a
    // script's angle(), which turns a body about the upright)
    public const int Wheel = 1, WheelTurns = 4, LeverRun = 5, LeverStop = 6, Needle = 7, LampRed = 11, LampGreen = 12, Lift = 13, Flywheel = 14, Drum = 18, Plank = 19, Nose = 20, NoseRung = 21,
        OfficeDoor = 22, Hoist = 23, ArrowEast = 24, ArrowWest = 25, PawlUp = 26, PawlDown = 27, SmallNeedle = 28, Mind = 32, CloverTin = 33, LunchBox = 34, Flask = 35, FirstAid = 36;
    // the steam lift's platform, from its top down (its place is its top's)
    public const int LiftThick = 120;
    // how high over its foot a wheel's middle is
    public const int WheelHigh = 640;
    private static int entity = -1;
    private static string? madeIn;
    public static List<string> Log = new();
    // (made once a game folder; again in another)
    public static int Entity(string gameDirectory) { if (madeIn != gameDirectory) { Log = Install(gameDirectory); madeIn = gameDirectory; } return entity; }

    public static List<string> Install(string gameDirectory)
    {
        var (e, line) = Citadel.CitadelProps.InstallOwn(gameDirectory, "the refinery's moving things", Bodies());
        entity = e;
        return new() { line };
    }

    // the interiors' palette's ramps, each from low down it: the halls are dark, a body at a colour's full brightness would glow in them
    private const int Steel = 3 * 16 + 3, Dark = 3 * 16 + 1, Light = 3 * 16 + 7, Red = 4 * 16 + 5, Yellow = 6 * 16 + 6, Black = 3 * 16, Brass = 6 * 16 + 4, BrassDark = 6 * 16 + 2, Copper = 5 * 16 + 4,
        Green = 8 * 16 + 5, Wood = 1 * 16 + 5, WoodDark = 1 * 16 + 2, Teal = 11 * 16 + 4, White = 14 * 16 + 9, Tan = 2 * 16 + 5, Blue = 12 * 16 + 4;

    private static CarMesh New(string name, float light = 0.6f) => new(name, new[] { -1 }) { Light = light, Rounded = true, Limit = Body.RacingLimit };
    private static void Hard(CarMesh m, Vector3 c, Vector3 size, int colour, float light = 0.6f) => HotelKit.HardBox(m, c, size, new Finish(colour, light));
    private static void Bevel(CarMesh m, Vector3 c, Vector3 size, float b, int colour, float light = 0.6f) => HotelKit.BevelBox(m, c, size, b, new Finish(colour, light));
    // something round on `axis`, `r` its radius and `w` its length about `c`, its rims bevelled
    private static void Round(CarMesh m, Vector3 c, Vector3 axis, float r, float w, int side, int end, int n = 12, float light = 0.6f)
    {
        var (u, v) = Across(axis);
        float h = w / 2, b = MathF.Min(r * 0.18f, h * 0.5f);
        if (n <= 8) HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -h), (r, -h), (r, -h), (r, h), (r, h), (0f, h) }, n, k => new Finish(k is 2 or 3 ? side : end, light));
        else HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -h), (r - b, -h), (r - b, -h), (r, b - h), (r, h - b), (r - b, h), (r - b, h), (0f, h) }, n, k => new Finish(k is 0 or 6 ? end : side, light));
    }
    private static (Vector3 U, Vector3 V) Across(Vector3 axis)
    {
        var u = Vector3.Normalize(MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, axis));
        return (u, Vector3.Cross(axis, u));
    }
    // a ring of round stuff: its middle, the way it faces, its radius and its stuff's
    private static void Torus(CarMesh m, Vector3 c, Vector3 axis, float r, float t, int colour, int n = 20, int around = 6, float light = 0.7f)
    {
        var (u, v) = Across(axis);
        HotelKit.Lathe(m, c, axis, u, v, Enumerable.Range(0, around + 1).Select(k => { var a = -MathF.PI / 2 + k * MathF.Tau / around; return (r + t * MathF.Cos(a), t * MathF.Sin(a)); }).ToArray(), n, _ => new Finish(colour, light));
    }
    private static void Bar(CarMesh m, Vector3 a, Vector3 b, float r, int colour, int n = 6, float light = 0.6f)
    {
        var axis = Vector3.Normalize(b - a);
        var (u, v) = Across(axis);
        HotelKit.Lathe(m, a, axis, u, v, new[] { (0f, 0f), (r, 0f), (r, (b - a).Length()), (0f, (b - a).Length()) }, n, _ => new Finish(colour, light));
    }
    // each one's box: what of it stops a walker (small: what stops by a thing is the room's own)
    private static short[] Slight => new short[] { -40, 0, -40, 40, 40, 40 };

    internal static List<(int Generic, string Name, Func<byte[], Body> Build, short[]? Box)> Bodies()
    {
        var all = new List<(int, string, Func<byte[], Body>, short[]?)>();
        void Make(int generic, string name, Action<CarMesh> build, short[]? box, float light = 0.6f) => all.Add((generic, name, h => { var m = New(name, light); build(m); return m.ToBody(h); }, box));

        // ---- a valve wheel on its spindle, facing the room and tipped up to whoever turns it
        var faces = Vector3.Normalize(new Vector3(0, 0.45f, 0.9f));
        for (var k = 0; k < WheelTurns; k++)
        {
            var turn = k;
            Make(Wheel + k, $"a valve wheel, turned {k}", m =>
            {
                var c = new Vector3(0, WheelHigh, 0);
                var (u, v) = Across(faces);
                Round(m, c - faces * 90, faces, 40, 180, Steel, Dark, 10);
                Torus(m, c, faces, 235, 30, Red);
                for (var s = 0; s < 5; s++)
                {
                    var a = (s + turn / (float)WheelTurns) * MathF.Tau / 5;
                    var d = u * MathF.Cos(a) + v * MathF.Sin(a);
                    Bar(m, c + d * 40, c + d * 222, 20, Red);
                }
                Round(m, c + faces * 14, faces, 62, 60, Brass, Brass, 12, 0.7f);
                Round(m, c + faces * 52, faces, 28, 26, Light, Light, 8, 0.7f);
            }, Slight);
        }
        // ---- the belt's lever in its slotted quadrant: run (leant east), stop (leant west)
        void Lever(CarMesh m, float lean)
        {
            Bevel(m, new(0, 260, 0), new(300, 520, 220), 26, Steel);
            Hard(m, new(0, 300, 113), new(180, 220, 8), Dark);
            HotelKit.Lathe(m, new(0, 520, 0), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (0f, -40f), (150f, -40f), (150f, -40f), (150f, 40f), (150f, 40f), (0f, 40f) }, 16, _ => new Finish(BrassDark, 0.6f));
            Vector3 d = new(MathF.Sin(lean), MathF.Cos(lean), 0), foot = new(0, 540, 62), head = foot + d * 520;
            Bar(m, foot, head, 24, Light, 8);
            Round(m, foot, Vector3.UnitZ, 56, 60, Brass, Brass, 10);
            HotelKit.Lathe(m, head, d, Across(d).U, Across(d).V, new[] { (0f, -20f), (40f, 0f), (58f, 60f), (40f, 120f), (0f, 136f) }, 12, _ => new Finish(Red, 0.75f));
        }
        Make(LeverRun, "the belt's lever, at run", m => Lever(m, 0.62f), Slight);
        Make(LeverStop, "the belt's lever, at stop", m => Lever(m, -0.62f), Slight);
        // ---- the pump hall's dial's needle, at 0, 1, 2 and 3 joints blowing (its middle at the actor's place, the wall behind it)
        void Hand(CarMesh m, float degrees, float reach)
        {
            var (s, c) = MathF.SinCos(degrees / 180 * MathF.PI);
            Vector3 d = new(s, c, 0), side = new(c, -s, 0);
            float w = reach * 0.09f;
            HotelKit.Face(m, new Finish(Red, 0.7f), new Vector3(0, 0, 1), -d * reach * 0.24f - side * w, -d * reach * 0.24f + side * w, d * reach + side * 4, d * reach - side * 4);
            Round(m, new(0, 0, 14), Vector3.UnitZ, reach * 0.17f, 28, Brass, Brass, 12, 0.7f);
        }
        for (var k = 0; k < 4; k++) { var at = k; Make(Needle + k, $"the pump hall's dial's needle, at {k}", m => Hand(m, RefineryKit.DialAngle(at, 4), 440), Slight); }
        for (var k = 0; k < 4; k++) { var at = k; Make(SmallNeedle + k, $"a small dial's needle, at {k}", m => Hand(m, RefineryKit.DialAngle(at, 4), 250), Slight); }
        // ---- a joint's lamp: red while it blows, green shut
        void Lamp(CarMesh m, int glass)
        {
            Round(m, new(0, 24, 0), Vector3.UnitY, 84, 48, Steel, Dark, 12);
            m.Light = 1;
            var rings = new[] { (0f, 48f), (62f, 48f), (66f, 110f), (50f, 170f), (0f, 196f) };
            HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, rings, 10, _ => new Finish(glass, 0.35f));
            for (var k = 0; k < 4; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 4 + 0.4f); Bar(m, new(c * 74, 40, s * 74), new(c * 60, 186, s * 60), 8, Dark, 4); }
            Round(m, new(0, 200, 0), Vector3.UnitY, 66, 18, Dark, Dark, 10);
        }
        Make(LampRed, "a joint's lamp, red", m => Lamp(m, 4 * 16 + 11), Slight);
        Make(LampGreen, "a joint's lamp, green", m => Lamp(m, 8 * 16 + 11), Slight);
        // ---- the steam lift: a chequer plate two cells square, a warning edge, its yoke and its two shoes on the rails behind it
        Make(Lift, "the steam lift", m =>
        {
            Bevel(m, new(0, -60, 0), new(1000, 120, 1000), 18, Steel, 0.55f);
            foreach (var t in new[] { -1, 1 })
            {
                for (var k = -3; k <= 3; k++) Hard(m, new(k * 142, 3, t * 462), new(142, 6, 68), (k & 1) == 0 ? Yellow : Black, 0.55f);
                Hard(m, new(t * 420, 640, -470), new(70, 1280, 60), Yellow, 0.55f);
                Hard(m, new(t * 420, 1100, -508), new(130, 180, 40), Dark);
                Hard(m, new(t * 420, 160, -508), new(130, 180, 40), Dark);
                Hard(m, new(t * 474, 420, -60), new(24, 24, 800), Tan, 0.6f); Hard(m, new(t * 474, 210, 330), new(24, 420, 24), Tan, 0.6f);
            }
            Hard(m, new(0, 1260, -470), new(910, 70, 60), Yellow, 0.55f);
            Hard(m, new(0, 640, -482), new(760, 26, 26), Tan, 0.55f);
            Hard(m, new(0, 2, 0), new(880, 5, 820), Dark, 0.55f);
            Round(m, new(0, 1180, -500), Vector3.UnitZ, 120, 40, BrassDark, Brass, 14, 0.65f);
        }, new short[] { -512, -120, -512, 512, 0, 512 });
        // ---- a pump's flywheel, turning about z
        for (var k = 0; k < WheelTurns; k++)
        {
            var turn = k;
            Make(Flywheel + k, $"a pump's flywheel, turned {k}", m =>
            {
                Torus(m, Vector3.Zero, Vector3.UnitX, 330, 46, Red, 20, 6, 0.6f);
                for (var s = 0; s < 6; s++)
                {
                    var a = (s + turn / (float)WheelTurns) * MathF.Tau / 6;
                    var d = new Vector3(0, MathF.Cos(a), MathF.Sin(a));
                    Bar(m, d * 50, d * 300, 24, Steel, 6);
                }
                Round(m, Vector3.Zero, Vector3.UnitX, 78, 150, Brass, Light, 12, 0.65f);
                Bar(m, new(-260, 0, 0), new(-60, 0, 0), 40, Light, 8);
            }, Slight);
        }
        // ---- a drum of the refinery's best on its way: a rolled rim at each end and two hoops, a painted band, its bung
        Make(Drum, "a drum of gazogem", m =>
        {
            var p = new[] { (0f, 0f), (170f, 0f), (184f, 12f), (184f, 30f), (172f, 42f), (172f, 150f), (186f, 164f), (172f, 178f), (172f, 300f), (186f, 314f), (172f, 328f), (172f, 440f), (184f, 452f), (184f, 474f), (168f, 482f), (160f, 466f), (160f, 466f), (0f, 466f) };
            HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, p, 16, k => k == 7 ? new Finish(Yellow, 0.6f) : k >= 15 ? new Finish(Teal - 2, 0.6f) : new Finish(Teal, 0.6f));
            Round(m, new(70, 476, 50), Vector3.UnitY, 30, 20, Brass, Brass, 8);
        }, new short[] { -180, 0, -180, 180, 480, 180 });
        // ---- the plank bridge over the belt: planks on two bearers
        Make(Plank, "the filling hand's plank bridge", m =>
        {
            foreach (var t in new[] { -1, 1 }) Bevel(m, new(t * 400, -20, 0), new(90, 60, 1080), 10, WoodDark);
            for (var k = -4; k <= 4; k++) Bevel(m, new((k & 1) * 14 - 7, 24, k * 118), new(1000 - (k * 37 & 31), 34, 108), 8, Wood + (k & 1));
            foreach (var t in new[] { -1, 1 }) for (var k = -4; k <= 4; k++) Round(m, new(t * 400, 43, k * 118), Vector3.UnitY, 11, 6, Light, Light, 6);
        }, Slight);
        // ---- the Nose: De La Fontaine's blend tester. A turned pedestal, a brass case with a dial, a great nose of a horn over a glass
        // cup for the drop, a lamp on its brow and a bell at its side
        void Tester(CarMesh m, bool rung)
        {
            HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (0f, 0f), (230f, 0f), (236f, 40f), (190f, 70f), (110f, 110f), (84f, 200f), (84f, 330f), (130f, 400f), (200f, 430f), (200f, 460f), (0f, 460f) }, 16, k => new Finish(k is 4 or 5 or 6 ? WoodDark + 2 : BrassDark, 0.6f));
            Bevel(m, new(0, 640, -40), new(440, 360, 300), 34, Brass, 0.55f);
            // (the nose: a bridge widening down to its tip, two nostrils flaring over the cup)
            HotelKit.Lathe(m, new(0, 860, 90), Vector3.Normalize(new Vector3(0, -0.86f, 0.5f)), Vector3.UnitX, Vector3.Normalize(new Vector3(0, 0.5f, 0.86f)),
                new[] { (0f, -40f), (52f, -20f), (62f, 80f), (84f, 200f), (118f, 290f), (126f, 340f), (104f, 392f), (0f, 412f) }, 14, _ => new Finish(Copper, 0.65f));
            foreach (var t in new[] { -1, 1 })
            {
                HotelKit.Lathe(m, new(t * 96, 560, 232), Vector3.Normalize(new Vector3(t * 0.25f, -0.9f, 0.2f)), Vector3.UnitX, Vector3.UnitZ, new[] { (0f, -70f), (58f, -50f), (76f, 0f), (70f, 46f), (40f, 50f), (40f, 50f), (0f, 30f) }, 12, k => new Finish(k >= 5 ? Black : Copper, 0.65f));
                Bar(m, new(t * 200, 470, -40), new(t * 200, 300, 60), 16, Brass, 6);
            }
            // (the cup the drop goes in, on its bracket)
            Hard(m, new(0, 446, 250), new(60, 20, 200), BrassDark);
            HotelKit.Lathe(m, new(0, 380, 330), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (0f, 0f), (46f, 4f), (74f, 50f), (84f, 110f), (84f, 110f), (70f, 100f), (0f, 60f) }, 12, k => new Finish(k >= 5 ? (rung ? Red : 9 * 16 + 5) : 14 * 16 + 6, 0.7f));
            // (its dial, the lamp on its brow, the bell)
            Round(m, new(-120, 700, 116), Vector3.UnitZ, 62, 24, BrassDark, White, 14, 0.7f);
            Hard(m, new(-120 + (rung ? 14 : -14), 722, 130), new(12, 52, 6), Red, 0.7f);
            Round(m, new(110, 850, -40), Vector3.UnitY, 60, 60, BrassDark, BrassDark, 12);
            m.Light = 1;
            HotelKit.Lathe(m, new(110, 880, -40), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (0f, 0f), (54f, 0f), (58f, 60f), (40f, 104f), (0f, 122f) }, 12, _ => new Finish(rung ? 4 * 16 + 12 : 8 * 16 + 11, 0.3f));
            Bar(m, new(-150, 800, -60), new(-150, 960, -60), 14, BrassDark, 6);
            HotelKit.Lathe(m, new(-150, rung ? 1000 : 990, -60), Vector3.Normalize(new Vector3(rung ? 0.3f : 0, -1, 0)), Vector3.UnitX, Vector3.UnitZ, new[] { (0f, -46f), (44f, -40f), (62f, 0f), (74f, 66f), (104f, 104f), (104f, 104f), (0f, 92f) }, 14, k => new Finish(k >= 5 ? Black : Yellow, 0.65f));
        }
        Make(Nose, "the Nose", m => Tester(m, false), new short[] { -200, 0, -200, 200, 1000, 200 });
        Make(NoseRung, "the Nose, ringing", m => Tester(m, true), new short[] { -200, 0, -200, 200, 1000, 200 });
        // ---- the office's door: a leaf of dark wood two cells wide, panelled and studded with brass, hinged at its west edge (x 0)
        Make(OfficeDoor, "the office's door", m =>
        {
            Hard(m, new(512, 800, 0), new(1016, 1600, 70), WoodDark, 0.6f);
            foreach (var (y, tall) in new[] { (400f, 560f), (1110, 700) })
                foreach (var x in new[] { 270f, 754 })
                    HotelKit.RaisedPanel(m, new(x, y, 38), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, 205, tall / 2, 24, 40, 22, new Finish(WoodDark, 0.6f), new Finish(Wood, 0.6f));
            Hard(m, new(512, 70, 42), new(990, 120, 12), Brass, 0.55f);
            for (var k = 0; k < 9; k++) { Round(m, new(56 + k * 114, 1556, 40), Vector3.UnitZ, 16, 14, Brass, Brass, 6); }
            Round(m, new(930, 760, 60), Vector3.UnitZ, 40, 60, Brass, Brass, 12, 0.7f);
            Hard(m, new(512, 1290, 60), new(360, 130, 8), Brass, 0.6f);
            Hard(m, new(512, 1290, 66), new(300, 30, 6), BrassDark, 0.4f);
        }, new short[] { 0, 0, -60, 1016, 1600, 60 });
        // ---- the hoist's hook with a drum in its sling, the ends of its chain (the rest of it hangs from the gantry, the room's)
        Make(Hoist, "a drum on the hoist", m =>
        {
            var p = new[] { (0f, -480f), (184f, -480f), (184f, -480f), (184f, -330f), (190f, -320f), (184f, -310f), (184f, -170f), (190f, -160f), (184f, -150f), (184f, 0f), (184f, 0f), (0f, 0f) };
            HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, p, 16, k => k == 6 ? new Finish(Yellow, 0.6f) : new Finish(Red - 1, 0.6f));
            foreach (var t in new[] { -1, 1 }) Bar(m, new(t * 180, -10, 0), new(0, 330, 0), 14, Dark, 5);
            Torus(m, new(0, 380, 0), Vector3.UnitZ, 58, 20, Brass, 12, 5);
            Bevel(m, new(0, 560, 0), new(170, 220, 120), 24, Yellow, 0.55f);
            foreach (var t in new[] { -1, 1 }) for (var k = 0; k < 2; k++) Hard(m, new(t * 40, 740 + k * 130, 0), (k & 1) == 0 ? new(30, 120, 12) : new(12, 120, 30), Dark);
        }, Slight);
        // ---- the organ's arrow: which way its wave runs, a lit plate that points east, or west
        void Arrow(CarMesh m, int to)
        {
            Bevel(m, new(0, 0, 0), new(900, 250, 60), 16, Dark, 0.5f);
            Vector3 P(float x, float y) => new(x * to, y, 36);
            HotelKit.Unlit(m, 6 * 16 + 12, Vector3.UnitZ, P(-360, -34), P(150, -34), P(150, 34), P(-360, 34));
            HotelKit.Unlit(m, 6 * 16 + 12, Vector3.UnitZ, P(130, -104), P(370, 0), P(130, 104));
        }
        Make(ArrowEast, "the organ's arrow, east", m => Arrow(m, 1), Slight);
        Make(ArrowWest, "the organ's arrow, west", m => Arrow(m, -1), Slight);
        // ---- the lift's pawl: a brass catch on its bracket, up, and dropped under the lift's edge
        void Pawl(CarMesh m, bool down)
        {
            Bevel(m, new(0, 200, -40), new(220, 400, 90), 18, Steel);
            Round(m, new(0, 300, 20), Vector3.UnitZ, 50, 60, Brass, Brass, 10);
            var lean = down ? 1.45f : 0.35f;
            Vector3 d = new(-MathF.Sin(lean), MathF.Cos(lean), 0);
            Bar(m, new Vector3(0, 300, 30), new Vector3(0, 300, 30) + d * 420, 34, Red, 8, 0.65f);
            Round(m, new Vector3(0, 300, 30) + d * 420, Vector3.UnitZ, 56, 70, Brass, Brass, 10);
        }
        Make(PawlUp, "the lift's pawl, up", m => Pawl(m, false), Slight);
        Make(PawlDown, "the lift's pawl, dropped", m => Pawl(m, true), Slight);
        // ---- what the two small rooms' finds are in. Each stands on a shelf, and the engine draws the bricks of an actor's own cell over it: its
        // place is the cell before the shelf's (At from it), the box he walks into from the shelf's edge out
        Make(CloverTin, "a tea tin with a clover on it", m =>
        {
            Vector3 At(float x, float y, float z) => new(x, y, z - 260);
            Bevel(m, At(0, 150, 0), new(260, 300, 200), 26, Green - 1);
            Bevel(m, At(0, 316, 0), new(276, 56, 216), 20, Green + 2);
            Round(m, At(0, 356, 0), Vector3.UnitY, 34, 28, Brass, Brass, 10);
            Hard(m, At(0, 150, 102), new(196, 210, 4), 14 * 16 + 7, 0.6f);
            foreach (var (x, y) in new[] { (-34f, 184f), (34, 184), (-34, 118), (34, 118) }) Round(m, At(x, y, 106), Vector3.UnitZ, 38, 8, Green + 3, Green + 3, 10, 0.6f);
            Bar(m, At(0, 150, 108), At(26, 66, 108), 9, Green, 5);
        }, new short[] { -150, 0, -380, 150, 340, 60 });
        Make(LunchBox, "somebody's lunch box", m =>
        {
            Vector3 At(float x, float y, float z) => new(x - 270, y, z);
            Bevel(m, At(0, 90, 0), new(200, 180, 320), 24, Red);
            HotelKit.Lathe(m, At(0, 180, 0), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (0f, -156f), (92f, -156f), (98f, -148f), (98f, 148f), (92f, 156f), (0f, 156f) }, 14, _ => new Finish(Red + 1, 0.6f));
            foreach (var t in new[] { -1, 1 }) { Hard(m, At(101, 150, t * 90), new(8, 70, 30), Brass); Bar(m, At(0, 270, t * 60), At(0, 330, t * 50), 11, Dark, 6); }
            Bar(m, At(0, 330, -56), At(0, 330, 56), 15, WoodDark, 8);
        }, new short[] { -380, 0, -170, 60, 330, 170 });
        Make(Flask, "a flask of something blue", m =>
        {
            Vector3 At(float x, float y, float z) => new(x, y, z - 200);
            HotelKit.Lathe(m, At(0, 0, 0), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (0f, 0f), (84f, 0f), (104f, 16f), (118f, 80f), (96f, 150f), (40f, 206f), (32f, 260f), (32f, 260f), (46f, 268f), (46f, 286f), (0f, 288f) }, 16, k => new Finish(k >= 6 ? 14 * 16 + 6 : Blue + 2, 0.85f));
            Round(m, At(0, 306, 0), Vector3.UnitY, 30, 50, Tan, Tan, 10);
            Hard(m, At(0, 90, 116), new(90, 70, 6), 14 * 16 + 9, 0.6f);
        }, new short[] { -130, 0, -330, 130, 330, 60 });
        Make(FirstAid, "the first-aid case", m =>
        {
            Vector3 At(float x, float y, float z) => new(x, y, z - 270);
            Bevel(m, At(0, 130, 0), new(380, 260, 190), 26, 14 * 16 + 8);
            Hard(m, At(0, 130, 97), new(140, 40, 6), Red, 0.7f); Hard(m, At(0, 130, 98), new(40, 140, 6), Red, 0.7f);
            foreach (var t in new[] { -1, 1 }) { Hard(m, At(t * 130, 232, 96), new(40, 46, 10), Brass); Bar(m, At(t * 60, 260, 0), At(t * 52, 306, 0), 11, Dark, 6); }
            Bar(m, At(-56, 308, 0), At(56, 308, 0), 14, Dark, 8);
        }, new short[] { -200, 0, -390, 200, 310, 60 });
        // (what a hall's own script runs on: nothing to see)
        Make(Mind, "a hall's mind", m => Hard(m, new(0, 2, 0), new(4, 4, 4), Black), Slight);
        return all;
    }

    // one of them as an actor: nothing walks into it unless `stops`; `moves`: its track carries it (goto_point_3d), and Twinsen with it
    public static Scenes.SceneActorModel Actor(string gameDirectory, int generic, double x, double y, double z, int beta = 0, bool stops = false, bool moves = false)
    {
        var a = Citadel.CitadelProps.Actor(generic, (int)x, (int)y, (int)z, beta);
        a.Entity = Entity(gameDirectory); a.HitForce = 0;
        // (what goes along its track is the engine's MOVE_TRACK, which starts a track again from its top once it has stopped: such a one waits, it
        // doesn't stop)
        a.Move = moves ? 3 : 0;
        if (!stops) a.Armor = RaceTrackStory.WalkOverArmour;
        if (moves) a.Flags |= (1u << 14) | (1u << 19);
        return a;
    }
}

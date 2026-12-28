using System.Numerics;

namespace LBAAssembler.Terrain.FrancoTrail;

// The refinery's yard: the loading rack where tankers are filled -- a platform on legs over the pipes, its ladder, its rail, two loading arms
// swung out over the tanker, one down in its hatch -- the tanker itself, in De La Fontaine's green with the ochre band and the flame's sign
// his own racing one carries, and a few drums. The rack stands north of the tanker, TankerAhead from middle to middle, the arms over the
// tanker's two hatches.
internal static partial class YardProps
{
    public const int TankerAhead = 1500;
    private const float HatchA = -950, HatchB = 150, TankTop = 1660;

    private static CarMesh BuildRack()
    {
        var m = Mesh("the loading rack");
        const float Deck = 1700, HalfX = 1500, HalfZ = 420;
        // the legs, each on its foot, and the braces between them
        foreach (var x in new[] { -HalfX + 70, 0f, HalfX - 70 })
            foreach (var z in new[] { -HalfZ + 50, HalfZ - 50 })
            {
                HotelKit.HardBox(m, V(x, 40, z), V(240, 80, 200), Stone);
                Bar(m, V(x, 70, z), V(x, Deck - 60, z), X, 110, 110, 22, Teal);
            }
        foreach (var (a, b) in new[] { (-HalfX + 70, 0f), (HalfX - 70, 0f) })
            Bar(m, V(a, 260, -HalfZ + 50), V(b, Deck - 160, -HalfZ + 50), Z, 40, 70, 0, TealDark);
        foreach (var x in new[] { -HalfX + 70, HalfX - 70 }) Bar(m, V(x, 260, HalfZ - 50), V(x, Deck - 160, -HalfZ + 50), X, 40, 70, 0, TealDark);
        // the deck: its frame, its grating in strips, the striped edge toward the tanker
        HotelKit.BevelBox(m, V(0, Deck - 40, 0), V(2 * HalfX + 40, 110, 2 * HalfZ + 20), 18, TealDark, Iron);
        for (var k = 0; k < 9; k++)
        {
            var x = -HalfX + 110 + k * (2 * HalfX - 220) / 8;
            HotelKit.Unlit(m, 3 * 16 + 4, Y, V(x - 60, Deck + 18, -HalfZ + 40), V(x + 60, Deck + 18, -HalfZ + 40), V(x + 60, Deck + 18, HalfZ - 40), V(x - 60, Deck + 18, HalfZ - 40));
        }
        for (var k = 0; k < 12; k++)
        {
            float x0 = -HalfX + k * HalfX / 6, x1 = x0 + HalfX / 6, lean = 40;
            HotelKit.Unlit(m, k % 2 == 0 ? 6 * 16 + 10 : 3 * 16 + 1, Z, V(Math.Max(-HalfX, x0 - lean), Deck - 90, HalfZ + 14), V(Math.Min(HalfX, x1 - lean), Deck - 90, HalfZ + 14), V(Math.Min(HalfX, x1 + lean), Deck + 10, HalfZ + 14), V(Math.Max(-HalfX, x0 + lean), Deck + 10, HalfZ + 14));
        }
        // the rail along its back and west end
        var rail = new[] { V(-HalfX + 40, 0, HalfZ - 40), V(-HalfX + 40, 0, -HalfZ + 40), V(HalfX - 40, 0, -HalfZ + 40), V(HalfX - 40, 0, HalfZ - 320) };
        foreach (var y in new[] { Deck + 330, Deck + 640 }) ModelKit.Tube(m, rail.Select(p => p + Y * y).ToArray(), 26, 4, Cream);
        foreach (var (x, z) in new[] { (-HalfX + 40, HalfZ - 40), (-HalfX + 40, -HalfZ + 40), (-HalfX / 2, -HalfZ + 40), (0f, -HalfZ + 40), (HalfX / 2, -HalfZ + 40), (HalfX - 40, -HalfZ + 40), (HalfX - 40, HalfZ - 320) })
            ModelKit.Tube(m, new[] { V(x, Deck, z), V(x, Deck + 650, z) }, 28, 4, Cream, capA: false, capB: false);
        // the ladder up its east end
        foreach (var z in new[] { 150f, 390f })
            ModelKit.Tube(m, new[] { V(HalfX + 330, 20, z), V(HalfX + 60, Deck, z), V(HalfX + 20, Deck + 480, z), V(HalfX - 60, Deck + 520, z) }, 26, 5, Cream);
        for (var k = 1; k < 7; k++) { var t = k / 7f; Bar(m, V(HalfX + 330 - 270 * t, 20 + (Deck - 20) * t, 150), V(HalfX + 330 - 270 * t, 20 + (Deck - 20) * t, 390), Y, 26, 60, 0, Steel); }
        // the feed pipe along the ground at the back, and each arm's riser from it: a red valve's wheel, a flange, up through the deck
        ModelKit.Tube(m, new[] { V(-HalfX - 40, 190, -300), V(HalfX, 190, -300) }, 90, 10, Ochre);
        foreach (var x in new[] { -HalfX - 40, -420f, 700f, HalfX }) Flange(m, V(x, 190, -300), X, 150, 50, Iron);
        foreach (var (x, down) in new[] { (HatchA, true), (HatchB, false) })
        {
            ModelKit.Tube(m, new[] { V(x, 190, -300), V(x, 2480, -300), V(x, 2620, -240), V(x, 2660, -100) }, 74, 8, Ochre, capA: false);
            Flange(m, V(x, 560, -300), Y, 130, 46, Iron, 7);
            Flange(m, V(x, Deck + 60, -300), Y, 140, 50, Iron, 7);
            HotelKit.Lathe(m, V(x, 960, -300), Y, X, Z, new[] { (74f, -150f), (128f, -90f), (140f, 0f), (128f, 90f), (74f, 150f) }, 8, _ => TealDark);
            HotelKit.Rod(m, V(x, 960, -200), V(x, 960, -60), 24, Steel, 5);
            Handwheel(m, V(x, 960, -40), Z, 150, Red, 8);
            // the swivel, the boom with its counterweight behind, the spout: down in the hatch, or swung up out of the way
            Flange(m, V(x, 2660, -90), Z, 140, 80, Steel, 8);
            var knee = down ? V(x, 2560, TankerAhead) : V(x, 3340, 760);
            ModelKit.Tube(m, new[] { V(x, 2660, -60), V(x, 2660, 60), knee }, i => i == 2 ? 50 : 64, 8, _ => SteelPale);
            var back = Vector3.Normalize(V(x, 2660, 0) - knee);
            HotelKit.Rod(m, V(x + 130, 2660, 0), V(x + 130, 2660, 0) + back * 460, 26, Iron, 5);
            HotelKit.BevelBox(m, V(x + 130, 2660, 0) + back * 520, V(170, 210, 170), 26, Iron, Steel);
            Flange(m, knee, down ? Z : Vector3.Normalize(knee - V(x, 2660, 60)), 96, 90, Iron, 8);
            var tip = down ? V(x, TankTop + 230, TankerAhead) : V(x, 2760, 900);
            ModelKit.Tube(m, new[] { knee, Vector3.Lerp(knee, tip, 0.5f), tip }, i => i == 2 ? 60 : 52, 8, i => i == 0 ? SteelPale : Rubber);
        }
        // a lamp at each end of the rail, over the deck
        foreach (var x in new[] { -HalfX + 40, HalfX - 40 })
        {
            ModelKit.Tube(m, new[] { V(x, Deck + 640, -HalfZ + 40), V(x, Deck + 1280, -HalfZ + 40), V(x, Deck + 1420, -HalfZ + 140), V(x, Deck + 1400, -HalfZ + 300) }, 26, 5, Teal, capA: false);
            HotelKit.Turned(m, V(x, Deck + 1290, -HalfZ + 300), new[] { (150f, 0f), (140f, 24f), (50f, 110f), (0f, 124f) }, 8, Teal);
            GlowOrb(m, V(x, Deck + 1270, -HalfZ + 300), 70, Amber, AmberHot, 6, 1);
        }
        return m;
    }

    private static CarMesh BuildTanker()
    {
        var m = Mesh("the tanker");
        const float R = 520, Cy = 1130;
        // the frame under it, its rear bumper
        foreach (var z in new[] { -250f, 250f }) Bar(m, V(-2060, 500, z), V(900, 500, z), Y, 130, 90, 0, Iron, true);
        ModelKit.Beam(m, V(-2110, 480, -560), V(-2110, 480, 560), Y, 130, 70, 18, Cream);
        // the tank: green, its ochre band, its iron hoops, both ends domed
        var profile = new[]
        {
            (0f, 0f), (R * 0.5f, 30f), (R * 0.84f, 110f), (R, 250f), (R, 420f), (R + 16, 420f), (R + 16, 480f), (R, 480f), (R, 1000f), (R + 5, 1000f), (R + 5, 1560f), (R, 1560f), (R, 2080f), (R + 16, 2080f), (R + 16, 2140f), (R, 2140f),
            (R, 2320f), (R * 0.84f, 2460f), (R * 0.5f, 2540f), (0f, 2570f),
        };
        HotelKit.Lathe(m, V(-2030, Cy, 0), X, Y, Z, profile, 16, k => k is 5 or 13 ? Iron : k == 9 ? Ochre : Green);
        // (its saddles on the frame)
        foreach (var x in new[] { -1560f, -750f, 90f }) HotelKit.HardBox(m, V(x, 640, 0), V(150, 160, 760), Iron);
        // the walk along its top between the two hatches; the west one open under the arm, its lid thrown back
        HotelKit.BevelBox(m, V(-750, Cy + R + 14, 0), V(2000, 40, 300), 10, Steel, SteelPale);
        foreach (var (x, open) in new[] { (HatchA, true), (HatchB, false) })
        {
            HotelKit.Turned(m, V(x, Cy + R, 0), open ? new[] { (190f, 0f), (190f, 90f), (150f, 104f), (150f, 60f), (0f, 60f) } : new[] { (190f, 0f), (190f, 90f), (204f, 96f), (196f, 126f), (110f, 170f), (0f, 184f) }, 10, open ? Iron : Steel);
            if (open) HotelKit.Lathe(m, V(x - 210, Cy + R + 110, 0), Vector3.Normalize(V(-1, 0.35f, 0)), Vector3.Normalize(V(0.35f, 1, 0)), Z, new[] { (0f, -20f), (200f, -20f), (204f, 10f), (110f, 56f), (0f, 70f) }, 10, _ => Steel);
        }
        // the ladder at its tail
        foreach (var z in new[] { -130f, 130f }) ModelKit.Tube(m, new[] { V(-2080, 540, z), V(-2080, 1250, z), V(-1960, 1610, z), V(-1700, 1690, z) }, 20, 4, Steel);
        for (var k = 0; k < 6; k++) HotelKit.HardBox(m, V(-2080, 620 + k * 130, 0), V(26, 26, 250), Steel, bottom: true);
        // each side: the flame's sign, the lockers and the pipe cabinet under the tank, the outlet with its red wheel
        foreach (var s in new[] { 1f, -1f })
        {
            var n = Z * s;
            var c = V(-750, Cy, s * (R + 8));
            Vector3 Q(float x, float y, float off = 0) => c + V(x, y, s * off);
            HotelKit.Unlit(m, 3 * 16 + 1, n, Q(0, 250), Q(250, 0), Q(0, -250), Q(-250, 0));
            HotelKit.Unlit(m, 6 * 16 + 11, n, Q(0, 222, 4), Q(222, 0, 4), Q(0, -222, 4), Q(-222, 0, 4));
            // (the flame: two tongues, a pale heart)
            HotelKit.Unlit(m, FlameRed, n, Q(-70, -90, 8), Q(70, -90, 8), Q(92, -10, 8), Q(-92, -10, 8));
            HotelKit.Unlit(m, FlameRed, n, Q(-92, -10, 8), Q(10, -10, 8), Q(-40, 80, 8));
            HotelKit.Unlit(m, FlameRed, n, Q(-30, -10, 8), Q(92, -10, 8), Q(30, 140, 8));
            HotelKit.Unlit(m, 242, n, Q(-34, -84, 12), Q(34, -84, 12), Q(36, -24, 12), Q(0, 40, 12));
            HotelKit.BevelBox(m, V(-430, 480, s * 470), V(620, 300, 230), 26, GreenDark, Green);
            HotelKit.RaisedPanel(m, V(-430, 470, s * 590), X * s, Y, n, 290, 120, 30, 18, 12, GreenDark, Green);
            HotelKit.HardBox(m, V(-430, 480, s * 612), V(90, 26, 26), Brass);
            ModelKit.Tube(m, new[] { V(-1000, 560, 0), V(-1000, 470, s * 180), V(-1000, 470, s * 520) }, 56, 8, Ochre);
            Flange(m, V(-1000, 470, s * 540), Z, 92, 40, Steel, 8);
            Handwheel(m, V(-1000, 640, s * 440), Y, 100, Red, 8);
        }
        // the exhaust behind the cab
        ModelKit.Tube(m, new[] { V(620, 600, -470), V(620, 1780, -470), V(560, 1880, -470) }, 40, 7, SteelPale);
        foreach (var x in new[] { -1180f, -1760f }) foreach (var s in new[] { 1f, -1f }) Wheel(m, x, s, 260);
        return m;
    }

    // a wheel: its tyre, a cream rim, its hub, its outer face 610 from the middle
    private static void Wheel(CarMesh m, float x, float s, float wide) =>
        HotelKit.Lathe(m, V(x, 330, s * (610 - wide)), Z * s, X, Y, new[] { (300f, 0f), (330f, 40f), (330f, wide - 40), (300f, wide), (216f, wide), (200f, wide - 36), (90f, wide - 30), (80f, wide + 6), (0f, wide + 16) }, 12, k => k < 4 ? Rubber : k < 6 ? Cream : Steel);

    private static CarMesh BuildTankerCab()
    {
        var m = Mesh("the tanker's cab");
        foreach (var z in new[] { -250f, 250f }) Bar(m, V(880, 500, z), V(1900, 500, z), Y, 130, 90, 0, Iron, true);
        // the cab: a rounded nose, a big curved roof, all one skin; its windows, its door's seam and handle, its grille and lamps
        Vector3[] Section(float x, float half, float low, float high, float power)
        {
            const int N = 14;
            float mid = (low + high) / 2, tall = (high - low) / 2;
            return Enumerable.Range(0, N).Select(k =>
            {
                var a = (k + 0.5f) * MathF.Tau / N;
                float c = MathF.Cos(a), s2 = MathF.Sin(a);
                return V(x, mid + tall * MathF.Sign(s2) * MathF.Pow(MathF.Abs(s2), 2 / power), half * MathF.Sign(c) * MathF.Pow(MathF.Abs(c), 2 / power));
            }).ToArray();
        }
        var cab = new[]
        {
            Section(690, 500, 470, 1620, 4.5f), Section(780, 540, 450, 1700, 5f), Section(1180, 545, 450, 1710, 5f), Section(1330, 535, 450, 1650, 5f), Section(1530, 520, 440, 1150, 4.5f), Section(1900, 480, 430, 1060, 4f),
            Section(2060, 400, 440, 960, 3.4f), Section(2130, 260, 520, 820, 2.8f),
        };
        ModelKit.Loft(m, cab, true, (_, _) => Green);
        ModelKit.Lid(m, cab[0], -X, GreenDark);
        ModelKit.Lid(m, cab[^1], X, Green);
        // (the windscreen up its slope, two panes and the bar between; the side windows)
        foreach (var s in new[] { 1f, -1f })
        {
            Vector3 a = V(1372, 1545, s * 34), b = V(1372, 1545, s * 370), c = V(1512, 1195, s * 380), d = V(1512, 1195, s * 34);
            var n = Vector3.Normalize(V(500, 200, 0));
            HotelKit.Face(m, Glass, n, a + n * 12, b + n * 12, c + n * 12, d + n * 12);
            HotelKit.Unlit(m, 12 * 16 + 9, n, Vector3.Lerp(a, b, 0.3f) + n * 17, Vector3.Lerp(a, b, 0.5f) + n * 17, Vector3.Lerp(d, c, 0.35f) + n * 17, Vector3.Lerp(d, c, 0.15f) + n * 17);
            var side = Z * s;
            var z = s * 548f;
            HotelKit.Face(m, Glass, side, V(850, 1210, z), V(1210, 1210, z), V(1210, 1530, z), V(880, 1530, z));
            HotelKit.Unlit(m, 12 * 16 + 9, side, V(940, 1230, z + s * 5), V(1000, 1230, z + s * 5), V(1100, 1510, z + s * 5), V(1040, 1510, z + s * 5));
            HotelKit.Unlit(m, 8 * 16 + 1, side, V(820, 560, z + s * 2), V(832, 560, z + s * 2), V(832, 1560, z + s * 2), V(820, 1560, z + s * 2));
            HotelKit.Unlit(m, 8 * 16 + 1, side, V(1240, 560, z + s * 2), V(1252, 560, z + s * 2), V(1252, 1560, z + s * 2), V(1240, 1560, z + s * 2));
            HotelKit.HardBox(m, V(930, 1080, z + s * 10), V(110, 26, 30), Brass);
            // the mudguard over the front wheel, the step behind it
            ModelKit.Tube(m, Enumerable.Range(0, 8).Select(k => { var t = MathF.PI * (1.04f - k * 1.08f / 7); return V(1560 + MathF.Cos(t) * 400, 330 + MathF.Sin(t) * 400, s * 520); }).ToArray(), _ => 60, 8, _ => GreenDark, across: _ => (46, 170));
            HotelKit.BevelBox(m, V(1010, 400, s * 560), V(330, 60, 190), 16, Iron, Steel);
            // the headlamps: a steel bowl, a pale glass
            HotelKit.Lathe(m, V(1960, 960, s * 330), X, Y, Z, new[] { (0f, 0f), (70f, 20f), (104f, 80f), (110f, 130f), (92f, 136f) }, 10, _ => Steel);
            HotelKit.Unlit(m, 6 * 16 + 13, X, Enumerable.Range(0, 4).Select(k => V(2098, 960 + MathF.Cos(k * MathF.PI / 3) * 88, s * 330 + MathF.Sin(k * MathF.PI / 3) * 88)).ToArray());
            HotelKit.Unlit(m, 6 * 16 + 13, X, Enumerable.Range(0, 4).Select(k => V(2098, 960 + MathF.Cos(MathF.PI + k * MathF.PI / 3) * 88, s * 330 + MathF.Sin(MathF.PI + k * MathF.PI / 3) * 88)).ToArray());
        }
        ModelKit.Beam(m, V(2170, 430, -560), V(2170, 430, 560), Y, 110, 70, 18, Cream);
        for (var k = 0; k < 5; k++) HotelKit.HardBox(m, V(2138, 672, (k - 2) * 92), V(26, 270, 34), SteelPale);
        HotelKit.Rod(m, V(1560, 1110, 0), V(1980, 1010, 0), 24, Brass, 6);
        foreach (var s in new[] { 1f, -1f }) Wheel(m, 1560, s, 170);
        return m;
    }

    // drums on a pallet by the rack: four standing, two of them the racing blend's with a red lid, and one on its side
    private static CarMesh BuildDrums()
    {
        var m = Mesh("the yard's drums");
        foreach (var z in new[] { -230f, 0f, 230f }) HotelKit.BevelBox(m, V(0, 40, z), V(1000, 60, 130), 10, Plank);
        foreach (var x in new[] { -400f, 0f, 400f }) HotelKit.HardBox(m, V(x, 86, 0), V(110, 34, 600), Plank);
        var k0 = 0;
        foreach (var (x, z) in new[] { (-330f, -140f), (0f, -150f), (330f, -130f), (-170f, 140f) })
        {
            var red = k0++ % 2 == 1;
            var side = red ? Green : Ochre;
            HotelKit.Turned(m, V(x, 104, z), new[] { (0f, 0f), (140f, 0f), (148f, 10f), (148f, 170f), (158f, 180f), (148f, 190f), (148f, 350f), (158f, 360f), (148f, 370f), (148f, 540f), (140f, 550f), (132f, 550f) }, 12, side);
            HotelKit.Turned(m, V(x, 634, z), new[] { (134f, 0f), (134f, 10f), (0f, 12f) }, 12, red ? Red : Iron);
            HotelKit.Turned(m, V(x + 80, 640, z), new[] { (26f, 0f), (26f, 20f), (0f, 22f) }, 6, Brass);
        }
        return m;
    }
}

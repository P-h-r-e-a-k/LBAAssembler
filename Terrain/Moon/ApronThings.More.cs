using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Beacon;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Moon;

// The apron's things, the rest (ApronThings): the baggage cart that drives itself, the lights round Pad B, the scanners, the signal mast, the
// horns the station speaks from, the surveyor's tripod, the guard's spare rover on its jacks, the electrician's slab, the saucer overhead --
// and all of them into the game folder.
internal static partial class ApronThings
{
    public const int CartAsleep = 33;

    // ---- 5: the baggage cart: a low flat bed on four small wheels, a head of its own at the front end on a bent neck -- two lenses, a brow,
    // an aerial -- that looks about when it stands (bones: the head a turn, the wheels' two axles). It carries what the barrow did; after
    // the win the marshal's flags as well
    private static Body Cart(byte[] header, bool on, bool flags)
    {
        var m = Mesh("the baggage cart", -1, 0, 0, 0);
        const float R = 115; var neck = V(0, 640, 640);
        m.Pivot(1, m.P(0, neck)); m.Pivot(2, m.P(0, V(0, R, 420))); m.Pivot(3, m.P(0, V(0, R, -420)));
        // the bed: a bevelled tray with a rail round it, a bumper of rubber at each end
        TowerKit.BevelBox(m, 0, V(0, 260, 0), V(620, 130, 1260), 34, White, bottom: true);
        TowerKit.BevelBox(m, 0, V(0, 338, -40), V(540, 40, 1080), 14, Violet);
        foreach (var s in new[] { -1f, 1f })
        {
            Pipe(m, 0, 17, Steel, V(s * 285, 320, -560), V(s * 285, 470, -560), V(s * 285, 470, 440), V(s * 285, 320, 440));
            TowerKit.Rod(m, 0, V(s * 285, 320, -60), V(s * 285, 470, -60), 14, Steel, 5);
            Pipe(m, 0, 34, Rubber, V(-250, 250, s * 640), V(-120, 250, s * 672), V(120, 250, s * 672), V(250, 250, s * 640));
            Stripes(m, 0, V(s * 314, 225, -520 * s), Z * s, Y, X * s, 1040, 70, 13);
        }
        foreach (var (b, z) in new[] { (2, 420f), (3, -420f) }) foreach (var s in new[] { -1f, 1f }) Wheel(m, b, V(s * 300, R, z), R, 96, Yellow);
        // the neck and the head
        Pipe(m, 0, 40, SteelDark, V(0, 320, 520), V(0, 500, 540), neck);
        TowerKit.Orb(m, 0, neck, 58, Steel, 8, 4);
        TowerKit.BevelBox(m, 1, neck + V(0, 90, 20), V(340, 170, 210), 52, Yellow, bottom: true);
        ModelKitLid(m, neck + V(0, 184, 60));
        foreach (var s in new[] { -1f, 1f })
        {
            var eye = neck + V(s * 82, 92, 122);
            TowerKit.Lathe(m, 1, eye, Z, X, Y, new[] { (66f, 0f), (66f, 30f), (52f, 42f) }, 10, _ => SteelDark);
            TowerKit.Disc(m, 1, eye + Z * 38, Z, X, 52, 10, Black, on ? LampBlue : LampOut);
            TowerKit.Disc(m, 1, eye + V(0, 0, 41), Z, X, 24, 8, Black, on ? 12 * 16 + 1 : Ink);
        }
        TowerKit.Rod(m, 1, neck + V(120, 170, -40), neck + V(150, 430, -80), 9, Steel, 5); Lamp(m, 1, neck + V(150, 430, -80), Y, 30, on ? LampRed : -1);
        // the baggage: a trunk with straps, two cases, a round hat box, a roll
        TowerKit.BevelBox(m, 0, V(-20, 510, -260), V(460, 300, 400), 30, Drum);
        foreach (var x in new[] { -170f, 130f }) StrapOver(m, V(x, 510, -260), 44, 300, 400, 30, ApronSuit.LeatherDark);
        if (!flags) { TowerKit.BevelBox(m, 0, V(40, 440, 130), V(420, 170, 300), 28, Teal); TowerKit.Rod(m, 0, V(-20, 540, 130), V(100, 540, 130), 14, Black, 6); }
        if (!flags) TowerKit.Lathe(m, 0, V(-60, 660, -300), Y, X, Z, new[] { (150f, 0f), (150f, 120f), (162f, 122f), (162f, 170f), (110f, 192f), (0f, 196f) }, 12, k => k is 1 or 2 ? VioletDark : White);
        if (!flags) TowerKit.Rod(m, 0, V(-170, 580, 130), V(190, 580, 130), 62, ApronSuit.Straw, 8);
        if (flags)
        {
            // the marshal's flags in a holder at its back corner, leaning out: chequered, green, red
            foreach (var (x, lean, kind) in new[] { (170f, 0.28f, 0), (60f, 0.05f, 1), (-60f, -0.2f, 2) })
            {
                Vector3 foot = V(x, 330, -540), top = foot + V(lean * 1000, 1080, -200);
                TowerKit.Rod(m, 0, foot, top, 17, ApronSuit.Wood, 6); TowerKit.Orb(m, 0, top, 32, Yellow, 6, 2);
                TowerKit.Lathe(m, 0, foot - Y * 20, Y, X, Z, new[] { (44f, 0f), (44f, 200f) }, 6, _ => SteelDark);
                Flag(m, top - Vector3.Normalize(top - foot) * 40, Vector3.Normalize(foot - top), kind);
            }
        }
        return m.ToBody(header);
    }
    // the head's brow: a lid slanting over its eyes
    private static void ModelKitLid(CarMesh m, Vector3 c)
    {
        TowerKit.Face(m, 1, SteelDark, Y, c + V(-190, 0, -90), c + V(190, 0, -90), c + V(170, -26, 130), c + V(-170, -26, 130));
        TowerKit.Face(m, 1, SteelDark, -Y, c + V(-190, -16, -90), c + V(190, -16, -90), c + V(170, -42, 130), c + V(-170, -42, 130));
        TowerKit.Face(m, 1, SteelDark, Z, c + V(-170, -42, 130), c + V(170, -42, 130), c + V(170, -26, 130), c + V(-170, -26, 130));
        foreach (var s in new[] { -1f, 1f }) TowerKit.Face(m, 1, SteelDark, X * s, c + V(s * 190, -16, -90), c + V(s * 170, -42, 130), c + V(s * 170, -26, 130), c + V(s * 190, 0, -90));
    }
    // a strap round a bevelled box: over its front, its top and its back
    private static void StrapOver(CarMesh m, Vector3 c, float wide, float tall, float deep, float b, Finish f)
    {
        float h = tall / 2 + 5, d = deep / 2 + 5; b += 2;
        var path = new[] { (-h + 5, d), (h - b, d), (h, d - b), (h, -d + b), (h - b, -d), (-h + 5, -d) };
        for (var k = 0; k + 1 < path.Length; k++)
        {
            var ((y0, z0), (y1, z1)) = (path[k], path[k + 1]); var n = Vector3.Normalize(V(0, z0 - z1, y1 - y0)); if (Vector3.Dot(n, V(0, (y0 + y1) / 2, (z0 + z1) / 2)) < 0) n = -n;
            TowerKit.Face(m, 0, f, n, c + V(-wide / 2, y0, z0), c + V(wide / 2, y0, z0), c + V(wide / 2, y1, z1), c + V(-wide / 2, y1, z1));
        }
        TowerKit.BevelBox(m, 0, c + V(0, tall * 0.1f, deep / 2 + 10), V(wide + 22, 46, 16), 5, Yellow);
    }
    // a flag hanging from its staff's top, folded in waves (there's no wind up here): 4 by 6 squares, seen from both sides
    private static void Flag(CarMesh m, Vector3 top, Vector3 down, int kind)
    {
        Vector3 At(int c, int r) { float t = c / 4f, d = r * 82; return top + down * d * (1 - t * 0.15f) + V(0, -t * 190, 0) + V(MathF.Sin(t * 7 + r * 0.5f) * 46 * t, 0, -t * 300 - r * 6); }
        // (each side its own points: lit by its own normals)
        foreach (var side in new[] { 1f, -1f })
        {
            m.Light = 0.8f; var hs = new int[5, 7];
            for (var c = 0; c <= 4; c++) for (var r = 0; r <= 6; r++) hs[c, r] = m.P(0, At(c, r));
            for (var c = 0; c < 4; c++)
                for (var r = 0; r < 6; r++)
                {
                    var n = Vector3.Normalize(Vector3.Cross(At(c + 1, r) - At(c, r), At(c, r + 1) - At(c, r))) * side;
                    m.In(new[] { hs[c, r], hs[c + 1, r], hs[c + 1, r + 1], hs[c, r + 1] }, kind == 1 ? 8 * 16 + 5 : kind == 2 ? 4 * 16 + 4 : (c + r) % 2 == 0 ? 3 * 16 + 8 : 3 * 16, At(c, r) + n * 1000);
                }
        }
        m.Light = 1;
    }
    private static Body Barrow(byte[] header)
    {
        var m = Mesh("the barrow, set down"); ApronSuit.BarrowOf(m, 0, 0, false); return m.ToBody(header);
    }
    private static List<CharacterAnim> CartMoves()
    {
        const int beat = 181 * 1000 / CartPace;     // (a quarter turn of a wheel 115 across its half is 181 along the ground)
        (int, Vector3)[] H(float nod, float turn, float tilt, float wheel) => new[] { (0, V(nod, Wrap(turn), tilt)), (0, V(wheel, 0, 0)), (0, V(wheel, 0, 0)) };
        return new()
        {
            Moves(CartRoll, "drives itself", 0, (beat, H(3, 4, 0, 90)), (beat, H(-2, 0, 2, 180)), (beat, H(3, -5, 0, -90)), (beat, H(-2, 0, -2, 0))),
            Moves(CartLook, "looks about", 1, (1, H(0, 0, 0, 0)), (900, H(0, 0, 0, 0)), (260, H(4, 62, 4, 0)), (900, H(4, 66, 4, 0)), (170, H(-14, 60, -12, 0)), (700, H(-14, 60, -12, 0)), (380, H(4, -58, 0, 0)), (1100, H(6, -64, 0, 0)),
                (320, H(-22, 0, 0, 0)), (700, H(-24, 0, 10, 0)), (300, H(0, 0, 0, 0))),
            Moves(CartShake, "won't have it", 1, (1, H(0, 0, 0, 0)), (160, H(8, 34, 0, 0)), (200, H(8, -34, 0, 0)), (200, H(8, 34, 0, 0)), (180, H(4, 0, 0, 0)), (1300, H(-6, 0, 14, 0))),
            Moves(CartAsleep, "its head hanging", 0, (1000, H(46, 14, 8, 0))),
        };
    }

    // ---- B: the lights round Pad B: a ring of low lamps on the ground outside its striped edge, none where a car drives off to the west;
    // dark; or alight, every fourth of them at a time, round and round (their four bones: the glass alight comes up over the dark one and
    // sinks into its collar again)
    public const float PadRing = 2560;
    private static Body PadLights(byte[] header, bool on)
    {
        var m = on ? Mesh("the pad's lights", -1, 0, 0, 0, 0) : Mesh("the pad's lights");
        if (on) for (var b = 1; b <= 4; b++) m.Pivot(b, m.P(0, V(0, 0, 0)));
        for (var k = 0; k < 16; k++)
        {
            if (k is 7 or 8) continue;              // (the west side: the car's way)
            var (s, c) = MathF.SinCos((k + 0.5f) * MathF.Tau / 16); var at = V(c * PadRing, 0, s * PadRing);
            TowerKit.Lathe(m, 0, at, Y, X, Z, new[] { (128f, 0f), (128f, 26f), (96f, 52f), (70f, 60f) }, on ? 6 : 8, _ => Hazard);
            var p = new[] { (72f, 58f), (66f, 112f), (36f, 146f), (0f, 156f) };
            TowerKit.Lathe(m, 0, at, Y, X, Z, on ? new[] { p[0], p[1], (0f, 140f) } : p, on ? 6 : 8, _ => new Finish(4 * 16 + 1, 0.7f));
            if (!on) continue;
            var b = 1 + k % 4;
            Glow(m, b, at, Y, X, Z, p.Select(q => (q.Item1 * 1.18f, 50 + (q.Item2 - 50) * 1.12f)).ToArray(), 8, j => j == 2 ? LampWhite : j == 1 ? 244 : LampAmber);
            // (its light on the ground round it)
            var ring = new[] { 132f, 236f }.Select(r => Enumerable.Range(0, 8).Select(i => { var (si, co) = MathF.SinCos(i * MathF.Tau / 8); return m.P(b, at + V(co * r, 9, si * r)); }).ToArray()).ToArray();
            for (var i = 0; i < 8; i++) m.Out(new[] { ring[0][i], ring[0][(i + 1) % 8], ring[1][(i + 1) % 8], ring[1][i] }, 9 * 16 + 10, at - Y * 1000, unlit: true);
        }
        return m.ToBody(header);
    }

    // ---- D, E: a scanner on a roof: a pedestal with its gear housing, over it a wide curved reflector with its feed on an arm (one bone,
    // turning), a lamp on top
    public const float ScannerScale = 0.8f;
    private static Body Scanner(byte[] header, bool on)
    {
        var m = Mesh("the scanner", -1, 0);
        m.Pivot(1, m.P(0, V(0, 620, 0)));
        TowerKit.Lathe(m, 0, Vector3.Zero, Y, X, Z, new[] { (430f, 0f), (430f, 50f), (380f, 90f), (210f, 110f), (170f, 430f), (250f, 450f), (250f, 560f), (170f, 590f) }, 12, k => k is 5 or 6 ? Hazard : k < 3 ? SteelDark : White);
        for (var k = 0; k < 6; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 6 + 0.26f); TowerKit.Lathe(m, 0, V(c * 330, 84, s * 330), Y, X, Z, new[] { (34f, 0f), (34f, 26f), (0f, 30f) }, 6, _ => Steel); }
        TowerKit.Lathe(m, 1, V(0, 585, 0), Y, X, Z, new[] { (190f, 0f), (190f, 60f), (120f, 80f), (90f, 210f), (0f, 220f) }, 10, _ => Steel);
        // the reflector: a slice of a dish, 7 across and 3 up, hollow to the front, ribs behind it
        const int Nu = 8, Nv = 3; const float W = 1000, H = 330;
        Vector3 D(float a, float b, float back = 0) { var (sx, sy) = (a * 2 - 1, b * 2 - 1); return V(sx * W * (1 - 0.14f * sy * sy), 1130 + sy * H * (1 - 0.35f * sx * sx * sx * sx), -150 + 420 * sx * sx * 0.75f + 90 * sy * sy - back); }
        for (var i = 0; i < Nu; i++)
            for (var j = 0; j < Nv; j++)
            {
                float a0 = i / (float)Nu, a1 = (i + 1) / (float)Nu, b0 = j / (float)Nv, b1 = (j + 1) / (float)Nv;
                Vector3 p = D(a0, b0), q = D(a1, b0), r = D(a1, b1), s = D(a0, b1); var n = Vector3.Normalize(Vector3.Cross(q - p, s - p)); if (n.Z < 0) n = -n;
                TowerKit.Face(m, 1, White, n, p, q, r, s);
                TowerKit.Face(m, 1, new Finish(3 * 16 + 4, 0.8f), -n, D(a0, b0, 26), D(a1, b0, 26), D(a1, b1, 26), D(a0, b1, 26));
            }
        // (a rolled rim round it, orange)
        var rim = Enumerable.Range(0, Nu + 1).Select(i => D(i / (float)Nu, 1, 13)).Concat(Enumerable.Range(0, Nu + 1).Select(i => D(1 - i / (float)Nu, 0, 13))).ToArray();
        for (var i = 0; i < rim.Length; i++) TowerKit.Rod(m, 1, rim[i], rim[(i + 1) % rim.Length], 24, Orange, 5);
        foreach (var a in new[] { 0.3f, 0.7f }) TowerKit.Rod(m, 1, V((a - 0.5f) * 300, 760, -60), D(a, 0.35f, 30), 26, Steel, 6);
        // the feed: an arm out from under it, a horn looking back into it
        Pipe(m, 1, 22, Steel, V(0, 740, 0), V(0, 800, 380), V(0, 980, 640)); TowerKit.Lathe(m, 1, V(0, 1010, 660), Vector3.Normalize(V(0, 0.25f, -1)), X, Vector3.Normalize(V(0, 1, 0.25f)), new[] { (40f, -60f), (44f, 0f), (96f, 110f), (80f, 100f), (30f, 20f), (0f, 18f) }, 8, _ => Red);
        Lamp(m, 1, V(0, 1480, -60), Y, 52, on ? LampRed : -1); TowerKit.Rod(m, 1, V(0, 1300, -110), V(0, 1480, -60), 18, Steel, 5);
        // (the triangle door's roof has the race's road over it: the plan's metre and a half of them and room to turn)
        m.ScaleAll(ScannerScale);
        return m.ToBody(header);
    }

    // ---- G: the signal mast: three legs of tube braced to a point, a yard with two baskets of lamps, a red lamp at the head; and a horn on a
    // post, one in each scene, that the station's voice comes from
    private static Body Mast(byte[] header, bool lit)
    {
        var m = Mesh("the signal mast");
        const float Top = 3300, R0 = 420, R1 = 90;
        Vector3 L(int k, float y) { var (s, c) = MathF.SinCos(k * MathF.Tau / 3 + 0.4f); var r = R0 + (R1 - R0) * y / Top; return V(c * r, y, s * r); }
        for (var k = 0; k < 3; k++)
        {
            TowerKit.Rod(m, 0, L(k, 0), L(k, Top), 32, k == 0 ? Steel : Steel, 6);
            TowerKit.Lathe(m, 0, L(k, 0) - Y * 10, Y, X, Z, new[] { (110f, 0f), (110f, 50f), (60f, 80f), (0f, 84f) }, 8, _ => SteelDark);
            var ys = new[] { 120f, 760, 1340, 1860, 2320, 2720, 3060 };
            for (var i = 0; i + 1 < ys.Length; i++) { TowerKit.Rod(m, 0, L(k, ys[i]), L((k + 1) % 3, ys[i + 1]), 16, SteelDark, 4); TowerKit.Rod(m, 0, L(k, ys[i + 1]), L((k + 1) % 3, ys[i + 1]), 18, Hazard, 5); }
        }
        TowerKit.Lathe(m, 0, V(0, Top - 40, 0), Y, X, Z, new[] { (0f, 0f), (150f, 0f), (150f, 46f), (90f, 60f), (60f, 200f), (0f, 204f) }, 10, _ => Hazard);
        Lamp(m, 0, V(0, Top + 160, 0), Y, 96, lit ? LampRed : -1);
        // the yard, its ends each a lamp in a shade looking down the path
        ModelKit.Beam(m, V(-760, 2560, 0), V(760, 2560, 0), Z, 60, 80, 14, Hazard, HazardDark);
        foreach (var s in new[] { -1f, 1f })
        {
            TowerKit.Rod(m, 0, V(s * 80, 2900, 0), V(s * 640, 2600, 0), 14, Steel, 5);
            TowerKit.Lathe(m, 0, V(s * 640, 2400, -90), Z, X, Y, new[] { (0f, 0f), (110f, 10f), (150f, 90f), (170f, 230f), (150f, 224f), (120f, 100f), (0f, 96f) }, 10, k => k > 3 ? Inside : SteelDark);
            TowerKit.Disc(m, 0, V(s * 640, 2400, 60), Z, X, 118, 10, Black, lit ? (s < 0 ? LampGreen : LampAmber) : LampOut); TowerKit.Rod(m, 0, V(s * 640, 2540, 0), V(s * 640, 2460, 0), 20, Steel, 5);
        }
        return m.ToBody(header);
    }
    private static Body Horns(byte[] header)
    {
        var m = Mesh("the station's horns");
        TowerKit.Lathe(m, 0, Vector3.Zero, Y, X, Z, new[] { (190f, 0f), (190f, 40f), (120f, 90f), (62f, 100f), (62f, 1700f), (50f, 1710f), (50f, 2140f), (84f, 2160f), (84f, 2230f), (0f, 2260f) }, 10, k => k is 3 ? White : k is 2 or 7 or 8 ? Hazard : SteelDark);
        // (two bells, back to back a little off the straight, each with its driver and its throat)
        foreach (var (deg, y) in new[] { (28f, 2020f), (-150f, 1880f) })
        {
            var a = deg * MathF.PI / 180; var axis = Vector3.Normalize(V(MathF.Sin(a), -0.12f, MathF.Cos(a))); var u = Vector3.Normalize(Vector3.Cross(Y, axis)); var v = Vector3.Cross(axis, u); var c = V(0, y, 0) + axis * 60;
            TowerKit.Lathe(m, 0, c, axis, u, v, new[] { (0f, -40f), (76f, -36f), (76f, 60f), (52f, 74f), (60f, 160f), (110f, 290f), (220f, 400f), (232f, 396f), (214f, 384f), (104f, 280f), (40f, 150f), (0f, 146f) }, 12, k => k >= 8 ? Inside : k < 3 ? SteelDark : k is 6 or 7 ? Red : White);
            TowerKit.Orb(m, 0, c + axis * 250, 44, Steel, 8, 4);
        }
        // a junction box, its cable down the post
        TowerKit.BevelBox(m, 0, V(0, 1240, 86), V(170, 230, 90), 18, Hazard); Pipe(m, 0, 11, Black, V(40, 1130, 84), V(50, 1000, 90), V(66, 120, 40), V(150, 30, 90));
        return m.ToBody(header);
    }

    // ---- 7: the surveyor's tripod, its instrument's eyepiece where he stoops to it: 470 before its middle he stands, the eyepiece at
    // (0, 1130, -170) from it, the glass looking +z
    public const float SightFrom = 470;
    private static Body TripodBody(byte[] header)
    {
        var m = Mesh("the surveyor's tripod");
        for (var k = 0; k < 3; k++)
        {
            var (s, c) = MathF.SinCos(k * MathF.Tau / 3 + MathF.PI / 2); Vector3 At(float t, float side) => Vector3.Lerp(V(c * 80, 930, s * 80), V(c * 400, 20, s * 400), t) + V(-s, 0, c) * side;
            foreach (var d in new[] { -1f, 1f }) TowerKit.Rod(m, 0, At(0, d * 38), At(0.62f, d * 26), 17, ApronSuit.Wood, 6);
            TowerKit.Rod(m, 0, At(0.45f, 0), At(1, 0), 20, Hazard, 6); TowerKit.Rod(m, 0, At(0.55f, -44), At(0.55f, 44), 15, SteelDark, 6);
            TowerKit.Lathe(m, 0, At(1, 0) - Y * 20, Y, X, Z, new[] { (6f, 0f), (30f, 34f), (0f, 60f) }, 6, _ => SteelDark);
        }
        TowerKit.Lathe(m, 0, V(0, 915, 0), Y, X, Z, new[] { (0f, 0f), (130f, 0f), (130f, 34f), (96f, 50f), (96f, 74f), (0f, 76f) }, 12, _ => Hazard);
        // the instrument: a yoke, a drum between its arms, the telescope through it, an eyepiece bent up to him
        foreach (var s in new[] { -1f, 1f }) { ModelKit.Beam(m, V(s * 96, 985, 0), V(s * 96, 1190, 0), Z, 80, 34, 8, White); TowerKit.Lathe(m, 0, V(s * 112, 1130, 0), X * s, Y, Z, new[] { (44f, 0f), (44f, 22f), (26f, 30f), (0f, 32f) }, 8, _ => SteelDark); }
        TowerKit.Lathe(m, 0, V(-78, 1130, 0), X, Y, Z, new[] { (0f, 0f), (74f, 0f), (74f, 156f), (0f, 156f) }, 12, _ => Teal);
        TowerKit.Lathe(m, 0, V(0, 1130, -170), Z, X, Y, new[] { (0f, 0f), (30f, 0f), (36f, 30f), (28f, 40f), (28f, 90f), (44f, 100f), (44f, 280f), (62f, 300f), (62f, 380f), (50f, 376f), (0f, 340f) }, 10, k => k >= 9 ? Glass : k is 0 or 1 or 2 ? Black : k > 5 ? SteelDark : Steel);
        TowerKit.Rod(m, 0, V(0, 1210, -40), V(0, 1250, 60), 16, Red, 6);
        return m.ToBody(header);
    }

    // ---- 8: the guard's spare rover (the race's, nobody in it) up on two trestle jacks, the wheel towards the mechanic off -- its nuts where his
    // spanner goes -- leaning on it, a toolbox open beside
    public const float RoverUp = 295;
    // (where he stands, from the rover's middle, looking -x at the bare hub)
    public static readonly Vector3 MechanicAt = new(930, 0, 390);
    private static Body Rover(byte[] header, byte[] suit, byte[] racer)
    {
        var car = RaceTrackCharacterCars.WithoutDriver(RaceTrackCharacterCars.CopyOf(RaceTrackCharacterCars.Spaceman.Build(Body.Read(suit, 2), Body.Read(racer, 2))));
        var m = Mesh("the rover on its jacks");
        var w = car.World();
        // (the wheel towards him: the bone whose points stand round (470, 175, 390))
        bool Off(int i) => w[i].X > 380 && MathF.Abs(w[i].Z - 390) < 200 && w[i].Y < 380;
        var hs = new int[w.Length];
        for (var i = 0; i < w.Length; i++) { m.Light = car.LightScale is { } ls ? ls[i] : 1; hs[i] = m.P(0, w[i] + Y * RoverUp); }
        m.Light = 1;
        foreach (var f in car.Faces.Where(f => !f.Points.All(Off))) m.Raw(f.Points.Select(i => hs[i]).ToArray(), f.Colour & 0xFF, f.Material);
        foreach (var l in car.Lines.Where(l => !(Off(l.A) && Off(l.B)))) m.Line(hs[l.A], hs[l.B], l.Colour);
        foreach (var s in car.Spheres.Where(s => !Off(s.Point))) m.Sphere(hs[s.Point], s.Radius, s.Colour);
        // the bare hub: a drum with five studs, three nuts on
        var hub = V(395, 175 + RoverUp, 390);
        TowerKit.Lathe(m, 0, hub, X, Y, Z, new[] { (108f, 0f), (108f, 30f), (84f, 38f), (40f, 40f), (40f, 64f), (0f, 70f) }, 12, k => k == 1 ? new Finish(1 * 16 + 5, 0.8f) : Steel);
        for (var k = 0; k < 5; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 5); var at = hub + V(36, s * 62, c * 62); TowerKit.Rod(m, 0, at, at + X * 40, 9, SteelDark, 5); if (k < 3) TowerKit.Lathe(m, 0, at + X * 4, X, Y, Z, new[] { (19f, 0f), (19f, 20f), (0f, 22f) }, 6, _ => Yellow); }
        // the wheel, leaned on the rover's flank behind the hub
        Leaning(m, V(560, 172, -70));
        // the jacks: under its middle at each end, a screw between splayed legs, a cradle
        foreach (var z in new[] { 210f, -250f })
        {
            foreach (var sx in new[] { -1f, 1f }) { foreach (var sz in new[] { -1f, 1f }) TowerKit.Rod(m, 0, V(sx * 210, 12, z + sz * 120), V(sx * 60, 250, z), 26, Red, 6); TowerKit.Rod(m, 0, V(sx * 170, 70, z - 96), V(sx * 170, 70, z + 96), 14, Red, 5); }
            TowerKit.Lathe(m, 0, V(0, 225, z), Y, X, Z, new[] { (76f, 0f), (76f, 50f), (30f, 56f), (30f, 150f), (96f, 160f), (110f, 196f), (0f, 200f) }, 10, k => k is 0 or 1 ? Red : Steel);
            TowerKit.Rod(m, 0, V(76, 250, z), V(330, 215, z + 60), 14, Steel, 5);
        }
        // the toolbox, its lid back, tools in it
        var box = V(760, 0, 860);
        TowerKit.BevelBox(m, 0, box + Y * 90, V(420, 180, 210), 22, Red); TowerKit.Face(m, 0, Inside, Y, box + V(-180, 183, -80), box + V(180, 183, -80), box + V(180, 183, 80), box + V(-180, 183, 80));
        ModelKit.Beam(m, box + V(-205, 200, 118), box + V(-205, 330, 205), X, 24, 20, 4, Red); ModelKit.Beam(m, box + V(-210, 262, 160), box + V(210, 262, 160), Vector3.Normalize(V(0, 1, 0.65f)), 170, 22, 6, Red);
        foreach (var (x, zz, len, f) in new[] { (-120f, -30f, 240f, Steel), (-40f, 30f, 200f, Yellow), (50f, -40f, 260f, Steel) }) TowerKit.Rod(m, 0, box + V(x, 195, zz), box + V(x + len * 0.8f, 205, zz + 20), 13, f, 6);
        return m.ToBody(header);
    }
    private static void Leaning(CarMesh m, Vector3 c)
    {
        var from = m.Count; Wheel(m, 0, Vector3.Zero, 175, 125, Yellow);
        var (s, k) = MathF.SinCos(0.32f);
        m.MoveFrom(from, p => c + V(p.X * k - p.Y * s, p.X * s + p.Y * k, p.Z));
    }

    // ---- 13: the lights electrician's slab beside the marshal's: the same block of the island's grey on its pillar, chamfered, a hazard edge
    public const int SlabThick = 120;
    private static Body SlabBody(byte[] header)
    {
        // (its top is its origin: he stands on it)
        var m = Mesh("the electrician's slab");
        TowerKit.BevelBox(m, 0, V(0, -SlabThick / 2f, 0), V(1024, SlabThick, 1024), 26, new Finish(3 * 16 + 6, 0.8f), bottom: true);
        foreach (var (n, u) in new[] { (Z, X), (-Z, -X), (X, -Z), (-X, Z) }) Stripes(m, 0, n * 513 - u * 480 - Y * 92, u, Y, n, 960, 52, 14);
        HotelKit.HardBox(m, V(0, -SlabThick - 2300, 0), V(360, 4600, 360), new Finish(3 * 16 + 5, 0.8f));
        foreach (var s in new[] { -1f, 1f }) { ModelKit.Beam(m, V(s * 180, -SlabThick - 420, 0), V(s * 440, -SlabThick - 10, 0), Z, 90, 70, 12, SteelDark); ModelKit.Beam(m, V(0, -SlabThick - 420, s * 180), V(0, -SlabThick - 10, s * 440), X, 90, 70, 12, SteelDark); }
        // a rail at the back, his box of bulbs under it
        foreach (var x in new[] { -440f, 440f }) TowerKit.Rod(m, 0, V(x, 0, 440), V(x, 640, 440), 20, Hazard, 6);
        TowerKit.Rod(m, 0, V(-440, 640, 440), V(440, 640, 440), 24, Hazard, 6); TowerKit.Rod(m, 0, V(-440, 330, 440), V(440, 330, 440), 15, Steel, 6);
        TowerKit.BevelBox(m, 0, V(300, 80, 300), V(260, 160, 200), 20, Orange); foreach (var x in new[] { 220f, 300f, 380f }) TowerKit.Orb(m, 0, V(x, 176, 300), 36, new Finish(3 * 16 + 9, 0.7f), 7, 4);
        return m.ToBody(header);
    }

    // ---- the saucer overhead, on its way up to orbit or down: the game's saucer, its legs away, a ring of lights under its rim (two looks,
    // swapped: they run round), its engine's glow behind
    public const float ShuttleScale = 1.15f;
    private static readonly int[] ShuttleLegs = Enumerable.Range(3, 12).ToArray();
    private static Body Shuttle(byte[] header, byte[] saucer, bool odd)
    {
        var body = Body.Read(saucer, 2); var w = body.World(); var m = Mesh("the saucer overhead");
        bool Leg(int i) { var b = body.Bones.FindIndex(x => i >= x.Start && i < x.Start + x.Count); return ShuttleLegs.Contains(b); }
        Vector3 At(Vector3 p) => (p - Y * 1200) * ShuttleScale;
        var hs = new int[w.Length];
        for (var i = 0; i < w.Length; i++) if (!Leg(i)) { m.Light = body.LightScale is { } ls ? ls[i] : 1; hs[i] = m.P(0, At(w[i])); }
        m.Light = 1;
        foreach (var f in body.Faces.Where(f => !f.Points.Any(Leg))) m.Raw(f.Points.Select(i => hs[i]).ToArray(), f.Colour & 0xFF, f.Material == 0 ? 0 : -1);
        for (var k = 0; k < 10; k++)
        {
            var (s, c) = MathF.SinCos((k + 0.5f) * MathF.Tau / 10); var axis = Vector3.Normalize(V(s, -0.35f, c)); var u = V(c, 0, -s); var lit = (k % 2 == 0) == odd;
            Glow(m, 0, At(V(s * 1710, 1040, c * 1710)), axis, u, Vector3.Cross(axis, u), new[] { (110f, 0f), (84f, 70f), (0f, 104f) }, 7, _ => lit ? LampWhite : 4 * 16 + 3);
        }
        // (the engine's glow: a long flame of three colours, longer in one look than in the other)
        var tail = At(V(0, 1200, -1960)); var len = odd ? 900f : 700f;
        foreach (var (r, l, colour) in new[] { (210f, len, 241), (140f, len * 0.7f, 243), (80f, len * 0.42f, LampWhite) })
            for (var i = 0; i < 8; i++) { var (s0, c0) = MathF.SinCos(i * MathF.Tau / 8); var (s1, c1) = MathF.SinCos((i + 1) * MathF.Tau / 8); TowerKit.Unlit(m, 0, colour, V(s0 + s1, c0 + c1, 0), tail + V(s0 * r, c0 * r, -r * 0.1f), tail + V(s1 * r, c1 * r, -r * 0.1f), tail - Z * l); }
        return m.ToBody(header);
    }

    // ---- all of them
    private static CharacterAnim StillMove() => Moves(Still, "still", 0, (1000, Array.Empty<(int, Vector3)>()));
    public static IEnumerable<(int Generic, string Name, Body Body, List<CharacterAnim> Anims)> Everything(string game)
    {
        var bodies = HqrArchive.Open(Path.Combine(game, "BODY.HQR"));
        byte[] saucer = bodies.Read(71), suit = bodies.Read(255), racer = bodies.Read(RaceTrackBaldinoCar.RacerBody), header = Body.Read(suit, 2).Header;
        var none = new List<CharacterAnim> { StillMove() };
        List<CharacterAnim> lane = ChuteMoves(), forks = LifterMoves(), cart = CartMoves();
        var dish = Moves(DishTurn, "turns", 0, Enumerable.Range(1, 4).Select(k => (1700, new[] { (0, V(0, Wrap(k * 90), 0)) })).ToArray());
        var hose = Moves(HoseRun, "the pump's beat runs down it", 0, (170, new[] { (1, V(0, 26, 0)), (1, V(0, 0, 0)), (1, V(0, 4, 0)) }), (170, new[] { (1, V(6, 4, 0)), (1, V(0, 28, 8)), (1, V(0, 0, 0)) }), (170, new[] { (1, V(0, 0, 0)), (1, V(0, 4, 0)), (1, V(0, 30, -8)) }), (420, new[] { (1, V(0, 0, 0)), (1, V(0, 0, 0)), (1, V(0, 0, 0)) }));
        yield return (LighterDark, "the cargo lighter", Lighter(header, saucer, false), none);
        yield return (LighterLit, "the cargo lighter, its lamps lit", Lighter(header, saucer, true), none);
        yield return (ChuteCrate, "a crate on the lane", Chute(header), lane);
        yield return (StackBase, "the crate stack", Stack(header), none);
        for (var k = 1; k <= 4; k++) yield return (StackLeft + k - 1, $"the stack's left, {k} up", StackPart(header, false, k), none);
        for (var k = 1; k <= 4; k++) yield return (StackRight + k - 1, $"the stack's right, {k} up", StackPart(header, true, k), none);
        yield return (LifterDead, "the lifter, dead", Lifter(header, false, false), forks);
        yield return (LifterEmpty, "the lifter", Lifter(header, true, false), forks);
        yield return (LifterLoaded, "the lifter with a crate", Lifter(header, true, true), forks);
        yield return (Bowser, "the bowser", Tank(header), none);
        yield return (PumpDead, "the bowser's pump, dead", Pump(header, false), none);
        yield return (PumpOn, "the bowser's pump, pumping", Pump(header, true), none);
        yield return (Hose, "the hose", HoseBody(header), new() { hose });
        yield return (DrumsFull, "four drums", Drums(header, 4), none);
        yield return (DrumsShort, "a drum short", Drums(header, 3), none);
        yield return (CartDead, "the cart, dead", Cart(header, false, false), cart);
        yield return (CartOn, "the cart", Cart(header, true, false), cart);
        yield return (CartFlags, "the cart with the marshal's flags", Cart(header, true, true), cart);
        yield return (BarrowParked, "the barrow, set down", Barrow(header), none);
        // (one of the four up, the next coming)
        (int, Vector3)[] Lit(int up) => Enumerable.Range(0, 4).Select(b => (1, V(0, b == up ? 0 : -190, 0))).ToArray();
        var chase = Moves(Chase, "round and round", 0, Enumerable.Range(0, 4).SelectMany(k => new[] { (60, Lit(k)), (330, Lit(k)) }).ToArray());
        yield return (PadLightsOff, "the pad's lights, out", PadLights(header, false), new() { StillMove(), chase });
        yield return (PadLightsOn, "the pad's lights, alight", PadLights(header, true), new() { StillMove(), chase });
        yield return (ScannerOff, "the scanner, still", Scanner(header, false), new() { StillMove(), dish });
        yield return (ScannerOn, "the scanner", Scanner(header, true), new() { StillMove(), dish });
        yield return (MastOff, "the signal mast, dark", Mast(header, false), none);
        yield return (MastOn, "the signal mast, lit", Mast(header, true), none);
        yield return (HornPost, "the station's horns", Horns(header), none);
        yield return (Tripod, "the tripod", TripodBody(header), none);
        yield return (RoverOnJacks, "the rover on its jacks", Rover(header, suit, racer), none);
        yield return (Slab, "the electrician's slab", SlabBody(header), none);
        yield return (ShuttleA, "the saucer overhead", Shuttle(header, saucer, false), none);
        yield return (ShuttleB, "the saucer overhead, its other lights", Shuttle(header, saucer, true), none);
        yield return (LooseCrate, "a crate", Loose(header), none);
        yield return (GalleryLegs, "the Gallery's legs", GalleryLegsBody(header), none);
        yield return (GalleryRoom, "the Gallery's room", GalleryRoomBody(header), none);
        yield return (GalleryInside, "the Gallery's seats", GalleryInsideBody(header), none);
        yield return (GalleryGlass, "the Gallery's glass", GalleryGlassBody(header), none);
        yield return (GalleryDark, "the Gallery's lamps, out", GalleryLamps(header, false), none);
        yield return (GalleryLit, "the Gallery's lamps, lit", GalleryLamps(header, true), none);
    }
}

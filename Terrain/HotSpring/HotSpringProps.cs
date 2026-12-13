using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.HotSpring;

// The hot spring's own bodies (HotSpringRoom places them), on an entity of their own (CitadelProps.InstallOwn). Each stands on the floor
// at its origin, its front towards +z; a wall piece's back on z 0. Modelled with faces of their own corners where they are hard and
// shared corners where they are round (HotelKit), so the game's light shows their edges and their curves:
//   - CaveMouth: the way in -- two leaning timber posts and a lintel across the gap in the rock (up the bridge's far bank), a split curtain hung under it,
//     rust red with a flame in gold on each half, a rope of knots over it;
//   - Bench: a bench cut from one block of basalt, its seat worn hollow, on two rough feet, a folded towel on one end;
//   - TowelRack: a timber rail on two turned posts, three towels over it (white, rust, blue-green), hanging in folds;
//   - Stool: a three-legged stool with a stack of folded towels and a wash-bowl beside it;
//   - Bucket: a cooper's bucket of staves and two hoops, water in it, its ladle across the rim;
//   - Lantern: a stone lantern -- a foot, a shaft, a firebox with four windows glowing with lava, a wide cap and a knob;
//   - SaunaBench: the sauna's corner against the north wall -- a panelled back of upright boards, two tiers of slatted bench before it,
//     a headrest, a towel left on the top tier;
//   - SaunaStove: an iron stove on four legs, its basket heaped with hot stones (glowing where they touch), its flue up; a bucket by it;
//   - SaunaScreen: a slatted timber screen, the sauna's side towards the pools;
//   - PoolSteps: three stone steps down into the hottest pool's water, at its edge, their foot at the water's surface (walked over: down
//     them he goes into the water, and swimming at them, as at any edge, the engine puts him out on the floor);
//   - Stalagmites (two): clusters of basalt spikes, the tallest lit from inside its cracks;
//   - Marker: the best time's mark on the gauge, a gold pointer on a ring;
//   - Sign: the signpost outside, by the island's door -- a board on a post, a bowl with three wisps of steam painted on it;
//   - Gauge .. Gauge + Notches: the spirit's gauge, one body a notch -- a stone column with a glass tube up its front, notched every
//     GaugeNotch from GaugeFoot, the red in the tube up to the body's notch, a bulb of it at the foot, a flame finial on top.
internal static class HotSpringProps
{
    private const string What = "Volcano Island's hot spring";
    public const int CaveMouth = 1, Bench = 2, TowelRack = 3, Stool = 4, Bucket = 5, Lantern = 6, SaunaBench = 7, SaunaStove = 8, SaunaScreen = 9, PoolSteps = 10,
        StalagmitesA = 11, StalagmitesB = 12, Marker = 13, Sign = 14, Gauge = 20;
    public const int GaugeFoot = 330, GaugeNotch = 90;
    private const int BodyMax = 1900;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a finish's light runs its colour up to light x 9 steps of its ramp: its colour's place + that stays within the ramp's 16)
    private static readonly Finish Stone = new(13 * 16 + 4, 0.9f), StoneDark = new(13 * 16 + 2, 0.8f), StonePale = new(14 * 16 + 5, 0.9f),
        Wood = new(1 * 16 + 6, 0.9f), WoodDark = new(1 * 16 + 3, 0.8f), Pale = new(6 * 16 + 5, 0.9f), PaleDark = new(6 * 16 + 3, 0.9f),
        White = new(3 * 16 + 9, 0.6f), Rust = new(4 * 16 + 5, 0.9f), Teal = new(10 * 16 + 6, 0.9f), Iron = new(3 * 16 + 2, 0.6f),
        Gold = new(6 * 16 + 6, 0.9f), Rope = new(1 * 16 + 8, 0.7f), Water = new(10 * 16 + 9, 0.6f), Red = new(4 * 16 + 7, 0.8f), Glass = new(11 * 16 + 8, 0.7f);
    private const int Glow = 15 * 16 + 3, GlowHot = 15 * 16 + 5, GlowDeep = 5 * 16 + 8;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (CaveMouth, "the hot spring's cave mouth and its curtain", BuildCaveMouth),
            (Bench, "the hot spring's basalt bench", BuildBench),
            (TowelRack, "the hot spring's towel rail", BuildTowelRack),
            (Stool, "the hot spring's stool of towels", BuildStool),
            (Bucket, "the hot spring's bucket and ladle", BuildBucket),
            (Lantern, "the hot spring's stone lantern", BuildLantern),
            (SaunaBench, "the sauna's benches", BuildSaunaBench),
            (SaunaStove, "the sauna's stove of hot stones", BuildSaunaStove),
            (SaunaScreen, "the sauna's slatted screen", BuildSaunaScreen),
            (PoolSteps, "the hottest pool's steps", BuildPoolSteps),
            (StalagmitesA, "the hot spring's stalagmites", h => BuildStalagmites(h, 1)),
            (StalagmitesB, "the hot spring's stalagmites, a low cluster", h => BuildStalagmites(h, 2)),
            (Marker, "the gauge's best mark", BuildMarker),
            (Sign, "the hot spring's signpost", BuildSign),
        }.Concat(Enumerable.Range(0, HotSpringRoom.Notches + 1).Select(n => (Gauge + n, $"the fire spirit's gauge at notch {n}", (Func<byte[], Body>)(h => BuildGauge(h, n)))))
            .Select(b => (b.Item1, b.Item2, (Func<byte[], Body>)(h => { try { return b.Item3(h); } catch (Exception e) { throw new System.IO.InvalidDataException($"{b.Item2}: {e.Message}"); } })));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in (the engine never turns a box with its actor: square ones for what is placed turned)
    public static short[]? Box(int generic) => generic switch
    {
        CaveMouth => new short[] { -900, 0, -200, -700, 1900, 0 },      // (its west post; the gap between the posts is the way through)
        Bench => new short[] { -520, 0, -520, 520, 430, 520 },
        TowelRack => new short[] { -620, 0, -150, 620, 1050, 150 },
        Stool => new short[] { -260, 0, -260, 260, 620, 260 },
        Bucket => new short[] { -200, 0, -200, 200, 380, 200 },
        Lantern => new short[] { -190, 0, -190, 190, 1250, 190 },
        SaunaBench => new short[] { -1900, 0, 0, 1900, 900, 760 },
        SaunaStove => new short[] { -330, 0, -330, 330, 900, 330 },
        SaunaScreen => new short[] { -150, 0, -720, 150, 1500, 720 },      // (as it is placed, turned a quarter: along z)
        PoolSteps => new short[] { -900, 0, -200, 900, 60, 200 },
        StalagmitesA => new short[] { -330, 0, -330, 330, 1300, 330 },
        StalagmitesB => new short[] { -300, 0, -300, 300, 700, 300 },
        Marker => new short[] { -40, 0, -40, 40, 40, 40 },
        Sign => new short[] { -130, 0, -130, 130, 1500, 130 },
        >= Gauge and <= Gauge + 20 => new short[] { -170, 0, -170, 170, 1500, 170 },
        _ => null,
    };

    // a level disc facing up, a fan of triangles about its middle (a polygon has three corners or four); lit, or its colour as it is
    internal static void Disc(CarMesh m, Vector3 c, float rx, float rz, int n, Finish? f, int unlit = 0)
    {
        for (var k = 0; k < n; k++)
        {
            Vector3 p0 = c + V(rx * MathF.Cos(k * MathF.Tau / n), 0, rz * MathF.Sin(k * MathF.Tau / n)), p1 = c + V(rx * MathF.Cos((k + 1) * MathF.Tau / n), 0, rz * MathF.Sin((k + 1) * MathF.Tau / n));
            if (f is { } finish) HotelKit.Face(m, finish, Y, c, p1, p0); else HotelKit.Unlit(m, unlit, Y, c, p1, p0);
        }
    }

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = BodyMax };

    // a towel folded flat: a soft slab, a stripe near each end
    private static void Folded(CarMesh m, Vector3 c, float w, float d, float h, Finish f)
    {
        HotelKit.Cushion(m, c, V(w / 2, h / 2, d / 2), 5, f, 8, 4);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Face(m, f with { Colour = f.Colour - 3 }, Y, c + V(s * w * 0.36f - 14, h / 2 + 3, -d / 2 + 8), c + V(s * w * 0.36f + 14, h / 2 + 3, -d / 2 + 8),
                c + V(s * w * 0.36f + 14, h / 2 + 3, d / 2 - 8), c + V(s * w * 0.36f - 14, h / 2 + 3, d / 2 - 8));
    }

    // ---- the cave mouth: 1,536 across between the rock (x -768..768), its back on z 0
    private static Body BuildCaveMouth(byte[] header)
    {
        var m = Mesh("the hot spring's cave mouth");
        foreach (var s in new[] { -1f, 1f })
        {
            // a post, leaning in a little, eight-sided, a stone shoe at its foot
            HotelKit.Lathe(m, V(s * 800, 0, -60), Vector3.Normalize(V(-s * 0.05f, 1, 0)), X, Z, new (float, float)[] { (95, 0), (95, 1700), (80, 1780), (0, 1780) }, 8, _ => Wood);
            HotelKit.BevelBox(m, V(s * 800, 70, -60), V(300, 140, 300), 40, Stone, StonePale);
            // (a brace from the post up to the lintel)
            HotelKit.Rod(m, V(s * 760, 1250, -60), V(s * 540, 1640, -60), 42, WoodDark, 6);
        }
        // the lintel, its ends past the posts and cut on the slant; a second beam over it
        HotelKit.BevelBox(m, V(0, 1730, -60), V(2100, 170, 220), 40, Wood, WoodDark);
        HotelKit.BevelBox(m, V(0, 1900, -60), V(1750, 110, 170), 30, WoodDark, Wood);
        // the rope of knots along the lintel's face
        for (var k = -5; k <= 5; k++) HotelKit.Orb(m, V(k * 150, 1730 + (k % 2 == 0 ? -10 : 10), 62), 38, Rope, 6, 3);
        // the curtain: two halves, a gap between, each hung in soft folds to a little over head height from the floor
        foreach (var s in new[] { -1f, 1f })
        {
            var a = V(s < 0 ? -690 : 40, 1640, 10); var b = V(s < 0 ? -40 : 690, 1640, 10);
            HotelKit.Drape(m, a, b, 760, 5, 34, Z, Rust, null, 0, 4);
            // (the flame on it, in gold: three tongues, flat on the cloth's front)
            var mid = (a + b) / 2 + V(0, -400, 40);
            HotelKit.Face(m, Gold, Z, mid + V(-90, -120, 0), mid + V(90, -120, 0), mid + V(0, 150, 0));
            HotelKit.Face(m, Gold, Z, mid + V(-150, -120, 0), mid + V(-40, -120, 0), mid + V(-120, 60, 0));
            HotelKit.Face(m, Gold, Z, mid + V(40, -120, 0), mid + V(150, -120, 0), mid + V(120, 60, 0));
        }
        // the curtain's pole
        HotelKit.Rod(m, V(-760, 1650, 10), V(760, 1650, 10), 26, WoodDark, 6);
        return m.ToBody(header);
    }

    // ---- a bench of basalt
    private static Body BuildBench(byte[] header)
    {
        var m = Mesh("the hot spring's bench");
        // the seat: a rounded block, hollowed by a darker worn top
        HotelKit.Cushion(m, V(0, 330, 0), V(500, 75, 210), 5, Stone, 12, 5);
        HotelKit.Face(m, StonePale, Y, V(-400, 408, -130), V(400, 408, -130), V(430, 408, 130), V(-430, 408, 130));
        // two feet, rough blocks set a little askew
        HotelKit.BevelBox(m, V(-330, 130, 0), V(190, 260, 330), 45, StoneDark, Stone);
        HotelKit.BevelBox(m, V(330, 130, 10), V(210, 260, 310), 45, StoneDark, Stone);
        // (a low back stone at one end, as a rest)
        HotelKit.Cushion(m, V(-430, 470, -120), V(70, 90, 80), 4, StoneDark, 8, 4);
        Folded(m, V(250, 440, 0), 300, 230, 60, White);
        Folded(m, V(250, 495, 10), 270, 210, 46, Teal);
        return m.ToBody(header);
    }

    // ---- the towel rail
    private static Body BuildTowelRack(byte[] header)
    {
        var m = Mesh("the hot spring's towel rail");
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Post(m, V(s * 560, 0, 0), 1020, 30, 2, WoodDark, 6);
            HotelKit.BevelBox(m, V(s * 560, 25, 0), V(120, 50, 300), 16, Wood, WoodDark);
        }
        HotelKit.Rod(m, V(-590, 930, 0), V(590, 930, 0), 28, Wood, 8);
        HotelKit.Rod(m, V(-560, 420, 0), V(560, 420, 0), 20, WoodDark, 6);
        // three towels over the rail: each a drape down its front and a shorter one down its back, its top round the rail
        var towels = new (float X0, float X1, Finish F, float Front, float Back)[] { (-480, -190, White, 560, 300), (-130, 150, Rust, 470, 380), (210, 490, Teal, 610, 260) };
        foreach (var (x0, x1, f, front, back) in towels)
        {
            HotelKit.Drape(m, V(x0, 950, 34), V(x1, 950, 34), front, 3, 22, Z, f, null, 0, 4);
            HotelKit.Drape(m, V(x1, 950, -34), V(x0, 950, -34), back, 3, 22, -Z, f, null, 0, 4);
            HotelKit.Cushion(m, V((x0 + x1) / 2, 952, 0), V((x1 - x0) / 2, 34, 46), 3, f, 8, 4);
            // (a stripe across its foot)
            HotelKit.Face(m, f with { Colour = f.Colour - 3 }, Z, V(x0 + 6, 950 - front + 60, 62), V(x1 - 6, 950 - front + 60, 62), V(x1 - 6, 950 - front + 100, 62), V(x0 + 6, 950 - front + 100, 62));
        }
        return m.ToBody(header);
    }

    // ---- a stool of towels
    private static Body BuildStool(byte[] header)
    {
        var m = Mesh("the hot spring's stool");
        HotelKit.Turned(m, V(0, 300, 0), new (float, float)[] { (0, 0), (215, 0), (235, 25), (235, 55), (215, 75), (0, 75) }, 10, Pale);
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.5f;
            HotelKit.Rod(m, V(150 * MathF.Cos(a), 310, 150 * MathF.Sin(a)), V(215 * MathF.Cos(a), 0, 215 * MathF.Sin(a)), 30, PaleDark, 6);
        }
        Folded(m, V(-20, 405, 0), 300, 250, 58, White);
        Folded(m, V(-10, 462, 5), 290, 240, 52, Rust);
        Folded(m, V(-20, 516, 0), 280, 235, 50, White);
        // (a sponge and a bar of soap on top)
        HotelKit.Cushion(m, V(40, 566, 20), V(70, 34, 52), 3, Gold, 8, 4);
        HotelKit.BevelBox(m, V(-90, 556, -40), V(90, 30, 60), 10, Teal);
        return m.ToBody(header);
    }

    // a bucket of staves at `at`: its hoops, its water, its bail's ears
    private static void BucketAt(CarMesh m, Vector3 at, float r, float h, bool ladle)
    {
        HotelKit.Lathe(m, at, Y, X, Z, new (float, float)[] { (r * 0.82f, 0), (r, h), (r * 0.9f, h), (r * 0.76f, h * 0.55f) }, 10, k => k % 2 == 0 ? Pale : PaleDark);
        foreach (var t in new[] { 0.22f, 0.78f })
            HotelKit.Lathe(m, at + Y * (h * t - 14), Y, X, Z, new (float, float)[] { (r * (0.82f + 0.18f * t) + 6, 0), (r * (0.82f + 0.18f * t) + 8, 28) }, 10, _ => Iron);
        Disc(m, at + Y * (h * 0.8f), r * 0.88f, r * 0.88f, 8, Water);
        if (!ladle) return;
        // the ladle: its handle across the rim, its cup in the water
        HotelKit.Rod(m, at + V(-r * 1.25f, h + 40, r * 0.2f), at + V(r * 0.3f, h * 0.9f, -r * 0.1f), 14, WoodDark, 5);
        HotelKit.Orb(m, at + V(r * 0.35f, h * 0.86f, -r * 0.12f), r * 0.3f, Pale, 6, 3, 0.7f);
    }
    private static Body BuildBucket(byte[] header)
    {
        var m = Mesh("the hot spring's bucket");
        BucketAt(m, Vector3.Zero, 170, 300, true);
        return m.ToBody(header);
    }

    // ---- a stone lantern, the lava's glow in its firebox
    private static Body BuildLantern(byte[] header)
    {
        var m = Mesh("the hot spring's stone lantern");
        HotelKit.BevelBox(m, V(0, 50, 0), V(360, 100, 360), 36, StoneDark, Stone);
        HotelKit.Turned(m, V(0, 100, 0), new (float, float)[] { (120, 0), (86, 60), (70, 300), (70, 520), (110, 580), (150, 600) }, 8, Stone);
        // the firebox: a block with a window each side, glowing
        HotelKit.BevelBox(m, V(0, 770, 0), V(300, 340, 300), 30, Stone, StonePale);
        foreach (var (n, u) in new[] { (Z, X), (-Z, -X), (X, -Z), (-X, Z) })
        {
            var c = V(0, 770, 0) + n * 152;
            HotelKit.Unlit(m, Glow, n, c - u * 80 - Y * 95, c + u * 80 - Y * 95, c + u * 80 + Y * 70, c - u * 80 + Y * 70);
            HotelKit.Unlit(m, GlowHot, n, c + n * 2 - u * 40 - Y * 95, c + n * 2 + u * 40 - Y * 95, c + n * 2 + Y * 20);
            // (a stone bar across the window)
            HotelKit.Face(m, StoneDark, n, c + n * 4 - u * 80 - Y * 8, c + n * 4 + u * 80 - Y * 8, c + n * 4 + u * 80 + Y * 12, c + n * 4 - u * 80 + Y * 12);
        }
        // the cap: a wide hipped roof, its corners turned up, a knob
        HotelKit.Turned(m, V(0, 940, 0), new (float, float)[] { (270, 0), (285, 30), (150, 150), (60, 190), (48, 230), (74, 262), (60, 300), (0, 318) }, 4, StoneDark, MathF.PI / 4);
        return m.ToBody(header);
    }

    // ---- the sauna's benches: 3,800 across, their back on z 0 (the north wall)
    private static Body BuildSaunaBench(byte[] header)
    {
        var m = Mesh("the sauna's benches");
        // the back: upright boards, every other a shade deeper, a rail along their top and a skirting
        const int Boards = 19;
        for (var k = 0; k < Boards; k++)
        {
            float x0 = -1900 + k * 200, x1 = x0 + 192;
            HotelKit.Face(m, k % 2 == 0 ? Pale : PaleDark, Z, V(x0, 60, 40), V(x1, 60, 40), V(x1, 1750, 40), V(x0, 1750, 40));
        }
        HotelKit.BevelBox(m, V(0, 1790, 40), V(3840, 90, 110), 20, Wood, WoodDark);
        HotelKit.BevelBox(m, V(0, 40, 50), V(3840, 80, 100), 16, Wood, WoodDark);
        // two tiers: the top one against the back, the lower one before it; each of five slats on bearers, a fascia board along its front
        void Tier(float y, float z0, float z1)
        {
            var n = 4;
            for (var k = 0; k < n; k++)
            {
                var z = z0 + (z1 - z0) * (k + 0.5f) / n;
                HotelKit.BevelBox(m, V(0, y, z), V(3760, 44, (z1 - z0) / n - 22), 10, k % 2 == 0 ? Pale : PaleDark, Pale);
            }
            HotelKit.HardBox(m, V(0, y - 70, z1 - 20), V(3760, 110, 40), Wood, WoodDark);
            for (var x = -1750f; x <= 1750; x += 875)
            {
                HotelKit.HardBox(m, V(x, (y - 22) / 2, z1 - 60), V(80, y - 22, 80), WoodDark);
                HotelKit.HardBox(m, V(x, y - 50, (z0 + z1) / 2), V(70, 56, z1 - z0 - 20), WoodDark);
            }
        }
        Tier(820, 60, 400);
        Tier(430, 400, 740);
        // a headrest on the top tier, a towel left lying, a ladle's bucket on the lower
        HotelKit.Cushion(m, V(-1500, 880, 230), V(160, 40, 110), 3, Wood, 8, 4);
        Folded(m, V(900, 872, 230), 420, 240, 50, White);
        HotelKit.Drape(m, V(1020, 848, 402), V(1300, 848, 402), 300, 3, 16, Z, Rust, null, 0, 4);
        HotelKit.Cushion(m, V(1160, 862, 320), V(140, 16, 90), 3, Rust, 8, 3);
        return m.ToBody(header);
    }

    // ---- the sauna's stove
    private static Body BuildSaunaStove(byte[] header)
    {
        var m = Mesh("the sauna's stove");
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
            HotelKit.Rod(m, V(sx * 230, 0, sz * 230), V(sx * 200, 190, sz * 200), 30, Iron, 5);
        // the firebox: an iron drum on its side, a door with a glowing grate on its front
        HotelKit.BevelBox(m, V(0, 400, 0), V(560, 440, 560), 70, Iron, Iron with { Colour = 3 * 16 + 4 });
        HotelKit.Unlit(m, GlowDeep, Z, V(-150, 260, 283), V(150, 260, 283), V(150, 400, 283), V(-150, 400, 283));
        for (var k = 0; k < 5; k++)
            HotelKit.Face(m, Iron, Z, V(-140 + k * 62, 255, 287), V(-116 + k * 62, 255, 287), V(-116 + k * 62, 405, 287), V(-140 + k * 62, 405, 287));
        HotelKit.Unlit(m, GlowHot, Z, V(-150, 300, 285), V(150, 300, 285), V(150, 330, 285), V(-150, 330, 285));
        // the basket of stones on top: an iron rim, the stones heaped in it, a glow between them
        HotelKit.Lathe(m, V(0, 620, 0), Y, X, Z, new (float, float)[] { (300, 0), (320, 20), (320, 110), (300, 120) }, 10, _ => Iron);
        Disc(m, V(0, 700, 0), 280, 280, 8, null, Glow);
        var rng = new Random(77);
        for (var k = 0; k < 11; k++)
        {
            var a = k * 2.4f; var r = k < 7 ? 190 : k < 10 ? 90 : 0;
            HotelKit.Orb(m, V(r * MathF.Cos(a), 730 + (k < 7 ? 0 : k < 10 ? 70 : 130) + rng.Next(20), r * MathF.Sin(a)), 80 + rng.Next(28), k % 3 == 0 ? StoneDark : Stone, 6, 3, 0.75f);
        }
        // the flue, up and away at the back
        HotelKit.Rod(m, V(0, 600, -200), V(0, 1500, -260), 60, Iron, 8);
        HotelKit.Lathe(m, V(0, 1500, -260), Y, X, Z, new (float, float)[] { (90, 0), (90, 40), (0, 90) }, 8, _ => Iron);
        return m.ToBody(header);
    }

    // ---- the sauna's screen: a frame of two posts and two rails, upright slats between, 1,400 across (along x)
    private static Body BuildSaunaScreen(byte[] header)
    {
        var m = Mesh("the sauna's screen");
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, V(s * 700, 760, 0), V(110, 1520, 110), 18, Wood, WoodDark);
            HotelKit.BevelBox(m, V(s * 700, 30, 0), V(150, 60, 320), 14, WoodDark);
        }
        HotelKit.BevelBox(m, V(0, 1420, 0), V(1300, 90, 80), 14, Wood, WoodDark);
        HotelKit.BevelBox(m, V(0, 160, 0), V(1300, 90, 80), 14, Wood, WoodDark);
        for (var k = 0; k < 11; k++)
            HotelKit.BevelBox(m, V(-600 + k * 120, 790, 0), V(64, 1180, 40), 8, k % 2 == 0 ? Pale : PaleDark);
        // (a towel thrown over its top rail)
        HotelKit.Drape(m, V(-300, 1470, 44), V(20, 1470, 44), 420, 3, 18, Z, Teal, null, 0, 4);
        HotelKit.Drape(m, V(20, 1470, -44), V(-300, 1470, -44), 300, 3, 18, -Z, Teal, null, 0, 4);
        HotelKit.Cushion(m, V(-140, 1474, 0), V(160, 26, 52), 3, Teal, 8, 4);
        return m.ToBody(header);
    }

    // ---- the pool's steps: three, down from the floor (y 256 over the body's origin, the pool's bed) to the bed, 1,800 across
    private static Body BuildPoolSteps(byte[] header)
    {
        var m = Mesh("the hottest pool's steps");
        for (var k = 0; k < 3; k++)
        {
            float top = 256 - 64 - k * 64, z0 = -250 + k * 150, z1 = z0 + 160;
            HotelKit.BevelBox(m, V(0, top / 2, (z0 + z1) / 2), V(1800 - k * 60, top, z1 - z0), 22, StoneDark, StonePale);
        }
        // (a rope rail's two posts at their ends)
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Post(m, V(s * 860, 256, -300), 560, 26, 1, WoodDark, 6);
            HotelKit.Rod(m, V(s * 860, 780, -300), V(s * 830, 420, 180), 16, Rope, 5);
        }
        return m.ToBody(header);
    }

    // ---- stalagmites: spikes of basalt, each a leaning six-sided cone in two stages, the tallest cracked and glowing
    private static Body BuildStalagmites(byte[] header, int seed)
    {
        var m = Mesh("the hot spring's stalagmites");
        var rng = new Random(seed * 131);
        var n = seed == 1 ? 6 : 5;
        for (var k = 0; k < n; k++)
        {
            var a = k * MathF.Tau / n + (float)rng.NextDouble();
            var r = k == 0 ? 0 : 150 + rng.Next(110);
            var h = k == 0 ? (seed == 1 ? 1250f : 660f) : (seed == 1 ? 380 : 240) + rng.Next(380);
            var w = 70 + h * 0.11f;
            var foot = V(r * MathF.Cos(a), 0, r * MathF.Sin(a));
            var lean = Vector3.Normalize(V((float)rng.NextDouble() * 0.24f - 0.12f, 1, (float)rng.NextDouble() * 0.24f - 0.12f));
            HotelKit.Lathe(m, foot, lean, X, Z, new (float, float)[] { (w * 1.25f, 0), (w, h * 0.16f), (w * 0.62f, h * 0.55f), (w * 0.3f, h * 0.86f), (0, h) }, 6,
                j => j % 2 == 0 ? Stone : StoneDark, (float)rng.NextDouble());
            if (k == 0)
                foreach (var t in new[] { 0.2f, 0.42f })
                    HotelKit.Unlit(m, t < 0.3f ? GlowHot : Glow, Z, foot + lean * (h * t) + V(-10, 0, w * 0.86f), foot + lean * (h * t) + V(14, 0, w * 0.86f), foot + lean * (h * (t + 0.16f)) + V(4, 0, w * 0.6f));
        }
        // (rubble round their feet)
        for (var k = 0; k < 5; k++)
            HotelKit.Orb(m, V(rng.Next(-300, 300), 30, rng.Next(-300, 300)), 50 + rng.Next(40), StoneDark, 5, 3, 0.6f);
        return m.ToBody(header);
    }

    // ---- the best mark: a gold collar round the gauge's tube and a pointer out to its side
    private static Body BuildMarker(byte[] header)
    {
        var m = Mesh("the gauge's best mark");
        HotelKit.Lathe(m, V(0, -16, 110), Y, X, Z, new (float, float)[] { (44, 0), (56, 8), (56, 24), (44, 32) }, 8, _ => Gold);
        HotelKit.Face(m, Gold, Z, V(56, -4, 132), V(190, 16, 132), V(56, 36, 132));
        HotelKit.Face(m, Gold, Z, V(-56, 36, 132), V(-190, 16, 132), V(-56, -4, 132));
        return m.ToBody(header);
    }

    // ---- the signpost outside
    private static Body BuildSign(byte[] header)
    {
        var m = Mesh("the hot spring's signpost");
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new (float, float)[] { (62, 0), (56, 1450), (40, 1500), (0, 1500) }, 6, _ => Wood);
        HotelKit.BevelBox(m, V(0, 60, 0), V(240, 120, 240), 30, Stone, StonePale);
        // the board: hung on the post's front, a frame round it
        HotelKit.BevelBox(m, V(0, 1100, 80), V(820, 560, 50), 14, Pale, PaleDark);
        foreach (var (c, size) in new[] { (V(0, 1385, 84), V(860, 44, 70)), (V(0, 815, 84), V(860, 44, 70)), (V(-420, 1100, 84), V(44, 600, 70)), (V(420, 1100, 84), V(44, 600, 70)) })
            HotelKit.BevelBox(m, c, size, 8, WoodDark);
        // painted on it: a bowl of water and three wisps of steam over it
        const float F = 108;
        HotelKit.Face(m, Teal, Z, V(-220, 930, F), V(220, 930, F), V(280, 1020, F), V(-280, 1020, F));
        HotelKit.Face(m, Rust, Z, V(-170, 890, F), V(170, 890, F), V(220, 930, F), V(-220, 930, F));
        for (var k = -1; k <= 1; k++)
        {
            float x = k * 150;
            HotelKit.Face(m, White, Z, V(x - 24, 1060, F), V(x + 24, 1060, F), V(x + 54, 1150, F), V(x + 6, 1150, F));
            HotelKit.Face(m, White, Z, V(x + 6, 1150, F), V(x + 54, 1150, F), V(x + 10, 1240, F), V(x - 38, 1240, F));
            HotelKit.Face(m, White, Z, V(x - 38, 1240, F), V(x + 10, 1240, F), V(x + 30, 1320, F));
        }
        // (a flame on the post's top)
        HotelKit.Lathe(m, V(0, 1500, 0), Y, X, Z, new (float, float)[] { (0, 0), (70, 50), (50, 130), (0, 230) }, 6, _ => new Finish(Glow, 0));
        return m.ToBody(header);
    }

    // ---- the gauge at a notch: the red up its tube to GaugeFoot + notch x GaugeNotch
    private static Body BuildGauge(byte[] header, int notch)
    {
        var m = Mesh("the fire spirit's gauge");
        var top = GaugeFoot + HotSpringRoom.Notches * GaugeNotch;
        // its foot and its column of stone, a channel up its front
        HotelKit.BevelBox(m, V(0, 60, 0), V(340, 120, 340), 36, StoneDark, Stone);
        HotelKit.BevelBox(m, V(0, 120 + (top + 60 - 120) / 2f, -30), V(230, top + 60 - 120, 200), 36, Stone, StonePale);
        HotelKit.Face(m, StoneDark, Z, V(-66, 200, 72), V(66, 200, 72), V(66, top + 30, 72), V(-66, top + 30, 72));
        // the bulb at the tube's foot, the tube: the red up to the notch, clear glass over it
        HotelKit.Orb(m, V(0, GaugeFoot - 80, 110), 78, new Finish(notch >= HotSpringRoom.TopUp / HotSpringRoom.NotchSeconds ? GlowHot : Glow, 0), 8, 4);
        var level = GaugeFoot + notch * GaugeNotch;
        HotelKit.Lathe(m, V(0, GaugeFoot - 30, 110), Y, X, Z, new (float, float)[] { (34, 0), (34, level - GaugeFoot + 30) }, 6, _ => new Finish(Glow, 0));
        Disc(m, V(0, level, 110), 34, 34, 6, null, GlowHot);
        if (notch < HotSpringRoom.Notches)
            HotelKit.Lathe(m, V(0, level, 110), Y, X, Z, new (float, float)[] { (30, 0), (30, top - level), (0, top - level + 24) }, 6, _ => Glass);
        // the notches: a bar each across the channel beside the tube, every second one longer; the top-up's and the prize's in gold
        for (var n = 0; n <= HotSpringRoom.Notches; n++)
        {
            var y = GaugeFoot + n * GaugeNotch;
            var f = n * HotSpringRoom.NotchSeconds == HotSpringRoom.TopUp || n * HotSpringRoom.NotchSeconds == HotSpringRoom.Great ? Gold : StonePale;
            var w = n % 2 == 0 ? 62f : 40f;
            HotelKit.Face(m, f, Z, V(40, y - 7, 76), V(40 + w, y - 7, 76), V(40 + w, y + 7, 76), V(40, y + 7, 76));
        }
        // its head: a cap stone and a flame of three tongues, the middle one tall
        HotelKit.BevelBox(m, V(0, top + 90, -30), V(300, 70, 260), 24, StoneDark, Stone);
        foreach (var (dx, h, r) in new[] { (0f, 300f, 70f), (-80f, 180f, 46f), (80f, 200f, 50f) })
            HotelKit.Lathe(m, V(dx, top + 125, -30), Vector3.Normalize(V(dx * 0.002f, 1, 0)), X, Z, new (float, float)[] { (0, 0), (r, h * 0.25f), (r * 0.7f, h * 0.6f), (0, h) }, 6,
                j => new Finish(dx == 0 ? (j % 2 == 0 ? GlowHot : Glow) : j % 2 == 0 ? Glow : 15 * 16 + 1, 0));
        return m.ToBody(header);
    }
}

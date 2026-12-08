using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The egg-laying house's bodies (120-159), its mechanical eggs among them (the user, 2026-12-08: "an egg laying area using '375: Mechanic
// owl' as inspiration in place of hens. This NPC is mechanical so let's have it produce mechanical eggs"). A real laying house, made in
// clockwork (research: E:\dump\TEMP\dec08\farm\eggs\research_notes.md): banks of roll-away nest boxes along the west rock -- riveted steel
// cubbies in two tiers, red curtain strips, sloping straw floors that roll the eggs forward into a gutter, a landing rail, a copper roof, a
// caged work lamp -- with the egg belt along their foot; the belt on past them to the candling booth and the grader, the packing table
// with its trays, the crates stacked for the refinery (the egg collector: "the refinery buys them by the crate for spare parts"); in the
// scratch pen the feed hopper of nuts and bolts and its chain trough, the oil-can drinker line, an A-frame perch by a dust bath, a low
// fence round it; the winding station where the hens are wound; the repair bench; a brooder ring of clockwork chicks under a heat lamp.
// The clockwork hens themselves: FarmAnimals.Hen; their places: FarmRoom.Hens.cs. Each body's front +z, on the floor at its origin; a body
// against the rock (the nest banks, the belt's run) its back on z 0, placed turned to face east (beta 1024: its +x then runs north).
internal static partial class FarmProps
{
    public const int NestBank = 120, NestBankB = 121, NestBankC = 122, BeltRun = 123, Grader = 124, PackingTable = 125, RefineryCrates = 126,
        WindingStation = 127, RepairBench = 128, FeedHopper = 129, OilDrinker = 130, PerchDustBath = 131, Brooder = 132, PenFenceLong = 133,
        PenFenceShort = 134, EggRun = 135;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> EggBodies => new (int, string, Func<byte[], Body>)[]
    {
        (NestBank, "a bank of nest boxes", h => BuildNestBank(h, 0)),
        (NestBankB, "a bank of nest boxes (2)", h => BuildNestBank(h, 1)),
        (NestBankC, "a bank of nest boxes (3)", h => BuildNestBank(h, 2)),
        (BeltRun, "the egg belt's run to the grader", BuildBeltRun),
        (Grader, "the candling booth and the egg grader", BuildGrader),
        (PackingTable, "the packing table", BuildPackingTable),
        (RefineryCrates, "crates of eggs for the refinery", BuildCrates),
        (WindingStation, "the hens' winding station", BuildWindingStation),
        (RepairBench, "the repair bench", BuildRepairBench),
        (FeedHopper, "the feed hopper of nuts and bolts and its chain trough", BuildFeedHopper),
        (OilDrinker, "the oil-can drinker line", BuildOilDrinker),
        (PerchDustBath, "an A-frame perch by a dust bath", BuildPerchDustBath),
        (Brooder, "a brooder ring of clockwork chicks under a heat lamp", BuildBrooder),
        (PenFenceLong, "the scratch pen's fence (east)", h => BuildPenFence(h, PenFenceLongLength)),
        (PenFenceShort, "the scratch pen's fence (south)", h => BuildPenFence(h, PenFenceShortLength)),
        (EggRun, "three eggs riding the belt", BuildEggRun),
    };

    // ---- sizes the placing needs (FarmRoom.Hens)
    public const int NestBankLength = 2560, NestBankDepth = 1000, BeltRunLength = 2800;
    // the belt: across a nest bank (its z, from the rock), its top
    public const int BeltNear = 660, BeltFar = 900, BeltTop = 250, BeltMid = (BeltNear + BeltFar) / 2;
    public const int GraderHalf = 1080, GraderDepth = 470, PackingHalf = 1150, PackingDepth = 450;
    public const int CratesLength = 3000, CratesDepth = 1150;
    public const int WindingPlatformY = 440;
    public const int BenchHalf = 650, BenchDepth = 800, BenchTop = 820;
    public const int HopperHalf = 460, TroughLength = 2900, TroughZ = 680;
    public const int DrinkerLength = 3000;
    public const int PerchRungY = 560, PerchX = -620;
    public const int BrooderRadius = 700;
    public const int PenFenceLongLength = 7400, PenFenceShortLength = 3400;

    // The boxes the egg house's things stand in, in the room's axes (a body placed turned a quarter: its box made for that turn)
    private static short[]? EggBox(int generic) => generic switch
    {
        NestBank or NestBankB or NestBankC => Box(0, 0, -NestBankLength / 2, NestBankDepth, 1680, NestBankLength / 2),
        BeltRun => Box(0, 0, -BeltRunLength / 2, NestBankDepth, 1200, BeltRunLength / 2),
        Grader => Box(-GraderHalf, 0, -GraderDepth, GraderHalf, 1500, GraderDepth),
        PackingTable => Box(-PackingHalf, 0, -PackingDepth, PackingHalf, 1000, PackingDepth),
        RefineryCrates => Box(0, 0, -CratesLength / 2, CratesDepth, 1500, CratesLength / 2),
        WindingStation => Box(-620, 0, -520, 620, 1500, 420),
        RepairBench => Box(-BenchHalf, 0, 0, BenchHalf, 1700, BenchDepth),
        FeedHopper => Box(-HopperHalf - 480, 0, 0, TroughLength + 220, 2000, 1000),
        OilDrinker => Box(-640, 0, -160, DrinkerLength, 900, 300),
        PerchDustBath => Box(-1300, 0, -560, 1200, 1000, 560),
        Brooder => Box(-BrooderRadius - 60, 0, -BrooderRadius - 200, BrooderRadius + 200, 1800, BrooderRadius + 60),
        PenFenceLong => Box(-60, 0, -PenFenceLongLength / 2, 60, 520, PenFenceLongLength / 2),
        PenFenceShort => Box(-PenFenceShortLength / 2, 0, -60, PenFenceShortLength / 2, 520, 60),
        EggRun => Box(-60, 0, -300, 60, 120, 300),
        _ => null,
    };
    private static short[] Box(int x0, int y0, int z0, int x1, int y1, int z1) => new[] { (short)x0, (short)y0, (short)z0, (short)x1, (short)y1, (short)z1 };

    // ---- the egg house's finishes (each colour low enough on its ramp for the light's 9 steps at most: colour % 16 + light x 9 <= 15)
    private static readonly Finish EgSteel = new(178, 0.75f), EgSteelDark = new(177, 0.6f), EgBrass = new(99, 0.8f), EgBrassDark = new(97, 0.7f),
        EgCopper = new(82, 0.8f), EgIron = new(49, 0.6f), EgBlack = new(48, 0.3f), EgInside = new(48, 0.22f), EgRubber = new(49, 0.3f),
        EgStraw = new(101, 0.55f), EgStrawDark = new(98, 0.6f), EgWood = new(20, 0.65f), EgWoodDark = new(18, 0.55f), EgRed = new(66, 0.65f),
        EgRedDark = new(65, 0.5f), EgOrange = new(84, 0.6f), EgDial = new(58, 0.4f), EgPulp = new(226, 0.6f), EgOil = new(113, 0.3f),
        EgGreen = new(131, 0.6f), EgCanvas = new(19, 0.6f);
    // (lamps: unlit glow colours)
    private const int EgGlowYellow = 245, EgGlowAmber = 243, EgGlowRed = 249, EgGlowOrange = 242;

    // ---- the nest banks (120-122) ----------------------------------------------------------------------------------------------------------
    // Two tiers of five cubbies, NestBankLength along x, against the rock (z 0) facing +z: a riveted steel skirt under them, end panels shaped
    // to the roof's slope, steel dividers, sloping straw floors, a gutter along each tier's front catching the eggs rolled out of the nests,
    // red curtain strips over most of the openings (dark nests), parted over the nests a hen sits in or an egg lies in; a landing rail before
    // the top tier; a corrugated copper roof sloping back up to the rock with a brass fascia and ridge; a caged lamp on a bracket off the roof;
    // an egg counter's dial on the south end (-x: turned to face east, the bank's -x is south, the camera's side); the egg belt along the
    // foot on its legs. `v` picks which cubbies the hens and eggs are in, where the lamp hangs.
    private const float NbHalf = NestBankLength / 2f, NbFront = 580, NbCubby = (NestBankLength - 120) / 5f;
    private static readonly float[] NbTier = { 420, 900 };
    private const float NbTop = 1380, NbRoofBack = 1650;

    private static Body BuildNestBank(byte[] header, int v)
    {
        var m = new CarMesh($"nest bank {v}", new[] { -1 }) { Limit = 1100 };
        const Sides front = Sides.Top | Sides.Front | Sides.Left;
        float x0 = -NbHalf + 60, x1 = NbHalf - 60;
        float Cx(int k) => x0 + NbCubby * (k + 0.5f);
        // (which cubbies hold a hen (its look), which an egg, which stand open and empty; the rest curtained)
        var hens = v switch { 1 => new[] { (0, 3, 1), (1, 1, 2) }, 2 => new[] { (0, 0, 2), (1, 2, 0) }, _ => new[] { (0, 1, 0), (1, 4, 1) } };
        var eggs = v switch { 1 => new[] { (0, 0), (1, 4) }, 2 => new[] { (1, 0), (0, 3) }, _ => new[] { (1, 2), (0, 4) } };

        // the skirt under the bottom tier: a steel panel with pressed ribs, a brass kick rail
        Block(m, new(x0, 60, 540), new(x1, 400, 560), EgSteelDark, Sides.Front);
        Block(m, new(x0, 0, 540), new(x1, 60, 580), EgBrassDark, Sides.Front | Sides.Top);
        for (var k = 0; k < 5; k++) Block(m, new(Cx(k) - 30, 100, 560), new(Cx(k) + 30, 360, 574), EgSteel, Sides.Front | Sides.Left);

        // the end panels, shaped to the roof's slope (the south one (-x) with the egg counter's dial on it)
        foreach (var s in new[] { -1f, 1f })
        {
            var f = s < 0 ? new Frame(new Vector3(-NbHalf, 0, 0), Z, Y, -X) : new Frame(new Vector3(NbHalf, 0, 0), -Z, Y, X);
            var outline = new (float, float)[] { (0, 0), (NbFront + 20, 0), (NbFront + 20, NbTop + 40), (40, NbRoofBack), (0, NbRoofBack) };
            Plate(m, 0, f, s < 0 ? outline : outline.Select(p => (-p.Item1, p.Item2)).ToArray(), 60, 14, EgSteel, EgBrass);
        }
        {
            var dial = new Vector3(-NbHalf - 2, 1060, 360);
            Lathe(m, 0, dial, -X, Z, Y, new[] { (78f, 0f), (78f, 18f), (64f, 26f), (0f, 26f) }, 6, k => k == 2 ? EgDial : EgBrass);
            Decal(m, 0, new Frame(dial - X * 27, -Z, Y, -X), new (float, float)[] { (-4, 0), (4, 0), (40, 34) }, new Finish(70, 0.3f), unlit: true);
            Decal(m, 0, new Frame(dial - X * 27, -Z, Y, -X), new (float, float)[] { (-30, -40), (30, -40), (30, -24), (-30, -24) }, new Finish(48, 0), unlit: true);
        }

        foreach (var (yb, t) in NbTier.Select((y, i) => (y, i)))
        {
            // the cubbies' dark backs, their straw floors sloping forward, the dividers between them
            HotelKit.Face(m, EgInside, Z, new(x0, yb, 40), new(x1, yb, 40), new(x1, yb + 480, 40), new(x0, yb + 480, 40));
            HotelKit.Tiles(m, EgStraw, Vector3.Normalize(new Vector3(0, 1, 0.08f)), new(x0, yb + 70, 40), new(x1, yb + 70, 40), new(x1, yb + 30, NbFront - 20), new(x0, yb + 30, NbFront - 20),
                5, 1, (i, _) => (i + t) % 2 == 0 ? EgStraw.Colour : EgStraw.Colour - 1);
            for (var k = 1; k < 5; k++)
            {
                var x = x0 + NbCubby * k;
                Block(m, new(x - 12, yb + 30, 40), new(x + 12, yb + 470, NbFront - 30), EgSteel, Sides.Front | Sides.Left);
            }
            // the shelf's brass edge over the tier, and the gutter along its foot: its lip, its floor, the eggs rolled into it
            Block(m, new(x0, yb + 470, NbFront - 40), new(x1, yb + 520, NbFront + 10), EgBrass, front, chamfer: 14);
            Block(m, new(x0, yb - 70, NbFront + 70), new(x1, yb + 40, NbFront + 90), EgBrass, front, chamfer: 8);
            HotelKit.Face(m, EgStrawDark, Y, new(x0, yb - 20, NbFront), new(x1, yb - 20, NbFront), new(x1, yb - 20, NbFront + 70), new(x0, yb - 20, NbFront + 70));
            foreach (var k in new[] { (1 + v + t) % 5, (3 + 2 * v + t) % 5 })
                Egg(m, 0, new Vector3(Cx(k) - 60 + 40 * t, yb + 22, NbFront + 35), X, 130, 46, EggLooks[(k + t + v) % EggLooks.Length], 3);
            // the curtain rail, the curtains: drawn over the empty nests, parted over a hen's or an egg's
            Rod(m, 0, new(x0, yb + 455, NbFront - 30), new(x1, yb + 455, NbFront - 30), 9, EgBrassDark, 4, false);
            for (var k = 0; k < 5; k++)
            {
                var open = hens.Any(h => h.Item1 == t && h.Item2 == k) || eggs.Any(e => e.Item1 == t && e.Item2 == k);
                var cx = Cx(k);
                if (open)
                {
                    // gathered to the sides: two bunches of strips
                    foreach (var s in new[] { -1f, 1f })
                        for (var j = 0; j < 1; j++)
                        {
                            var xa = cx + s * (NbCubby / 2 - 30 - j * 32);
                            HotelKit.Face(m, j == 0 ? EgRed : EgRedDark, Vector3.Normalize(new Vector3(-s * 0.5f, 0, 1)),
                                new(xa, yb + 450, NbFront - 28 + j * 4), new(xa - s * 36, yb + 450, NbFront - 24 + j * 4), new(xa - s * 30, yb + 120, NbFront - 10 + j * 10), new(xa + s * 4, yb + 120, NbFront - 14 + j * 10));
                        }
                    continue;
                }
                for (var j = 0; j < 3; j++)
                {
                    float xa = cx - NbCubby / 2 + 26 + j * (NbCubby - 52) / 3, xb = xa + (NbCubby - 52) / 3 - 6, drop = 300 + ((j * 7 + k * 3 + t) % 4) * 30;
                    var lean = (j % 2 == 0 ? 1 : -1) * 0.18f;
                    HotelKit.Face(m, (j + k) % 3 == 0 ? EgOrange : EgRed, Vector3.Normalize(new Vector3(lean, 0.1f, 1)),
                        new(xa, yb + 450, NbFront - 26), new(xb, yb + 450, NbFront - 26), new(xb + lean * 60, yb + 450 - drop, NbFront - 8), new(xa + lean * 60, yb + 450 - drop, NbFront - 8));
                }
            }
        }
        // the hens on their nests, and the eggs in the open empty ones
        foreach (var (t, k, look) in hens) SittingHen(m, new Vector3(Cx(k), NbTier[t] + 50, 320), look);
        foreach (var (t, k) in eggs)
        {
            Egg(m, 0, new Vector3(Cx(k) - 70, NbTier[t] + 80, 300), Vector3.Normalize(new Vector3(1, 0.1f, 0.3f)), 140, 50, EggLooks[(k + t) % EggLooks.Length], 3);
            Egg(m, 0, new Vector3(Cx(k) + 20, NbTier[t] + 78, 380), Vector3.Normalize(new Vector3(1, 0.05f, -0.4f)), 140, 50, EggLooks[(k + t + 2) % EggLooks.Length], 3);
        }
        // the landing rail before the top tier, on three brackets
        Rod(m, 0, new(x0 + 20, NbTier[1] - 40, NbFront + 150), new(x1 - 20, NbTier[1] - 40, NbFront + 150), 14, EgBrass, 5, false);
        foreach (var x in new[] { x0 + 200, 0f, x1 - 200 }) Block(m, new(x - 14, NbTier[1] - 50, NbFront + 90), new(x + 14, NbTier[1] - 30, NbFront + 150), EgIron, front);

        // the roof: corrugated copper sloping up to the rock, its brass fascia along the front and a ridge along the back
        {
            const int n = 12;
            var cols = Enumerable.Range(0, n + 1).Select(i =>
            {
                var x = -NbHalf + 20 + (NestBankLength - 40) * i / (float)n;
                var lift = i % 2 == 0 ? 0f : 22f;
                m.Light = EgCopper.Light;
                return (m.P(0, new Vector3(x, NbTop + 30 + lift, NbFront + 40)), m.P(0, new Vector3(x, NbRoofBack + lift, 0)));
            }).ToArray();
            var slope = Vector3.Normalize(new Vector3(0, NbFront + 40, NbRoofBack - NbTop - 30));
            for (var i = 0; i < n; i++)
            {
                var hs = new[] { cols[i].Item1, cols[i + 1].Item1, cols[i + 1].Item2, cols[i].Item2 };
                m.In(hs, EgCopper.Colour, (m.At(hs[0]) + m.At(hs[2])) / 2 + slope * 1000);
            }
            Block(m, new(-NbHalf, NbTop - 20, NbFront + 20), new(NbHalf, NbTop + 60, NbFront + 50), EgBrass, front, chamfer: 10);
            Block(m, new(-NbHalf, NbRoofBack, 0), new(NbHalf, NbRoofBack + 40, 50), EgBrassDark, Sides.Top | Sides.Front | Sides.Left);
            foreach (var x in new[] { -NbHalf + 300, NbHalf - 300 }) Rivet(m, 0, new Vector3(x, NbTop + 20, NbFront + 51), Z, 14, EgBrassDark, 4);
        }
        // the caged lamp on its bracket out from the fascia: an iron arm, a brass cap, the glowing bulb in its cage's bars
        {
            var lx = v switch { 1 => NbHalf - 700, 2 => 0f, _ => -NbHalf + 700 };
            var hang = new Vector3(lx, NbTop - 60, NbFront + 230);
            Block(m, new(lx - 12, NbTop + 30, NbFront + 50), new(lx + 12, NbTop + 50, NbFront + 230), EgIron, front);
            HotelKit.Turned(m, hang + Y * 60, new[] { (0f, 0f), (36f, 4f), (40f, 20f), (16f, 46f), (8f, 60f) }, 6, EgBrass);
            HotelKit.Orb(m, hang + Y * 18, 30, new Finish(EgGlowYellow, 0), 6, 3);
            m.Light = 1;
            foreach (var a in new[] { 0f, 120f, 240f })
            {
                var d = new Vector3(MathF.Cos(a * MathF.PI / 180), 0, MathF.Sin(a * MathF.PI / 180));
                Rod(m, 0, hang + Y * 62 + d * 34, hang - Y * 20 + d * 34, 4, EgIron, 3, false);
            }
        }

        // the egg belt along the foot: its two side rails, the belt's slats between them, its legs; a roller at the line's start (bank 0's +x end)
        BeltSection(m, -NbHalf, NbHalf, v == 0);
        return m.ToBody(header);
    }

    // A stretch of the egg belt from x a to b at the foot of a bank (z BeltNear..BeltFar): side rails, the belt (dark slats), legs every 640;
    // its end roller and drum at b if `end`
    private static void BeltSection(CarMesh m, float a, float b, bool end)
    {
        const Sides seen = Sides.Top | Sides.Front | Sides.Left;
        Block(m, new(a, BeltTop - 70, BeltNear), new(b, BeltTop + 24, BeltNear + 30), EgSteel, seen);
        Block(m, new(a, BeltTop - 70, BeltFar - 30), new(b, BeltTop + 24, BeltFar), EgSteel, seen, chamfer: 8);
        var n = Math.Max(2, (int)((b - a) / 320));
        HotelKit.Tiles(m, EgRubber, Y, new(a, BeltTop, BeltNear + 30), new(b, BeltTop, BeltNear + 30), new(b, BeltTop, BeltFar - 30), new(a, BeltTop, BeltFar - 30),
            n, 1, (i, _) => i % 2 == 0 ? 49 : 48);
        for (var x = a + 160; x < b - 80; x += 640)
            Block(m, new(x - 20, 0, BeltFar - 34), new(x + 20, BeltTop - 70, BeltFar - 4), EgIron, Sides.Front | Sides.Left);
        if (end)
            HotelKit.Lathe(m, new Vector3(b - 30, BeltTop - 40, BeltNear + 10), Z, X, Y, new[] { (0f, 0f), (40f, 0f), (40f, BeltFar - BeltNear - 20), (0f, BeltFar - BeltNear - 20) }, 6, _ => EgBrass);
    }

    // ---- the belt's run (123): the belt on from the last nest bank to the grader, BeltRunLength along x against the rock; between the belt
    // and the rock the belt's drive (a motor, its gearbox and chain guard) and a control cabinet (gauges, a lever, a big brass switch);
    // pipes along the rock; a candling hood over the belt near its end (-x: south), its lamp glowing through slots
    private static Body BuildBeltRun(byte[] header)
    {
        var m = new CarMesh("the belt's run", new[] { -1 }) { Limit = 1100 };
        const float half = BeltRunLength / 2f;
        const Sides seen = Sides.Top | Sides.Front | Sides.Left;
        BeltSection(m, -half, half, false);
        // the control cabinet against the rock: a steel cabinet, its door's panel, two dials, a lever, the switch
        {
            float cx = 500;
            Block(m, new(cx - 320, 0, 40), new(cx + 320, 1300, 420), EgSteel, seen, chamfer: 20);
            Block(m, new(cx - 270, 120, 420), new(cx + 270, 1180, 436), EgSteelDark, seen);
            foreach (var (dx, dy) in new[] { (-130f, 960f), (130f, 960f) })
            {
                var c = new Vector3(cx + dx, dy, 436);
                Lathe(m, 0, c, Z, X, Y, new[] { (80f, 0f), (80f, 16f), (66f, 24f), (0f, 24f) }, 8, k => k == 2 ? EgDial : EgBrass);
                Decal(m, 0, new Frame(c + Z * 25, X, Y, Z), new (float, float)[] { (-4, 0), (4, 0), (dx > 0 ? -36f : 40f, 46) }, new Finish(70, 0.3f), unlit: true);
            }
            HotelKit.Rod(m, new(cx - 100, 560, 436), new(cx - 160, 760, 520), 12, EgIron, 5);
            HotelKit.Orb(m, new(cx - 160, 770, 524), 30, EgRed, 6, 3);
            Block(m, new(cx + 40, 500, 436), new(cx + 220, 720, 470), EgBrassDark, seen, chamfer: 10);
            Block(m, new(cx + 110, 560, 470), new(cx + 150, 680, 520), EgBlack, seen);
            Decal(m, 0, new Frame(new Vector3(cx - 240, 260, 437), X, Y, Z), new (float, float)[] { (0, 0), (480, 0), (480, 50), (0, 50) }, new Finish(EgGlowAmber, 0), unlit: true);
        }
        // the drive: a motor (a ribbed drum on its feet), its gearbox, the chain guard down to the belt
        {
            float cx = -500;
            HotelKit.Lathe(m, new Vector3(cx - 260, 300, 330), X, Y, Z, new[] { (0f, 0f), (150f, 0f), (160f, 30f), (160f, 90f), (150f, 100f), (160f, 110f), (160f, 200f), (150f, 210f), (160f, 220f), (160f, 300f), (120f, 330f), (0f, 340f) }, 8,
                k => k is 4 or 7 ? EgIron : EgGreen);
            Block(m, new(cx - 300, 0, 200), new(cx + 140, 150, 460), EgIron, seen);
            Block(m, new(cx + 90, 160, 220), new(cx + 360, 480, 460), EgBrassDark, seen, chamfer: 16);
            Cog(m, 0, new Frame(new Vector3(cx + 225, 0, 461), X, Y, Z), 0, 330, 110, 10, 0, EgBrass, EgBrassDark);
            Block(m, new(cx + 260, 140, 460), new(cx + 340, 330, BeltNear), EgSteelDark, seen);
        }
        // pipes along the rock, brackets
        foreach (var (y, r, f) in new[] { (1500f, 34f, EgCopper), (1420f, 22f, EgSteel) })
            HotelKit.Rod(m, new(-half, y, 70), new(half, y, 70), r, f, 6);
        // the candling hood over the belt: a steel hood on two legs, its lamp's slots glowing, a dark mouth the eggs ride into
        {
            float cx = -half + 520, z0 = BeltNear - 60, z1 = BeltFar + 60;
            foreach (var x in new[] { cx - 320, cx + 320 }) Block(m, new(x - 20, 0, z1 - 20), new(x + 20, 620, z1 + 10), EgIron, seen);
            Block(m, new(cx - 340, 620, z0), new(cx + 340, 820, z1 + 10), EgSteel, seen, chamfer: 24);
            HotelKit.Lathe(m, new Vector3(cx, 820, (z0 + z1) / 2), Y, X, Z, new[] { (200f, 0f), (120f, 120f), (60f, 160f), (60f, 220f), (0f, 230f) }, 6, k => k == 2 ? EgBrass : EgSteelDark);
            foreach (var dx in new[] { -200f, 0f, 200f })
                Decal(m, 0, new Frame(new Vector3(cx + dx, 0, z1 + 11), X, Y, Z), new (float, float)[] { (-60, 660), (60, 660), (60, 690), (-60, 690) }, new Finish(EgGlowYellow, 0), unlit: true);
            HotelKit.Face(m, EgInside, Z, new(cx - 320, BeltTop, z1 - 30), new(cx + 320, BeltTop, z1 - 30), new(cx + 320, 620, z1 - 30), new(cx - 320, 620, z1 - 30));
        }
        return m.ToBody(header);
    }

    // ---- the grader (124): facing +z (south), the belt coming in at its north-west corner; the candling booth (a hood glowing on the eggs
    // riding under it, its window), then the grading rails running east over a frame -- four lanes sloping down, each sorting a size, a
    // weighing arm and its cog over each -- each lane ending in a bin of graded eggs at the front
    private static Body BuildGrader(byte[] header)
    {
        var m = new CarMesh("the grader", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        const float h = GraderHalf, d = GraderDepth;
        // the frame: four legs, the bed's rails
        foreach (var (x, z) in new[] { (-h + 260, -d + 40), (h - 40, -d + 40), (-h + 260, d - 240), (h - 40, d - 240) })
            Block(m, new(x - 24, 0, z - 24), new(x + 24, 640, z + 24), EgIron, seen);
        Block(m, new(-h + 220, 600, -d), new(h, 680, d - 220), EgSteel, seen, chamfer: 12);
        // the booth at the west end: its box, its glowing window, a lamp on top
        Block(m, new(-h, 0, -d), new(-h + 420, 1300, d - 80), EgSteel, seen, chamfer: 30);
        Decal(m, 0, new Frame(new Vector3(-h + 60, 0, d - 79), X, Y, Z), new (float, float)[] { (0, 820), (300, 820), (300, 1080), (0, 1080) }, new Finish(EgGlowYellow, 0), unlit: true);
        Decal(m, 0, new Frame(new Vector3(-h + 421, 0, 0), -Z, Y, X), new (float, float)[] { (-300, 820), (200, 820), (200, 1080), (-300, 1080) }, new Finish(EgGlowAmber, 0), unlit: true);
        foreach (var (a, b) in new[] { (100f, 820f), (200f, 820f) })
            Block(m, new(-h + 60 + a - 6, 820, d - 78), new(-h + 60 + a + 6, 1080, d - 70), EgIron, Sides.Front);
        HotelKit.Lathe(m, new Vector3(-h + 210, 1300, -40), Y, X, Z, new[] { (160f, 0f), (110f, 90f), (40f, 130f), (40f, 200f), (0f, 210f) }, 6, k => k == 2 ? EgBrass : EgSteelDark);
        Block(m, new(-h + 30, 140, d - 80), new(-h + 390, 600, d - 70), EgSteelDark, Sides.Front);
        // the lanes: four, each two rails sloping down to the front; eggs riding them; a weighing arm's cog and counterweight over each
        for (var k = 0; k < 4; k++)
        {
            var x = -h + 560 + k * 380;
            var lean = (k % 2 == 0) ? 0f : 1f;
            foreach (var s in new[] { -1f, 1f })
                Rod(m, 0, new(x + s * 60, 760, -d + 40), new(x + s * 60, 690, d - 200), 12, EgBrass, 4, false);
            Block(m, new(x - 70, 680, -d + 40), new(x + 70, 700, d - 220), EgSteelDark, Sides.Top);
            Egg(m, 0, new Vector3(x - 60, 715, -60 + 120 * lean), X, 120, 44, EggLooks[k], 3);
            if (k < 3) Egg(m, 0, new Vector3(x - 60, 730, -300 + 60 * lean), X, 120, 44, EggLooks[(k + 2) % 5], 3);
            // the weighing arm: a post, the cog on it, the arm out over the lane with its counterweight
            Block(m, new(x + 110, 680, -d + 40), new(x + 140, 1080, -d + 80), EgIron, seen);
            Cog(m, 0, new Frame(new Vector3(x + 125, 0, -d + 81), X, Y, Z), 0, 1060, 70 - k * 8, 6, 0, EgBrass, phase: k * 0.3f);
            HotelKit.Rod(m, new(x + 125, 1060, -d + 100), new(x - 40, 1000, 40), 7, EgSteel, 3);
            HotelKit.Orb(m, new(x - 40, 980, 40), 26, EgIron, 5, 2);
        }
        // the bins at the lanes' ends, standing out beyond the bed: each a steel tray lined with straw, its front lip, the graded eggs in it
        for (var k = 0; k < 4; k++)
        {
            var x = -h + 560 + k * 380;
            Block(m, new(x - 170, 520, d - 220), new(x + 170, 560, d - 30), EgSteel, Sides.Front | Sides.Right);
            HotelKit.Face(m, EgStrawDark, Y, new(x - 160, 560, d - 220), new(x + 160, 560, d - 220), new(x + 160, 560, d - 30), new(x - 160, 560, d - 30));
            Block(m, new(x - 170, 520, d - 30), new(x + 170, 630, d), EgSteel, seen, chamfer: 8);
            for (var j = 0; j < 2; j++)
                Egg(m, 0, new Vector3(x - 120 + j * 120, 562, d - 150), Vector3.Normalize(new Vector3(1, 0.1f, 0.3f * (j * 2 - 1))), 110, 40, EggLooks[(k + j) % EggLooks.Length], 3);
        }
        return m.ToBody(header);
    }

    // ---- the packing table (125): facing +z; a long timber table on steel legs with a shelf under it; on it two trays being filled (thirty
    // cells, six by five, pressed pulp), a stack of full trays, the scale (a brass dish on a dial), the collector's clipboard; under it stacks
    // of empty trays and a basket
    private static Body BuildPackingTable(byte[] header)
    {
        var m = new CarMesh("the packing table", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        const float h = PackingHalf, d = PackingDepth, top = 780;
        foreach (var (x, z) in new[] { (-h + 60, -d + 60), (h - 60, -d + 60), (-h + 60, d - 60), (h - 60, d - 60) })
            Block(m, new(x - 26, 0, z - 26), new(x + 26, top - 60, z + 26), EgSteel, seen);
        Block(m, new(-h, top - 60, -d), new(h, top, d), EgWood, seen, chamfer: 14);
        Block(m, new(-h + 40, 160, -d + 40), new(h - 40, 200, d - 40), EgWoodDark, seen);
        // trays on the top: one full, one being filled, and a stack of five full ones
        Tray(m, new Vector3(-h + 400, top, 20), 20, 0);
        Tray(m, new Vector3(-h + 1060, top, 20), 8, 1);
        for (var k = 0; k < 4; k++) Block(m, new(h - 700, top + k * 70, -300), new(h - 120, top + k * 70 + 60, 180), EgPulp, k == 3 ? seen : Sides.Front | Sides.Right, chamfer: 10);
        Tray(m, new Vector3(h - 410, top + 270, -60), 20, 2, bare: true);
        // the scale: a dial on a brass stand, its dish
        {
            var c = new Vector3(-h + 1720, top, -260);
            Block(m, c + new Vector3(-110, 0, -60), c + new Vector3(110, 60, 120), EgBrassDark, seen, chamfer: 10);
            Lathe(m, 0, c + new Vector3(0, 220, 130), Z, X, Y, new[] { (110f, -10f), (110f, 10f), (94f, 18f), (0f, 18f) }, 8, k => k == 2 ? EgDial : EgBrass);
            Block(m, c + new Vector3(-30, 60, 100), c + new Vector3(30, 140, 130), EgBrass, seen);
            Decal(m, 0, new Frame(c + new Vector3(0, 220, 149), X, Y, Z), new (float, float)[] { (-4, 0), (4, 0), (50, 60) }, new Finish(70, 0.3f), unlit: true);
            HotelKit.Turned(m, c + new Vector3(0, 60, -10), new[] { (16f, 0f), (16f, 40f), (120f, 50f), (128f, 70f), (0f, 64f) }, 8, EgBrass);
            Egg(m, 0, c + new Vector3(-50, 120, 0), new Vector3(1, 0.1f, 0.2f), 120, 44, EggLooks[2], 1);
        }
        // the clipboard, a pencil
        Block(m, new(-h + 1960, top, 140), new(-h + 2160, top + 12, 400), EgWoodDark, Sides.Top | Sides.Front | Sides.Right);
        HotelKit.Face(m, EgDial, Y, new(-h + 1980, top + 13, 180), new(-h + 2140, top + 13, 180), new(-h + 2140, top + 13, 390), new(-h + 1980, top + 13, 390));
        // under it: empty trays stacked, a wire basket of eggs
        for (var k = 0; k < 4; k++) Block(m, new(-h + 160, 200 + k * 50, -260), new(-h + 760, 240 + k * 50, 260), EgPulp, k == 3 ? seen : Sides.Front | Sides.Right);
        {
            var c = new Vector3(h - 420, 200, 0);
            HotelKit.Turned(m, c, new[] { (180f, 0f), (220f, 40f), (240f, 230f), (250f, 250f), (230f, 250f) }, 8, EgIron);
            for (var j = 0; j < 3; j++)
                Egg(m, 0, c + new Vector3(-90 + j * 90, 170 + (j % 2) * 30, -60 + (j * 53 % 120)), Vector3.Normalize(new Vector3(1, 0.3f * (j % 3 - 1), 0.4f * (j % 2 * 2 - 1))), 120, 44, EggLooks[j], 3);
        }
        return m.ToBody(header);
    }

    // A tray of twenty cells (five by four, pressed pulp), `count` eggs' caps standing out of its cells from its back left; its foot at `at`
    // (`bare`: no tray, the eggs only, on a stack's top)
    private static void Tray(CarMesh m, Vector3 at, int count, int seed, bool bare = false)
    {
        const float w = 560, dd = 460, cell = 104.8f;
        if (!bare)
        {
            Block(m, at + new Vector3(-w / 2, 0, -dd / 2), at + new Vector3(w / 2, 50, dd / 2), EgPulp, Sides.Top | Sides.Front | Sides.Right, chamfer: 10);
            HotelKit.Tiles(m, EgPulp, Y, at + new Vector3(-w / 2 + 18, 51, -dd / 2 + 18), at + new Vector3(w / 2 - 18, 51, -dd / 2 + 18), at + new Vector3(w / 2 - 18, 51, dd / 2 - 18), at + new Vector3(-w / 2 + 18, 51, dd / 2 - 18),
                5, 4, (i, j) => (i + j) % 2 == 0 ? 227 : 225);
        }
        for (var k = 0; k < count; k++)
        {
            int i = k % 5, j = k / 5;
            var foot = at + new Vector3(-w / 2 + 18 + cell * (i + 0.5f), bare ? -36 : 13, -dd / 2 + 18 + (dd - 36) * (j + 0.5f) / 4);
            Egg(m, 0, foot, Y, 100, 42, EggLooks[(k * 3 + seed) % EggLooks.Length], 4, k * 0.37f);
        }
    }

    // ---- the refinery's crates (126): against the rock (z 0), CratesLength along x; slatted timber crates with iron corners and a stencilled
    // cog on each one's face (the refinery's), stacked on pallets two and three high, the top one of the low stack open and full of eggs in
    // straw; its lid leaning by it; a sack barrow waiting
    private static Body BuildCrates(byte[] header)
    {
        var m = new CarMesh("crates for the refinery", new[] { -1 }) { Limit = 1100 };
        const float half = CratesLength / 2f;
        // pallets
        foreach (var (x0, x1) in new[] { (half - 1340, half - 40), (-half + 600, -half + 1260) })
        {
            Block(m, new(x0, 0, 60), new(x1, 50, 1060), EgWoodDark, Sides.Top | Sides.Front | Sides.Left);
            Block(m, new(x0, 50, 60), new(x1, 90, 1060), EgWood, Sides.Top | Sides.Front | Sides.Left);
        }
        // a stack three high, two across, at the north end (+x: the far end from the camera); south of it a low stack of two, its top one
        // open, a third crate before it
        var crates = new List<(Vector3 Lo, bool Open)>();
        for (var y = 0; y < 3; y++) foreach (var x in new[] { half - 1320, half - 680 }) crates.Add((new Vector3(x, 90 + y * 440, 100), false));
        crates.Add((new Vector3(-half + 620, 90, 100), false));
        crates.Add((new Vector3(-half + 620, 530, 100), true));
        crates.Add((new Vector3(-half + 620, 90, 560), false));
        foreach (var (lo, open) in crates) Crate(m, lo, open, end: lo.X < half - 1000);
        // the open crate's lid leaning on the tall stack's south end, the sack barrow at the south end
        {
            var a = new Vector3(half - 1520, 0, 100);
            var f = new Frame(a, Z, Vector3.Normalize(new Vector3(0.35f, 1, 0)), Vector3.Normalize(new Vector3(-1, 0.35f, 0)));
            Plate(m, 0, f, new (float, float)[] { (0, 0), (420, 0), (420, 600), (0, 600) }, 30, 8, EgWood, EgWoodDark);
            foreach (var b in new[] { 120f, 480f }) Plate(m, 0, f.Up(2), new (float, float)[] { (10, b - 30), (410, b - 30), (410, b + 30), (10, b + 30) }, 14, 5, EgWoodDark);
        }
        {
            float bx = -half + 280;
            foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, new(bx + s * 160, 60, 300), new(bx + s * 160, 1150, 120), 18, EgIron, 5);
            HotelKit.Rod(m, new(bx - 160, 1150, 120), new(bx + 160, 1150, 120), 16, EgIron, 5);
            Block(m, new(bx - 200, 0, 300), new(bx + 200, 30, 520), EgSteel, Sides.Top | Sides.Front | Sides.Left);
            foreach (var s in new[] { -1f, 1f })
                HotelKit.Lathe(m, new Vector3(bx + s * 200, 110, 290), X * s, Y, Z, new[] { (0f, 0f), (100f, 0f), (110f, 20f), (110f, 60f), (60f, 70f), (0f, 70f) }, 8, k => k < 3 ? EgBlack : EgIron);
            Crate(m, new Vector3(bx - 190, 30, 330), false, 380, end: true);
        }
        return m.ToBody(header);
    }

    // A crate from `lo` (its back left foot), 600 along x, 420 high, 420 deep (smaller if asked): slatted timber faces, iron corner posts, the
    // refinery's cog stencilled on its front; open: no lid, eggs in straw showing; `end`: its -x end shows (the end of a row)
    private static void Crate(CarMesh m, Vector3 lo, bool open, float w = 600, bool end = false)
    {
        float hh = w * 0.7f, dd = w * 0.7f;
        var hi = lo + new Vector3(w, hh, dd);
        Block(m, lo, hi, EgWood, Sides.Front | (end ? Sides.Left : 0) | (open ? 0 : Sides.Top), chamfer: 0);
        // the slats' gaps: dark strips across the front and the end
        foreach (var t in new[] { 0.34f, 0.67f })
        {
            HotelKit.Face(m, EgWoodDark, Z, lo + new Vector3(0, hh * t - 8, dd + 1), lo + new Vector3(w, hh * t - 8, dd + 1), lo + new Vector3(w, hh * t + 8, dd + 1), lo + new Vector3(0, hh * t + 8, dd + 1));
            if (end) HotelKit.Face(m, EgWoodDark, -X, lo + new Vector3(-1, hh * t - 8, 0), lo + new Vector3(-1, hh * t - 8, dd), lo + new Vector3(-1, hh * t + 8, dd), lo + new Vector3(-1, hh * t + 8, 0));
        }
        // iron corners on the front
        foreach (var x in new[] { 0f, w - 36 }) Block(m, lo + new Vector3(x, 0, dd), lo + new Vector3(x + 36, hh, dd + 10), EgIron, Sides.Front);
        // the stencilled cog
        Cog(m, 0, new Frame(lo + new Vector3(w / 2, hh / 2, dd + 2), X, Y, Z), 0, 0, hh * 0.24f, 6, 0, new Finish(17, 0.4f));
        if (!open)
        {
            if (w >= 500) HotelKit.Face(m, EgWoodDark, Y, lo + new Vector3(w * 0.5f - 8, hh + 1, 0), lo + new Vector3(w * 0.5f + 8, hh + 1, 0), lo + new Vector3(w * 0.5f + 8, hh + 1, dd), lo + new Vector3(w * 0.5f - 8, hh + 1, dd));
            return;
        }
        // open: the straw inside, eggs nested in it
        HotelKit.Face(m, EgInside, Y, lo + new Vector3(0, hh, 0), lo + new Vector3(w, hh, 0), lo + new Vector3(w, hh, dd), lo + new Vector3(0, hh, dd));
        HotelKit.Tiles(m, EgStraw, Y, lo + new Vector3(30, hh - 60, 30), lo + new Vector3(w - 30, hh - 60, 30), lo + new Vector3(w - 30, hh - 60, dd - 30), lo + new Vector3(30, hh - 60, dd - 30), 3, 2, (i, j) => (i + j) % 2 == 0 ? 101 : 99);
        for (var k = 0; k < 6; k++)
        {
            var p = lo + new Vector3(80 + (k % 4) * 130 + (k / 4) * 60, hh - 70, 100 + (k / 4) * 180 + (k % 2) * 30);
            Egg(m, 0, p, Vector3.Normalize(new Vector3(0.6f * ((k % 3) - 1), 1, 0.4f * ((k % 2) * 2 - 1))), 120, 44, EggLooks[k % EggLooks.Length], 3);
        }
    }

    // ---- the winding station (127): where the hens are wound -- facing +z, a hen stood on its turntable at WindingPlatformY facing +z (her
    // key towards the frame): a cast-iron plinth, the brass turntable on its column; behind, a frame of two posts carrying a big brass gear
    // wheel facing south, its crank with a red knob, a smaller pinion meshing with it, the winding shaft reaching forward to a brass socket at
    // the hen's key; a tension gauge on the post, a ratchet's pawl, a lever; a box of spare keys at its foot
    private static Body BuildWindingStation(byte[] header)
    {
        var m = new CarMesh("the winding station", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        Block(m, new(-560, 0, -480), new(560, 120, 400), EgIron, seen, chamfer: 24);
        Block(m, new(-500, 120, -440), new(500, 160, 360), EgBrassDark, seen, chamfer: 10);
        // the turntable: a turned column and the dish the hen stands on, its rim's teeth
        HotelKit.Turned(m, new Vector3(0, 160, 0), new[] { (150f, 0f), (110f, 40f), (80f, 60f), (80f, 230f), (130f, 260f), (240f, 270f), (250f, 280f), (250f, WindingPlatformY - 160f - 10f), (220f, WindingPlatformY - 160f), (0f, WindingPlatformY - 160f) }, 10,
            EgBrass);
        Cog(m, 0, new Frame(new Vector3(0, WindingPlatformY - 40, 0), X, -Z, Y), 0, 0, 300, 18, 0, EgBrassDark);
        // the frame behind: two posts and a crossbeam
        foreach (var x in new[] { -420f, 420f })
        {
            Block(m, new(x - 40, 160, -440), new(x + 40, 1380, -360), EgIron, seen, chamfer: 10);
            HotelKit.Turned(m, new Vector3(x, 1380, -400), new[] { (50f, 0f), (50f, 20f), (30f, 40f), (0f, 70f) }, 6, EgBrass);
        }
        Block(m, new(-460, 1240, -450), new(460, 1320, -350), EgIron, seen, chamfer: 12);
        // the great gear wheel (on its axle in the frame), its spokes, the crank and its red knob; the pinion; the winding shaft to the hen
        {
            var c = new Vector3(-80, 820, -330);
            var f = new Frame(c, X, Y, Z);
            Cog(m, 0, f, 0, 0, 360, 24, 40, EgBrass);
            HotelKit.Lathe(m, c, Z, X, Y, new[] { (0f, -10f), (300f, -10f), (300f, 4f), (0f, 4f) }, 12, _ => EgBrassDark);
            foreach (var a in new[] { 0f, 60f, 120f })
            {
                var dir = new Vector3(MathF.Cos(a * MathF.PI / 180), MathF.Sin(a * MathF.PI / 180), 0);
                HotelKit.Rod(m, c - dir * 290 + Z * 8, c + dir * 290 + Z * 8, 22, EgBrass, 4);
            }
            HotelKit.Lathe(m, c, Z, X, Y, new[] { (70f, 0f), (70f, 40f), (40f, 60f), (24f, 60f), (24f, 120f), (0f, 120f) }, 8, _ => EgBrassDark);
            var arm0 = c + Z * 110;
            var arm1 = arm0 + new Vector3(250, -150, 0);
            Block(m, Vector3.Min(arm0, arm1) + new Vector3(-20, -20, -12), Vector3.Max(arm0, arm1) + new Vector3(20, 20, 12), EgIron, seen);
            HotelKit.Rod(m, arm1, arm1 + Z * 150, 16, EgIron, 5);
            HotelKit.Turned(m, arm1 + Z * 150, new[] { (30f, 0f), (40f, 30f), (40f, 90f), (30f, 120f), (0f, 130f) }, 6, EgRed);
            // the pinion beside it, the shaft from it forward to the socket at the hen's key
            var p = new Vector3(330, 520, -330);
            Cog(m, 0, new Frame(p, X, Y, Z), 0, 0, 120, 10, 40, EgSteel, EgBrassDark);
            HotelKit.Lathe(m, new Vector3(0, 230 + WindingPlatformY - 40, -360), Z, X, Y, new[] { (0f, 0f), (26f, 0f), (26f, 100f), (40f, 110f), (40f, 140f), (20f, 150f), (0f, 150f) }, 6, k => k < 2 ? EgSteel : EgBrass);
            Block(m, new(-30, WindingPlatformY + 190, -380), new(330, WindingPlatformY + 250, -340), EgSteelDark, seen);
        }
        // the tension gauge on the east post, the ratchet's pawl, the lever
        {
            var g = new Vector3(420, 1060, -350);
            Lathe(m, 0, g, Z, X, Y, new[] { (110f, 0f), (110f, 24f), (92f, 34f), (0f, 34f) }, 10, k => k == 2 ? EgDial : EgBrass);
            Decal(m, 0, new Frame(g + Z * 35, X, Y, Z), new (float, float)[] { (-5, 0), (5, 0), (62, 40) }, new Finish(70, 0.3f), unlit: true);
            Decal(m, 0, new Frame(g + Z * 35, X, Y, Z), new (float, float)[] { (30, -70), (80, -40), (70, -30), (25, -58) }, new Finish(EgGlowRed, 0), unlit: true);
            HotelKit.Rod(m, new(380, 160, 300), new(330, 700, 300), 16, EgIron, 5);
            HotelKit.Orb(m, new(330, 715, 300), 36, EgRed, 6, 3);
        }
        // a box of spare keys at its front: a tray, the red keys in it
        {
            var b = new Vector3(-360, 120, 300);
            Block(m, b + new Vector3(-120, 40, -40), b + new Vector3(120, 120, 80), EgWood, seen);
            foreach (var k in new[] { -70f, 0f, 70f })
            {
                var f = new Frame(b + new Vector3(k, 140, 20), X, Vector3.Normalize(new Vector3(0, 0.4f, 1)), Vector3.Normalize(new Vector3(0, 1, -0.4f)));
                foreach (var s in new[] { -1f, 1f })
                    Plate(m, 0, f, new (float, float)[] { (-6, s * 6), (6, s * 6), (22, s * 34), (0, s * 44), (-22, s * 34) }, 8, 8, EgRed);
            }
        }
        return m.ToBody(header);
    }

    // ---- the repair bench (128): against the rock (z 0) facing +z: a heavy timber bench on iron legs, its drawers; a pegboard behind with
    // spanners, a saw and a coil of spring hung on it; on the bench a vice, a clockwork hen's shell opened (its plates off, its spring and
    // gears showing), springs, cogs and a spare goggled head, an oil can, a hammer; a work lamp on its arm, glowing
    private static Body BuildRepairBench(byte[] header)
    {
        var m = new CarMesh("the repair bench", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        const float h = BenchHalf, d = BenchDepth, top = BenchTop;
        foreach (var x in new[] { -h + 60, h - 60 })
        foreach (var z in new[] { 100f, d - 80 })
            Block(m, new(x - 30, 0, z - 30), new(x + 30, top - 80, z + 30), EgIron, seen);
        Block(m, new(-h + 40, 150, 80), new(h - 40, 190, d - 50), EgIron, seen);
        Block(m, new(-h, top - 80, 0), new(h, top, d), EgWood, seen, chamfer: 16);
        // the drawers under the top
        foreach (var x in new[] { -h + 120, 120f })
        {
            Block(m, new(x, top - 300, 60), new(x + 460, top - 90, d - 40), EgWoodDark, seen);
            Block(m, new(x + 180, top - 210, d - 40), new(x + 280, top - 180, d - 20), EgBrass, seen);
        }
        // the pegboard on the rock: its board, its frame, what hangs on it
        Block(m, new(-h, top, 0), new(h, top + 860, 40), EgWoodDark, Sides.Front | Sides.Top | Sides.Right);
        var board = new Frame(new Vector3(0, top, 41), X, Y, Z);
        foreach (var (x, len, r) in new[] { (-520f, 300f, 26f), (-450f, 340f, 30f), (-380f, 380f, 34f), (-300f, 420f, 38f) })
        {
            Plate(m, 0, board, new (float, float)[] { (x - 9, 740 - len), (x + 9, 740 - len), (x + 9, 720), (x - 9, 720) }, 8, 8, EgSteel);
            Plate(m, 0, board, Round(x, 740 - len, r, r, 6), 8, 8, EgSteel);
        }
        // the saw, the coil of spring (rings), a wing panel template
        Plate(m, 0, board, new (float, float)[] { (-160, 440), (120, 520), (130, 600), (-170, 560) }, 6, 6, EgSteel);
        Plate(m, 0, board, new (float, float)[] { (120, 520), (200, 520), (210, 620), (130, 600) }, 10, 10, EgWood);
        for (var k = 0; k < 3; k++)
            HotelKit.Lathe(m, new Vector3(420, top + 420 + k * 42, 80), Y, X, Z, new[] { (90f, 0f), (100f, 14f), (90f, 28f), (80f, 14f), (90f, 0f) }, 6, _ => EgCopper);
        Plate(m, 0, board.Up(2), new (float, float)[] { (230, 660), (330, 700), (420, 690), (500, 640), (430, 600), (300, 610) }, 8, 8, EgBrass);
        // the vice at the west end
        {
            var v = new Vector3(-h + 160, top, d - 140);
            Block(m, v + new Vector3(-90, 0, -120), v + new Vector3(90, 150, 40), EgSteelDark, seen, chamfer: 10);
            Block(m, v + new Vector3(-90, 40, 40), v + new Vector3(90, 150, 110), EgSteelDark, seen, chamfer: 10);
            HotelKit.Rod(m, v + new Vector3(0, 90, 110), v + new Vector3(0, 90, 260), 14, EgSteel, 5);
            HotelKit.Rod(m, v + new Vector3(-90, 90, 250), v + new Vector3(90, 90, 250), 10, EgSteel, 4);
        }
        // the opened hen on the bench: her shell's lower half, her mainspring and gears showing in it, her plates laid by, a spare head
        {
            var c = new Vector3(60, top, 420);
            HotelKit.Lathe(m, c + Y * 10, Z, X, Y, new[] { (0f, -150f), (60f, -140f), (100f, -90f), (110f, 0f), (100f, 90f), (60f, 140f), (0f, 150f) }, 8, _ => EgBrass);
            // (her open top: the dark inside, the spring's coil, two gears)
            HotelKit.Face(m, EgInside, Y, c + new Vector3(-90, 112, -120), c + new Vector3(90, 112, -120), c + new Vector3(90, 112, 120), c + new Vector3(-90, 112, 120));
            for (var k = 0; k < 3; k++)
                HotelKit.Lathe(m, c + new Vector3(-20, 112 + k * 14, -20), Y, X, Z, new[] { (60f - k * 14, 0f), (64f - k * 14, 7f), (60f - k * 14, 14f) }, 8, _ => EgSteel);
            Cog(m, 0, new Frame(c + new Vector3(50, 120, 60), X, -Z, Y), 0, 0, 46, 8, 0, EgBrass);
            Cog(m, 0, new Frame(c + new Vector3(30, 130, -80), X, -Z, Y), 0, 0, 30, 6, 0, EgCopper);
            // a plate laid by, a spare head with its goggles
            Plate(m, 0, new Frame(c + new Vector3(220, 12, 0), X, Z, -Y), Round(0, 0, 100, 70, 7), 12, 12, EgBrass);
            var head = c + new Vector3(-280, 60, 80);
            HotelKit.Orb(m, head, 60, EgSteel, 7, 3);
            foreach (var s in new[] { -1f, 1f }) Lathe(m, 0, head + new Vector3(s * 30, 10, 50), Z, X, Y, new[] { (24f, 0f), (26f, 16f), (0f, 20f) }, 6, k => k == 1 ? new Finish(196, 0.55f) : EgBrass);
            foreach (var (z0, z1, zt, yt) in new[] { (-40f, -5f, -25f, 110f), (-8f, 28f, 12f, 120f) })
                foreach (var s in new[] { 1f, -1f })
                    Decal(m, 0, new Frame(head + new Vector3(s * 6, 0, 0), -Z, Y, X * s), new (float, float)[] { (z0, 50), (z1, 50), (zt, yt) }, new Finish(67, 0.7f));
        }
        // springs and cogs lying about, an oil can, a hammer
        foreach (var (x, z, r, n, f) in new[] { (380f, 520f, 64f, 8, EgBrass), (480f, 300f, 40f, 6, EgCopper), (300f, 660f, 30f, 6, EgSteel) })
            Cog(m, 0, new Frame(new Vector3(x, top + 4, z), X, -Z, Y), 0, 0, r, n, 0, f);
        for (var k = 0; k < 3; k++)
            HotelKit.Lathe(m, new Vector3(-380 + k * 26, top + 40, 260), X, Y, Z, new[] { (34f, 0f), (40f, 10f), (34f, 20f) }, 6, _ => EgSteel);
        {
            var o = new Vector3(520, top, 620);
            HotelKit.Turned(m, o, new[] { (70f, 0f), (74f, 10f), (74f, 90f), (50f, 120f), (16f, 140f), (12f, 200f), (0f, 204f) }, 8, EgCopper);
            HotelKit.Rod(m, o + new Vector3(0, 110, 40), o + new Vector3(0, 170, 170), 8, EgCopper, 4);
        }
        HotelKit.Rod(m, new(-200, top + 20, 650), new(80, top + 20, 700), 12, EgWood, 4);
        Block(m, new(-240, top, 620), new(-160, top + 50, 700), EgIron, seen);
        // the work lamp: its clamp at the east end, its arm up and over, its shade, the bulb glowing
        {
            var b = new Vector3(h - 120, top, 120);
            Block(m, b + new Vector3(-40, 0, -40), b + new Vector3(40, 60, 40), EgIron, seen);
            var elbow = b + new Vector3(0, 600, 120);
            var head = elbow + new Vector3(-280, -40, 160);
            HotelKit.Rod(m, b + Y * 60, elbow, 12, EgGreen, 4);
            HotelKit.Rod(m, elbow, head, 12, EgGreen, 4);
            HotelKit.Orb(m, elbow, 22, EgBrass, 5, 2);
            HotelKit.Lathe(m, head, -Y, X, Z, new[] { (30f, -20f), (40f, 0f), (110f, 110f), (120f, 120f), (0f, 120f) }, 8, k => k == 3 ? new Finish(EgGlowYellow, 0) : EgGreen);
        }
        return m.ToBody(header);
    }

    // ---- the feed hopper (129) and its chain trough: facing +z, its back on the rock (z 0); at x 0 the hopper -- a riveted steel bin on four
    // legs, heaped with nuts and bolts (the hens' feed), its funnel down to the trough's head with a crank -- and the chain trough running
    // TroughLength east (+x) along TroughZ: a steel trough on its feet, the chain's links in it among scattered nuts and washers, a corner
    // wheel at its end; sacks of bolts at the hopper's foot, a scoop
    private static Body BuildFeedHopper(byte[] header)
    {
        var m = new CarMesh("the feed hopper", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        const float h = HopperHalf, binLo = 1100, binHi = 1850, cz = 480;
        foreach (var (x, z) in new[] { (-h + 40, cz - h + 40), (h - 40, cz - h + 40), (-h + 40, cz + h - 40), (h - 40, cz + h - 40) })
            Block(m, new(x - 26, 0, z - 26), new(x + 26, binLo, z + 26), EgIron, seen);
        // the bin: its walls (steel, rivet strips), its brass rim, the funnel under it
        Block(m, new(-h, binLo, cz - h), new(h, binHi, cz + h), EgSteel, Sides.Front | Sides.Right);
        Block(m, new(-h - 20, binHi - 40, cz + h), new(h + 20, binHi + 30, cz + h + 20), EgBrass, seen, chamfer: 10);
        Block(m, new(h, binHi - 40, cz - h - 20), new(h + 20, binHi + 30, cz + h), EgBrass, Sides.Top | Sides.Right);
        foreach (var y in new[] { binLo + 250, binLo + 500 })
            for (var k = 0; k < 6; k++)
                Rivet(m, 0, new Vector3(-h + 80 + k * (2 * h - 160) / 5, y, cz + h + 1), Z, 14, EgBrassDark, 4);
        HotelKit.Lathe(m, new Vector3(0, binLo, cz), -Y, X * 1.0f, Z * 1.0f, new[] { (h * 1.3f, 0f), (h * 0.9f, 260f), (140f, 560f), (110f, 640f), (110f, 700f) }, 4, k => k == 3 ? EgBrass : EgSteelDark, 0.5f);
        // the heap of nuts and bolts in it: a mound, nuts (hex rings) and bolts lying on it
        HotelKit.Turned(m, new Vector3(0, binHi - 20, cz), new[] { (h * 1.25f, 0f), (h * 0.9f, 90f), (h * 0.5f, 150f), (0f, 170f) }, 8, new Finish(51, 0.5f), 0.5f);
        for (var k = 0; k < 9; k++)
        {
            var a = k * 2.4f; var r = 60 + (k * 47 % 240);
            var p = new Vector3(MathF.Cos(a) * r, binHi + 150 - r * 0.45f, cz + MathF.Sin(a) * r);
            if (k % 3 == 0) HotelKit.Rod(m, p, p + new Vector3(MathF.Cos(a + 1.3f) * 110, 10, MathF.Sin(a + 1.3f) * 110), 11, k % 2 == 0 ? EgSteel : EgBrass, 5);
            else HotelKit.Lathe(m, p, Y, X, Z, new[] { (0f, 0f), (28f, 0f), (28f, 16f), (12f, 16f), (12f, 18f) }, 6, _ => k % 2 == 0 ? EgBrass : EgSteel);
        }
        // the trough's head under the funnel, its crank
        Block(m, new(-200, 0, TroughZ - 160), new(260, 380, TroughZ + 160), EgSteelDark, seen, chamfer: 16);
        Cog(m, 0, new Frame(new Vector3(0, 0, TroughZ + 161), X, Y, Z), 0, 220, 110, 10, 0, EgBrass, EgBrassDark);
        HotelKit.Rod(m, new(0, 220, TroughZ + 170), new(120, 320, TroughZ + 240), 10, EgIron, 4);
        HotelKit.Orb(m, new(120, 330, TroughZ + 250), 24, EgRed, 5, 2);
        // the trough: its sides, the chain's links along it, nuts in it, its feet; the corner wheel at its end
        const float t0 = 260, t1 = TroughLength;
        Block(m, new(t0, 160, TroughZ - 110), new(t1, 280, TroughZ - 80), EgSteel, seen, chamfer: 8);
        Block(m, new(t0, 160, TroughZ + 80), new(t1, 280, TroughZ + 110), EgSteel, seen, chamfer: 8);
        HotelKit.Face(m, EgIron, Y, new(t0, 180, TroughZ - 80), new(t1, 180, TroughZ - 80), new(t1, 180, TroughZ + 80), new(t0, 180, TroughZ + 80));
        for (var x = t0 + 60; x < t1 - 60; x += 130)
            HotelKit.Face(m, EgSteelDark, Y, new(x, 190, TroughZ - 22), new(x + 90, 190, TroughZ - 22), new(x + 90, 190, TroughZ + 22), new(x, 190, TroughZ + 22));
        for (var k = 0; k < 10; k++)
        {
            var x = t0 + 200 + k * 270;
            HotelKit.Lathe(m, new Vector3(x, 190, TroughZ - 40 + (k * 37 % 80)), Y, X, Z, new[] { (0f, 0f), (24f, 0f), (24f, 14f), (10f, 14f), (10f, 16f) }, 6, _ => k % 2 == 0 ? EgBrass : EgSteel);
        }
        for (var x = t0 + 300; x < t1; x += 900)
            Block(m, new(x - 30, 0, TroughZ - 120), new(x + 30, 160, TroughZ + 120), EgIron, Sides.Front | Sides.Right);
        HotelKit.Lathe(m, new Vector3(t1 + 40, 160, TroughZ), Y, X, Z, new[] { (0f, 0f), (170f, 0f), (170f, 140f), (60f, 160f), (0f, 170f) }, 10, k => k == 1 ? EgSteelDark : EgBrass);
        // sacks of bolts by the hopper, a scoop on them
        foreach (var (x, z, turn) in new[] { (-h - 250, 380f, 0.2f), (-h - 210, 780f, -0.3f) })
        {
            HotelKit.Cushion(m, new Vector3(x, 200, z), new Vector3(220, 200, 150), 2.6f, EgCanvas, 8, 4);
            HotelKit.Turned(m, new Vector3(x, 380, z), new[] { (110f, 0f), (70f, 50f), (90f, 80f), (0f, 90f) }, 6, EgCanvas);
        }
        HotelKit.Lathe(m, new Vector3(-h - 400, 470, 560), X, Y, Z, new[] { (0f, 0f), (60f, 0f), (70f, 160f), (20f, 170f), (14f, 300f), (0f, 310f) }, 6, k => k < 2 ? EgSteel : EgWood);
        return m.ToBody(header);
    }

    // ---- the oil-can drinker line (130): an oil tank on its stand at x 0 (a brass drum with a sight glass and a regulator's dial), its pipe
    // running DrinkerLength along x at a hen's head's height on T-posts, a drip nipple every 250 with a little cup under it, and the long drip
    // trough of oil beneath; facing +z, the line along z 0
    private static Body BuildOilDrinker(byte[] header)
    {
        var m = new CarMesh("the oil drinker line", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        const float pipeY = 470, len = DrinkerLength;
        // the tank
        foreach (var x in new[] { -320f, -80f })
        foreach (var z in new[] { -100f, 100f })
            Block(m, new(x - 20, 0, z - 20), new(x + 20, 520, z + 20), EgIron, seen);
        HotelKit.Lathe(m, new Vector3(-400, 680, 0), X, Y, Z, new[] { (0f, 0f), (150f, 0f), (170f, 20f), (170f, 300f), (150f, 320f), (0f, 320f) }, 10, k => k is 0 or 4 ? EgBrassDark : EgBrass);
        foreach (var x in new[] { -330f, -170f }) HotelKit.Lathe(m, new Vector3(x, 680, 0), X, Y, Z, new[] { (174f, 0f), (174f, 20f) }, 10, _ => EgIron);
        Decal(m, 0, new Frame(new Vector3(-250, 680, 171), X, Y, Z), new (float, float)[] { (-14, -100), (14, -100), (14, 100), (-14, 100) }, new Finish(EgGlowAmber, 0), unlit: true);
        HotelKit.Turned(m, new Vector3(-250, 850, 0), new[] { (40f, 0f), (40f, 40f), (60f, 50f), (60f, 70f), (0f, 80f) }, 6, EgBrass);
        Lathe(m, 0, new Vector3(-40, 640, 0), X, Y, Z, new[] { (0f, -20f), (70f, -20f), (70f, 10f), (58f, 18f), (0f, 18f) }, 8, k => k == 3 ? EgDial : EgBrass);
        HotelKit.Rod(m, new(-60, 600, 0), new(0, pipeY, 0), 16, EgCopper, 5);
        // the pipe, its posts, nipples and cups
        HotelKit.Rod(m, new(0, pipeY, 0), new(len, pipeY, 0), 18, EgCopper, 6);
        for (var x = 700f; x < len; x += 1000)
        {
            Block(m, new(x - 18, 0, -18), new(x + 18, pipeY - 10, 18), EgIron, seen);
            Block(m, new(x - 60, 0, -60), new(x + 60, 30, 60), EgIron, seen);
        }
        for (var x = 200f; x < len - 50; x += 250)
        {
            HotelKit.Lathe(m, new Vector3(x, pipeY - 16, 0), -Y, X, Z, new[] { (14f, 0f), (14f, 30f), (6f, 50f), (0f, 56f) }, 5, _ => EgBrass);
            HotelKit.Turned(m, new Vector3(x, pipeY - 150, 0), new[] { (12f, 0f), (36f, 30f), (30f, 34f), (0f, 30f) }, 5, EgBrassDark);
        }
        // the drip trough below, its oil
        Block(m, new(150, 0, -110), new(len - 60, 110, -80), EgSteel, seen, chamfer: 6);
        Block(m, new(150, 0, 80), new(len - 60, 110, 110), EgSteel, seen, chamfer: 6);
        HotelKit.Face(m, EgOil, Y, new(150, 80, -80), new(len - 60, 80, -80), new(len - 60, 80, 80), new(150, 80, 80));
        Block(m, new(len - 60, 0, -110), new(len - 30, 110, 110), EgSteel, seen);
        // oil cans waiting by the tank
        foreach (var (x, z) in new[] { (-560f, 160f), (-420f, 230f) })
        {
            HotelKit.Turned(m, new Vector3(x, 0, z), new[] { (60f, 0f), (62f, 10f), (62f, 120f), (40f, 150f), (14f, 160f), (12f, 210f), (0f, 212f) }, 7, EgRed);
            HotelKit.Rod(m, new(x, 120, z + 40), new(x + 10, 190, z + 130), 7, EgBrass, 4);
        }
        return m.ToBody(header);
    }

    // ---- the A-frame perch by a dust bath (131): facing +z; at x PerchX an A-frame of two ladders leaning together, its rungs steel rails
    // with brass end caps, the top one PerchRungY... and two lower; east of it the dust bath -- a low timber box of grey dust and straw,
    // a hen's hollows in it, a brush and a scattered washer or two
    private static Body BuildPerchDustBath(byte[] header)
    {
        var m = new CarMesh("the perch and dust bath", new[] { -1 }) { Limit = 1100 };
        const Sides seen = Sides.Top | Sides.Front | Sides.Right;
        const float half = 600, foot = 480;
        float top = PerchRungY + 300;
        // the A-frame's four legs (two each side), its rungs from end to end
        foreach (var x in new[] { PerchX - half, PerchX + half })
            foreach (var s in new[] { -1f, 1f })
                HotelKit.Rod(m, new(x, 0, s * foot), new(x, top, s * 30), 20, EgIron, 5);
        foreach (var (y, z) in new[] { (top - 20, 0f), (PerchRungY, 160f), (PerchRungY - 280, 320f), (PerchRungY, -160f), (PerchRungY - 280, -320f) })
        {
            HotelKit.Rod(m, new(PerchX - half - 40, y, z), new(PerchX + half + 40, y, z), 22, EgSteel, 6);
            foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, new(PerchX + s * (half + 50), y, z), 28, EgBrass, 6, 2);
        }
        // the dust bath: its box, the dust, hollows, straw
        {
            float x0 = 100, x1 = 1150, z0 = -480, z1 = 480;
            Block(m, new(x0, 0, z0), new(x1, 180, z0 + 40), EgWood, seen, chamfer: 8);
            Block(m, new(x0, 0, z1 - 40), new(x1, 180, z1), EgWood, seen, chamfer: 8);
            Block(m, new(x0, 0, z0), new(x0 + 40, 180, z1), EgWood, seen, chamfer: 8);
            Block(m, new(x1 - 40, 0, z0), new(x1, 180, z1), EgWood, seen, chamfer: 8);
            HotelKit.Tiles(m, new Finish(227, 0.5f), Y, new(x0 + 40, 140, z0 + 40), new(x1 - 40, 140, z0 + 40), new(x1 - 40, 140, z1 - 40), new(x0 + 40, 140, z1 - 40), 5, 4,
                (i, j) => (i * 7 + j * 3) % 5 == 0 ? 227 : 226);
            foreach (var (x, z) in new[] { (380f, -120f), (820f, 150f) })
                HotelKit.Lathe(m, new Vector3(x, 141, z), -Y, X, Z, new[] { (130f, 0f), (90f, 30f), (0f, 40f) }, 8, _ => new Finish(225, 0.45f));
            HotelKit.Rod(m, new(x1 - 200, 190, z0 + 20), new(x1 + 160, 40, z0 - 160), 12, EgWood, 4);
            HotelKit.Cushion(m, new Vector3(x1 + 200, 40, z0 - 180), new Vector3(90, 40, 50), 3, EgStrawDark, 6, 3);
        }
        return m.ToBody(header);
    }

    // ---- the brooder (132): a low ring of steel sheet BrooderRadius round, straw inside, a chick feeder and drinker in the middle, five
    // clockwork chicks (little brass and copper balls with goggles and keys), and a heat lamp on its tall stand at the ring's north-east, its arm
    // over the middle, its red-glowing bulb in a reflector hood
    private static Body BuildBrooder(byte[] header)
    {
        var m = new CarMesh("the brooder", new[] { -1 }) { Limit = 1100 };
        const float r = BrooderRadius;
        // the ring: a band of steel (seen inside and out), its rolled rim
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (r, 0f), (r, 260f), (r + 14, 270f), (r + 14, 286f), (r - 14, 286f), (r - 14, 270f), (r - 14, 10f) }, 18, k => k is 2 or 3 or 4 ? EgBrass : EgSteel);
        HotelKit.Tiles(m, EgStraw, Y, new(-r * 0.7f, 12, -r * 0.7f), new(r * 0.7f, 12, -r * 0.7f), new(r * 0.7f, 12, r * 0.7f), new(-r * 0.7f, 12, r * 0.7f), 4, 4, (i, j) => (i + j) % 2 == 0 ? 101 : 99);
        // the feeder (a round pan) and the drinker (a bell)
        HotelKit.Turned(m, new Vector3(-150, 12, 120), new[] { (130f, 0f), (140f, 40f), (110f, 40f), (110f, 20f), (40f, 20f), (40f, 120f), (0f, 130f) }, 8, EgSteel);
        HotelKit.Turned(m, new Vector3(220, 12, -80), new[] { (110f, 0f), (110f, 30f), (60f, 40f), (60f, 180f), (20f, 230f), (0f, 236f) }, 8, EgBrass);
        // the chicks
        foreach (var (x, z, a, look) in new[] { (-380f, -200f, 0.6f, 0), (60f, -380f, 2.2f, 1), (400f, 230f, -1.8f, 2), (-120f, 420f, 3.0f, 0), (-420f, 180f, -0.4f, 1) })
        {
            var from = m.Count;
            var main = look switch { 1 => EggKit.Copper, 2 => EggKit.Steel, _ => EggKit.Brass };
            HotelKit.Orb(m, new Vector3(0, 70, 0), 62, main, 7, 3, 1.05f);
            HotelKit.Orb(m, new Vector3(0, 150, 40), 42, main, 6, 3);
            foreach (var s in new[] { -1f, 1f }) Lathe(m, 0, new Vector3(s * 20, 160, 74), Z, X, Y, new[] { (15f, 0f), (15f, 8f), (0f, 10f) }, 5, k => k == 1 ? new Finish(196, 0.55f) : EggKit.Brass);
            HotelKit.Lathe(m, new Vector3(0, 140, 78), Z, X * 0.8f, Y, new[] { (12f, 0f), (0f, 26f) }, 4, _ => new Finish(102, 0.55f));
            Plate(m, 0, new Frame(new Vector3(0, 100, -70), -X, Y, -Z), new (float, float)[] { (-4, 0), (4, 0), (14, 34), (0, 40), (-14, 34) }, 6, 6, new Finish(67, 0.7f), back: true);
            foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, new Vector3(s * 22, 14, 10), new Vector3(s * 26, 0, 40), 6, EgSteel, 3);
            var c = MathF.Cos(a); var sn = MathF.Sin(a);
            m.MoveFrom(from, p => new Vector3(x + p.X * c + p.Z * sn, 12 + p.Y, z - p.X * sn + p.Z * c));
        }
        // the heat lamp: its base on the floor outside the ring (north-east), the stand, the arm over the middle, the hood and its bulb
        {
            var b = new Vector3(r * 0.78f + 160, 0, -r * 0.78f - 160);
            HotelKit.Turned(m, b, new[] { (140f, 0f), (140f, 30f), (60f, 50f), (30f, 60f), (0f, 64f) }, 8, EgIron);
            HotelKit.Rod(m, b, b + Y * 1700, 20, EgIron, 5);
            HotelKit.Orb(m, b + Y * 1700, 30, EgBrass, 6, 2);
            var hood = new Vector3(0, 1250, 0);
            HotelKit.Rod(m, b + Y * 1690, hood + Y * 160, 14, EgIron, 4);
            HotelKit.Rod(m, hood + Y * 160, hood + Y * 80, 8, EgBlack, 3);
            HotelKit.Lathe(m, hood, -Y, X, Z, new[] { (0f, -90f), (40f, -80f), (100f, -20f), (190f, 100f), (200f, 120f), (170f, 112f), (90f, 0f), (0f, -20f) }, 10,
                k => k is 4 or 5 or 6 ? new Finish(EgGlowOrange, 0) : EgCopper);
            HotelKit.Orb(m, hood - Y * 150, 60, new Finish(EgGlowRed, 0), 8, 3);
        }
        return m.ToBody(header);
    }

    // ---- the pen's fence (133, 134): `length` along x, facing +z: a low fence of timber posts with brass caps every 620 or so, two steel
    // rails and the wire mesh between them (see-through)
    private static Body BuildPenFence(byte[] header, int length)
    {
        var m = new CarMesh($"the pen's fence ({length})", new[] { -1 }) { Limit = 1100 };
        const float height = 480;
        var half = length / 2f;
        var n = Math.Max(2, (int)MathF.Round(length / 620f));
        for (var k = 0; k <= n; k++)
        {
            var x = -half + length * k / (float)n;
            Block(m, new(x - 32, 0, -32), new(x + 32, height, 32), EgWood, Sides.Front | Sides.Left | Sides.Right);
            HotelKit.Turned(m, new Vector3(x, height, 0), new[] { (44f, 0f), (44f, 14f), (30f, 30f), (0f, 44f) }, 4, EgBrass, 0.5f);
        }
        foreach (var y in new[] { 120f, height - 60 })
            Block(m, new(-half, y - 22, 34), new(half, y + 22, 50), EgSteel, Sides.Top | Sides.Front, chamfer: 8);
        // the mesh: a see-through grey pane between the rails, in panels between the posts
        for (var k = 0; k < n; k++)
        {
            float xa = -half + length * k / (float)n + 34, xb = -half + length * (k + 1) / (float)n - 34;
            m.Pane(0, 52, new(xa, 30, 20), new(xb, 30, 20), new(xb, height - 40, 20), new(xa, height - 40, 20));
        }
        return m.ToBody(header);
    }

    // ---- three eggs riding the belt (135): lying along z, one behind another, on the belt's top (their feet on y 0); moved along the belt
    // by their track (FarmRoom.Hens)
    private static Body BuildEggRun(byte[] header)
    {
        var m = new CarMesh("three eggs on the belt", new[] { -1 });
        foreach (var (z, look, wob) in new[] { (-200f, 0, 0.12f), (0f, 2, -0.08f), (200f, 1, 0.05f) })
            Egg(m, 0, new Vector3(wob * 200, 50, z - 70), Vector3.Normalize(new Vector3(wob, 0, 1)), 150, 50, EggLooks[look], 0, 0.5f);
        return m.ToBody(header);
    }
}

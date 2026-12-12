using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's workshop (FarmProps.Eggs has the family's numbers and finishes): the winding station -- the big key machine on its dais
// (an owl stood on the brass turntable, its key in the machine's coupling behind it; the machine's green cast standards, its shaft turned
// by a chain from the motor, a flywheel at one end and a giant brass key at the other, its lamp on an arm over the turntable, its
// lectern, the queue's stanchions) -- the repair bench against the north rock (the tool board over it, the vice, the parts bins, oil
// cans, the magnifier lamp; the opened owl on its stand is FarmAnimals.OwlOpened, stood on it), and the parts cabinet (its many drawers,
// one pulled out full of cogs; spare goggles on top).
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> OwlWorkBodies => new (int, string, Func<byte[], Body>)[]
    {
        (WindingStation, "the owls' winding station: the big key machine", BuildWindingStation),
        (RepairBench, "the owl mechanic's repair bench", BuildRepairBench),
        (PartsCabinet, "the cabinet of owl parts", BuildPartsCabinet),
        (WindingControls, "the winding station's controls", BuildWindingControls),
        (ToolBoard, "the owl mechanic's tool board", BuildToolBoard),
    };

    // the winding station: its origin the turntable's middle on the dais, its top TurntableTop (the owl stands on it, facing +z, its key
    // in the coupling behind it); its machine behind, from z MachineFront back; the lamp's place over the turntable (for its pool)
    public const int TurntableTop = 70, MachineFront = -330, WindingLampX = 150, WindingLampZ = -60;
    // the repair bench: its top's height, its half length; the place on it the opened owl stands (from the bench's origin)
    public const int BenchTop = 850, BenchHalf = 700, BenchOwlX = -80, BenchOwlZ = 400, BenchLampX = 420, BenchLampZ = 380;

    // (boxes: the winding station's only its machine, and no higher than the turntable, so the owl on the turntable is drawn over it)
    private static short[]? OwlWorkBox(int generic) => generic switch
    {
        WindingStation => Bx(-780, 0, -1150, 780, TurntableTop, MachineFront),
        RepairBench => Bx(-BenchHalf - 20, 0, 0, BenchHalf + 20, 1400, 1000),
        ToolBoard => Bx(-BenchHalf, 900, 0, BenchHalf, 1950, 120),
        WindingControls => Bx(-520, 0, -200, 260, 1250, 200),
        PartsCabinet => Bx(-520, 0, 0, 520, 2100, 560),
        _ => null,
    };

    // ---- the winding station (131) ------------------------------------------------------------------------------------------------------
    private static Body BuildWindingStation(byte[] header)
    {
        var m = new CarMesh("the winding station", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // the turntable: its iron foot, its brass top with a ring of rivets, a pointer on its rim
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (460f, 0f), (460f, 22f), (430f, 30f), (430f, TurntableTop - 14), (400f, TurntableTop), (0f, TurntableTop) }, 12,
            k => k == 4 ? EgBrass : k >= 2 ? EgBrassDark : EgIron);
        for (var k = 0; k < 6; k++)
        {
            var a = k * MathF.Tau / 6;
            Rivet(m, 0, new Vector3(360 * MathF.Cos(a), TurntableTop + 1, 360 * MathF.Sin(a)), Y, 14, EgBrassDark);
        }
        // the machine's foot, its two cast standards, the shaft across them
        const float sz = -760, sy = 1260;
        Bevel(m, new Vector3(-760, 0, -1120), new Vector3(760, 100, -380), 20, EgIronDark, EgIron);
        foreach (var x in new[] { -560f, 560f })
        {
            var f = new Frame(new Vector3(x + 45, 100, sz), Z, Y, X);
            Plate(m, 0, f, new (float, float)[] { (-330, 0), (330, 0), (110, sy - 40), (60, sy + 120), (-60, sy + 120), (-110, sy - 40) }, 90, 24, EgGreen, EgGreenDark);
            Lathe(m, 0, new Vector3(x + 45, sy, sz), X, Z, Y, new[] { (0f, 0f), (96f, 0f), (96f, 50f), (0f, 50f) }, 8, _ => EgBrassDark);
        }
        Rod(m, 0, new Vector3(-700, sy, sz), new Vector3(700, sy, sz), 46, EgSteelLight, 8, false);
        // the flywheel at the west end: its rim (inside and out), its spokes, its hub
        {
            var c = new Vector3(-700, sy, sz);
            HotelKit.Lathe(m, c, -X, Z, Y, new[] { (370f, 0f), (420f, 12f), (420f, 78f), (370f, 90f), (370f, 0f) }, 12, k => k == 1 ? EgGreen : k == 3 ? EgGreenDark : EgSteel);
            for (var k = 0; k < 4; k++)
            {
                var a = k * MathF.Tau / 4 + 0.4f;
                var d = new Vector3(0, MathF.Sin(a), MathF.Cos(a));
                Beam(m, c - X * 45 + d * 70, c - X * 45 + d * 380, X, 40, 60, 0, EgGreenDark);
            }
            HotelKit.Lathe(m, c, -X, Z, Y, new[] { (0f, 0f), (90f, 0f), (90f, 100f), (60f, 120f), (0f, 120f) }, 8, _ => EgBrassDark);
        }
        // the giant brass key at the east end: its stem, its bow's two lobes and boss, the lobes' holes
        {
            var c = new Vector3(660, sy, sz);
            Rod(m, 0, c, c + X * 140, 60, EgBrass, 8, false);
            var f = new Frame(c + X * 200, -Z, Y, X);
            foreach (var s in new[] { -1f, 1f })
            {
                Plate(m, 0, f, Round(s * 210, 60, 170, 170, 10), 60, 20, EgBrass, EgBrassDark);
                Decal(m, 0, f.Up(1), Round(s * 210, 60, 70, 70, 10), EgBrassDark);
            }
            Plate(m, 0, f.Up(16), Round(0, 0, 120, 120, 10), 76, 22, EgBrass, EgBrassDark);
            Plate(m, 0, f.Up(18), new (float, float)[] { (-60, -260), (60, -260), (60, 0), (-60, 0) }, 60, 16, EgBrass, EgBrassDark);
        }
        // the drive: the motor on the foot, its chain up to the shaft's sprocket
        HotelKit.Lathe(m, new Vector3(-260, 330, -980), X, Z, Y, new[] { (0f, 0f), (150f, 0f), (166f, 24f), (166f, 120f), (150f, 130f), (166f, 140f), (166f, 260f), (130f, 300f), (50f, 310f), (0f, 330f) }, 8,
            k => k is 3 or 4 ? EgGreenDark : k >= 7 ? EgSteel : EgGreen);
        Bevel(m, new Vector3(-330, 100, -1100), new Vector3(140, 170, -860), 10, EgIron);
        Cog(m, 0, new Frame(new Vector3(160, sy, sz + 2), X, Y, Z), 0, 0, 150, 10, 30, EgBrass, EgBrassDark);
        foreach (var s in new[] { -1f, 1f })
            Wire(m, new Vector3(120 + s * 10, 330 + s * 70, -980 + 230), new Vector3(160 + s * 10, sy + s * 150, sz + 40), 10, EgBlack);
        // the coupling: the gearbox on the shaft, the drop shaft down behind the owl, the bevel box, the spindle forward to the owl's key
        Bevel(m, new Vector3(-170, sy - 200, sz - 170), new Vector3(170, sy + 180, sz + 170), 30, EgGreen, EgGreenDark);
        Rod(m, 0, new Vector3(0, sy - 200, sz + 60), new Vector3(0, 520, sz + 60), 40, EgSteelLight, 8, false);
        Bevel(m, new Vector3(-120, 340, sz - 60), new Vector3(120, 560, sz + 190), 24, EgGreen, EgGreenDark);
        Lathe(m, 0, new Vector3(0, 392, sz + 190), Z, X, Y, new[] { (0f, 0f), (40f, 0f), (40f, 120f), (56f, 130f), (76f, 140f), (76f, 200f), (60f, 210f), (0f, 210f) }, 8,
            k => k >= 3 ? EgBrass : EgSteelLight);
        // the lamp on its arm from the east standard over the turntable: its enamel shade, its bulb
        {
            var top = new Vector3(605, sy + 120, sz);
            var hang = new Vector3(WindingLampX, 1820, WindingLampZ);
            Beam(m, top, top + Y * 520, X, 50, 50, 10, EgIron);
            Beam(m, top + Y * 520, hang + Y * 150, Y, 40, 40, 8, EgIron);
            Rod(m, 0, hang + Y * 150, hang + Y * 40, 10, EgIron, 5, false);
            HotelKit.Lathe(m, hang + Y * 40, -Y, X, Z, new[] { (0f, -20f), (50f, -20f), (70f, 0f), (230f, 150f), (250f, 170f) }, 12, k => k >= 2 ? EgGreen : EgGreenDark);
            GlowOrb(m, hang - Y * 120, 46, GlowYellow, GlowWhite, 6, 1.2f);
        }
        return Culled(m).ToBody(header);
    }

    // ---- the repair bench (132): against the north rock, its back on z 0 ----------------------------------------------------------------
    // A thick timber top (its boards a shade each, a steel edge along its front) on four steel legs, a shelf of parts bins under it (each its
    // colour and brass label), the vice at its east end; on the rock the tool board (spanners, screwdrivers, a hammer, springs, spare cogs
    // on their pegs, spare lenses); on the bench oil cans, cogs, a spring, a spare key, the magnifier lamp on its arm (its bulb lit). The
    // middle of the top is left clear for the opened owl on its stand (BenchOwlX, BenchOwlZ).
    private static Body BuildRepairBench(byte[] header)
    {
        var m = new CarMesh("the repair bench", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float h = BenchHalf, top = BenchTop, d = 720;
        Bevel(m, new Vector3(-h, top - 80, 20), new Vector3(h, top, d), 16, EgWood);
        HotelKit.Tiles(m, EgWood, Y, new(-h + 16, top + 1, 36), new(h - 16, top + 1, 36), new(h - 16, top + 1, d - 16), new(-h + 16, top + 1, d - 16), 1, 5,
            (_, j) => j % 2 == 0 ? EgWood.Colour : EgWoodDark.Colour + 1);
        AlongX(m, -h, h, top - 30, d + 6, 60, 14, 4, EgSteel);
        foreach (var x in new[] { -h + 60, h - 60 })
            foreach (var z in new[] { 90f, d - 60 })
                Post(m, new Vector3(x, 0, z), top - 80, 70, 70, 0, EgSteel);
        Block(m, new Vector3(-h + 30, 200, 60), new Vector3(h - 30, 230, d - 40), EgSteelDark, Sides.Lit);
        foreach (var (x, f) in new[] { (-480f, EgBlue), (-160f, EgRed), (160f, EgGreen), (480f, EgBlue) })
        {
            Block(m, new Vector3(x - 140, 230, 200), new Vector3(x + 140, 400, d - 60), f, Sides.Lit, chamfer: 14);
            Plate(m, 0, new Frame(new Vector3(x, 330, d - 59), X, Y, Z), new (float, float)[] { (-50, -24), (50, -24), (50, 24), (-50, 24) }, 6, 3, EgBrass);
        }
        // the vice at the east end
        {
            float vx = h - 160;
            Bevel(m, new Vector3(vx - 90, top, d - 260), new Vector3(vx + 90, top + 140, d - 40), 16, EgBlueDark, EgBlue);
            Bevel(m, new Vector3(vx - 110, top + 60, d - 40), new Vector3(vx + 110, top + 230, d + 20), 12, EgBlue);
            Bevel(m, new Vector3(vx - 110, top + 60, d + 70), new Vector3(vx + 110, top + 230, d + 130), 12, EgBlue);
            Rod(m, 0, new Vector3(vx, top + 120, d + 130), new Vector3(vx, top + 120, d + 260), 20, EgSteelLight, 6, false);
            Rod(m, 0, new Vector3(vx - 150, top + 120, d + 260), new Vector3(vx + 150, top + 120, d + 260), 12, EgSteelLight, 5);
        }
        // on the bench: oil cans, cogs, a spring, a spare key, the magnifier lamp
        foreach (var (x, z, s) in new[] { (-560f, 200f, 1f), (-430f, 300f, 0.8f) })
        {
            HotelKit.Turned(m, new Vector3(x, top, z), new[] { (0f, 0f), (90 * s, 0f), (96 * s, 10f), (96 * s, 120 * s), (60 * s, 170 * s), (20 * s, 190 * s), (0f, 190 * s) }, 8, EgRed);
            Rod(m, 0, new Vector3(x + 12 * s, top + 180 * s, z), new Vector3(x + 150 * s, top + 330 * s, z + 40), 9, EgBrass, 5, false);
        }
        foreach (var (x, z, r) in new[] { (300f, 560f, 70f), (420f, 640f, 50f) })
            Cog(m, 0, new Frame(new Vector3(x, top + 2, z), X, -Z, Y), 0, 0, r, 9, 0, EgBrass, EgBrassDark);
        {
            // the spare key, lying: its stem and its bow
            var k0 = new Vector3(220, top + 14, 260);
            Rod(m, 0, k0, k0 + new Vector3(220, 0, 60), 14, EgBrass, 5, false);
            Plate(m, 0, new Frame(k0 + new Vector3(260, 0, 70), X, -Z, Y), Round(0, 0, 60, 40, 8), 20, 6, EgBrass);
        }
        {
            // the magnifier lamp: its clamp on the bench's back, the arm up and over, the round shade with its ring of light
            var foot = new Vector3(BenchLampX + 160, top, 120);
            var elbow = foot + new Vector3(-60, 520, 60);
            var head = new Vector3(BenchLampX, top + 520, BenchLampZ);
            Bevel(m, foot + new Vector3(-50, 0, -50), foot + new Vector3(50, 60, 50), 10, EgIron);
            Beam(m, foot + Y * 60, elbow, X, 30, 30, 6, EgSteel);
            Beam(m, elbow, head + Y * 60, X, 26, 26, 6, EgSteel);
            HotelKit.Lathe(m, head + Y * 60, -Y, X, Z, new[] { (0f, -30f), (90f, -30f), (110f, 0f), (150f, 60f), (150f, 80f), (90f, 80f) }, 12, k => k >= 4 ? EgGreenDark : EgGreen);
            HotelKit.Unlit(m, GlowWhite, -Y, head + new Vector3(-80, -22, -80), head + new Vector3(80, -22, -80), head + new Vector3(80, -22, 80), head + new Vector3(-80, -22, 80));
        }
        return Culled(m).ToBody(header);
    }

    // ---- the winding station's controls (147): on the main floor by the dais, the owl mechanic's ---------------------------------------
    // The lectern (its pillar, its sloping desk: a gauge, two levers, the turns counter, the lamps), the queue's board on its post beside it
    // (a key)
    private static Body BuildWindingControls(byte[] header)
    {
        var m = new CarMesh("the winding station's controls", new[] { -1 }) { Limit = FarmProps.BodyMax };
        {
            var p = Vector3.Zero;
            // (the pillar on a stepped foot, a collar under the desk, a hatch in its south face: a cast pedestal, not a plain box)
            Bevel(m, p + new Vector3(-130, 0, -130), p + new Vector3(130, 60, 130), 14, EgGreenDark, EgGreen);
            Bevel(m, p + new Vector3(-90, 60, -90), p + new Vector3(90, 780, 90), 16, EgGreen, EgGreenDark);
            Bevel(m, p + new Vector3(-112, 780, -112), p + new Vector3(112, 830, 112), 12, EgGreenDark, EgGreen);
            Plate(m, 0, new Frame(p + new Vector3(0, 420, 90), X, Y, Z), new (float, float)[] { (-60, -220), (60, -220), (60, 220), (-60, 220) }, 14, 8, EgGreen, EgGreenDark);
            EggKit.Bolt(m, p + new Vector3(40, 420, 104), Z, 10, EgBrass);
            var desk = Frame.Facing(p + new Vector3(0, 900, 0), X, Vector3.Normalize(new Vector3(0, 1, -0.7f)));
            Plate(m, 0, desk, new (float, float)[] { (-220, -150), (220, -150), (220, 150), (-220, 150) }, 50, 14, EgGreen, EgGreenDark);
            Lathe(m, 0, desk.At(-90, 30, 1), desk.N, desk.R, desk.U, new[] { (80f, 0f), (80f, 16f), (68f, 24f), (0f, 24f) }, 10, k => k == 2 ? EgDial : EgBrass);
            Decal(m, 0, desk with { O = desk.At(-90, 30, 26) }, new (float, float)[] { (-4, 0), (4, 0), (30, 50) }, EgRedDark);
            foreach (var (a, lean) in new[] { (90f, 0.3f), (160f, -0.2f) })
            {
                var foot = desk.At(a, -60, 2);
                var tip = foot + desk.N * 180 + desk.U * (lean * 120);
                Rod(m, 0, foot, tip, 10, EgSteelLight, 5, false);
                Orb(m, 0, tip, 26, EgRed, 6, 3);
            }
            Block(m, desk.At(40, 90, 0) - new Vector3(50, 0, 0), desk.At(40, 90, 0) + new Vector3(50, 50, 30), EgBrassDark, Sides.Lit);
            GlowOrb(m, desk.At(150, 90, 14), 16, GlowGreen, GlowGreen, 5, 1);
            GlowOrb(m, desk.At(190, 90, 14), 16, GlowRed, GlowRed, 5, 1);
        }
        {
            Post(m, new Vector3(-420, 0, 0), 1150, 34, 34, 8, EgIron);
            var board = new Frame(new Vector3(-420, 1120, 30), X, Y, Z);
            Plate(m, 0, board, new (float, float)[] { (-160, -100), (160, -100), (160, 100), (-160, 100) }, 30, 10, EgCream, EgWood);
            Decal(m, 0, board.Up(1), Round(-70, 0, 50, 50, 8), EgBrassDark);
            Decal(m, 0, board.Up(1), new (float, float)[] { (-20, -12), (110, -12), (110, 12), (-20, 12) }, EgBrassDark);
            Decal(m, 0, board.Up(1), new (float, float)[] { (70, -12), (90, -12), (90, -50), (70, -50) }, EgBrassDark);
        }
        return Culled(m).ToBody(header);
    }

    // ---- the tool board (148): on the north rock over the repair bench, the same origin -------------------------------------------------
    // A pegboard of boards in its frame: spanners small to large, screwdrivers, the hammer, a spring, spare cogs on their pegs, spare lenses
    // (the owls' goggles)
    private static Body BuildToolBoard(byte[] header)
    {
        var m = new CarMesh("the tool board", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // the tool board on the rock
        {
            var f = new Frame(new Vector3(0, 1450, 40), X, Y, Z);
            // (2026-12-11, the user: "A lot of the farm models look flat and need revisiting": the board was one slab -- now four boards a
            // shade each in a chamfered frame proud of them, a ledge along its foot)
            Plate(m, 0, f, new (float, float)[] { (-660, -440), (660, -440), (660, 440), (-660, 440) }, 30, 12, EgBoard, EgWoodDark);
            HotelKit.Tiles(m, EgBoard, Z, f.At(-600, -380, 1), f.At(600, -380, 1), f.At(600, 380, 1), f.At(-600, 380, 1), 1, 4,
                (_, j) => j % 2 == 0 ? EgBoard.Colour : EgBoard.Colour - 1);
            foreach (var y in new[] { -410f, 410f }) AlongX(m, -690, 690, 1450 + y, 48, 64, 76, 14, EgWood, EgWoodDark);
            foreach (var x in new[] { -660f, 660f }) Post(m, new Vector3(x, 1450 - 378, 48), 1450 + 378, 64, 76, 14, EgWood);
            Block(m, new(-640, 1450 - 470, 40), new(640, 1450 - 442, 118), EgWoodDark, Sides.Lit, EgWood, 10);
            // spanners, small to large
            foreach (var (x, len, w) in new[] { (-560f, 360f, 46f), (-480f, 420f, 54f), (-390f, 480f, 62f) })
            {
                Plate(m, 0, f with { O = f.At(x, 180, 14) }, new (float, float)[] { (-w / 3, -len / 2), (w / 3, -len / 2), (w / 3, len / 2 - w), (-w / 3, len / 2 - w) }, 12, 4, EgSteelLight);
                Plate(m, 0, f with { O = f.At(x, 180 + len / 2 - w / 2, 16) }, Round(0, 0, w * 0.75f, w * 0.75f, 8), 14, 5, EgSteelLight);
            }
            // screwdrivers
            foreach (var (x, col) in new[] { (-260f, EgRed), (-200f, EgBlue), (-140f, EgRed) })
            {
                Rod(m, 0, f.At(x, 300, 30), f.At(x, 120, 30), 26, col, 6);
                Rod(m, 0, f.At(x, 120, 30), f.At(x, -80, 30), 8, EgSteelLight, 4, false);
            }
            // the hammer
            Rod(m, 0, f.At(-40, -320, 30), f.At(-40, 200, 30), 18, EgWood, 5);
            Beam(m, f.At(-130, 240, 40), f.At(60, 240, 40), Z, 60, 60, 12, EgSteel);
            // springs
            foreach (var (x, r) in new[] { (190f, 46f) })
                Tube(m, Enumerable.Range(0, 19).Select(i => f.At(x + r * MathF.Cos(i * 1.2f), 300 - i * 14, 30 + r * 0.6f * (1 + MathF.Sin(i * 1.2f)))).ToArray(), 7, EgSteelLight, 4);
            // spare cogs on their pegs
            foreach (var (x, y, r, t) in new[] { (380f, 260f, 90f, 10), (540f, 270f, 70f, 8), (380f, 20f, 60f, 8), (520f, 30f, 80f, 9), (450f, -200f, 100f, 11) })
            {
                Cog(m, 0, f with { O = f.At(x, y, 24) }, 0, 0, r, t, 14, EgBrass, EgBrassDark);
            }
            // spare lenses (the owls' goggles)
            foreach (var x in new[] { 160f, 260f })
                Lathe(m, 0, f.At(x, -220, 2), Z, X, Y, new[] { (54f, 0f), (54f, 30f), (40f, 40f), (0f, 44f) }, 8, k => k == 2 ? new Finish(10 * 16 + 4, 0.9f) : EgBrassDark);
        }
        return Culled(m).ToBody(header);
    }

    // ---- the parts cabinet (133): against the north rock ---------------------------------------------------------------------------------
    // A tall steel cabinet of little drawers (their fronts in rows, each with its brass label and pull), one drawer pulled out full of cogs;
    // on top spare goggles on their strap, a jar of springs and a box of keys
    private static Body BuildPartsCabinet(byte[] header)
    {
        var m = new CarMesh("the cabinet of owl parts", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float hw = 500, d = 520, h = 1900;
        Bevel(m, new Vector3(-hw, 0, 20), new Vector3(hw, h, d), 26, EgSteelDark, EgSteel);
        const int cols = 4, rows = 9;
        float x0 = -hw + 50, x1 = hw - 50, y0 = 120, y1 = h - 80, cw = (x1 - x0) / cols, rh = (y1 - y0) / rows;
        // (each drawer's front a block of its own standing off the carcase, a dark joint round it: their tops lit, their sides in shade
        // -- they were one sheet of checks; the user, 2026-12-11: "A lot of the farm models look flat and need revisiting")
        const float proud = 30;
        for (var i = 0; i < cols; i++)
            for (var j = 0; j < rows; j++)
            {
                if (i == 2 && j == 4) continue;
                float cx = x0 + cw * (i + 0.5f), cy = y0 + rh * (j + 0.5f);
                Block(m, new(cx - cw / 2 + 13, cy - rh / 2 + 13, d + 1), new(cx + cw / 2 - 13, cy + rh / 2 - 13, d + proud),
                    (i + j) % 2 == 0 ? EgSteel : new Finish(EgSteelLight.Colour - 1, EgSteelLight.Light), Sides.Top | Sides.Front | Sides.Right, EgSteelLight);
                Decal(m, 0, new Frame(new Vector3(cx, cy + rh * 0.18f, d + proud + 1), X, Y, Z), new (float, float)[] { (-40, -14), (40, -14), (40, 14), (-40, 14) }, (i * 3 + j) % 4 == 0 ? EgCream : EgBrass);
                Block(m, new(cx - 36, cy - rh * 0.22f - 10, d + proud), new(cx + 36, cy - rh * 0.22f + 10, d + proud + 16), EgBrassDark, Sides.Top | Sides.Front | Sides.Right);
            }
        // the drawer pulled out, its cogs
        {
            float cx = x0 + cw * 2.5f, cy = y0 + rh * 4.5f;
            Bevel(m, new Vector3(cx - cw / 2 + 8, cy - rh / 2 + 8, d - 100), new Vector3(cx + cw / 2 - 8, cy + rh / 2 - 8, d + 260), 8, EgSteelLight);
            HotelKit.Face(m, EgInside, Y, new(cx - cw / 2 + 24, cy + rh / 2 - 7, d - 60), new(cx + cw / 2 - 24, cy + rh / 2 - 7, d - 60), new(cx + cw / 2 - 24, cy + rh / 2 - 7, d + 240), new(cx - cw / 2 + 24, cy + rh / 2 - 7, d + 240));
            foreach (var (dx, dz, r, t) in new[] { (-40f, 40f, 44f, 8), (40f, 120f, 36f, 7), (-20f, 190f, 30f, 6) })
                Cog(m, 0, new Frame(new Vector3(cx + dx, cy + rh / 2 - 4, d + dz), X, -Z, Y), 0, 0, r, t, 10, EgBrass);
        }
        // on top: the goggles on their strap, the jar of springs, the box of keys
        foreach (var x in new[] { -300f, -170f })
            Lathe(m, 0, new Vector3(x, h, 280), Y, X, Z, new[] { (70f, 0f), (70f, 40f), (54f, 52f), (0f, 56f) }, 8, k => k == 2 ? new Finish(10 * 16 + 4, 0.9f) : EgBrassDark);
        Tube(m, new[] { new Vector3(-370, h + 20, 280), new Vector3(-420, h + 20, 200), new Vector3(-235, h + 20, 140), new Vector3(-60, h + 20, 200), new Vector3(-100, h + 20, 280) }, 12, EgWoodDark, 4);
        HotelKit.Lathe(m, new Vector3(130, h, 280), Y, X, Z, new[] { (0f, 0f), (90f, 0f), (96f, 20f), (96f, 200f), (70f, 230f), (70f, 260f), (0f, 260f) }, 8, k => k >= 4 ? EgBrass : new Finish(10 * 16 + 3, 0.9f));
        Bevel(m, new Vector3(260, h, 160), new Vector3(460, h + 120, 400), 10, EgWood);
        foreach (var z in new[] { 210f, 280f, 350f })
            Rod(m, 0, new Vector3(290, h + 130, z), new Vector3(430, h + 130, z), 10, EgBrass, 5, false);
        return Culled(m).ToBody(header);
    }
}

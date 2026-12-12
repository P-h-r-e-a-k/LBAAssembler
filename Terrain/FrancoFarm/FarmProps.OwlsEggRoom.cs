using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's egg room (FarmProps.Eggs has the family's numbers and finishes): where the belt brings the eggs -- the candling booth
// over the belt's end (a lamp under the eggs shows each one's works through its shell: the cracked and the empty are picked out), the
// grader east of it (the eggs hung in the clips of its overhead weighing chain, each let go over the lane of its weight: five lanes
// sloping down to the front, a lamp at each lane's head), the packing table before the lanes (trays of thirty, the egg collector's stack
// of them), the tray trolley, the cold store against the west rock, the refinery's crates on the loading dock, the dispatch pallet, the
// laying board on the rock (each owl's eggs counted).
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> EggRoomBodies => new (int, string, Func<byte[], Body>)[]
    {
        (CandlingBooth, "the candling booth over the egg belt's end", BuildCandlingBooth),
        (Grader, "the egg grader: its weighing chain and five lanes", BuildGrader),
        (PackingTable, "the packing table, its trays of eggs", BuildPackingTable),
        (TrayTrolley, "a trolley of egg trays", BuildTrayTrolley),
        (EggCooler, "the eggs' cold store", BuildEggCooler),
        (RefineryCrates, "crates of eggs for the refinery", BuildRefineryCrates),
        (DispatchPallet, "a pallet of egg crates, strapped", BuildDispatchPallet),
        (LayingBoard, "the laying board: each owl's eggs counted", BuildLayingBoard),
    };

    // the candling booth: BoothW across x, BoothD deep, the belt coming in at its north face's middle; the grader's west end against its
    // east face, GraderLength long, its lanes' foot GraderLanesTo before it
    public const int BoothW = 900, BoothD = 760, BoothH = 1500, GraderLength = 3000, GraderTop = 820, GraderLanesTo = 760, PackingHalfX = 1000, PackingHalfZ = 300,
        PackingTop = 850, CoolerDepth = 900, CoolerHalfZ = 700, CratesDepth = 1300, CratesHalfZ = 1400;

    private static short[]? EggRoomBox(int generic) => generic switch
    {
        CandlingBooth => Bx(-BoothW / 2, 0, -BoothD / 2, BoothW / 2, BoothH + 300, BoothD / 2 + 60),
        Grader => Bx(-GraderLength / 2, 0, -260, GraderLength / 2 + 60, 1450, GraderLanesTo),
        PackingTable => Bx(-PackingHalfX, 0, -PackingHalfZ, PackingHalfX, PackingTop + 120, PackingHalfZ),
        TrayTrolley => Bx(-320, 0, -460, 320, 1300, 560),
        EggCooler => Bx(0, 0, -CoolerHalfZ - 40, CoolerDepth + 60, 2300, CoolerHalfZ + 40),
        RefineryCrates => Bx(0, 0, -CratesHalfZ, CratesDepth, 1300, CratesHalfZ),
        DispatchPallet => Bx(-520, 0, -520, 520, 1050, 520),
        LayingBoard => Bx(0, 0, -700, 360, 2200, 700),
        _ => null,
    };

    // ---- the candling booth (125) -------------------------------------------------------------------------------------------------------
    // A steel cabinet on an iron foot, a sloping hood with its vent stack and a red lamp lit while it works; in its front the window: four
    // eggs on their rollers over the lamp, glowing amber (the candled egg's shell lit from inside); below it the controls (the egg plate, a
    // dial, three switches, the ready lamp); rivets down its front edges; the hatch to the grader in its east side
    private static Body BuildCandlingBooth(byte[] header)
    {
        var m = new CarMesh("the candling booth", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float hw = BoothW / 2f, hd = BoothD / 2f, body = 1250;
        Bevel(m, new Vector3(-hw - 20, 0, -hd - 20), new Vector3(hw + 20, 90, hd + 20), 18, EgIronDark, EgIron);
        Bevel(m, new Vector3(-hw, 90, -hd), new Vector3(hw, body, hd), 34, EgSteel, EgSteelLight);
        // the hood: sloping up from the cabinet's top to the stack's foot (the faces the camera sees), its rim a brass band
        {
            float t0 = body, t1 = body + 220, ix = 220, iz = 170;
            HotelKit.Face(m, EgSteelLight, Vector3.Normalize(new Vector3(0, hw - ix, t1 - t0)), new(-hw + 30, t0, hd - 30), new(hw - 30, t0, hd - 30), new(ix, t1, iz), new(-ix, t1, iz));
            HotelKit.Face(m, EgSteel, Vector3.Normalize(new Vector3(t1 - t0, hw - ix, 0)), new(hw - 30, t0, hd - 30), new(hw - 30, t0, -hd + 30), new(ix, t1, -iz), new(ix, t1, iz));
            HotelKit.Face(m, EgSteelLight, Y, new(-ix, t1, -iz), new(ix, t1, -iz), new(ix, t1, iz), new(-ix, t1, iz));
            HotelKit.Lathe(m, new Vector3(0, t1, 0), Y, X, Z, new[] { (110f, 0f), (110f, 180f), (126f, 190f), (126f, 230f), (110f, 240f), (110f, 330f), (190f, 340f), (150f, 400f), (0f, 420f) }, 8,
                k => k is 1 or 2 or 3 ? EgBrass : k >= 6 ? EgSteelDark : EgSteel);
            GlowOrb(m, new Vector3(hw - 120, t0 + 60, hd - 90), 34, GlowRed, GlowRed, 6, 1.1f);
            HotelKit.Turned(m, new Vector3(hw - 120, t0 - 4, hd - 90), new[] { (44f, 0f), (44f, 20f), (30f, 30f), (0f, 30f) }, 6, EgBrassDark);
        }
        // the window: a dark recess, the lamp's strip, the rollers, four candled eggs glowing, the bevelled frame round it
        {
            float x0 = -300, x1 = 300, y0 = 620, y1 = 1000, z = hd;
            HotelKit.Face(m, EgInside, Z, new(x0, y0, z + 2), new(x1, y0, z + 2), new(x1, y1, z + 2), new(x0, y1, z + 2));
            HotelKit.Unlit(m, GlowAmber, Z, new(x0 + 30, y0 + 70, z + 4), new(x1 - 30, y0 + 70, z + 4), new(x1 - 30, y0 + 92, z + 4), new(x0 + 30, y0 + 92, z + 4));
            Rod(m, 0, new(x0 + 20, y0 + 110, z + 22), new(x1 - 20, y0 + 110, z + 22), 12, EgSteelLight, 5, false);
            foreach (var (x, hot) in new[] { (-190f, GlowYellow), (-65f, GlowAmber), (65f, GlowYellow), (190f, GlowAmber) })
                GlowOrb(m, new Vector3(x, y0 + 170, z + 24), 34, GlowOrange, hot, 6, 1.35f);
            foreach (var (a, b, side) in new[] { (new Vector3(x0 - 30, y1 + 30, z + 24), new Vector3(x1 + 30, y1 + 30, z + 24), Y), (new Vector3(x0 - 30, y0 - 30, z + 24), new Vector3(x1 + 30, y0 - 30, z + 24), Y),
                (new Vector3(x0 - 30, y0 - 60, z + 24), new Vector3(x0 - 30, y1 + 60, z + 24), X), (new Vector3(x1 + 30, y0 - 60, z + 24), new Vector3(x1 + 30, y1 + 60, z + 24), X) })
                Beam(m, a, b, side, 60, 48, 14, EgBrassDark);
        }
        // the controls under the window: the egg plate, a dial, three switches, the ready lamp
        {
            var z = hd + 2;
            Plate(m, 0, new Frame(new Vector3(-170, 380, z + 16), X, Y, Z), Round(0, 0, 70, 96, 10), 16, 8, EgBrass);
            Plate(m, 0, new Frame(new Vector3(-170, 380, z + 18), X, Y, Z), Round(0, -18, 40, 52, 8), 2, 0, EgBrassDark);
            Lathe(m, 0, new Vector3(60, 420, z), Z, X, Y, new[] { (80f, 0f), (80f, 18f), (68f, 26f), (0f, 26f) }, 10, k => k == 2 ? EgDial : EgSteelLight);
            Decal(m, 0, new Frame(new Vector3(60, 420, z + 27), X, Y, Z), new (float, float)[] { (-4, 0), (4, 0), (40, 48) }, EgRedDark);
            foreach (var x in new[] { -10f, 40f, 90f })
            {
                Block(m, new(x - 18, 260, z), new(x + 18, 310, z + 14), EgBlack, Sides.Lit);
                Rod(m, 0, new(x, 285, z + 14), new(x, 320, z + 60), 7, EgSteelLight, 5);
            }
            GlowOrb(m, new Vector3(230, 300, z + 20), 22, GlowGreen, GlowGreen, 6, 1);
            HotelKit.Turned(m, new Vector3(230, 300 - 2, z + 4), new[] { (0f, 0f), (30f, 0f), (30f, 10f), (0f, 10f) }, 6, EgBrassDark);
        }
        // rivets down the front's edges; the hatch to the grader in the east side
        for (var k = 0; k < 7; k++)
            foreach (var x in new[] { -hw + 60, hw - 60 })
                Rivet(m, 0, new Vector3(x, 200 + k * 150, hd + 1), Z, 14, EgSteelLight);
        Block(m, new(hw, 520, -160), new(hw + 24, 760, 160), EgBrassDark, Sides.Top | Sides.Front | Sides.Right);
        HotelKit.Face(m, EgInside, X, new(hw + 25, 550, -120), new(hw + 25, 730, -120), new(hw + 25, 730, 120), new(hw + 25, 550, 120));
        return Culled(m).ToBody(header);
    }

    // ---- the grader (126) ---------------------------------------------------------------------------------------------------------------
    // Its origin the middle of its length, at its foot: the conveyor table on legs carrying the candled eggs east (rollers, a shade each);
    // over it the weighing chain on its two posts -- a steel rail, the chain's clips hanging under it, an egg in some; the five lanes off its
    // front, sloping down towards the front, each with its weight's plate (one to five studs) and a green lamp at its head, eggs gathered at
    // its stop; at the east end the scale cabinet (green enamel, its big dial, its knobs)
    private static Body BuildGrader(byte[] header)
    {
        var m = new CarMesh("the egg grader", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float hl = GraderLength / 2f, top = GraderTop, cab = 300;
        float east = hl - cab;
        // the table: legs, rails, the roller top
        foreach (var x in new[] { -hl + 80, -hl / 3, hl / 3, east - 60 })
            foreach (var z in new[] { -200f, 200f })
                Post(m, new Vector3(x, 0, z), top - 40, 50, 50, 0, EgIron);
        AlongX(m, -hl, east, top - 40, 230, 70, 40, 0, EgSteel);
        AlongX(m, -hl + 80, east - 60, 160, 210, 40, 40, 0, EgIronDark);
        HotelKit.Tiles(m, EgSteel, Y, new(-hl, top, -210), new(east, top, -210), new(east, top, 210), new(-hl, top, 210), 18, 1, (i, _) => i % 2 == 0 ? EgSteelLight.Colour : EgSteel.Colour);
        foreach (var (x, look) in new[] { (-1000f, 2) })
            Egg(m, 0, new Vector3(x, top + 46, -20 + look * 15), Vector3.Normalize(new Vector3(1, 0, 0.2f * look - 0.2f)), 130, 46, EggLooks[look], 3);
        // the weighing chain: its posts, its rail, the clips under it (an egg hung in some, tip down)
        const float rail = 1330;
        foreach (var x in new[] { -hl + 60, east - 120 })
        {
            Post(m, new Vector3(x, top, -170), rail + 60, 60, 60, 0, EgSteel);
        }
        Beam(m, new Vector3(-hl + 20, rail, -170), new Vector3(east - 80, rail, -170), Z, 110, 90, 0, EgSteel, EgSteelDark);
        Wire(m, new Vector3(-hl + 60, rail - 60, -110), new Vector3(east - 120, rail - 60, -110), 10, EgBrass);
        for (var k = 0; k < 9; k++)
        {
            var x = -1150 + k * 300f;
            foreach (var s in new[] { -1f, 1f })
                Wire(m, new Vector3(x + s * 30, rail - 50, -150), new Vector3(x + s * 52, rail - 190, -150), 9, EgBrass);
            if (k % 3 != 1) continue;
            Egg(m, 0, new Vector3(x, rail - 150, -150), -Y, 130, 46, EggLooks[(k / 3 + 1) % EggLooks.Length], 3);
        }
        // the lanes, sloping from the table's front edge down to their stop, the rails between them, a lamp and a plate at each one's head
        const int lanes = 5;
        const float laneW = 440, laneHead = top - 20, laneFoot = 600;
        var lane0 = -hl + 300;
        Vector3 L(float x, float t) => new(x, laneHead + (laneFoot - laneHead) * t, 240 + (GraderLanesTo - 60 - 240) * t);
        for (var k = 0; k <= lanes; k++)
        {
            var x = lane0 + k * laneW;
            Beam(m, L(x, 0) + Y * 20, L(x, 1) + Y * 20, X, 22, 56, 0, EgSteelLight);
        }
        for (var k = 0; k < lanes; k++)
        {
            float xa = lane0 + k * laneW + 12, xb = xa + laneW - 24, xm = (xa + xb) / 2;
            HotelKit.Tiles(m, EgSteel, Vector3.Normalize(new Vector3(0, 1, 0.3f)), L(xa, 0), L(xb, 0), L(xb, 1), L(xa, 1), 1, 4, (_, j) => j % 2 == 0 ? EgSteelDark.Colour : EgSteel.Colour);
            // its eggs gathered at its stop
            var at = L(xm, 0.86f);
            for (var e = 0; e < (k % 2) + 1; e++)
                Egg(m, 0, at + new Vector3(-110 + e * 110, 46, -e * 30), Vector3.Normalize(new Vector3(0.3f - e * 0.3f, 0, 1)), 130, 46, EggLooks[(k + e) % EggLooks.Length], 3);
            // its head: the weight's plate with its studs, the lamp
            var head = L(xm, 0) + new Vector3(0, 90, -20);
            Plate(m, 0, new Frame(head, X, Y, Z), new (float, float)[] { (-90, -40), (90, -40), (90, 40), (-90, 40) }, 14, 6, EgBrass);
            for (var d = 0; d <= k; d++) Decal(m, 0, new Frame(head + new Vector3(-64 + d * 32, 0, 1), X, Y, Z), new (float, float)[] { (-9, -9), (9, -9), (9, 9), (-9, 9) }, EgBlack);
            GlowOrb(m, head + new Vector3(110, 30, 0), 16, GlowGreen, GlowGreen, 5, 1);
        }
        AlongX(m, lane0, lane0 + lanes * laneW, laneFoot + 30, GraderLanesTo - 40, 70, 40, 10, EgRed);
        foreach (var x in new[] { lane0 + 40, lane0 + lanes * laneW - 40 }) Post(m, new Vector3(x, 0, GraderLanesTo - 70), laneFoot, 40, 40, 0, EgIron);
        // the scale cabinet at the east end: green enamel, its dial, its knobs
        Bevel(m, new Vector3(east, 0, -260), new Vector3(hl, 1400, 260), 30, EgGreen, EgGreenDark);
        Lathe(m, 0, new Vector3(east + cab / 2, 1020, 260), Z, X, Y, new[] { (150f, 0f), (150f, 24f), (136f, 34f), (0f, 34f) }, 12, k => k == 2 ? EgDial : EgBrass);
        for (var k = 0; k < 7; k++)
        {
            var a = MathF.PI * (0.15f + 0.7f * k / 6);
            var d = new Vector3(-MathF.Cos(a), MathF.Sin(a), 0);
            Decal(m, 0, new Frame(new Vector3(east + cab / 2, 1020, 295) + d * 112, X, Y, Z), new (float, float)[] { (-5, -5), (5, -5), (5, 5), (-5, 5) }, EgBlack);
        }
        Decal(m, 0, new Frame(new Vector3(east + cab / 2, 1020, 296), X, Y, Z), new (float, float)[] { (-5, 0), (5, 0), (64, 96) }, EgRedDark);
        foreach (var x in new[] { east + 90, east + 210 })
            Block(m, new Vector3(x - 30, 670, 260), new Vector3(x + 30, 730, 300), EgBlack, Sides.Lit);
        Plate(m, 0, new Frame(new Vector3(east + cab / 2, 500, 262), X, Y, Z), new (float, float)[] { (-110, -50), (110, -50), (110, 50), (-110, 50) }, 12, 6, EgBrass);
        return Culled(m).ToBody(header);
    }

    // ---- the packing table (127) --------------------------------------------------------------------------------------------------------
    // A timber top (its boards a shade each) on bevelled steel legs, a shelf under it with stacks of empty trays; on top two trays of thirty
    // (pulp, their cups' rows a shade each, eggs in them), a stack of full trays at the east end, the rubber stamp and its pad, the tally
    // clipboard
    private static Body BuildPackingTable(byte[] header)
    {
        var m = new CarMesh("the packing table", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float hx = PackingHalfX, hz = PackingHalfZ, top = PackingTop;
        Bevel(m, new Vector3(-hx, top - 60, -hz), new Vector3(hx, top, hz), 14, EgWood);
        HotelKit.Tiles(m, EgWood, Y, new(-hx + 14, top + 1, -hz + 14), new(hx - 14, top + 1, -hz + 14), new(hx - 14, top + 1, hz - 14), new(-hx + 14, top + 1, hz - 14), 8, 1,
            (i, _) => i % 3 == 0 ? EgWoodDark.Colour + 1 : i % 3 == 1 ? EgWood.Colour : EgWood.Colour - 1);
        foreach (var x in new[] { -hx + 70, hx - 70 })
            foreach (var z in new[] { -hz + 60, hz - 60 })
                Post(m, new Vector3(x, 0, z), top - 60, 60, 60, 0, EgSteel);
        Block(m, new Vector3(-hx + 40, 220, -hz + 40), new Vector3(hx - 40, 250, hz - 40), EgSteelDark, Sides.Lit);
        // the empty trays' stacks on the shelf
        foreach (var x in new[] { -620f, 40f })
        {
            TrayStack(m, new(x - 280, 250, -230), new(x + 280, 430, 230), 6);
        }
        // two trays on top, the stack of full ones
        EggTray(m, new Vector3(-560, top, 0), (i, j) => j >= 2 || (j == 1 && i < 2), 0);
        EggTray(m, new Vector3(110, top, 0), (i, j) => j >= 4 && i < 4, 2);
        {
            float x0 = 520, x1 = 940, y0 = top, y1 = top + 6 * 44;
            TrayStack(m, new(x0, y0, -220), new(x1, y1, 220), 6);
            for (var i = 0; i < 4; i++)
                for (var j = 1; j < 4; j++)
                    Egg(m, 0, new Vector3(x0 + 60 + i * 100, y1 - 52, -150 + j * 100), Y, 124, 44, EggLooks[(i * 3 + j) % EggLooks.Length], 4);
        }
        // the stamp and its pad; the tally board
        Bevel(m, new Vector3(-960, top, 140), new Vector3(-820, top + 24, 260), 6, EgBlueDark);
        HotelKit.Turned(m, new Vector3(-890, top + 24, 200), new[] { (40f, 0f), (40f, 30f), (16f, 40f), (16f, 110f), (34f, 120f), (30f, 160f), (0f, 170f) }, 6, EgWood);
        Bevel(m, new Vector3(-150, top, 150), new Vector3(70, top + 14, 290), 4, EgWoodDark);
        HotelKit.Face(m, EgCream, Y, new(-130, top + 15, 165), new(50, top + 15, 165), new(50, top + 15, 280), new(-130, top + 15, 280));
        for (var k = 0; k < 4; k++) HotelKit.Face(m, EgBlack, Y, new(-110, top + 16, 190 + k * 22), new(10 - (k % 2) * 50, top + 16, 190 + k * 22), new(10 - (k % 2) * 50, top + 16, 198 + k * 22), new(-110, top + 16, 198 + k * 22));
        return Culled(m).ToBody(header);
    }

    // A stack of `n` pulp trays from lo to hi: each tray its own layer -- its rim proud, a chamfer under it, the next one's set in a little
    // (2026-12-11: a stack was one block with lines drawn on it; now every tray's rim catches the light and throws its ledge)
    private static void TrayStack(CarMesh m, Vector3 lo, Vector3 hi, int n)
    {
        var step = (hi.Y - lo.Y) / n;
        for (var k = 0; k < n; k++)
        {
            float y = lo.Y + k * step, rim = step * 0.5f;
            // the tray's foot (set in), its rim (proud) over it, the rim's top a ledge round the next one's foot
            Block(m, new(lo.X + 12, y, lo.Z + 12), new(hi.X - 12, y + step - rim, hi.Z - 12), EgPulpDark, Sides.Front | Sides.Right);
            Block(m, new(lo.X, y + step - rim, lo.Z), new(hi.X, y + step, hi.Z), EgPulp, Sides.Lit, null, k == n - 1 ? 8 : 0);
        }
    }

    // A pulp tray of thirty (six by five, 100 apart) centred at `c` on what it lies on: its bevelled rim, its cups' rows (a shade each), the
    // caps of the eggs in the cups `egg` says
    private static void EggTray(CarMesh m, Vector3 c, Func<int, int, bool> egg, int seed)
    {
        Bevel(m, c + new Vector3(-310, 0, -260), c + new Vector3(310, 34, 260), 10, EgPulp);
        HotelKit.Tiles(m, EgPulp, Y, c + new Vector3(-290, 35, -240), c + new Vector3(290, 35, -240), c + new Vector3(290, 35, 240), c + new Vector3(-290, 35, 240), 6, 5,
            (i, j) => (i + j) % 2 == 0 ? EgPulpDark.Colour : EgPulp.Colour);
        for (var i = 0; i < 6; i++)
            for (var j = 0; j < 5; j++)
                if (egg(i, j)) Egg(m, 0, c + new Vector3(-250 + i * 100, 35 - 52, -200 + j * 100), Y, 124, 44, EggLooks[(i * 7 + j * 3 + seed) % EggLooks.Length], 4);
    }

    // ---- the tray trolley (128) ---------------------------------------------------------------------------------------------------------
    // Four bevelled corner posts on castors, four shelves, a stack of trays on each (the top one's eggs showing), the push bar bent round at
    // its front
    private static Body BuildTrayTrolley(byte[] header)
    {
        var m = new CarMesh("the tray trolley", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float hx = 300, hz = 440, top = 1250;
        foreach (var x in new[] { -hx + 30, hx - 30 })
            foreach (var z in new[] { -hz + 30, hz - 30 })
            {
                Post(m, new Vector3(x, 90, z), top, 40, 40, 8, EgSteel);
                HotelKit.Lathe(m, new Vector3(x - 15, 50, z), X, Y, Z, new[] { (0f, 0f), (42f, 0f), (50f, 8f), (50f, 22f), (42f, 30f), (0f, 30f) }, 8, _ => EgBlack);
                Block(m, new(x - 26, 50, z - 26), new(x + 26, 92, z + 26), EgSteelDark, Sides.Lit);
            }
        var shelves = new[] { 150f, 430f, 710f, 990f };
        foreach (var (y, k) in shelves.Select((y, k) => (y, k)))
        {
            Bevel(m, new Vector3(-hx, y, -hz), new Vector3(hx, y + 24, hz), 6, EgSteelLight);
            var h = k == 3 ? 5 : 4;
            TrayStack(m, new(-260, y + 24, -400), new(260, y + 24 + h * 44, 220), h);
            if (k != 3) continue;
            for (var i = 0; i < 5; i++)
                for (var j = 0; j < 6; j++)
                    if ((i + j) % 4 != 3) Egg(m, 0, new Vector3(-200 + i * 100, y + 24 + h * 44 - 52, -350 + j * 100), Y, 124, 44, EggLooks[(i + j * 2) % EggLooks.Length], 4);
        }
        Tube(m, new[] { new Vector3(-hx + 30, top - 160, hz - 30), new Vector3(-hx + 30, top + 20, hz + 40), new Vector3(-hx + 60, top + 60, hz + 90), new Vector3(hx - 60, top + 60, hz + 90),
            new Vector3(hx - 30, top + 20, hz + 40), new Vector3(hx - 30, top - 160, hz - 30) }, 18, EgRed, 6);
        return Culled(m).ToBody(header);
    }

    // ---- the cold store (130): against the west rock, its front towards +x --------------------------------------------------------------
    // A teal enamelled cabinet on short feet, two doors with chunky hinges and lever latches, a frosted window in one (the trays inside), its
    // thermometer dial and a blue lamp; the refrigerating unit on top: its box, the fan's grille, the copper coil, a pressure dial
    private static Body BuildEggCooler(byte[] header)
    {
        var m = new CarMesh("the cold store", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float d = CoolerDepth, hz = CoolerHalfZ, h = 1900;
        foreach (var z in new[] { -hz + 80, hz - 80 })
            Bevel(m, new Vector3(d - 160, 0, z - 50), new Vector3(d - 60, 70, z + 50), 10, EgIronDark);
        Bevel(m, new Vector3(0, 70, -hz), new Vector3(d, h, hz), 40, EgTeal, EgSteelLight);
        Frame Front(float z, float y, float out_ = 0) => new(new Vector3(d + out_, y, z), -Z, Y, X);
        foreach (var (z0, z1) in new[] { (-hz + 40, -20f), (20f, hz - 40) })
        {
            var zc = (z0 + z1) / 2;
            Plate(m, 0, Front(zc, (130 + h - 60) / 2, 34), new (float, float)[] { (-(z1 - z0) / 2, -(h - 190) / 2), ((z1 - z0) / 2, -(h - 190) / 2), ((z1 - z0) / 2, (h - 190) / 2), (-(z1 - z0) / 2, (h - 190) / 2) },
                34, 18, EgTeal, EgSteelLight);
            // the hinges at the outer edge, the latch at the inner
            var outer = MathF.Abs(z0) > MathF.Abs(z1) ? z0 + 20 : z1 - 20;
            foreach (var y in new[] { 380f, 1500f })
                Lathe(m, 0, new Vector3(d + 44, y - 90, outer), Y, X, Z, new[] { (0f, 0f), (30f, 0f), (34f, 10f), (34f, 170f), (30f, 180f), (0f, 180f) }, 6, _ => EgSteelLight);
            // (a pressed panel in the door's lower half, standing off it: the door is more than one flat sheet)
            Plate(m, 0, Front(zc, 500, 60), new (float, float)[] { (-(z1 - z0) / 2 + 80, -260), ((z1 - z0) / 2 - 80, -260), ((z1 - z0) / 2 - 80, 260), (-(z1 - z0) / 2 + 80, 260) },
                26, 26, new Finish(EgTeal.Colour + 1, EgTeal.Light), EgTeal);
            var inner = MathF.Abs(z0) > MathF.Abs(z1) ? z1 - 70 : z0 + 70;
            Bevel(m, new Vector3(d + 34, 940, inner - 40), new Vector3(d + 64, 1100, inner + 40), 8, EgSteelLight);
            Beam(m, new Vector3(d + 80, 1080, inner), new Vector3(d + 110, 860, inner), Z, 34, 30, 8, EgSteelLight);
            EggKit.Bolt(m, new Vector3(d + 66, 1060, inner), X, 18, EgBrass);
        }
        // (a kick plate along its foot, front and south, and a steel band round its head under the top's bevel)
        Beam(m, new Vector3(d + 22, 150, -hz - 10), new Vector3(d + 22, 150, hz + 44), X, 44, 150, 14, EgIronDark);
        Beam(m, new Vector3(20, 150, hz + 22), new Vector3(d, 150, hz + 22), Z, 44, 150, 14, EgIronDark);
        Beam(m, new Vector3(20, h - 110, hz + 16), new Vector3(d - 40, h - 110, hz + 16), Z, 32, 70, 10, EgSteelLight);
        foreach (var x in new[] { 260f, 620f })
            Plate(m, 0, new Frame(new Vector3(x + (d - 880) / 2, 900, hz + 22), X, Y, Z), new (float, float)[] { (-150, -560), (150, -560), (150, 560), (-150, 560) }, 22, 24, EgTeal);
        // the frosted window in the south door, the trays' edges behind it
        {
            var f = Front(330, 1280, 36);
            Plate(m, 0, f, new (float, float)[] { (-170, -150), (170, -150), (170, 150), (-170, 150) }, 10, 10, new Finish(11 * 16 + 7, 0.75f), EgSteelLight);
            for (var k = 0; k < 4; k++) Decal(m, 0, Front(330, 1170 + k * 70, 37), new (float, float)[] { (-150, -6), (150, -6), (150, 6), (-150, 6) }, new Finish(11 * 16 + 4, 0.7f));
        }
        // the thermometer dial and the blue lamp on the north door
        Lathe(m, 0, new Vector3(d + 36, 1450, -330), X, -Z, Y, new[] { (90f, 0f), (90f, 20f), (78f, 30f), (0f, 30f) }, 10, k => k == 2 ? EgDial : EgSteelLight);
        Decal(m, 0, Front(-330, 1450, 67), new (float, float)[] { (-4, 0), (4, 0), (-40, 56) }, EgBlueDark);
        GlowOrb(m, new Vector3(d + 50, 1300, -330), 20, GlowCyan, GlowWhite, 6, 1);
        // the refrigerating unit on top
        Bevel(m, new Vector3(120, h, -560), new Vector3(780, h + 330, 320), 26, EgSteelDark, EgSteel);
        Lathe(m, 0, new Vector3(780, h + 165, -170), X, -Z, Y, new[] { (140f, 0f), (140f, 14f), (126f, 20f), (110f, 12f), (92f, 20f), (74f, 12f), (56f, 20f), (38f, 12f), (0f, 24f) }, 12,
            k => k % 2 == 0 ? EgSteel : EgBlack);
        Tube(m, Enumerable.Range(0, 17).Select(i => new Vector3(320 + 30 * MathF.Cos(i * 0.9f) + i * 22, h + 90 + 40 * MathF.Sin(i * 0.9f) + 60, 330)).ToArray(), 14, EgCopper, 5);
        Lathe(m, 0, new Vector3(780, h + 250, 160), X, -Z, Y, new[] { (50f, 0f), (50f, 16f), (42f, 22f), (0f, 22f) }, 8, k => k == 2 ? EgDial : EgBrass);
        return Culled(m).ToBody(header);
    }

    // ---- the refinery's crates (129): on the loading dock against the west rock, their fronts towards +x ---------------------------------
    // Slatted timber crates stacked two high (each a bevelled box with its battens, an egg and a cog stencilled on), one open in front, its
    // eggs bedded in straw, its lid leant against it; the refinery's plate on the rock over them (a drop of fuel)
    private static Body BuildRefineryCrates(byte[] header)
    {
        var m = new CarMesh("crates of eggs for the refinery", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float s = 560;
        // the stack: three below along the rock, two on them (only the faces the room sees)
        foreach (var (x, y, z, k, seen) in new[] { (40f, 0f, -1180f, 0, Sides.Top | Sides.Right), (40f, 0f, -600f, 1, Sides.Top | Sides.Right), (40f, 0f, -20f, 2, Sides.Lit),
            (60f, s, -900f, 3, Sides.Top | Sides.Right), (60f, s, -320f, 4, Sides.Lit) })
            Crate(m, new Vector3(x, y, z), s, k, seen, X);
        // the open one in front, its lid against it, eggs in its straw
        {
            float x0 = 640, x1 = 1200, z0 = 380, z1 = 940, y1 = 420;
            Block(m, new Vector3(x0, 0, z1 - 30), new Vector3(x1, y1, z1), EgWood, Sides.Top | Sides.Front | Sides.Right);
            Block(m, new Vector3(x1 - 30, 0, z0), new Vector3(x1, y1, z1), EgBoard, Sides.Top | Sides.Right);
            Block(m, new Vector3(x0, 0, z0), new Vector3(x1, y1, z0 + 30), EgWood, Sides.Top);
            for (var k = 0; k < 3; k++)
            {
                AlongZ(m, z0 - 10, z1 + 10, 90 + k * 130, x1 + 8, 60, 24, 0, k % 2 == 0 ? EgWoodDark : EgWood);
                AlongX(m, x0 - 10, x1 + 10, 90 + k * 130, z1 + 8, 60, 24, 0, k % 2 == 0 ? EgWood : EgWoodDark);
            }
            HotelKit.Tiles(m, EgStraw, Y, new(x0, y1 - 60, z0 + 30), new(x1 - 30, y1 - 60, z0 + 30), new(x1 - 30, y1 - 60, z1 - 30), new(x0, y1 - 60, z1 - 30), 3, 3,
                (i, j) => (i + j) % 2 == 0 ? EgStraw.Colour : EgStrawDark.Colour);
            foreach (var (x, z, look) in new[] { (760f, 520f, 0), (900f, 640f, 2), (1050f, 500f, 1), (780f, 790f, 3), (980f, 830f, 4), (1080f, 700f, 0) })
                Egg(m, 0, new Vector3(x, y1 - 30, z), Vector3.Normalize(new Vector3(0.5f - look * 0.25f, 0.2f, 1)), 130, 46, EggLooks[look], 3);
            // the lid leant against the crate's south side
            Beam(m, new Vector3(x0 + 40, 0, z1 + 140), new Vector3(x0 + 40, 520, z1 + 40), X, 560, 30, 8, EgBoard);
        }
        // the refinery's plate on the rock: a fuel drop on a red disc
        Plate(m, 0, new Frame(new Vector3(30, 1500, -600), -Z, Y, X), Round(0, 0, 190, 190, 12), 24, 12, EgRed, EgRedDark);
        Plate(m, 0, new Frame(new Vector3(32, 1480, -600), -Z, Y, X), new (float, float)[] { (0, 120), (60, 20), (70, -30), (40, -80), (0, -96), (-40, -80), (-70, -30), (-60, 20) }, 4, 0, EgCream);
        return Culled(m).ToBody(header);
    }

    // A slatted crate of side s at lo (its corner nearest the rock and the floor), k its stencil's turn, only its `seen` faces (in a stack the
    // faces against its neighbours are hidden): its faces (the top's front edge chamfered), two battens across each seen side, its stencil
    // (an egg, a cog) on the side facing `face` (X: a crate whose front looks east, Z: south)
    private static void Crate(CarMesh m, Vector3 lo, float s, int k, Sides seen, Vector3 face)
    {
        var hi = lo + new Vector3(s, s - 20, s - 20);
        var front = seen.HasFlag(Sides.Front);
        Block(m, lo, hi, k % 2 == 0 ? EgWood : EgBoard, seen, EgWoodDark, chamfer: front && seen.HasFlag(Sides.Top) ? 16 : 0);
        foreach (var y in new[] { lo.Y + 90, hi.Y - 90 })
        {
            if (seen.HasFlag(Sides.Right)) Block(m, new(hi.X, y - 30, lo.Z + 10), new(hi.X + 20, y + 30, hi.Z - 10), EgWoodDark, Sides.Top | Sides.Right | (front ? Sides.Front : 0));
            if (front) Block(m, new(lo.X + 10, y - 30, hi.Z), new(hi.X - 10, y + 30, hi.Z + 20), EgWoodDark, Sides.Top | Sides.Front | Sides.Right);
        }
        if (face == X ? !seen.HasFlag(Sides.Right) : !front) return;
        var c = face == X ? new Vector3(hi.X + 2, (lo.Y + hi.Y) / 2, (lo.Z + hi.Z) / 2) : new Vector3((lo.X + hi.X) / 2, (lo.Y + hi.Y) / 2, hi.Z + 2);
        var f = face == X ? new Frame(c, -Z, Y, X) : new Frame(c, X, Y, Z);
        Decal(m, 0, f, Round(-70, 0, 62, 86, 8), EgBlack);
        Cog(m, 0, f, 90, -10, 70, 6, 0, EgBlack, phase: k * 0.3f);
    }

    // ---- the dispatch pallet (143) ------------------------------------------------------------------------------------------------------
    // A timber pallet (its boards a shade each on three bearers), eight crates on it in two layers, two red straps round them, a tag
    private static Body BuildDispatchPallet(byte[] header)
    {
        var m = new CarMesh("a pallet of egg crates", new[] { -1 }) { Limit = FarmProps.BodyMax };
        foreach (var z in new[] { -420f, 0f, 420f })
            AlongX(m, -500, 500, 50, z, 100, 90, 0, EgWoodDark);
        for (var k = 0; k < 7; k++)
            AlongZ(m, -500, 500, 122, -450 + k * 150, 44, 120, 6, k % 2 == 0 ? EgBoard : EgWood);
        const float s = 440;
        foreach (var layer in new[] { 0, 1 })
            foreach (var (i, j) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
            {
                var seen = (layer == 1 ? Sides.Top : 0) | (i == 1 ? Sides.Right : 0) | (j == 1 ? Sides.Front : 0);
                if (seen == 0) continue;
                Crate(m, new Vector3(-460 + i * 460, 144 + layer * s, -460 + j * 460), s, i + j * 2 + layer * 4, seen, Z);
            }
        foreach (var x in new[] { -230f, 240f })
        {
            AlongZ(m, -470, 470, 144 + 2 * s - 18, x, 6, 50, 0, EgRed);
            Beam(m, new Vector3(x, 140, 472), new Vector3(x, 144 + 2 * s - 10, 472), X, 50, 6, 0, EgRed);
        }
        Plate(m, 0, new Frame(new Vector3(300, 600, 472), X, Y, Z), new (float, float)[] { (-70, -50), (70, -50), (70, 50), (-70, 50) }, 6, 3, EgCream);
        return Culled(m).ToBody(header);
    }

    // ---- the laying board (145): against the west rock, its front towards +x ------------------------------------------------------------
    // A timber-framed board of cream paper ruled in rows, each owl's eggs a bar of its own colour; the owl's brass plate over it (its goggles
    // and key), the clock over that; a shelf under it with the ledger and the inkwell; a clipboard on its nail beside it
    private static Body BuildLayingBoard(byte[] header)
    {
        var m = new CarMesh("the laying board", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float y0 = 1050, y1 = 1850, hz = 560;
        Frame F(float z, float y, float x) => new(new Vector3(x, y, z), -Z, Y, X);
        // the paper, ruled; the bars
        HotelKit.Face(m, EgCream, X, new(30, y0, hz), new(30, y0, -hz), new(30, y1, -hz), new(30, y1, hz));
        for (var r = 0; r < 7; r++)
        {
            var y = y0 + 80 + r * 100;
            Decal(m, 0, F(0, y - 46, 31), new (float, float)[] { (-hz + 30, -3), (hz - 30, -3), (hz - 30, 3), (-hz + 30, 3) }, EgWoodDark);
            var len = 200 + (r * 173 % 7) * 90;
            var col = (r % 3) switch { 0 => EgRed, 1 => EgBlue, _ => EgGreen };
            Decal(m, 0, F(0, y, 32), new (float, float)[] { (-hz + 140, -22), (-hz + 140 + len, -22), (-hz + 140 + len, 22), (-hz + 140, 22) }, col);
            Decal(m, 0, F(0, y, 32), new (float, float)[] { (-hz + 40, -24), (-hz + 100, -24), (-hz + 100, 24), (-hz + 40, 24) }, EgBlack);
        }
        foreach (var (a, b, side) in new[] { (new Vector3(40, y0 - 30, hz + 30), new Vector3(40, y0 - 30, -hz - 30), Y), (new Vector3(40, y1 + 30, hz + 30), new Vector3(40, y1 + 30, -hz - 30), Y),
            (new Vector3(40, y0 - 60, hz + 30), new Vector3(40, y1 + 60, hz + 30), Z), (new Vector3(40, y0 - 60, -hz - 30), new Vector3(40, y1 + 60, -hz - 30), Z) })
            Beam(m, a, b, side, 60, 60, 14, EgWood);
        // the owl's plate: its goggles and its key
        Plate(m, 0, F(0, y1 + 170, 24), new (float, float)[] { (-200, -70), (200, -70), (220, 0), (200, 70), (-200, 70), (-220, 0) }, 24, 10, EgBrass, EgBrassDark);
        foreach (var z in new[] { -60f, 60f })
            Lathe(m, 0, new Vector3(26, y1 + 175, z), X, -Z, Y, new[] { (44f, 0f), (44f, 12f), (30f, 18f), (0f, 18f) }, 8, k => k == 2 ? new Finish(10 * 16 + 4, 0.9f) : EgBrassDark);
        Decal(m, 0, F(0, y1 + 175, 27), new (float, float)[] { (130, -10), (190, -10), (190, 10), (130, 10) }, EgRedDark);
        // the clock
        Lathe(m, 0, new Vector3(0, y1 + 420, 0), X, -Z, Y, new[] { (150f, 0f), (150f, 40f), (136f, 56f), (126f, 50f), (0f, 50f) }, 12, k => k == 3 ? EgCream : EgWoodDark);
        Decal(m, 0, F(0, y1 + 420, 51), new (float, float)[] { (-5, 0), (5, 0), (0, 100) }, EgBlack);
        Decal(m, 0, F(0, y1 + 420, 52), new (float, float)[] { (0, -5), (0, 5), (70, 0) }, EgBlack);
        // the shelf, the ledger and the inkwell
        Bevel(m, new Vector3(0, y0 - 140, -400), new Vector3(240, y0 - 100, 400), 8, EgWood);
        foreach (var z in new[] { -300f, 300f }) Beam(m, new Vector3(10, y0 - 120, z), new Vector3(10, y0 - 330, z), Z, 30, 40, 6, EgIron);
        Bevel(m, new Vector3(40, y0 - 100, -300), new Vector3(220, y0 - 50, 0), 8, EgRedDark, EgCream);
        HotelKit.Turned(m, new Vector3(140, y0 - 100, 200), new[] { (0f, 0f), (50f, 0f), (54f, 40f), (30f, 60f), (24f, 76f), (0f, 76f) }, 8, EgBlueDark);
        // the clipboard on its nail beside it
        Plate(m, 0, F(-hz - 260, y0 + 420, 22), new (float, float)[] { (-110, -150), (110, -150), (110, 150), (-110, 150) }, 18, 6, EgWoodDark);
        HotelKit.Face(m, EgCream, X, new(41, y0 + 290, -hz - 170), new(41, y0 + 290, -hz - 350), new(41, y0 + 540, -hz - 350), new(41, y0 + 540, -hz - 170));
        Block(m, new(20, y0 + 545, -hz - 300), new(50, y0 + 590, -hz - 220), EgSteelLight, Sides.Lit);
        return Culled(m).ToBody(header);
    }
}

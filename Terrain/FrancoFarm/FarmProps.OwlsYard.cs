using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's yard, the litter the owls walk on (FarmProps.Eggs has the family's numbers and finishes): the feed hopper of nuts and
// bolts and the pan feeder line it fills (an auger pipe on stands, a pan under each drop: its cone and fins, nuts in its dish), the oil
// header tank and the nipple drinker lines off it (an owl tips its head back under a nipple, a drip cup under each), the A-frame perches
// (steel rungs on the straw) and the tiered perch (brass rungs, steel and timber frames), the dust bath's things (the riddle, the sack
// of sand, the rake, its sign), the lamps on their goosenecks, the oil drums.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> OwlYardBodies => new (int, string, Func<byte[], Body>)[]
    {
        (FeedHopper, "the feed hopper of nuts and bolts", BuildFeedHopper),
        (FeedLine, "the pan feeder line", BuildFeedLine),
        (OilTank, "the oil header tank", BuildOilTank),
        (DrinkerLine, "a nipple drinker line of oil", BuildDrinkerLine),
        (PerchFrame, "an A-frame perch", BuildPerchFrame),
        (PerchTiers, "the tiered perch", BuildPerchTiers),
        (DustBathKit, "the dust bath's riddle, sand and rake", BuildDustBathKit),
        (HangingLamp, "a lamp hung from its gooseneck stand", BuildHangingLamp),
        (OilDrums, "oil drums, one on its cradle", BuildOilDrums),
    };

    // the feed line: FeedLineLength along x about its origin, its pipe FeedPipeY up, a pan every FeedPanPitch (FeedPans of them); the
    // hopper's pipe comes out FeedHopperReach east of the hopper's origin (the line's west end)
    public const int FeedLineLength = 4096, FeedPipeY = 380, FeedPanPitch = 800, FeedPans = 5, FeedHopperReach = 700;
    public static float FeedPanX(int k) => (k - (FeedPans - 1) / 2f) * FeedPanPitch;
    // the drinker line: DrinkerLength along x about its origin, its nipples' tips at DrinkerTip, one every DrinkerPitch; the tank's outlet
    // DrinkerTankReach west of the line's west end
    public const int DrinkerLength = 3000, DrinkerTip = 400, DrinkerPitch = 250, DrinkerTankReach = 620;
    // the perches: the rungs' heights and places across (z) the owls stand on (the A-frame's on its front, the tiers' rails)
    public static readonly (int Y, int Z)[] PerchRungs = { (300, 420), (600, 240), (900, 60) };
    public static readonly (int Y, int Z)[] TierRails = { (250, 450), (500, 150), (750, -150), (1000, -450) };
    public const int PerchHalf = 1000, TiersHalf = 1200, RungR = 22;
    // the gooseneck lamp: its shade's place from its foot
    public const int LampReach = 700, LampY = 2050;

    // (boxes: the perches' no higher than the lowest rung an owl stands on, so the owls on them are drawn over them; the drinker line's only
    // its pipe, over an owl's head (FarmAnimals' OwlBox: 470 tall), so the line is drawn over the owls sipping under it; the lamp's only
    // round its post's foot and its head; the hopper's to the foot of its ladder, the drums' to the cradled drum's tap, east -- zvcheck had him
    // 193 into each)
    private static short[]? OwlYardBox(int generic) => generic switch
    {
        FeedHopper => Bx(-500, 0, -500, FeedHopperReach, 2000, 716),
        FeedLine => Bx(-FeedLineLength / 2, 0, -190, FeedLineLength / 2, FeedPipeY + 60, 190),
        OilTank => Bx(-560, 0, -360, 700, 1400, 380),
        DrinkerLine => Bx(-DrinkerLength / 2, 471, -120, DrinkerLength / 2, DrinkerTip + 120, 120),
        PerchFrame => Bx(-PerchHalf - 60, 0, -640, PerchHalf + 60, PerchRungs[0].Y, 640),
        PerchTiers => Bx(-TiersHalf - 60, 0, -560, TiersHalf + 60, TierRails[0].Y, 560),
        DustBathKit => Bx(-700, 0, -250, 700, 900, 300),
        HangingLamp => Bx(-160, 0, -160, 160, 900, 160),
        OilDrums => Bx(-700, 0, -450, 996, 1000, 450),
        _ => null,
    };

    // ---- the feed hopper (134) ----------------------------------------------------------------------------------------------------------
    // A riveted steel bin on four legs, its funnel narrowing to the auger box under it; its heap of nuts and bolts; the auger's pipe out east
    // to the feed line, its motor; the ladder up its south side; its plate (a hex nut)
    private static Body BuildFeedHopper(byte[] header)
    {
        var m = new CarMesh("the feed hopper", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float hw = 440, y0 = 1000, y1 = 1800, fw = 120, fy = 520;
        foreach (var x in new[] { -hw + 40, hw - 40 })
            foreach (var z in new[] { -hw + 40, hw - 40 })
                Post(m, new Vector3(x, 0, z), y0 + 100, 70, 70, 12, EgIron);
        Bevel(m, new Vector3(-hw, y0, -hw), new Vector3(hw, y1, hw), 24, EgSteel, EgSteelDark);
        // the funnel's seen faces, down to the auger box
        HotelKit.Face(m, EgSteelLight, Vector3.Normalize(new Vector3(0, -(hw - fw), y0 - fy) * -1 + new Vector3(0, 0, 0)) * new Vector3(1, -1, 1),
            new(-hw, y0, hw), new(hw, y0, hw), new(fw, fy, fw), new(-fw, fy, fw));
        HotelKit.Face(m, EgSteel, Vector3.Normalize(new Vector3(y0 - fy, -(hw - fw), 0)), new(hw, y0, hw), new(hw, y0, -hw), new(fw, fy, -fw), new(fw, fy, fw));
        // its seams' rivets, its band
        for (var k = 0; k < 6; k++)
        {
            Rivet(m, 0, new Vector3(-hw + 80 + k * 150, y1 - 60, hw + 1), Z, 14, EgSteelLight);
            Rivet(m, 0, new Vector3(hw + 1, y1 - 60, -hw + 80 + k * 150), X, 14, EgSteelLight);
        }
        AlongX(m, -hw - 10, hw + 10, y0 + 40, hw + 6, 50, 16, 4, EgBrassDark);
        AlongZ(m, -hw - 10, hw + 10, y0 + 40, hw + 6, 50, 16, 4, EgBrassDark);
        // the heap of nuts and bolts on top: a low mound, a few big nuts on it
        {
            var c = new Vector3(0, y1 + 90, 0);
            foreach (var (a, b, col) in new[] { (new Vector3(-hw + 24, y1, hw - 24), new Vector3(hw - 24, y1, hw - 24), 3 * 16 + 4), (new Vector3(hw - 24, y1, hw - 24), new Vector3(hw - 24, y1, -hw + 24), 3 * 16 + 3) })
            {
                m.Light = 0.9f;
                var hs = new[] { m.P(0, a), m.P(0, b), m.P(0, c) };
                m.Out(hs, col, new Vector3(0, y1 - 300, 0));
            }
            foreach (var (x, z, r) in new[] { (-180f, 220f, 40f), (120f, 260f, 34f), (260f, 40f, 38f), (-40f, 100f, 30f), (220f, -200f, 34f) })
                EggKit.Bolt(m, new Vector3(x, y1 + 90 * (1 - MathF.Max(MathF.Abs(x), MathF.Abs(z)) / hw) - 6, z), Vector3.Normalize(new Vector3(x * 0.002f, 1, z * 0.002f)), r, EgSteelLight);
        }
        // the auger box under the funnel, its motor, its pipe east to the line
        Bevel(m, new Vector3(-160, FeedPipeY - 140, -160), new Vector3(200, fy, 160), 16, EgGreenDark, EgGreen);
        HotelKit.Lathe(m, new Vector3(-160, FeedPipeY - 30, 0), -X, Z, Y, new[] { (0f, 0f), (110f, 0f), (120f, 20f), (120f, 60f), (110f, 70f), (120f, 80f), (120f, 140f), (110f, 150f), (120f, 160f), (120f, 220f), (90f, 250f), (0f, 260f) }, 8,
            k => k is 3 or 6 ? EgGreenDark : EgGreen);
        Rod(m, 0, new Vector3(200, FeedPipeY, 0), new Vector3(FeedHopperReach, FeedPipeY, 0), 40, EgSteel, 8, false);
        Lathe(m, 0, new Vector3(FeedHopperReach - 40, FeedPipeY, 0), X, Z, Y, new[] { (52f, 0f), (52f, 40f) }, 8, _ => EgBrass);
        // the ladder up its south side
        foreach (var x in new[] { -170f, 170f }) Beam(m, new Vector3(x, 0, hw + 260), new Vector3(x, y1 + 120, hw + 40), X, 36, 36, 8, EgIron);
        for (var k = 1; k <= 7; k++)
        {
            var t = k / 8f;
            var p = Vector3.Lerp(new Vector3(0, 0, hw + 260), new Vector3(0, y1 + 120, hw + 40), t);
            Rod(m, 0, p - X * 170, p + X * 170, 14, EgSteelLight, 5, false);
        }
        // its plate: a hex nut on brass
        var plate = new Frame(new Vector3(-200, y0 + 420, hw + 2), X, Y, Z);
        Plate(m, 0, plate, new (float, float)[] { (-110, -90), (110, -90), (110, 90), (-110, 90) }, 14, 6, EgBrass);
        Plate(m, 0, plate.Up(1), Round(0, 0, 60, 60, 6, 30, 390), 4, 0, EgSteelDark);
        Decal(m, 0, plate.Up(2), Round(0, 0, 26, 26, 8), EgBrass);
        return Culled(m).ToBody(header);
    }

    // ---- the pan feeder line (135) ------------------------------------------------------------------------------------------------------
    // The auger's pipe along x on its T-stands, brass collars; at each pan its drop tube down to the pan's cone and fins, the dish on the
    // floor with nuts in it
    private static Body BuildFeedLine(byte[] header)
    {
        var m = new CarMesh("the pan feeder line", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float half = FeedLineLength / 2f, y = FeedPipeY;
        Rod(m, 0, new Vector3(-half, y, 0), new Vector3(half, y, 0), 40, EgSteel, 8, false);
        foreach (var x in new[] { -half + 400, 0f, half - 400 })
        {
            Post(m, new Vector3(x, 0, 0), y - 44, 40, 40, 0, EgIron);
            Beam(m, new Vector3(x, 30, -180), new Vector3(x, 30, 180), X, 40, 60, 0, EgIronDark);
            Lathe(m, 0, new Vector3(x - 30, y, 0), X, Z, Y, new[] { (50f, 0f), (50f, 60f) }, 8, _ => EgBrassDark);
        }
        for (var k = 0; k < FeedPans; k++)
        {
            var x = FeedPanX(k);
            Lathe(m, 0, new Vector3(x - 26, y, 0), X, Z, Y, new[] { (50f, 0f), (50f, 52f) }, 8, _ => EgBrass);
            Rod(m, 0, new Vector3(x, y - 40, 0), new Vector3(x, 190, 0), 22, EgSteelLight, 6, false);
            // the dish: its rolled rim, its floor (red enamel)
            HotelKit.Lathe(m, new Vector3(x, 0, 0), Y, X, Z, new[] { (0f, 20f), (130f, 20f), (170f, 60f), (176f, 80f), (160f, 84f), (150f, 64f) }, 8, j => j == 0 ? EgRedDark : EgRed);
            // the cone and its fins
            HotelKit.Lathe(m, new Vector3(x, 60, 0), Y, X, Z, new[] { (90f, 0f), (30f, 120f), (24f, 140f) }, 8, _ => EgSteelLight);
            for (var f = 0; f < 3; f++)
            {
                var a = f * MathF.Tau / 3 + 0.5f;
                var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
                Beam(m, new Vector3(x, 70, 0) + d * 40, new Vector3(x, 24, 0) + d * 150, Y, 10, 40, 0, EgSteel);
            }
            // nuts in the dish
            foreach (var (dx, dz) in new[] { (-90f + (k % 2) * 150, 60f) })
                EggKit.Bolt(m, new Vector3(x + dx + k * 7, 22, dz - k * 11), Y, 22, EgSteelLight);
        }
        return Culled(m).ToBody(header);
    }

    // ---- the oil header tank (136) ------------------------------------------------------------------------------------------------------
    // A riveted cylinder lying on two saddles, domed at its ends; its sight glass, its filler cap, its pressure dial on the east dome; the
    // outlet down and east to the drinker lines with its tap; its plate (a drop of oil)
    private static Body BuildOilTank(byte[] header)
    {
        var m = new CarMesh("the oil header tank", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float r = 300, axisY = 900, x0 = -480, x1 = 480;
        HotelKit.Lathe(m, new Vector3(x0 - 120, axisY, 0), X, Z, Y, new[] { (0f, 0f), (190f, 30f), (270f, 80f), (r, 120f), (r + 12, 140f), (r, 160f), (r, 1080f - 40), (r + 12, 1080f - 20), (r, 1080f),
            (270f, 1120f), (190f, 1170f), (0f, 1200f) }, 12, k => k is 3 or 4 or 6 or 7 ? EgBrassDark : EgTeal);
        foreach (var x in new[] { x0 + 120, x1 - 120 })
        {
            var f = new Frame(new Vector3(x + 50, 0, 0), Z, Y, X);
            Plate(m, 0, f, new (float, float)[] { (-320, 0), (320, 0), (320, 120), (r * 0.95f, axisY - r * 0.31f), (r * 0.59f, axisY - r * 0.81f), (0, axisY - r - 6),
                (-r * 0.59f, axisY - r * 0.81f), (-r * 0.95f, axisY - r * 0.31f), (-320, 120) }, 100, 20, EgIron, EgIronDark);
            // (a saddle is a web between flanges, not a slab: its base plate bolted down, two stiffening ribs up its face, a strap over
            // the tank's back down to it)
            Bevel(m, new Vector3(x - 80, 0, -350), new Vector3(x + 110, 44, 350), 12, EgIronDark, EgSteel);
            foreach (var z in new[] { -215f, 215f })
            {
                Beam(m, new Vector3(x + 70, 44, z), new Vector3(x + 70, 520, z), Z, 56, 40, 12, EgSteel);
                EggKit.Bolt(m, new Vector3(x + 80, 44, z * 1.4f), Y, 22, EgSteelLight);
            }
        }
        for (var k = 0; k < 9; k++)
        {
            var x = x0 + 40 + k * 110;
            Rivet(m, 0, new Vector3(x, axisY + r * 0.7f + 2, r * 0.72f), new Vector3(0, 0.7f, 0.72f), 14, EgSteelLight);
            Rivet(m, 0, new Vector3(x, axisY + r + 2, 0), Y, 14, EgSteelLight);
        }
        // the sight glass on its south side, the filler cap on top, the dial on the east dome
        Bevel(m, new Vector3(-60, axisY - 200, r - 10), new Vector3(60, axisY + 200, r + 30), 10, EgBrass);
        HotelKit.Face(m, EgOil, Z, new(-30, axisY - 170, r + 31), new(30, axisY - 170, r + 31), new(30, axisY + 20, r + 31), new(-30, axisY + 20, r + 31));
        HotelKit.Face(m, new Finish(10 * 16 + 5, 0.9f), Z, new(-30, axisY + 20, r + 31), new(30, axisY + 20, r + 31), new(30, axisY + 170, r + 31), new(-30, axisY + 170, r + 31));
        HotelKit.Turned(m, new Vector3(260, axisY + r - 10, 0), new[] { (70f, 0f), (70f, 50f), (90f, 60f), (90f, 100f), (40f, 120f), (0f, 130f) }, 8, EgBrass);
        Lathe(m, 0, new Vector3(x1 + 100, axisY + 60, 0), X, -Z, Y, new[] { (80f, 0f), (80f, 16f), (68f, 22f), (0f, 22f) }, 10, k => k == 2 ? EgDial : EgBrass);
        // the outlet: down from its belly, east along the floor to the line's height, its tap
        Tube(m, new[] { new Vector3(x1 - 60, axisY - r, 0), new Vector3(x1 - 60, DrinkerTip + 120, 0), new Vector3(x1 + 40, DrinkerTip + 60, 0), new Vector3(700, DrinkerTip + 60, 0) }, 26, EgBlue, 6);
        Lathe(m, 0, new Vector3(x1 - 60, DrinkerTip + 250, 0), Y, X, Z, new[] { (0f, 0f), (44f, 0f), (44f, 60f), (0f, 60f) }, 8, _ => EgBrassDark);
        Rod(m, 0, new Vector3(x1 - 60, DrinkerTip + 280, 0), new Vector3(x1 - 60, DrinkerTip + 280, 120), 10, EgSteelLight, 5, false);
        Lathe(m, 0, new Vector3(x1 - 60, DrinkerTip + 280, 120), Z, X, Y, new[] { (70f, 0f), (70f, 20f), (0f, 20f) }, 8, _ => EgRed);
        // its plate: a drop on brass
        var plate = new Frame(new Vector3(-220, axisY + 60, r + 12), X, Y, Z);
        Plate(m, 0, plate, Round(0, 0, 110, 110, 10), 16, 6, EgBrass);
        Plate(m, 0, plate.Up(1), new (float, float)[] { (0, 70), (40, 10), (46, -24), (26, -54), (0, -64), (-26, -54), (-46, -24), (-40, 10) }, 4, 0, EgBlack);
        return Culled(m).ToBody(header);
    }

    // ---- a nipple drinker line (137) ----------------------------------------------------------------------------------------------------
    // A painted pipe along x on its T-stands (blue: brass is the straw's own colour and was lost on it), its nipples (steel cones, tips
    // down) one every DrinkerPitch with a red drip cup on a clip under each, a pressure regulator at its west end
    private static Body BuildDrinkerLine(byte[] header)
    {
        var m = new CarMesh("a nipple drinker line", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float half = DrinkerLength / 2f, y = DrinkerTip + 70;
        Rod(m, 0, new Vector3(-half, y, 0), new Vector3(half, y, 0), 26, EgBlue, 8, false);
        foreach (var x in new[] { -half + 200, 0f, half - 200 })
        {
            Post(m, new Vector3(x, 0, -60), y + 40, 40, 40, 8, EgIron);
            Beam(m, new Vector3(x, 24, -200), new Vector3(x, 24, 120), X, 40, 48, 10, EgIronDark);
            AlongZ(m, -80, 40, y + 40, x, 30, 30, 6, EgIron);
        }
        for (var k = 0; k < (int)(DrinkerLength / DrinkerPitch) - 1; k++)
        {
            var x = -half + DrinkerPitch * (k + 1);
            HotelKit.Lathe(m, new Vector3(x, y - 24, 0), -Y, X, Z, new[] { (20f, 0f), (20f, 14f), (14f, 26f), (8f, y - DrinkerTip - 24), (0f, y - DrinkerTip - 20) }, 6, _ => EgSteelLight);
            if (k % 2 == 1) continue;
            Rod(m, 0, new Vector3(x, y - 20, 24), new Vector3(x, DrinkerTip - 50, 50), 5, EgSteel, 4, false);
            HotelKit.Lathe(m, new Vector3(x, DrinkerTip - 80, 40), Y, X, Z, new[] { (0f, 0f), (22f, 0f), (34f, 30f), (30f, 34f) }, 6, j => j == 0 ? EgOil : EgRed);
        }
        Bevel(m, new Vector3(-half - 40, y - 90, -70), new Vector3(-half + 120, y + 110, 70), 14, EgBlue, EgBlueDark);
        Lathe(m, 0, new Vector3(-half + 40, y + 10, 70), Z, X, Y, new[] { (46f, 0f), (46f, 14f), (38f, 20f), (0f, 20f) }, 8, k => k == 2 ? EgDial : EgBrass);
        return Culled(m).ToBody(header);
    }

    // ---- an A-frame perch (138) ---------------------------------------------------------------------------------------------------------
    // Two A-shaped timber ends, braced, steel rungs between them on both slopes (PerchRungs on the front), a cross foot under each end, an
    // oil tray under it all (the owls drip)
    private static Body BuildPerchFrame(byte[] header)
    {
        var m = new CarMesh("an A-frame perch", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float h = PerchHalf, apex = 1080, foot = 600;
        Bevel(m, new Vector3(-h + 80, 0, -foot + 120), new Vector3(h - 80, 30, foot - 120), 10, EgIronDark);
        HotelKit.Face(m, EgOil, Y, new(-h + 160, 31, -foot + 200), new(h - 160, 31, -foot + 200), new(h - 160, 31, foot - 200), new(-h + 160, 31, foot - 200));
        foreach (var x in new[] { -h, h })
        {
            Beam(m, new Vector3(x, 30, -foot - 60), new Vector3(x, 30, foot + 60), X, 80, 60, 12, EgWoodDark);
            foreach (var s in new[] { -1f, 1f })
                Beam(m, new Vector3(x, 30, s * foot), new Vector3(x, apex, s * 20), X, 70, 70, 14, EgWood);
            Beam(m, new Vector3(x, 450, -foot * 0.58f), new Vector3(x, 450, foot * 0.58f), X, 50, 50, 10, EgWoodDark);
            HotelKit.Turned(m, new Vector3(x, apex - 10, 0), new[] { (60f, 0f), (60f, 30f), (30f, 60f), (0f, 70f) }, 6, EgBrass);
        }
        foreach (var (y, z) in PerchRungs)
            foreach (var s in new[] { -1f, 1f })
            {
                Rod(m, 0, new Vector3(-h - 30, y - RungR, s * z), new Vector3(h + 30, y - RungR, s * z), RungR, EgSteelLight, 6, false);
                if (s > 0) foreach (var x in new[] { -h + 60, h - 60 }) EggKit.Bolt(m, new Vector3(x, y - RungR, z + RungR + 2), Z, 14, EgSteelDark);
            }
        return Culled(m).ToBody(header);
    }

    // ---- the tiered perch (139) ---------------------------------------------------------------------------------------------------------
    // Brass rails in four tiers rising towards the back (TierRails), on three stepped steel frames; skids under them
    private static Body BuildPerchTiers(byte[] header)
    {
        var m = new CarMesh("the tiered perch", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float h = TiersHalf;
        foreach (var x in new[] { -h, 0f, h })
        {
            Beam(m, new Vector3(x, 30, 560), new Vector3(x, 30, -560), X, 60, 60, 12, EgIronDark);
            for (var k = 0; k < TierRails.Length; k++)
            {
                var (y, z) = TierRails[k];
                Post(m, new Vector3(x, 60, z), y - RungR * 2, 44, 44, 8, EgGreen);
                if (k > 0)
                {
                    var (py, pz) = TierRails[k - 1];
                    Beam(m, new Vector3(x, py - 40, pz), new Vector3(x, y - 40, z), X, 34, 34, 8, EgGreenDark);
                }
            }
        }
        foreach (var (y, z) in TierRails)
        {
            Rod(m, 0, new Vector3(-h - 50, y - RungR, z), new Vector3(h + 50, y - RungR, z), RungR, EgBrass, 6, false);
            foreach (var x in new[] { -h - 50f, h + 50f }) HotelKit.Turned(m, new Vector3(x, y - RungR * 2 - 6, z), new[] { (34f, 0f), (34f, 44f), (0f, 50f) }, 6, EgBrassDark);
        }
        return Culled(m).ToBody(header);
    }

    // ---- the dust bath's things (140): on the main level along the pit's north edge -----------------------------------------------------
    // The riddle on its legs (its mesh in a timber frame), the sack of sand slumped against it, the rake leant on it, the sign (sand, not
    // grit) on its post
    private static Body BuildDustBathKit(byte[] header)
    {
        var m = new CarMesh("the dust bath's things", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // the riddle
        const float rx = -250, ry = 560;
        foreach (var (x, z) in new[] { (-560f, -150f), (60f, -150f), (-560f, 150f), (60f, 150f) })
            Post(m, new Vector3(x, 0, z), ry, 40, 40, 8, EgWoodDark);
        // (a deep frame, the mesh sunk in it -- its far sides seen over the mesh -- and stretchers between the legs)
        foreach (var z in new[] { -190f, 190f }) AlongX(m, -600, 100, ry + 55, z, 120, 44, 12, EgWood);
        foreach (var x in new[] { -600f, 100f }) AlongZ(m, -190, 190, ry + 55, x, 120, 44, 12, EgWood);
        foreach (var z in new[] { -150f, 150f }) AlongX(m, -540, 40, 200, z, 44, 30, 8, EgWoodDark);
        foreach (var x in new[] { -560f, 60f }) AlongZ(m, -130, 130, 200, x, 44, 30, 8, EgWoodDark);
        HotelKit.Tiles(m, EgSteel, Y, new(-580, ry + 20, -170), new(80, ry + 20, -170), new(80, ry + 20, 170), new(-580, ry + 20, 170), 8, 4,
            (i, j) => (i + j) % 2 == 0 ? EgSteelDark.Colour : EgSteel.Colour);
        // the sack of sand
        HotelKit.Cushion(m, new Vector3(320, 230, 40), new Vector3(200, 230, 150), 2.6f, EgStrawDark, 10, 5);
        HotelKit.Turned(m, new Vector3(320, 440, 40), new[] { (80f, 0f), (40f, 40f), (60f, 90f), (0f, 110f) }, 6, EgStrawDark);
        HotelKit.Face(m, EgBoard, Z, new(220, 200, 191), new(420, 200, 191), new(420, 320, 191), new(220, 320, 191));
        // the rake leant on the riddle
        Rod(m, 0, new Vector3(130, 0, 230), new Vector3(-120, 1100, 230), 16, EgWood, 5);
        Beam(m, new Vector3(-10, 30, 230), new Vector3(270, 30, 230), Y, 50, 30, 6, EgSteel);
        for (var k = 0; k < 6; k++) Beam(m, new Vector3(10 + k * 50, 30, 245), new Vector3(10 + k * 50, -10, 290), X, 10, 10, 0, EgSteel);
        // the sign on its post
        Post(m, new Vector3(600, 0, -60), 900, 40, 40, 8, EgWoodDark);
        var f = new Frame(new Vector3(600, 820, -30), X, Y, Z);
        Plate(m, 0, f, new (float, float)[] { (-130, -90), (130, -90), (130, 90), (-130, 90) }, 30, 10, EgCream, EgWood);
        for (var k = 0; k < 3; k++) Decal(m, 0, f.Up(1), Round(-60 + k * 60, -40, 40, 18, 8, 0, 180), EgStrawDark);
        Decal(m, 0, f.Up(1), Round(0, 30, 30, 30, 8), EgBrassDark);
        return Culled(m).ToBody(header);
    }

    // ---- a gooseneck lamp (142) ---------------------------------------------------------------------------------------------------------
    // A cast foot, a bevelled post, the neck bent out LampReach along x, the enamel shade hanging from it and its bulb lit
    private static Body BuildHangingLamp(byte[] header)
    {
        var m = new CarMesh("a gooseneck lamp", new[] { -1 }) { Limit = FarmProps.BodyMax };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (0f, 60f), (150f, 60f), (170f, 40f), (170f, 0f) }, 10, _ => EgIron);
        Post(m, new Vector3(0, 60, 0), LampY + 300, 60, 60, 14, EgGreenDark);
        HotelKit.Turned(m, new Vector3(0, 60, 0), new[] { (70f, 0f), (70f, 40f), (40f, 60f), (40f, 70f) }, 8, EgBrass);
        var bend = Enumerable.Range(0, 7).Select(i =>
        {
            var a = i * MathF.PI / 6;
            return new Vector3(LampReach / 2f - MathF.Cos(a) * LampReach / 2f, LampY + 300 + MathF.Sin(a) * 260, 0);
        }).ToArray();
        Tube(m, bend, 26, EgGreenDark, 6);
        var head = new Vector3(LampReach, LampY, 0);
        Rod(m, 0, bend[^1], head + Y * 120, 14, EgIron, 5, false);
        HotelKit.Lathe(m, head + Y * 120, -Y, X, Z, new[] { (0f, -20f), (50f, -20f), (70f, 0f), (240f, 160f), (260f, 180f) }, 12, k => k >= 2 ? EgGreen : EgGreenDark);
        GlowOrb(m, head - Y * 40, 50, GlowYellow, GlowWhite, 6, 1.2f);
        return Culled(m).ToBody(header);
    }

    // ---- oil drums (144) ----------------------------------------------------------------------------------------------------------------
    // Two standing (red, blue; rolled hoops, a bung on top, a funnel in one), one lying on its cradle with its tap and the drip tray under it
    private static Body BuildOilDrums(byte[] header)
    {
        var m = new CarMesh("oil drums", new[] { -1 }) { Limit = FarmProps.BodyMax };
        (float, float)[] Drum(float r, float h) => new[] { (0f, 0f), (r - 10, 0f), (r, 16f), (r, h * 0.33f - 14), (r + 12, h * 0.33f), (r, h * 0.33f + 14), (r, h * 0.66f - 14), (r + 12, h * 0.66f),
            (r, h * 0.66f + 14), (r, h - 16), (r - 10, h), (r - 30, h), (r - 30, h - 14), (0f, h - 14) };
        HotelKit.Lathe(m, new Vector3(-420, 0, -180), Y, X, Z, Drum(280, 880), 12, k => k is 4 or 5 or 7 or 8 ? EgRedDark : EgRed);
        HotelKit.Lathe(m, new Vector3(160, 0, -220), Y, X, Z, Drum(280, 880), 12, k => k is 4 or 5 or 7 or 8 ? EgBlueDark : EgBlue);
        HotelKit.Turned(m, new Vector3(-360, 866, -120), new[] { (40f, 0f), (40f, 24f), (0f, 30f) }, 6, EgBrass);
        HotelKit.Turned(m, new Vector3(220, 866, -260), new[] { (0f, 0f), (20f, 0f), (20f, 120f), (150f, 260f), (160f, 280f), (140f, 280f) }, 8, EgSteelLight);
        // the one on its cradle, its tap, the tray
        foreach (var x in new[] { 280f, 700f })
            Plate(m, 0, new Frame(new Vector3(x + 30, 0, 220), Z, Y, X), new (float, float)[] { (-260, 0), (260, 0), (260, 160), (180, 190), (0, 230), (-180, 190), (-260, 160) }, 60, 12, EgIron, EgIronDark);
        HotelKit.Lathe(m, new Vector3(160, 450, 220), X, Z, Y, Drum(260, 760), 12, k => k is 4 or 5 or 7 or 8 ? EgGreenDark : EgGreen);
        Rod(m, 0, new Vector3(920, 350, 220), new Vector3(980, 350, 220), 22, EgBrass, 6, false);
        Rod(m, 0, new Vector3(980, 350, 220), new Vector3(980, 250, 220), 14, EgBrass, 5, false);
        Bevel(m, new Vector3(860, 0, 100), new Vector3(1100, 40, 340), 8, EgIronDark);
        HotelKit.Face(m, EgOil, Y, new(880, 41, 120), new(1080, 41, 120), new(1080, 41, 320), new(880, 41, 320));
        return Culled(m).ToBody(header);
    }
}

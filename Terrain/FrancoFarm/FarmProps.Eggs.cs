using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.EggKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's bodies (120-159, 240-254: FarmRoom.Owls places them): the egg-laying house of the game's own mechanic owls (the user,
// 2026-12-08: "I like the mechanical chicken model, but I asked you to use the mechanical owls that already existed in-game to produce the
// mechanical eggs"; the owls themselves, and the bodies with the owl in them, FarmAnimals.Owl). A real laying house, made in clockwork:
// what a commercial one holds -- banks of roll-away nests in tiers, curtained to keep them dark, the eggs rolling out of the owl's reach
// into a gutter and onto the egg belt along their foot, the belt carrying them to the egg room (a candling booth, a grader sorting them by
// weight into lanes, the packing table with its trays of thirty, a trolley of full trays, a cold store, the crates on the loading dock),
// the feed hopper and its pan feeder line, the nipple drinker lines and their header tank, perches, a dust bath, a brooder under a heat
// lamp -- and the farm's own: the winding station, the repair bench. The families' files:
//   - FarmProps.Eggs.cs        the nest banks on their plinth along the north wall, the egg belt along their foot, its corner and run
//                              south to the egg room, the eggs riding it
//   - FarmProps.OwlsEggRoom.cs the candling booth, the grader, the packing table, the tray trolley, the cold store, the refinery's crates,
//                              the dispatch pallet, the laying board
//   - FarmProps.OwlsWork.cs    the winding station, the repair bench and its tool board, the parts cabinet
//   - FarmProps.OwlsYard.cs    the feed hopper and its pan line, the oil header tank and the drinker lines, the perches, the dust bath's
//                              things, the hanging lamps, the oil drums
// Each stands on the floor at its origin, its front towards +z (a body against the west rock: towards +x), placed at beta 0 and made for
// the room's camera (from the south-east): its faces the camera never sees left out (EggKit.Culled). A body against the north rock has its
// back on z 0, against the west rock on x 0. Finishes lit strongly (light 0.9-1.0 on colours low on their ramps: each face its own
// shade), edges bevelled.
internal static partial class FarmProps
{
    public const int NestBankA = 120, NestBankB = 121, NestBankC = 122, NestBelt = 123, BeltRun = 124, CandlingBooth = 125, Grader = 126, PackingTable = 127,
        TrayTrolley = 128, RefineryCrates = 129, EggCooler = 130, WindingStation = 131, RepairBench = 132, PartsCabinet = 133, FeedHopper = 134, FeedLine = 135,
        OilTank = 136, DrinkerLine = 137, PerchFrame = 138, PerchTiers = 139, DustBathKit = 140, EggRun = 141, HangingLamp = 142, DispatchPallet = 143,
        OilDrums = 144, LayingBoard = 145, NestBeltDrive = 146, WindingControls = 147, ToolBoard = 148;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> EggBodies => new (int, string, Func<byte[], Body>)[]
    {
        (NestBankA, "a bank of the owls' nest boxes", h => BuildNestBank(h, 0)),
        (NestBankB, "a bank of the owls' nest boxes (2)", h => BuildNestBank(h, 1)),
        (NestBankC, "a bank of the owls' nest boxes (3)", h => BuildNestBank(h, 2)),
        (NestBelt, "the egg belt along a nest bank's foot", h => BuildNestBelt(h, false)),
        (NestBeltDrive, "the egg belt along a nest bank's foot, its drive", h => BuildNestBelt(h, true)),
        (BeltRun, "the egg belt's corner and its run to the egg room", BuildBeltRun),
        (EggRun, "eggs riding the belt", BuildEggRun),
    }.Concat(EggRoomBodies).Concat(OwlWorkBodies).Concat(OwlYardBodies);

    // The boxes the owl floor's things stand in, in the room's axes (null: the body's extent, made square by the engine)
    private static short[]? EggBox(int generic) => generic switch
    {
        NestBankA or NestBankB or NestBankC => Bx(-NestBankLength / 2, 0, 0, NestBankLength / 2, 1900, NestBankDepth),
        NestBelt => Bx(-NestBankLength / 2, 0, PlinthBeltNear - 20, NestBankLength / 2, BeltTopOnPlinth + 40, PlinthBeltFar + 20),
        NestBeltDrive => Bx(-NestBankLength / 2, 0, PlinthBeltNear - 70, NestBankLength / 2 + BeltDriveLength, 780, PlinthBeltFar + 160),
        BeltRun => Bx(-140, 0, -140, BeltCornerR + 10, BeltTop, BeltRunLength),
        EggRun => Bx(-110, 0, -110, 110, 110, 110),
        _ => EggRoomBox(generic) ?? OwlWorkBox(generic) ?? OwlYardBox(generic),
    };
    private static short[] Bx(int x0, int y0, int z0, int x1, int y1, int z1) => new[] { (short)x0, (short)y0, (short)z0, (short)x1, (short)y1, (short)z1 };

    // ---- the owl floor's finishes (palette 42's ramps; each base low enough on its ramp for the light's steps, colour % 16 + light x 9 <= 15):
    // painted steel (the slates), dark iron (the greys), brass (the golds), copper (the red-browns), red rubber and paint, green and blue enamel,
    // timber, fresh boards, straw, the pulp of the egg trays (the warm greys), cream paint
    private static readonly Finish EgSteel = new(11 * 16 + 3, 0.95f), EgSteelDark = new(11 * 16 + 1, 0.95f), EgSteelLight = new(11 * 16 + 5, 0.95f),
        EgIron = new(3 * 16 + 2, 0.95f), EgIronDark = new(3 * 16 + 1, 0.9f), EgBrass = new(6 * 16 + 3, 1f), EgBrassDark = new(6 * 16 + 1, 1f),
        EgCopper = new(5 * 16 + 2, 1f), EgRed = new(4 * 16 + 3, 0.95f), EgRedDark = new(4 * 16 + 1, 0.95f), EgGreen = new(8 * 16 + 3, 1f),
        EgGreenDark = new(8 * 16 + 1, 1f), EgBlue = new(12 * 16 + 3, 1f), EgBlueDark = new(12 * 16 + 1, 1f), EgWood = new(1 * 16 + 3, 1f), EgWoodDark = new(1 * 16 + 1, 1f),
        EgBoard = new(6 * 16 + 2, 1f), EgStraw = new(6 * 16 + 4, 0.95f), EgStrawDark = new(6 * 16 + 2, 0.95f), EgPulp = new(14 * 16 + 3, 1f),
        EgPulpDark = new(14 * 16 + 1, 1f), EgRubber = new(3 * 16 + 1, 0.6f), EgInside = new(3 * 16 + 0, 0.3f), EgCream = new(2 * 16 + 4, 1f),
        EgTeal = new(10 * 16 + 3, 0.95f), EgOil = new(10 * 16 + 1, 0.6f), EgDial = new(2 * 16 + 6, 0.9f), EgBlack = new(3 * 16 + 0, 0.4f);
    // (glows, drawn as they are)
    private const int GlowOrange = 15 * 16 + 1, GlowAmber = 15 * 16 + 3, GlowYellow = 15 * 16 + 4, GlowGreen = 15 * 16 + 7, GlowCyan = 15 * 16 + 8,
        GlowRed = 15 * 16 + 9, GlowWhite = 15 * 16 + 12, GlowHot = 15 * 16 + 14;

    // ---- the nest banks (120-122) -----------------------------------------------------------------------------------------------------------
    // Seven cubbies in each of two tiers, NestBankLength along x, against the rock (z 0) facing +z, on the nest plinth (y 0 its top): a ribbed
    // steel skirt under the lower tier (the belt runs before it); each tier's dark backs, its straw floors sloping forward (a roll-away nest:
    // the egg rolls out of the owl's reach), steel dividers; the upper tier's gutter along the shelf's front, its eggs rolled into it, and the
    // landing rail before it on brackets; red rubber curtain strips over the empty nests (a laying owl wants a dark nest), gathered aside
    // over the open ones with an egg or two lying in the straw; end panels shaped to the roof, the east one's egg counter; a corrugated copper
    // roof sloping back up to the rock with a brass fascia; a caged lamp under the fascia; the upper gutter's chute down to the belt at the
    // west end. The cubbies an owl sits in are left bare: FarmAnimals.OwlInNest -- the owl, its nest, the cubby's front -- stands in each.
    public const int NestBankLength = 4096, NestPitch = 560, NestCubbies = 7, NestEnd = 88, NestOwlZ = 340, NestFront = 280, NestFloorUp = 40, NestHeight = 640,
        NestBankDepth = 900, NestRoofFront = 1600, NestRoofBack = 1880;
    public static readonly int[] NestTierFloor = { 220, 920 };
    // the belt along the banks' foot: across (z from the rock), its top over the plinth
    public const int PlinthBeltNear = 640, PlinthBeltFar = 860, BeltTopOnPlinth = 170;
    public static float CubbyX(int k) => -NestBankLength / 2f + NestEnd + NestPitch * (k + 0.5f);
    // where an owl sits in a cubby (over the bank's origin): the cubby's middle, the owl's root over its floor
    public static (float X, float Y, float Z) NestOwlAt(int tier, int cubby) => (CubbyX(cubby), NestTierFloor[tier] + NestFloorUp, NestOwlZ);
    // the owls in each bank's cubbies (tier, cubby, eggs laid before it) and the cubbies left open (no owl, an egg in the straw)
    public static (int Tier, int Cubby, bool Eggs)[] NestOwls(int bank) => bank switch
    {
        0 => new[] { (0, 1, true), (1, 3, false), (0, 5, false) },
        1 => new[] { (1, 1, true), (0, 3, false), (1, 5, false) },
        _ => new[] { (0, 2, false), (1, 4, true), (0, 6, true) },
    };
    private static (int Tier, int Cubby)[] NestOpen(int bank) => bank switch
    {
        0 => new[] { (1, 0), (0, 3) },
        1 => new[] { (0, 0), (1, 3) },
        _ => new[] { (1, 1), (0, 4) },
    };
    // its lamp's place along it (x over the bank's origin), for the floor's pool of light under it
    public static int NestLampX(int bank) => bank switch { 1 => 300, 2 => 1100, _ => -900 };

    private static readonly Finish NbInside = new(3 * 16 + 0, 0.35f), NbRoof = new(5 * 16 + 2, 1f), NbRoofDark = new(5 * 16 + 1, 1f);

    private static Body BuildNestBank(byte[] header, int v)
    {
        var m = new CarMesh($"nest bank {v}", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float half = NestBankLength / 2f, x0 = -half + NestEnd, x1 = half - NestEnd, front = NestOwlZ + NestFront;
        var owls = NestOwls(v);
        var open = NestOpen(v);
        bool OwlIn(int t, int k) => owls.Any(o => o.Tier == t && o.Cubby == k);
        bool Open(int t, int k) => open.Any(o => o.Tier == t && o.Cubby == k);

        // the skirt under the lower tier, behind the belt: a dark steel panel, a pressed rib under each divider, a brass kick strip
        Block(m, new(x0, 0, front - 80), new(x1, NestTierFloor[0] - 20, front - 60), EgSteelDark, Sides.Front);
        for (var k = 0; k <= NestCubbies; k++)
        {
            var x = x0 + NestPitch * k;
            Block(m, new(x - 18, 30, front - 60), new(x + 18, NestTierFloor[0] - 20, front - 40), EgSteel, Sides.Front | Sides.Right);
        }
        AlongX(m, x0, x1, 18, front - 50, 36, 24, 0, EgBrassDark);

        foreach (var t in new[] { 0, 1 })
        {
            float yf = NestTierFloor[t], top = yf + NestHeight;
            // the dark backs, the straw floors sloping forward (each cubby's own straw shade)
            HotelKit.Face(m, NbInside, Z, new(x0, yf, 40), new(x1, yf, 40), new(x1, top, 40), new(x0, top, 40));
            HotelKit.Tiles(m, EgStraw, Vector3.Normalize(new Vector3(0, 1, 0.06f)), new(x0, yf + 34, 40), new(x1, yf + 34, 40), new(x1, yf, front - 8), new(x0, yf, front - 8),
                NestCubbies, 1, (i, _) => (i + t + v) % 3 == 0 ? EgStrawDark.Colour : (i + t) % 2 == 0 ? EgStraw.Colour : EgStraw.Colour - 1);
            // the dividers: steel sheets, their front edges folded (a lit lip)
            for (var k = 1; k < NestCubbies; k++)
            {
                var x = x0 + NestPitch * k;
                Block(m, new(x - 10, yf, 40), new(x + 10, top, front - 30), EgSteel, Sides.Right);
                Block(m, new(x - 15, yf, front - 30), new(x + 15, top, front - 4), EgSteelLight, Sides.Front | Sides.Right);
            }
            // the curtain rail
            Rod(m, 0, new(x0 + 10, top - 24, front - 12), new(x1 - 10, top - 24, front - 12), 8, EgBrassDark, 5, false);
            for (var k = 0; k < NestCubbies; k++)
            {
                var cx = CubbyX(k);
                if (OwlIn(t, k)) continue;
                if (Open(t, k))
                {
                    // gathered aside: a bunch of strips each side; eggs lying in the straw
                    foreach (var s in new[] { -1f, 1f })
                        Strip(m, cx + s * (NestPitch / 2f - 40), top - 24, front - 10, 64, NestHeight - 260, s * 0.6f, EgRedDark);
                    Egg(m, 0, new Vector3(cx - 90, yf + 40, front - 170), Vector3.Normalize(new Vector3(1, 0.1f, 0.25f)), 140, 50, EggLooks[(k + t + v) % EggLooks.Length], 3);
                    Egg(m, 0, new Vector3(cx + 40, yf + 36, front - 90), Vector3.Normalize(new Vector3(0.8f, 0.05f, -0.5f)), 140, 50, EggLooks[(k + t + v + 2) % EggLooks.Length], 3);
                    continue;
                }
                // drawn: a pleated curtain of three strips over the opening, each its own length and lean
                Pleats(m, cx, top - 24, front - 6, NestPitch - 50, NestHeight - 120, k * 3 + t + v);
            }
        }
        // the upper tier's gutter along the shelf's front, the eggs rolled into it (low and close in: nothing of the bank's may stand in
        // front of a lower tier's owl on the screen -- the bank is drawn under the actors)
        {
            const float y = 860;
            AlongX(m, x0, x1, y, front + 30, 50, 80, 12, EgBrass);
            HotelKit.Face(m, EgStrawDark, Y, new(x0, y + 26, front - 10), new(x1, y + 26, front - 10), new(x1, y + 26, front + 66), new(x0, y + 26, front + 66));
            foreach (var (x, look) in new[] { (-1250f, 1), (-180f, 3), (900f, 0), (1500f, 2) })
                Egg(m, 0, new Vector3(x + v * 90, y + 66, front + 28), Vector3.Normalize(new Vector3(1, 0.04f, (look % 2) * 0.3f - 0.15f)), 130, 46, EggLooks[(look + v) % EggLooks.Length], 3);
        }
        // the end panels, shaped to the roof (the west one's faces turned from the camera are left out); the egg counter on the east one
        foreach (var s in new[] { -1f, 1f })
        {
            var f = s < 0 ? new Frame(new Vector3(-half, 0, 0), Z, Y, -X) : new Frame(new Vector3(half, 0, 0), -Z, Y, X);
            var outline = new (float, float)[] { (0, 0), (front + 120, 0), (front + 120, NestRoofFront - 10), (60, NestRoofBack - 10), (0, NestRoofBack - 10) };
            Plate(m, 0, f, s < 0 ? outline : outline.Select(p => (-p.Item1, p.Item2)).ToArray(), NestEnd, 20, EgSteel, EgSteelLight);
        }
        // (the east panel's pressed ribs and its bolts: a sheet with a form, not a slab)
        foreach (var y in new[] { 560f, 1060f, 1460f })
            Block(m, new(half, y, 70), new(half + 16, y + 44, y > 1400 ? front - 60 : front + 60), EgSteelLight, Sides.Lit, chamfer: 14);
        foreach (var z in new[] { 110f, front + 40 })
            foreach (var y in new[] { 120f, 400f, 880f, 1300f })
                Bolt(m, new Vector3(half, y, z), X, 14, EgSteelLight);
        {
            var dial = new Vector3(half + 2, 1220, 380);
            Lathe(m, 0, dial, X, -Z, Y, new[] { (90f, 0f), (90f, 16f), (78f, 24f), (0f, 24f) }, 10, k => k == 2 ? EgDial : EgBrass);
            Decal(m, 0, new Frame(dial + X * 25, -Z, Y, X), new (float, float)[] { (-4, 0), (4, 0), (36, 54) }, EgBlack);
            Decal(m, 0, new Frame(dial + X * 25, -Z, Y, X), new (float, float)[] { (-44, -50), (44, -50), (44, -30), (-44, -30) }, EgBlack);
            Block(m, new(half, 820, 260), new(half + 50, 960, 500), EgBrassDark, Sides.Lit, chamfer: 10);
            for (var d = 0; d < 4; d++)
                Decal(m, 0, new Frame(new Vector3(half + 51, 890, 300 + d * 50), -Z, Y, X), new (float, float)[] { (-18, -30), (18, -30), (18, 30), (-18, 30) }, EgCream);
        }
        // the roof: corrugated copper sloping up to the rock, its brass fascia along the front, the ridge flashing against the rock
        {
            // (2026-12-11, the user: "A lot of the farm models look flat and need revisiting": the roof was one smooth sheet in two
            // shades -- now standing seams: each pan a flat between two ribs, every face its own corners, so a rib's east side, its top
            // and the pan each take their own light, and the sheet's front edge shows its profile)
            const int n = 10;
            var slope = Vector3.Normalize(new Vector3(0, front + 180, NestRoofBack - NestRoofFront));
            const float rib = 34, ribW = 44;
            Vector3 F(float x, float lift) => new(x, NestRoofFront + 40 + lift, front + 180);
            Vector3 B(float x, float lift) => new(x, NestRoofBack + lift, 30);
            var pitch = (NestBankLength - 20) / n;
            for (var i = 0; i < n; i++)
            {
                float xa = -half + 10 + pitch * i, xb = xa + pitch - ribW;
                var pan = (i + v) % 3 == 0 ? NbRoofDark : NbRoof;
                HotelKit.Face(m, pan, slope, F(xa, 0), F(xb, 0), B(xb, 0), B(xa, 0));
                // the rib: its west slope, its top, its east slope; its front end
                HotelKit.Face(m, NbRoofDark, Vector3.Normalize(slope - X * 1.2f), F(xb, 0), F(xb + 12, rib), B(xb + 12, rib), B(xb, 0));
                HotelKit.Face(m, new Finish(NbRoof.Colour + 1, 1f), slope, F(xb + 12, rib), F(xb + ribW - 12, rib), B(xb + ribW - 12, rib), B(xb + 12, rib));
                HotelKit.Face(m, NbRoofDark, Vector3.Normalize(slope + X * 1.2f), F(xb + ribW - 12, rib), F(xb + ribW, 0), B(xb + ribW, 0), B(xb + ribW - 12, rib));
                HotelKit.Face(m, NbRoofDark, Z, F(xb, 0), F(xb + ribW, 0), F(xb + ribW - 12, rib), F(xb + 12, rib));
            }
            AlongX(m, -half - 20, half + 20, NestRoofFront + 20, front + 190, 90, 50, 14, EgBrass);
            AlongX(m, -half, half, NestRoofBack + 20, 40, 50, 70, 12, EgBrassDark);
        }
        // the caged lamp under the fascia: a bracket, its brass cap, the glowing bulb in its cage
        {
            var lx = NestLampX(v);
            var hang = new Vector3(lx, NestRoofFront - 140, front + 260);
            AlongZ(m, front + 170, front + 260, NestRoofFront + 10, lx, 24, 24, 6, EgIron);
            Rod(m, 0, new Vector3(lx, NestRoofFront + 10, front + 260), hang + Y * 70, 6, EgIron, 4, false);
            HotelKit.Turned(m, hang + Y * 30, new[] { (0f, 0f), (54f, 0f), (60f, 16f), (30f, 40f), (12f, 50f), (0f, 52f) }, 8, EgBrass);
            GlowOrb(m, hang - Y * 20, 34, GlowAmber, GlowWhite, 6, 1.2f);
            for (var k = 0; k < 4; k++)
            {
                var d = new Vector3(MathF.Cos(k * MathF.PI / 2 + 0.4f), 0, MathF.Sin(k * MathF.PI / 2 + 0.4f));
                Rod(m, 0, hang + Y * 30 + d * 50, hang - Y * 70 + d * 44, 5, EgIron, 4, false);
            }
        }
        // the upper gutter's chute down to the belt at the west end
        Tube(m, new[] { new Vector3(x0 + 60, NestTierFloor[1] - 30, front + 40), new Vector3(x0 - 10, NestTierFloor[1] - 120, front + 90), new Vector3(x0 - 40, 520, front + 120),
            new Vector3(x0 - 40, BeltTopOnPlinth + 70, front + 120) }, 34, EgCopper, 8);
        return Culled(m).ToBody(header);
    }

    // A curtain strip of red rubber hanging from (x, y, z) `drop` down, `w` across, folded down its middle (two faces catching the light
    // apart), its foot swung `lean` across
    private static void Strip(CarMesh m, float x, float y, float z, float w, float drop, float lean, Finish f)
    {
        float hw = w / 2, sx = lean * 60;
        var tl = new Vector3(x - hw, y, z); var tm = new Vector3(x, y, z + 12); var tr = new Vector3(x + hw, y, z);
        var bl = new Vector3(x - hw + sx, y - drop, z + 20); var bm = new Vector3(x + sx, y - drop, z + 34); var br = new Vector3(x + hw + sx, y - drop, z + 20);
        HotelKit.Face(m, f, Vector3.Normalize(new Vector3(-0.45f, 0, 1)), tl, tm, bm, bl);
        HotelKit.Face(m, f with { Colour = f.Colour + 1 }, Vector3.Normalize(new Vector3(0.45f, 0, 1)), tm, tr, br, bm);
    }

    // A curtain of red rubber strips hung from (x, y, z), `w` across, about `drop` long: three strips, their edges shared, pleated (in and
    // out along z, so each catches the light its own way), each strip's foot its own length, a shade apart
    private static void Pleats(CarMesh m, float x, float y, float z, float w, float drop, int seed)
    {
        // (each strip a fold of its own -- two faces a shade apart, its foot swung its own way, the middle one hung in front of its
        // neighbours -- under a pelmet strip along the rail: a hanging thing with thickness, not a sheet)
        for (var i = 0; i < 3; i++)
        {
            var sw = w / 3 + 14;
            var len = drop - ((seed * 7 + i * 5) % 4) * 36;
            var lean = ((seed + i) % 3 - 1) * 0.25f;
            Strip(m, x - w / 3 + w / 3 * i, y, z + (i == 1 ? 16 : 0), sw, len, lean, (i + seed) % 3 == 0 ? EgRedDark : EgRed);
        }
        HotelKit.Face(m, EgRedDark, Vector3.Normalize(new Vector3(0, 0.5f, 1)), new(x - w / 2 - 6, y - 46, z + 30), new(x + w / 2 + 6, y - 46, z + 30), new(x + w / 2 + 6, y + 8, z + 14), new(x - w / 2 - 6, y + 8, z + 14));
    }

    // ---- the egg belt along a bank's foot (123; 146 the line's east end, its drive beyond it): NestBankLength along x, across z
    // PlinthBeltNear-Far, its top BeltTopOnPlinth over the plinth: side channels (bevelled steel with a brass edge), the belt (dark rubber,
    // its slats a shade each), legs; eggs lying on it here and there; the drive (a ribbed green motor on its gearbox, the chain guard up to
    // the belt's end roller, a brass cog) past the east end
    public const int BeltDriveLength = 720;
    private static Body BuildNestBelt(byte[] header, bool drive)
    {
        var m = new CarMesh(drive ? "the egg belt's drive" : "the egg belt", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float half = NestBankLength / 2f, near = PlinthBeltNear, far = PlinthBeltFar, top = BeltTopOnPlinth, mid = (near + far) / 2;
        BeltFrame(m, new Vector3(-half, 0, 0), new Vector3(half, 0, 0), mid, top, 0);
        foreach (var (x, look, a) in new[] { (-1500f, 0, 0.2f), (-1350f, 2, -0.3f), (-300f, 1, 0.1f), (700f, 4, 0.5f), (820f, 3, -0.1f), (1700f, 2, 0.3f) })
            Egg(m, 0, new Vector3(x, top + 50, mid - 40 + (look % 3) * 30), Vector3.Normalize(new Vector3(MathF.Cos(a), 0, MathF.Sin(a))), 140, 50, EggLooks[look], 3);
        if (drive)
        {
            // the gearbox on its iron foot past the belt's end, the motor on it along x, the chain guard up to the end roller
            float g0 = half + 60, g1 = half + 380;
            Bevel(m, new Vector3(g0 - 20, 0, near - 60), new Vector3(g1 + 40, 70, far + 60), 14, EgIron);
            Bevel(m, new Vector3(g0, 70, near - 20), new Vector3(g1, 360, far + 20), 24, EgGreenDark, EgGreen);
            foreach (var (y, z) in new[] { (130f, near - 21), (300f, near - 21), (130f, far + 21), (300f, far + 21) })
                EggKit.Bolt(m, new Vector3(g1 - 40, y, z), z > mid ? Z : -Z, 14, EgBrass);
            Lathe(m, 0, new Vector3(g1, 230, mid), X, Z, Y, new[] { (0f, 0f), (110f, 0f), (124f, 20f), (124f, 70f), (110f, 80f), (124f, 90f), (124f, 160f), (110f, 170f),
                (124f, 180f), (124f, 250f), (96f, 290f), (40f, 300f), (40f, 330f), (0f, 330f) }, 10, k => k is 3 or 6 or 9 ? EgGreenDark : k >= 10 ? EgSteel : EgGreen);
            Cog(m, 0, new Frame(new Vector3((g0 + g1) / 2, 0, far + 21), X, Y, Z), 0, 220, 88, 12, 16, EgBrass, EgBrassDark);
            Block(m, new Vector3(half - 30, top - 110, far - 10), new Vector3(g0 + 60, top + 10, far + 30), EgSteelDark, Sides.Lit, chamfer: 10);
            // its switch box on a post, a red lamp lit while it runs
            Post(m, new Vector3(g1 + 240, 0, far + 40), 640, 40, 40, 8, EgIron);
            Bevel(m, new Vector3(g1 + 170, 560, far + 20), new Vector3(g1 + 310, 760, far + 100), 12, EgRed);
            GlowOrb(m, new Vector3(g1 + 240, 720, far + 104), 16, GlowRed, GlowRed, 5, 1);
            Rod(m, 0, new Vector3(g1 + 200, 620, far + 100), new Vector3(g1 + 220, 670, far + 150), 10, EgBlack, 5);
        }
        return Culled(m).ToBody(header);
    }

    // A stretch of the egg belt from a to b (along x or z, y 0 the floor under it) at `mid` across: its two side channels (bevelled, a brass
    // edge on top), the belt between (rubber slats, a shade each), legs every 700 or so from `legsTo` up, rollers at its ends; its top `top`
    private static void BeltFrame(CarMesh m, Vector3 a, Vector3 b, float mid, float top, float legsTo, bool rollers = true)
    {
        var alongX = MathF.Abs(b.X - a.X) > MathF.Abs(b.Z - a.Z);
        var d = Vector3.Normalize(b - a);
        var across = alongX ? Z : X;
        Vector3 At(Vector3 p, float side, float y) => alongX ? new Vector3(p.X, y, mid + side) : new Vector3(mid + side, y, p.Z);
        const float w = 110;
        foreach (var s in new[] { -1f, 1f })
        {
            Beam(m, At(a, s * w, top - 30), At(b, s * w, top - 30), across, 26, 90, 8, EgSteel);
            Beam(m, At(a, s * (w + 4), top + 18), At(b, s * (w + 4), top + 18), across, 20, 14, 4, EgBrass);
        }
        var len = Vector3.Distance(a, b);
        var n = Math.Max(2, (int)(len / 180));
        HotelKit.Tiles(m, EgRubber, Y, At(a, -w + 13, top), At(b, -w + 13, top), At(b, w - 13, top), At(a, w - 13, top), alongX ? n : 1, alongX ? 1 : n,
            (i, j) => (i + j) % 2 == 0 ? 3 * 16 + 1 : 3 * 16 + 2);
        var legs = Math.Max(1, (int)(len / 1400) + 1);
        for (var k = 0; k < legs; k++)
        {
            var p = Vector3.Lerp(a, b, (k + 0.5f) / legs);
            foreach (var s in new[] { -1f, 1f }) Post(m, At(p, s * (w - 6), legsTo), top - 70, 30, 30, 0, EgIron);
            Beam(m, At(p, -w, top - 90), At(p, w, top - 90), d, 24, 24, 0, EgIronDark);
        }
        if (!rollers) return;
        foreach (var e in new[] { a, b })
            Lathe(m, 0, At(e, -w, top - 30), across, alongX ? X : Z, Y, new[] { (0f, 0f), (36f, 0f), (36f, 2 * w), (0f, 2 * w) }, 8, _ => EgSteelLight);
    }

    // ---- the belt's corner and run (124): its origin the run's middle line (x 0) level with the nest line's belt's middle (z 0), on the
    // floor's main level. The nest line's belt ends at x BeltCornerR; the belt turns there from running west to running south (a quarter
    // round BeltCornerR about (BeltCornerR, BeltCornerR)), then runs on to z BeltRunLength, the candling booth's mouth; its top BeltTop over
    // the floor throughout -- on the nest plinth (z < RunPlinthEdge) its legs stand on the plinth. Its box no higher than the belt's top:
    // the eggs riding it are drawn over it.
    public const int BeltTop = 426, BeltRunLength = 3858, RunPlinthEdge = 778, PlinthRise = 256, BeltCornerR = 260;
    private static Body BuildBeltRun(byte[] header)
    {
        var m = new CarMesh("the egg belt's corner and run", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float top = BeltTop, r = BeltCornerR;
        var centre = new Vector3(r, 0, r);
        var arcs = Enumerable.Range(0, 5).Select(i => i * MathF.PI / 8).ToArray();
        Vector3 Arc(float a, float radius, float y) => centre + new Vector3(-MathF.Sin(a) * radius, y, -MathF.Cos(a) * radius);
        for (var i = 0; i < 4; i++)
        {
            m.Light = EgRubber.Light;
            var hs = new[] { m.P(0, Arc(arcs[i], r - 97, top)), m.P(0, Arc(arcs[i + 1], r - 97, top)), m.P(0, Arc(arcs[i + 1], r + 97, top)), m.P(0, Arc(arcs[i], r + 97, top)) };
            m.In(hs, i % 2 == 0 ? 3 * 16 + 1 : 3 * 16 + 2, (m.At(hs[0]) + m.At(hs[2])) / 2 + Y * 1000);
        }
        Tube(m, arcs.Select(a => Arc(a, r + 116, top + 18)).ToArray(), 12, EgBrass, 6);
        Tube(m, arcs.Select(a => Arc(a, r + 110, top - 30)).ToArray(), 40, EgSteel, 6);
        Tube(m, arcs.Select(a => Arc(a, r - 110, top - 30)).ToArray(), 30, EgSteel, 6);
        Post(m, Arc(MathF.PI / 4, r + 40, PlinthRise), top - 70, 34, 34, 8, EgIron);
        // the run south, its legs on the plinth and then on the floor
        BeltFrame(m, new Vector3(0, 0, r), new Vector3(0, 0, RunPlinthEdge - 40), 0, top, PlinthRise, rollers: false);
        BeltFrame(m, new Vector3(0, 0, RunPlinthEdge - 40), new Vector3(0, 0, BeltRunLength), 0, top, 0);
        foreach (var (z, look) in new[] { (1300f, 1), (1420f, 3), (2500f, 0), (3300f, 2) })
            Egg(m, 0, new Vector3(-40 + look * 25, top + 50, z), Vector3.Normalize(new Vector3(0.2f * look - 0.3f, 0, 1)), 140, 50, EggLooks[look], 3);
        return Culled(m).ToBody(header);
    }

    // ---- eggs riding the belt (141): four on the belt's top (their feet on y 0), lying every which way; moved along by their track
    private static Body BuildEggRun(byte[] header)
    {
        var m = new CarMesh("eggs riding the belt", new[] { -1 }) { Limit = FarmProps.BodyMax };
        foreach (var (x, z, a, look) in new[] { (-50f, -60f, 0.3f, 0), (60f, 10f, -0.9f, 2), (-30f, 80f, 1.6f, 1), (40f, -90f, 2.4f, 4) })
            Egg(m, 0, new Vector3(x, 50, z) - new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 70, new Vector3(MathF.Cos(a), 0.04f, MathF.Sin(a)), 140, 50, EggLooks[look], 0);
        return m.ToBody(header);
    }
}

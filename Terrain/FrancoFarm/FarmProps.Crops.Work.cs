using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow room's working things (90-94): the ebb-and-flow table of potted peppers and herbs under its LED bars, the propagation cart of
// seedling trays, the potting bench and compost bin, the harvest cart of full crates with the platform scale, and the corner of tools -- a
// step ladder for the racks' top tiers, a circulation fan, a hose reel, empty crates, a knapsack sprayer. Each body's origin its middle on
// the floor, placed at beta 0 (FarmRoom.Crops.cs).
internal static partial class FarmProps
{
    private const float CropEbbHalfX = 460, CropEbbHalfZ = 1200, CropCartHalfX = 320, CropCartHalfZ = 680, CropBenchHalfX = 380, CropBenchHalfZ = 1300,
        CropHarvestHalfX = 460, CropHarvestHalfZ = 1050, CropCornerHalfX = 480, CropCornerHalfZ = 950;

    private static short[]? CropWorkBox(int generic) => generic switch
    {
        CropEbbTable => new short[] { -(short)CropEbbHalfX, 0, -(short)CropEbbHalfZ, (short)CropEbbHalfX, 1700, (short)CropEbbHalfZ },
        CropSeedCart => new short[] { -(short)CropCartHalfX, 0, -(short)CropCartHalfZ, (short)CropCartHalfX, 1550, (short)CropCartHalfZ },
        CropPottingBench => new short[] { -(short)CropBenchHalfX, 0, -(short)CropBenchHalfZ, (short)CropBenchHalfX, 1500, (short)CropBenchHalfZ },
        CropHarvestCart => new short[] { -(short)CropHarvestHalfX, 0, -(short)CropHarvestHalfZ, (short)CropHarvestHalfX, 1100, (short)CropHarvestHalfZ },
        CropWorkCorner => new short[] { -(short)CropCornerHalfX, 0, -(short)CropCornerHalfZ, (short)CropCornerHalfX, 1550, (short)CropCornerHalfZ },
        _ => null,
    };

    // An LED frame over a table: a T-post at each end, the crossbar on each, LED bars along it at `xs` hung from the crossbars at height y;
    // the driver box on the south post, its lamp
    private static void CropLedFrame(CarMesh m, float L, float y, float[] xs)
    {
        foreach (var z in new[] { -L + 40, L - 40 })
        {
            GrowPost(m, new Vector3(0, 0, z), y + 80, 50, GrowGalv);
            GrowAlongX(m, xs.Min() - 80, xs.Max() + 80, y + 60, z, 50, 40, GrowGalv);
        }
        foreach (var x in xs) CropLedBarZ(m, -L + 70, L - 70, y, x, 80, 56);
        GrowBox(m, new Vector3(0, 700, L + 10), new Vector3(140, 200, 60), 0, GrowSteelDark);
        CropGlow(m, CropLampGreen, CropZ, new(-40, 760, L + 41), new(-15, 760, L + 41), new(-15, 780, L + 41), new(-40, 780, L + 41));
    }

    // =====================================================================================================================================
    // 90: the ebb-and-flow table: a black flood tray on a steel table (its legs, aprons), the reservoir tub under it with the fill hose and the
    // overflow; two rows of square pots in the tray -- sweet peppers (red and yellow fruit hanging) down the east row, herbs down the west --
    // under two LED bars on their posts.
    private static Body BuildCropEbbTable(byte[] header)
    {
        const string name = "the ebb-and-flow table";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float X = CropEbbHalfX - 20, Z = CropEbbHalfZ - 20, top = 780;
        foreach (var (x, z) in new[] { (X - 30, Z - 30), (X - 30, -Z + 30), (-X + 30, Z - 30) })
            CropSlab(m, new Vector3(x, (top - 60) / 2, z), new Vector3(60, top - 60, 60), CropSteel);
        CropSlab(m, new Vector3(X - 20, top - 100, 0), new Vector3(40, 80, 2 * Z - 60), CropSteel, null, CropSteelDark);
        CropSlab(m, new Vector3(0, top - 100, Z - 20), new Vector3(2 * X - 60, 80, 40), CropSteel, CropSteelDark);
        CropBlock(m, new Vector3(0, top - 30, 0), new Vector3(2 * X, 60, 2 * Z), 14, CropBlack, CropCharcoal);
        // the tray's water film between the pots
        CropFace(m, new Finish(10 * 16 + 2, 0.5f), CropY, new(-X + 40, top + 2, -Z + 40), new(X - 40, top + 2, -Z + 40), new(X - 40, top + 2, Z - 40), new(-X + 40, top + 2, Z - 40));
        // the reservoir tub under it, its lid, the fill hose up into the tray, the overflow down
        CropBlock(m, new Vector3(-40, 230, 0), new Vector3(620, 460, 1500), 20, CropBlack, CropCharcoal);
        CropTube(m, new[] { new Vector3(220, 400, 500), new Vector3(330, 560, 520), new Vector3(330, top - 40, 560) }, 18, 18, CropRubber, 3);
        CropTube(m, new Vector3(120, top + 80, -700), new Vector3(120, 470, -700), 20, CropPvc, 4);
        CropMark(m, "table");
        // the pots and their plants
        for (var k = 0; k < 6; k++)
        {
            var z = -Z + 220 + k * (2 * Z - 440) / 5f;
            foreach (var x in new[] { -220f, 220f })
            {
                CropSlab(m, new Vector3(x, top + 100, z), new Vector3(190, 200, 190), CropBlack, CropSoil, CropBlack);
                var soil = new Vector3(x, top + 200, z);
                if (x < 0)
                {
                    // a herb: a round bush
                    CropLettuce(m, soil, 190, k % 2 == 0 ? CropGreen : CropGreenDark, CropGreenPale, 900 + k, 5, CropLedLit);
                    continue;
                }
                // a pepper: its stem, leaves off two nodes, two peppers hanging
                var tip = soil + new Vector3(20, 420, 10);
                CropTube(m, new[] { soil, soil + new Vector3(-10, 220, 0), tip }, 16, 10, CropStem, 3);
                foreach (var (node, a) in new[] { (0.5f, 0.3f), (0.5f, 3.4f), (1f, 1.5f), (1f, 4.6f), (1f, 0.0f) })
                {
                    var at = Vector3.Lerp(soil + CropY * 200, tip, node - 0.3f);
                    CropLeaf(m, at, new Vector3(MathF.Cos(a + k), 0.4f, MathF.Sin(a + k)), 220, 110, 20, 60, node == 1f && a == 0f ? CropLedLit : CropGreen);
                }
                var fruit = k % 2 == 0 ? CropPepperRed : CropPepperYellow;
                CropPod(m, soil + new Vector3(70, 260, 60), new Vector3(0.2f, -1, 0.2f), 150, 55, fruit);
                CropPod(m, soil + new Vector3(-30, 300, 80), new Vector3(-0.1f, -1, 0.3f), 130, 50, k == 3 ? CropTomatoGreen : fruit);
            }
        }
        CropMark(m, "plants");
        CropLedFrame(m, CropEbbHalfZ - 20, 1550, new[] { -200f, 200f });
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 91: the propagation cart: a steel cart on casters (its posts, three shelves, the push handle at its south end), two seedling trays on
    // each shelf (a carpet of seedlings, a few standing taller), clear domes on the top ones, an LED tube over each lower shelf, a misting line
    // over the top with its nozzles and supply hose, a clipboard on the handle.
    private static Body BuildCropSeedCart(byte[] header)
    {
        const string name = "the propagation cart";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float X = CropCartHalfX - 20, Z = CropCartHalfZ - 60;
        float[] shelves = { 260, 700, 1140 };
        foreach (var (x, z) in new[] { (X - 20, Z - 20), (X - 20, -Z + 20), (-X + 20, Z - 20) })
        {
            CropSlab(m, new Vector3(x, 750, z), new Vector3(40, 1300, 40), CropAlu);
            // its caster: the fork, the wheel
            CropSlab(m, new Vector3(x, 85, z), new Vector3(50, 50, 60), CropSteelDark);
            CropLathe(m, new Vector3(x - 20, 45, z), CropX, CropY, CropZ, new[] { (0f, 0f), (40f, 0f), (45f, 15f), (40f, 40f), (0f, 40f) }, 6, _ => CropRubber);
        }
        CropMark(m, "frame");
        for (var s = 0; s < shelves.Length; s++)
        {
            var y = shelves[s];
            CropSlab(m, new Vector3(0, y - 15, 0), new Vector3(2 * X, 30, 2 * Z), CropAlu, CropAluDark, CropAluDark);
            for (var t = 0; t < 2; t++)
            {
                var zc = (t == 0 ? -1 : 1) * (Z / 2);
                CropSlab(m, new Vector3(0, y + 25, zc), new Vector3(2 * X - 60, 50, Z - 40), CropBlack);
                float x0 = -X + 45, x1 = X - 45, z0 = zc - Z / 2 + 35, z1 = zc + Z / 2 - 35;
                HotelKit.Tiles(m, CropGreen, CropY, new(x0, y + 52, z0), new(x1, y + 52, z0), new(x1, y + 58, z1), new(x0, y + 58, z1), 3, 3,
                    (i, j) => (CropRand(910 + s * 2 + t, i * 3 + j) * 5) switch { < 1 => 1 * 16 + 3, < 3 => 8 * 16 + 5, < 4.2f => 8 * 16 + 6, _ => 13 * 16 + 6 });
                // a few seedlings standing taller: two seed leaves each
                for (var k = 0; k < 4; k++)
                {
                    var p = new Vector3(x0 + 60 + (x1 - x0 - 120) * CropRand(911 + s, t * 9 + k), y + 55, z0 + 60 + (z1 - z0 - 120) * CropRand(912 + s, t * 9 + k));
                    var stem = CropPoint(m, p + CropY * 60, CropGreenPale.Light);
                    var a = CropRand(913, k + s * 4);
                    int l = CropPoint(m, p + new Vector3(55 * MathF.Cos(a), 80, 55 * MathF.Sin(a)), CropGreenPale.Light), r = CropPoint(m, p + new Vector3(-55 * MathF.Cos(a), 85, -55 * MathF.Sin(a)), CropGreenPale.Light);
                    int b = CropPoint(m, p, CropGreenPale.Light), c = CropPoint(m, p + new Vector3(25 * MathF.Sin(a), 95, -25 * MathF.Cos(a)), CropGreenPale.Light);
                    CropSheet(m, CropGreenPale.Colour, stem, l, c); CropSheet(m, CropGreen.Colour, stem, c, r);
                    CropSheet(m, CropStem.Colour, b, stem, c);
                }
                // the top shelf's trays under clear domes
                if (s == shelves.Length - 1)
                {
                    float dy = y + 230;
                    int a0 = CropPoint(m, new(x0 - 10, dy, z0 - 10), 0), a1 = CropPoint(m, new(x1 + 10, dy, z0 - 10), 0), a2 = CropPoint(m, new(x1 + 10, dy, z1 + 10), 0), a3 = CropPoint(m, new(x0 - 10, dy, z1 + 10), 0);
                    int b1 = CropPoint(m, new(x1 + 10, y + 50, z0 - 10), 0), b2 = CropPoint(m, new(x1 + 10, y + 50, z1 + 10), 0), b3 = CropPoint(m, new(x0 - 10, y + 50, z1 + 10), 0);
                    CropPane(m, 11, a0, a1, a2, a3);
                    CropPane(m, 11, a1, b1, b2, a2);
                    CropPane(m, 11, a3, a2, b2, b3);
                }
            }
            CropMark(m, $"shelf {s}");
            // the LED tube under the shelf above, over this one
            if (s + 1 < shelves.Length) CropLedBarZ(m, -Z + 40, Z - 40, shelves[s + 1] - 90, 60, 60, 40);
        }
        // the misting line over the top: its pipe along the cart, three nozzles, the supply hose down the post
        CropTube(m, new Vector3(0, 1460, -Z + 20), new Vector3(0, 1460, Z - 20), 12, CropPvcGrey, 4);
        foreach (var z in new[] { -Z * 0.6f, 0f, Z * 0.6f }) CropTurned(m, new Vector3(0, 1405, z), new[] { (10f, 0f), (20f, 20f), (16f, 45f), (0f, 50f) }, 5, CropBrass);
        CropTube(m, new[] { new Vector3(0, 1460, Z - 20), new Vector3(X - 20, 1440, Z), new Vector3(X, 900, Z + 10), new Vector3(X + 20, 40, Z + 40) }, 10, 10, CropRubber, 3);
        // the push handle at the south end, a clipboard hung on it
        CropTube(m, new[] { new Vector3(-X + 20, 900, Z), new Vector3(-X + 20, 1000, Z + 120), new Vector3(X - 20, 1000, Z + 120), new Vector3(X - 20, 900, Z) }, 16, 16, CropSteel, 4);
        CropSlab(m, new Vector3(0, 870, Z + 125), new Vector3(240, 300, 10), CropPlank, CropPlank, CropPlank);
        CropGlow(m, CropWhite, CropZ, new(-100, 740, Z + 131), new(100, 740, Z + 131), new(100, 990, Z + 131), new(-100, 990, Z + 131));
        for (var k = 0; k < 4; k++) CropGlow(m, CropCharcoal.Colour, CropZ, new(-80, 950 - k * 50, Z + 132), new(60 - k * 15, 950 - k * 50, Z + 132), new(60 - k * 15, 958 - k * 50, Z + 132), new(-80, 958 - k * 50, Z + 132));
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 92: the potting bench and compost bin: a timber bench (its planked top, legs, lower shelf, the back board with a shelf of pots), on it
    // stacks of terracotta pots, a watering can, a trowel, seedling pots, a sack of compost, a bundle of labels; under it sacks and a stack of
    // trays; at its south end a slatted compost bin, its heap with green scraps, a fork stuck in it.
    private static Body BuildCropPottingBench(byte[] header)
    {
        const string name = "the potting bench";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float X = CropBenchHalfX - 30, top = 850, z0 = -CropBenchHalfZ + 40, z1 = 500;
        float mz = (z0 + z1) / 2, len = z1 - z0;
        // the bench
        CropBlock(m, new Vector3(0, top - 25, mz), new Vector3(2 * X, 50, len), 10, CropPlank);
        for (var k = 1; k < 4; k++) CropGlow(m, CropTimberDark.Colour, CropY, new(-X + k * 2 * X / 4 - 4, top + 1, z0 + 10), new(-X + k * 2 * X / 4 + 4, top + 1, z0 + 10), new(-X + k * 2 * X / 4 + 4, top + 1, z1 - 10), new(-X + k * 2 * X / 4 - 4, top + 1, z1 - 10));
        foreach (var (x, z) in new[] { (X - 40, z1 - 40), (X - 40, z0 + 40), (-X + 40, z1 - 40) })
            CropSlab(m, new Vector3(x, (top - 50) / 2, z), new Vector3(70, top - 50, 70), CropCedar);
        CropSlab(m, new Vector3(0, 220, mz), new Vector3(2 * X - 60, 30, len - 60), CropPlank);
        CropSlab(m, new Vector3(-X + 15, top + 320, mz), new Vector3(30, 640, len), CropCedar, null, CropPlank);
        CropSlab(m, new Vector3(-X + 110, top + 450, mz), new Vector3(190, 25, len - 40), CropPlank, CropCedar);
        CropMark(m, "bench");
        // on the shelf: a row of small pots
        for (var k = 0; k < 5; k++) CropTurned(m, new Vector3(-X + 110, top + 462, z0 + 200 + k * (len - 400) / 4), new[] { (45f, 0f), (60f, 90f), (66f, 100f), (0f, 104f) }, 6, CropTerracotta);
        // stacks of terracotta pots (their rims stepping up)
        foreach (var (x, z, n) in new[] { (-120f, z0 + 220, 4), (-140f, z0 + 520, 3) })
        {
            var p = new List<(float, float)> { (70f, 0f) };
            for (var k = 0; k < n; k++) { p.Add((95f + k * 2, 120f + k * 45)); p.Add((112f + k * 2, 128f + k * 45)); p.Add((112f + k * 2, 150f + k * 45)); }
            p.Add((0f, 152f + (n - 1) * 45));
            CropTurned(m, new Vector3(x, top, z), p.ToArray(), 8, CropTerracotta);
        }
        // the watering can: its body, the spout and rose, the handle over it
        var can = new Vector3(120, top, z0 + 380);
        CropTurned(m, can, new[] { (120f, 0f), (128f, 20f), (128f, 240f), (110f, 270f), (60f, 285f), (0f, 290f) }, 8, CropHose);
        CropTube(m, can + new Vector3(80, 60, 60), can + new Vector3(260, 330, 220), 18, CropHose, 4);
        CropLathe(m, can + new Vector3(250, 320, 210), Vector3.Normalize(new Vector3(0.55f, 0.6f, 0.55f)), Vector3.Normalize(new Vector3(1, 0, -1)), Vector3.Normalize(new Vector3(-0.4f, 0.8f, -0.4f)), new[] { (0f, 0f), (22f, 0f), (45f, 40f), (0f, 44f) }, 6, _ => CropHose);
        CropTube(m, new[] { can + new Vector3(-80, 250, -60), can + new Vector3(-30, 400, -20), can + new Vector3(60, 380, 50), can + new Vector3(90, 270, 70) }, 14, 14, CropHose, 4);
        // the trowel: its blade, its handle
        CropFace(m, CropAlu, CropY, new Vector3(160, top + 6, z0 + 680), new Vector3(240, top + 6, z0 + 700), new Vector3(220, top + 10, z0 + 860), new Vector3(170, top + 10, z0 + 850));
        CropTube(m, new Vector3(195, top + 25, z0 + 690), new Vector3(180, top + 30, z0 + 560), 18, CropCedar, 4);
        // seedling pots in a row, a sprout in each
        for (var k = 0; k < 4; k++)
        {
            var p = new Vector3(60 + (k % 2) * 130, top, z0 + 980 + k * 90);
            CropTurned(m, p, new[] { (50f, 0f), (66f, 110f), (0f, 112f) }, 6, CropTerracotta);
            CropLettuce(m, p + CropY * 110, 70, CropGreen, CropGreenPale, 920 + k, 2);
        }
        // the sack of compost lying on the bench, its label; a bundle of labels
        CropBlock(m, new Vector3(-60, top + 110, z1 - 260), new Vector3(420, 220, 340), 50, CropSack);
        CropGlow(m, CropWhite, CropZ, new(-180, top + 60, z1 - 89), new(40, top + 60, z1 - 89), new(40, top + 160, z1 - 89), new(-180, top + 160, z1 - 89));
        CropGlow(m, CropGreen.Colour + 3, CropZ, new(-160, top + 120, z1 - 88), new(20, top + 120, z1 - 88), new(20, top + 145, z1 - 88), new(-160, top + 145, z1 - 88));
        foreach (var k in new[] { 0, 1, 2 }) CropGlow(m, CropWhite, new Vector3(0.3f, 1, 0.2f), new(230 + k * 12, top + 6, z1 - 180 + k * 20), new(300 + k * 12, top + 6, z1 - 190 + k * 20), new(300 + k * 12, top + 16, z1 - 150 + k * 20), new(230 + k * 12, top + 16, z1 - 140 + k * 20));
        // under it: two sacks, a stack of trays
        CropBlock(m, new Vector3(100, 220 + 170, z0 + 300), new Vector3(300, 340, 260), 60, CropSack);
        CropBlock(m, new Vector3(80, 220 + 150, z0 + 640), new Vector3(280, 300, 240), 60, new Finish(6 * 16 + 3, 0.7f));
        CropSlab(m, new Vector3(80, 300, z0 + 1150), new Vector3(400, 160, 520), CropBlack, CropCharcoal);
        CropMark(m, "on the bench");
        // the compost bin at its south end: corner posts, slats on its east and south sides, the heap, the fork
        const float bx = 320, bz0 = 640, bz1 = CropBenchHalfZ - 20, bh = 720;
        foreach (var (x, z) in new[] { (bx - 35, bz1 - 35), (bx - 35, bz0 + 35), (-bx + 35, bz1 - 35) })
            CropSlab(m, new Vector3(x, bh / 2 + 20, z), new Vector3(70, bh + 40, 70), CropTimberDark);
        for (var k = 0; k < 4; k++)
        {
            var y0 = 40 + k * (bh - 40) / 4f;
            var y1 = y0 + (bh - 40) / 4f - 40;
            CropFace(m, CropCedar, CropX, new(bx, y0, bz0 + 70), new(bx, y1, bz0 + 70), new(bx, y1, bz1 - 70), new(bx, y0, bz1 - 70));
            CropFace(m, CropPlank, CropY, new(bx - 30, y1, bz0 + 70), new(bx, y1, bz0 + 70), new(bx, y1, bz1 - 70), new(bx - 30, y1, bz1 - 70));
            CropFace(m, CropCedar, CropZ, new(-bx + 70, y0, bz1), new(bx - 70, y0, bz1), new(bx - 70, y1, bz1), new(-bx + 70, y1, bz1));
            CropFace(m, CropPlank, CropY, new(-bx + 70, y1, bz1 - 30), new(bx - 70, y1, bz1 - 30), new(bx - 70, y1, bz1), new(-bx + 70, y1, bz1));
        }
        float bmx = 0, bmz = (bz0 + bz1) / 2;
        CropCanopy(m, -bx + 40, bx - 40, bz0 + 40, bz1 - 40, 0, 4, 4, (x, z) => 640 * MathF.Max(0, 1 - ((x - bmx) * (x - bmx) + (z - bmz) * (z - bmz)) / (bx * bx * 1.6f)) + 40 * CropRand((int)x / 40, (int)z / 40),
            (i, j) => (CropRand(930 + i, j) * 7) switch { < 3 => 1 * 16 + 2, < 5 => 1 * 16 + 4, < 6 => 7 * 16 + 4, _ => 5 * 16 + 4 }, 0.6f);
        var fork = new Vector3(60, 560, bmz + 60);
        CropTube(m, fork, fork + new Vector3(-80, 600, -40), 16, CropCedar, 4);
        for (var k = -1; k <= 1; k++) CropFace(m, CropAluDark, CropZ, fork + new Vector3(k * 40 - 6, -180, 0), fork + new Vector3(k * 40 + 6, -180, 0), fork + new Vector3(k * 30 + 6, 10, 0), fork + new Vector3(k * 30 - 6, 10, 0));
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 93: the harvest cart and the scale: a flatbed trolley (its steel deck, wheels, the pull handle at its north end) with four crates on it
    // and a fifth on top -- lettuces, tomatoes, carrots with their tops, blue Zeelich pods, peppers -- and south of it the platform scale, a
    // crate of cabbages on it, its column and lit display.
    private static Body BuildCropHarvestCart(byte[] header)
    {
        const string name = "the harvest cart";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float X = CropHarvestHalfX - 60, deck = 330, cz0 = -CropHarvestHalfZ + 120, cz1 = 420;
        float cm = (cz0 + cz1) / 2;
        CropBlock(m, new Vector3(0, deck - 25, cm), new Vector3(2 * X, 50, cz1 - cz0), 12, CropSteel, CropSteelDark);
        foreach (var (x, z) in new[] { (X - 40, cz1 - 140), (X - 40, cz0 + 140), (-X + 40, cz1 - 140) })
        {
            CropLathe(m, new Vector3(x - 40, 140, z), CropX, CropY, CropZ, new[] { (0f, 0f), (110f, 0f), (140f, 20f), (140f, 70f), (110f, 90f), (0f, 90f) }, 8, k => k is 1 or 2 or 3 ? CropRubber : CropAlu);
            CropSlab(m, new Vector3(x - 80, 240, z), new Vector3(30, 160, 60), CropSteelDark);
        }
        CropTube(m, new[] { new Vector3(-X + 60, deck, cz0), new Vector3(-X + 60, 950, cz0 - 120), new Vector3(X - 60, 950, cz0 - 120), new Vector3(X - 60, deck, cz0) }, 18, 18, CropSteel, 4);
        CropMark(m, "trolley");
        // the crates and what's in them
        void Crate(Vector3 c, Finish shell, Func<int, int, int> produce, float bumps, Action<Vector3>? extra = null)
        {
            const float hx = 170, hy = 130, hz = 270;
            CropFace(m, shell, CropX, c + new Vector3(hx, -hy, -hz), c + new Vector3(hx, hy, -hz), c + new Vector3(hx, hy, hz), c + new Vector3(hx, -hy, hz));
            CropFace(m, shell, CropZ, c + new Vector3(-hx, -hy, hz), c + new Vector3(hx, -hy, hz), c + new Vector3(hx, hy, hz), c + new Vector3(-hx, hy, hz));
            CropGlow(m, CropBlack.Colour, CropX, c + new Vector3(hx + 1, hy - 60, -70), c + new Vector3(hx + 1, hy - 25, -70), c + new Vector3(hx + 1, hy - 25, 70), c + new Vector3(hx + 1, hy - 60, 70));
            CropGlow(m, CropBlack.Colour, CropZ, c + new Vector3(-50, hy - 60, hz + 1), c + new Vector3(50, hy - 60, hz + 1), c + new Vector3(50, hy - 25, hz + 1), c + new Vector3(-50, hy - 25, hz + 1));
            CropFace(m, shell, CropY, c + new Vector3(hx - 20, hy, -hz), c + new Vector3(hx, hy, -hz), c + new Vector3(hx, hy, hz), c + new Vector3(hx - 20, hy, hz));
            CropFace(m, shell, CropY, c + new Vector3(-hx, hy, hz - 20), c + new Vector3(hx, hy, hz - 20), c + new Vector3(hx, hy, hz), c + new Vector3(-hx, hy, hz));
            var seed = (int)(c.X + c.Z * 3);
            CropCanopy(m, c.X - hx + 15, c.X + hx - 20, c.Z - hz + 15, c.Z + hz - 20, c.Y + hy - 40, 3, 4, (x, z) => bumps * (0.5f + 0.5f * MathF.Sin(x / 47f + seed) * MathF.Cos(z / 53f)), produce, 0.8f);
            extra?.Invoke(c + CropY * (hy + 30));
        }
        float y1 = deck + 130, y2 = deck + 390;
        Crate(new Vector3(-190, y1, cz0 + 290), CropCrateGreen, CropLeafTiles(940, 8 * 16 + 4, 8 * 16 + 7), 90);
        Crate(new Vector3(190, y1, cz0 + 290), CropCrateRed, (i, j) => CropRand(941 + i, j) < 0.2f ? 5 * 16 + 6 : 4 * 16 + 5, 60, c =>
        {
            foreach (var (dx, dz) in new[] { (-60f, -90f), (50f, 20f), (-20f, 130f) }) CropOrb(m, c + new Vector3(dx, -30, dz), 58, CropTomato, 5, 3, 0.85f);
        });
        Crate(new Vector3(-190, y1, cz1 - 290), CropCrateBlue, (i, j) => CropRand(942 + i, j) < 0.5f ? 5 * 16 + 7 : 5 * 16 + 6, 50, c =>
        {
            for (var k = 0; k < 3; k++)
            {
                var at = c + new Vector3(-60 + k * 60, -10, -80 + k * 70);
                CropTurned(m, at - CropY * 20, new[] { (40f, 0f), (0f, 30f) }, 5, CropCarrot);
                var crown = CropPoint(m, at + CropY * 10, CropGreen.Light);
                int p = CropPoint(m, at + new Vector3(60, 160, 40), CropGreen.Light), q = CropPoint(m, at + new Vector3(-30, 170, 70), CropGreen.Light);
                CropSheet(m, CropGreenPale.Colour, crown, p, q);
            }
        });
        Crate(new Vector3(190, y1, cz1 - 290), CropCrateGreen, (i, j) => CropRand(943 + i, j) < 0.3f ? 12 * 16 + 6 : 12 * 16 + 4, 60, c =>
        {
            CropPod(m, c + new Vector3(-40, 20, -60), new Vector3(1, 0.1f, 0.6f), 260, 50, CropPodBlue, CropLampCyan);
            CropPod(m, c + new Vector3(-80, 10, 60), new Vector3(1, 0.2f, -0.2f), 240, 46, CropPodDeep, CropLampCyan);
        });
        Crate(new Vector3(0, y2, cm), CropCrateRed, (i, j) => (CropRand(944 + i, j) * 3) switch { < 1 => 4 * 16 + 6, < 2 => 6 * 16 + 6, _ => 8 * 16 + 4 }, 70, c =>
        {
            CropPod(m, c + new Vector3(-30, 40, -40), new Vector3(0.6f, -0.3f, 0.7f), 150, 55, CropPepperYellow);
            CropPod(m, c + new Vector3(40, 40, 40), new Vector3(-0.3f, -0.3f, 0.8f), 140, 52, CropPepperRed);
        });
        CropMark(m, "crates");
        // the scale: its platform, column, the head with its lit display, a crate of cabbages weighed on it
        var sc = new Vector3(0, 0, CropHarvestHalfZ - 310);
        CropBlock(m, sc + new Vector3(0, 45, 0), new Vector3(560, 90, 560), 16, CropSteel, CropAlu);
        CropTube(m, sc + new Vector3(-240, 90, -240), sc + new Vector3(-240, 1020, -240), 22, CropSteelDark, 4);
        CropBlock(m, sc + new Vector3(-240, 1060, -200), new Vector3(240, 170, 110), 16, CropPvc, CropPvcGrey);
        CropGlow(m, CropScreen, CropZ, sc + new Vector3(-330, 1040, -144), sc + new Vector3(-150, 1040, -144), sc + new Vector3(-150, 1110, -144), sc + new Vector3(-330, 1110, -144));
        for (var d = 0; d < 3; d++) CropGlow(m, CropLampGreen, CropZ, sc + new Vector3(-315 + d * 50, 1052, -143), sc + new Vector3(-285 + d * 50, 1052, -143), sc + new Vector3(-285 + d * 50, 1098, -143), sc + new Vector3(-315 + d * 50, 1098, -143));
        var weighed = sc + new Vector3(30, 90 + 130, 20);
        CropFace(m, CropCrateBlue, CropX, weighed + new Vector3(170, -130, -270), weighed + new Vector3(170, 130, -270), weighed + new Vector3(170, 130, 270), weighed + new Vector3(170, -130, 270));
        CropFace(m, CropCrateBlue, CropZ, weighed + new Vector3(-170, -130, 270), weighed + new Vector3(170, -130, 270), weighed + new Vector3(170, 130, 270), weighed + new Vector3(-170, 130, 270));
        foreach (var (dx, dz) in new[] { (-70f, -130f), (70f, -20f), (-60f, 120f) }) CropOrb(m, weighed + new Vector3(dx, 70, dz), 110, CropGreenPale, 6, 3, 0.85f);
        // the clipboard on the top crate
        CropFace(m, CropPlank, CropY, new Vector3(-100, y2 + 160, cm + 120), new Vector3(120, y2 + 160, cm + 120), new Vector3(120, y2 + 160, cm + 260), new Vector3(-100, y2 + 160, cm + 260));
        CropGlow(m, CropWhite, CropY, new(-80, y2 + 162, cm + 135), new(100, y2 + 162, cm + 135), new(100, y2 + 162, cm + 245), new(-80, y2 + 162, cm + 245));
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // 94: the corner of tools: an aluminium step ladder (its rails, ribbed steps, the top platform, the spreader bars) for the racks' top
    // tiers; a pedestal circulation fan (its base, pole, motor, the cage's rings and spokes, three blades); a hose reel cart (its frame, the
    // drum wound with green hose, the crank, the hose trailing to its spray gun); a stack of empty crates; a knapsack sprayer.
    private static Body BuildCropWorkCorner(byte[] header)
    {
        const string name = "the corner of tools";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        // the step ladder, facing south: front rails up to the platform, back rails behind
        var lz = -CropCornerHalfZ + 420;
        const float lh = 1450;
        foreach (var s in new[] { -1f, 1f })
        {
            CropTube(m, new Vector3(s * 230, 0, lz + 320), new Vector3(s * 200, lh, lz), 22, CropAlu, 4);
            CropTube(m, new Vector3(s * 230, 0, lz - 380), new Vector3(s * 200, lh - 60, lz - 60), 20, CropAluDark, 4);
        }
        for (var k = 1; k <= 3; k++)
        {
            var t = k / 4f;
            var y = lh * t;
            var z = lz + 320 * (1 - t);
            CropSlab(m, new Vector3(0, y, z), new Vector3(400, 30, 120), CropAlu, CropAluDark);
            for (var r = 0; r < 3; r++) CropGlow(m, CropAluDark.Colour, CropY, new(-190, y + 16, z - 40 + r * 40), new(190, y + 16, z - 40 + r * 40), new(190, y + 16, z - 30 + r * 40), new(-190, y + 16, z - 30 + r * 40));
        }
        CropBlock(m, new Vector3(0, lh + 20, lz - 30), new Vector3(440, 40, 260), 10, CropAlu);
        foreach (var s in new[] { -1f, 1f }) CropTube(m, new Vector3(s * 215, 600, lz + 190), new Vector3(s * 215, 560, lz - 230), 8, CropSteelDark, 3);
        CropMark(m, "ladder");
        // the fan on its pedestal, facing south-east
        var fan = new Vector3(-220, 0, 150);
        CropTurned(m, fan, new[] { (230f, 0f), (220f, 30f), (80f, 60f), (40f, 80f) }, 8, CropCharcoal);
        CropTube(m, fan + CropY * 80, fan + CropY * 1050, 22, CropAlu, 6);
        var face = Vector3.Normalize(new Vector3(0.75f, -0.1f, 0.65f));
        var fu = Vector3.Normalize(Vector3.Cross(face, CropY));
        var fv = Vector3.Cross(fu, face);
        var hub = fan + CropY * 1150;
        CropLathe(m, hub - face * 160, face, fu, fv, new[] { (0f, 0f), (70f, 10f), (90f, 80f), (80f, 150f), (60f, 170f) }, 8, _ => CropCharcoal);
        CropLathe(m, hub + face * 40, face, fu, fv, new[] { (300f, -10f), (310f, 10f), (310f, 50f), (290f, 70f) }, 12, _ => CropAlu);
        CropLathe(m, hub + face * 100, face, fu, fv, new[] { (0f, 0f), (60f, 0f), (64f, 10f), (40f, 20f), (0f, 22f) }, 8, _ => CropValveBlue);
        for (var b = 0; b < 3; b++)
        {
            var a = b * MathF.Tau / 3 + 0.4f;
            Vector3 R(float ang, float r) => hub + face * 80 + (fu * MathF.Cos(ang) + fv * MathF.Sin(ang)) * r;
            CropSheet(m, CropPvcGrey.Colour, CropPoint(m, R(a - 0.15f, 60), 0.8f), CropPoint(m, R(a - 0.35f, 270), 0.8f), CropPoint(m, R(a + 0.25f, 280), 0.8f), CropPoint(m, R(a + 0.2f, 60), 0.8f));
        }
        for (var k = 0; k < 6; k++)
        {
            var a = k * MathF.Tau / 6;
            var d = fu * MathF.Cos(a) + fv * MathF.Sin(a);
            var side = Vector3.Cross(face, d) * 6;
            CropSheet(m, CropAlu.Colour, CropPoint(m, hub + face * 105 + d * 60 - side, 0.8f), CropPoint(m, hub + face * 105 + d * 60 + side, 0.8f), CropPoint(m, hub + face * 95 + d * 300 + side, 0.8f), CropPoint(m, hub + face * 95 + d * 300 - side, 0.8f));
        }
        CropMark(m, "fan");
        // the hose reel: its frame, the drum wound with hose, the crank; the hose trailing out to the spray gun
        var reel = new Vector3(160, 0, CropCornerHalfZ - 330);
        foreach (var s in new[] { -1f, 1f })
        {
            CropTube(m, reel + new Vector3(s * 230, 0, 160), reel + new Vector3(s * 230, 520, 0), 16, CropSteel, 4);
            CropTube(m, reel + new Vector3(s * 230, 0, -160), reel + new Vector3(s * 230, 520, 0), 16, CropSteelDark, 4);
        }
        CropLathe(m, reel + new Vector3(-220, 420, 0), CropX, CropY, CropZ, new[] { (0f, 0f), (230f, 0f), (230f, 20f), (150f, 25f), (175f, 60f), (150f, 100f), (175f, 140f), (150f, 180f), (175f, 220f), (150f, 260f), (175f, 300f), (150f, 360f), (150f, 400f), (230f, 405f), (230f, 425f), (0f, 425f) }, 10,
            k => k is 0 or 1 or 12 or 13 or 14 ? CropValveRed : CropHose);
        CropTube(m, new[] { reel + new Vector3(240, 420, 0), reel + new Vector3(300, 420, 0), reel + new Vector3(300, 330, 40) }, 12, 12, CropSteelDark, 3);
        CropTurned(m, reel + new Vector3(300, 280, 40), new[] { (25f, 0f), (25f, 60f), (0f, 60f) }, 5, CropBlack);
        var hose = new[] { reel + new Vector3(60, 280, 170), reel + new Vector3(80, 30, 260), reel + new Vector3(-120, 25, 380), reel + new Vector3(-380, 25, 330), reel + new Vector3(-420, 25, 120) };
        CropTube(m, hose, 22, 22, CropHose, 4);
        CropBlock(m, hose[^1] + new Vector3(10, 40, -60), new Vector3(70, 80, 160), 12, CropValveRed);
        CropTube(m, hose[^1] + new Vector3(10, 50, -140), hose[^1] + new Vector3(10, 50, -260), 14, CropBrass, 4);
        CropMark(m, "reel");
        // a stack of empty crates, a knapsack sprayer leaning on it
        for (var k = 0; k < 3; k++)
        {
            var c = new Vector3(300, 130 + k * 255, 80);
            var f = k == 1 ? CropCrateBlue : CropCrateGreen;
            CropSlab(m, c, new Vector3(340, 250, 520), f, f, f);
            CropGlow(m, CropBlack.Colour, CropX, c + new Vector3(171, 50, -70), c + new Vector3(171, 85, -70), c + new Vector3(171, 85, 70), c + new Vector3(171, 50, 70));
            CropGlow(m, CropBlack.Colour, CropZ, c + new Vector3(-50, 50, 261), c + new Vector3(50, 50, 261), c + new Vector3(50, 85, 261), c + new Vector3(-50, 85, 261));
        }
        CropGlow(m, CropCharcoal.Colour, CropY, new(150, 766, -165), new(450, 766, -165), new(450, 766, 325), new(150, 766, 325));
        var sprayer = new Vector3(170, 0, 430);
        CropTurned(m, sprayer, new[] { (130f, 0f), (140f, 30f), (140f, 460f), (110f, 520f), (50f, 540f), (50f, 580f), (0f, 580f) }, 8, k => k >= 4 ? CropBlack : CropPvc);
        CropTube(m, new[] { sprayer + new Vector3(80, 120, 100), sprayer + new Vector3(160, 260, 170), sprayer + new Vector3(180, 640, 120) }, 10, 10, CropRubber, 3);
        return CropBody(m, header, name);
    }
}

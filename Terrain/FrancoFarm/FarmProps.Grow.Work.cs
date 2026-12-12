using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow floor's west end, where the crops start and finish (220-225): the propagation benches (seed trays on a heated bench under
// fluorescent tubes, some under their domes; the second bench's trays grown on into plugs), the germination cabinet against the west rock
// (its glass doors glowing on the shelves of trays inside), the packing table (crates of the day's pick, the scale, the bags, boxes), and
// the plant's stock of nutrient in two IBC totes (A and B, in their cages on their pallets) with a drum beside. Each body's origin its
// middle on the floor, placed at beta 0.
internal static partial class FarmProps
{
    public const int GrowSeedBench = 220, GrowPlugBench = 221, GrowGermination = 222, GrowPacking = 223, GrowTotes = 225;

    private const float GrowBenchHalfX = 1100, GrowBenchHalfZ = 450;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GrowWorkBodies => new (int, string, Func<byte[], Body>)[]
    {
        (GrowSeedBench, "the grow floor's propagation bench: seed trays on its heat mat, two domes, fluorescent tubes, the misting line", h => BuildGrowBench(h, false)),
        (GrowPlugBench, "the grow floor's second propagation bench: trays of plug plants grown on under fluorescent tubes", h => BuildGrowBench(h, true)),
        (GrowGermination, "the grow floor's germination cabinet: glass doors on lit shelves of trays, its controller", BuildGrowGermination),
        (GrowPacking, "the grow floor's packing table: crates of tomatoes, lettuces and peppers, the scale, bags and boxes", BuildGrowPacking),
        (GrowTotes, "the grow floor's IBC totes of nutrient stock A and B in their cages, a drum beside them", BuildGrowTotes),
    };

    private static short[]? GrowWorkBox(int generic) => generic switch
    {
        GrowSeedBench or GrowPlugBench => new short[] { -(short)GrowBenchHalfX, 0, -(short)GrowBenchHalfZ, (short)GrowBenchHalfX, 1650, (short)GrowBenchHalfZ },
        GrowGermination => new short[] { -380, 0, -520, 380, 2150, 520 },
        GrowPacking => new short[] { -950, 0, -520, 1300, 1200, 520 },
        GrowTotes => new short[] { -1150, 0, -650, 1700, 1400, 650 },
        _ => null,
    };

    // ---- the propagation benches: legs, aprons, the bench's tray with its heat mat, eight seed trays (some under domes), the light frame
    // with two tubes over them, the misting line; a shelf under with spare trays and a watering can
    private static Body BuildGrowBench(byte[] header, bool plugs)
    {
        var name = plugs ? "the plug bench" : "the seed bench";
        var m = GrowMesh(name);
        const float X = GrowBenchHalfX, Z = GrowBenchHalfZ, top = 820;
        foreach (var (x, z) in new[] { (-X + 50, -Z + 50), (X - 50, -Z + 50), (-X + 50, Z - 50), (X - 50, Z - 50) })
            GrowPost(m, new Vector3(x, 0, z), top - 60, 60, GrowGalv);
        GrowAlongX(m, -X + 20, X - 20, top - 100, Z - 50, 40, 80, GrowGalv);
        GrowAlongZ(m, -Z + 20, Z - 20, top - 100, X - 50, 40, 80, GrowGalv);
        // the shelf under: its slats, spare trays stacked, a watering can
        GrowBox(m, new Vector3(0, 260, 0), new Vector3(2 * X - 120, 30, 2 * Z - 120), 0, GrowGalv);
        for (var k = 0; k < 3; k++) GrowBox(m, new Vector3(-500, 300 + k * 45, -40), new Vector3(520, 40, 360), 0, GrowBlack);
        GrowLathe(m, new Vector3(450, 275, 60), CropY, new[] { (0f, 0f), (130f, 0f), (140f, 20f), (130f, 260f), (110f, 280f), (0f, 282f) }, 8, new Finish(8 * 16 + 3, 1f));
        CropTube(m, new[] { new Vector3(560, 330, 60), new Vector3(720, 470, 100), new Vector3(780, 520, 110) }, 22, 14, new Finish(8 * 16 + 3, 1f), 4);
        CropMark(m, "frame");
        // the bench's tray (galvanised, its lip), the red heat mat showing round the trays
        GrowBox(m, new Vector3(0, top, 0), new Vector3(2 * X, 60, 2 * Z), 16, GrowGalv);
        GrowLit(m, 4 * 16 + 9, new Vector3(0, top + 31, 0), CropY, CropX, 2 * X - 80, 2 * Z - 80);
        // the trays: two rows of four, black, their seedlings a lumpy carpet (green, the odd one catching the tubes' light), their labels
        for (var k = 0; k < 8; k++)
        {
            var seed = 1200 + k + (plugs ? 50 : 0);
            float cx = -X + 150 + 250 + (k % 4) * 520, cz = k < 4 ? -200 : 200;
            GrowBox(m, new Vector3(cx, top + 55, cz), new Vector3(490, 50, 370), 12, new Finish(3 * 16 + 2, 0.7f), GrowBlack);
            if (plugs)
            {
                for (var j = 0; j < 4; j++)
                    GrowLump(m, new Vector3(cx - 165 + j * 110, top + 120, cz + (j % 2 == 0 ? -80 : 80)), 70, seed * 4 + j, k % 3 == 1 ? 4 * 16 + 2 : GrowGreenBright, -1, 1f, 0.1f);
            }
            else
                CropCanopy(m, cx - 225, cx + 225, cz - 165, cz + 165, top + 80, 3, 2, (x, z) => 18 + 22 * CropRand(seed, (int)(x + z)), (i, j) => CropRand(seed, i * 3 + j) < 0.2f ? 8 * 16 + 6 : 8 * 16 + 3 + (i + j) % 2, 1f);
            GrowLit(m, 3 * 16 + 12, new Vector3(cx + 120, top + 70, cz + 186), CropZ, CropX, 90, 26);
        }
        CropMark(m, "trays");
        // the domes over two trays (seed bench): clear plastic, pale, their vents
        if (!plugs)
            foreach (var cx in new[] { -X + 400f, -X + 920f })
            {
                GrowBox(m, new Vector3(cx, top + 150, -200), new Vector3(470, 150, 350), 40, new Finish(11 * 16 + 5, 1f));
                GrowBox(m, new Vector3(cx + 100, top + 232, -200), new Vector3(90, 20, 60), 0, new Finish(11 * 16 + 3, 1f));
            }
        // the light frame: a T-post at each end, the bar along, two tubes under their reflector
        const float ly = 1600;
        foreach (var x in new[] { -X + 60, X - 60 })
        {
            GrowPost(m, new Vector3(x, top + 30, 0), ly + 40, 50, GrowGalv);
            GrowAlongZ(m, -260, 260, ly, x, 44, 44, GrowGalv);
        }
        GrowAlongX(m, -X + 60, X - 60, ly - 30, 0, 36, 36, GrowGalv);
        foreach (var z in new[] { -170f, 170f })
        {
            GrowBox(m, new Vector3(0, ly - 70, z), new Vector3(2 * X - 260, 26, 150), 0, GrowGalv);
            CropLatheGlow(m, new Vector3(-X + 160, ly - 105, z + 85), CropX, CropZ, CropY, new[] { (0f, 0f), (26f, 10f), (26f, 2 * X - 330), (0f, 2 * X - 320) }, 4, k => GrowGlowWhite);
        }
        // the misting line along the front with its nozzles
        CropTube(m, new Vector3(-X + 60, ly - 200, 300), new Vector3(X - 60, ly - 200, 300), 10, 10, GrowBlack, 3);
        for (var k = 0; k < 4; k++) GrowFruit(m, new Vector3(-X + 300 + k * 520, ly - 230, 300), 18, 3 * 16 + 6, 1.2f);
        CropMark(m, "lights");
        return GrowDone(m, header, name);
    }

    // ---- the germination cabinet: its white steel case, two glass doors on its east side glowing pink on the shelves of trays inside, their
    // handles; the controller over the doors (a red readout, a green lamp, its keys); a fan on top; the clipboard on its south side
    private static Body BuildGrowGermination(byte[] header)
    {
        const string name = "the germination cabinet";
        var m = GrowMesh(name);
        const float X = 350, Z = 500, H = 2000;
        foreach (var (x, z) in new[] { (-X + 50, -Z + 50), (X - 50, -Z + 50), (-X + 50, Z - 50), (X - 50, Z - 50) })
            GrowBox(m, new Vector3(x, 30, z), new Vector3(60, 60, 60), 0, GrowBlack);
        GrowBox(m, new Vector3(0, 60 + H / 2, 0), new Vector3(2 * X, H, 2 * Z), 30, GrowWhite);
        // the doors: each a frame round its glass; inside the glass the shelves (dark bars) and the trays' greens on them
        foreach (var s in new[] { -1f, 1f })
        {
            var zc = s * Z / 2;
            // (the door a frame of stiles and rails proud of its glass, bevelled out to the case and in to the pane)
            GrowFrame(m, new Vector3(X, 1100, zc), CropX, CropZ, Z - 40, 1700, 40, 76, GrowGrey, GrowWhite);
            GrowLit(m, 13 * 16 + 9, new Vector3(X + 13, 1100, zc), CropX, CropZ, Z - 190, 1550);
            for (var k = 0; k < 5; k++)
            {
                var y = 450 + k * 300;
                GrowLit(m, 3 * 16 + 2, new Vector3(X + 14, y, zc), CropX, CropZ, Z - 190, 26);
                GrowLit(m, 8 * 16 + 6 + k % 2, new Vector3(X + 14, y + 60, zc), CropX, CropZ, Z - 270, 70);
            }
            // (its handle on two stand-offs)
            var hz = zc - s * (Z / 2 - 80);
            GrowBeam(m, new Vector3(X + 74, 900, hz), new Vector3(X + 74, 1300, hz), CropZ, 30, 30, 0, GrowStainless);
            foreach (var y in new[] { 930f, 1270f }) GrowBeam(m, new Vector3(X + 38, y, hz), new Vector3(X + 62, y, hz), CropZ, 22, 22, 0, GrowStainlessDark);
        }
        // the controller over the doors
        GrowBox(m, new Vector3(X + 30, 2000, 0), new Vector3(60, 90, 2 * Z - 160), 0, GrowGrey);
        GrowLit(m, GrowScreenDark, new Vector3(X + 61, 2000, -150), CropX, CropZ, 300, 60);
        GrowLit(m, GrowGlowRed, new Vector3(X + 62, 2000, -200), CropX, CropZ, 120, 34);
        GrowLit(m, GrowGlowGreen, new Vector3(X + 62, 2000, -40), CropX, CropZ, 60, 34);
        for (var k = 0; k < 3; k++) GrowLit(m, 3 * 16 + 9, new Vector3(X + 62, 2000, 120 + k * 80), CropX, CropZ, 50, 40);
        // the fan on top, the clipboard on the south side
        GrowLathe(m, new Vector3(0, 60 + H, 0), CropY, new[] { (220f, 0f), (220f, 60f), (200f, 70f), (60f, 80f), (0f, 82f) }, 8, GrowGrey);
        // (its south side a pressed panel, a louvred vent low in it; the plinth's kick strip dark)
        GrowFrame(m, new Vector3(0, 1150, Z), CropZ, CropX, 2 * X - 120, 1640, 22, 60, GrowWhite);
        for (var k = 0; k < 4; k++)
        {
            var y = 480 + k * 70;
            HotelKit.Face(m, GrowGrey, Vector3.Normalize(new Vector3(0, 1, 1)), new(-200, y, Z + 8), new(200, y, Z + 8), new(200, y + 26, Z + 34), new(-200, y + 26, Z + 34));
            GrowLit(m, 3 * 16 + 1, new Vector3(0, y + 44, Z + 9), CropZ, CropX, 400, 34);
        }
        GrowLit(m, 3 * 16 + 2, new Vector3(0, 100, Z + 1), CropZ, CropX, 2 * X - 70, 70);
        GrowLit(m, 3 * 16 + 2, new Vector3(X + 1, 100, 0), CropX, CropZ, 2 * Z - 70, 70);
        GrowPanel(m, new Vector3(100, 1200, Z + 8), CropZ, CropX, 260, 360, 10, new Finish(1 * 16 + 4, 1f));
        GrowLit(m, 3 * 16 + 12, new Vector3(100, 1180, Z + 19), CropZ, CropX, 220, 280);
        for (var k = 0; k < 4; k++) GrowLit(m, 3 * 16 + 6, new Vector3(100, 1260 - k * 50, Z + 20), CropZ, CropX, 170, 10);
        return GrowDone(m, header, name);
    }

    // ---- the packing table: its timber top on steel legs, a shelf of flat boxes under; on it three crates of the pick (tomatoes, lettuces,
    // peppers), the scale with its readout, a roll of bags, an open box being filled; boxes stacked on the floor by its east end
    private static Body BuildGrowPacking(byte[] header)
    {
        const string name = "the packing table";
        var m = GrowMesh(name);
        const float X = 900, Z = 450, top = 860;
        foreach (var (x, z) in new[] { (-X + 50, -Z + 50), (X - 50, -Z + 50), (-X + 50, Z - 50), (X - 50, Z - 50) })
            GrowPost(m, new Vector3(x, 0, z), top - 50, 60, GrowSteelDark);
        GrowBox(m, new Vector3(0, top - 25, 0), new Vector3(2 * X, 50, 2 * Z), 12, new Finish(1 * 16 + 5, 1f));
        GrowBox(m, new Vector3(0, 220, 0), new Vector3(2 * X - 100, 30, 2 * Z - 100), 0, GrowSteelDark);
        for (var k = 0; k < 4; k++) GrowBox(m, new Vector3(-100, 250 + k * 22, 20), new Vector3(1200 - k * 30, 20, 700), 0, new Finish(6 * 16 + 2, 1f));
        CropMark(m, "table");
        // the crates and their pick
        void Crate(Vector3 c, Finish f) { CropCrate(m, c + CropY * 110, 260, 110, 180, f); GrowLit(m, 3 * 16 + 1, c + new Vector3(0, 150, 0), CropY, CropX, 470, 310); }
        var c1 = new Vector3(-560, top, -100);
        Crate(c1, new Finish(9 * 16 + 3, 1f));
        for (var k = 0; k < 8; k++) GrowFruit(m, c1 + new Vector3(-170 + (k % 4) * 115, 230 + (k / 4) * 20, -70 + (k / 4) * 130), 62, k % 5 == 0 ? 5 * 16 + 5 : 4 * 16 + 4);
        var c2 = new Vector3(-20, top, -100);
        Crate(c2, new Finish(4 * 16 + 3, 1f));
        for (var k = 0; k < 3; k++) GrowHead(m, c2 + new Vector3(-150 + k * 150, 200, k % 2 == 0 ? -40 : 60), 120, 1300 + k, GrowGreenBright, GrowLeafLight, 0.7f);
        var c3 = new Vector3(-300, top, 250);
        CropCrate(m, c3 + CropY * 90, 220, 90, 150, new Finish(12 * 16 + 3, 1f));
        GrowLit(m, 3 * 16 + 1, c3 + new Vector3(0, 120, 0), CropY, CropX, 390, 250);
        for (var k = 0; k < 5; k++) GrowLongFruit(m, c3 + new Vector3(-150 + k * 75, 220, (k % 2) * 60 - 30), 55, 1.4f, k % 3 == 0 ? 6 * 16 + 4 : 4 * 16 + 4, k);
        CropMark(m, "crates");
        // the scale, its readout; the roll of bags; the open box
        GrowBox(m, new Vector3(500, top + 40, -150), new Vector3(360, 80, 320), 14, GrowStainlessDark);
        GrowBox(m, new Vector3(500, top + 90, -150), new Vector3(310, 20, 270), 0, GrowStainless);
        GrowBox(m, new Vector3(500, top + 130, 40), new Vector3(200, 100, 50), 10, GrowGrey);
        GrowLit(m, GrowGlowGreen - 1, new Vector3(500, top + 135, 66), CropZ, CropX, 140, 40);
        GrowCylinder(m, new Vector3(250, top + 90, 270), new Vector3(560, top + 90, 270), 85, new Finish(3 * 16 + 6, 0.9f), 8);
        {
            var b = new Vector3(650, top, 150);
            var cardboard = new Finish(6 * 16 + 3, 1f);
            HotelKit.Face(m, cardboard, CropZ, b + new Vector3(-150, 0, 150), b + new Vector3(150, 0, 150), b + new Vector3(150, 220, 150), b + new Vector3(-150, 220, 150));
            HotelKit.Face(m, cardboard, CropX, b + new Vector3(150, 0, -150), b + new Vector3(150, 0, 150), b + new Vector3(150, 220, 150), b + new Vector3(150, 220, -150));
            HotelKit.Face(m, new Finish(6 * 16 + 1, 1f), CropZ, b + new Vector3(-150, 60, -148), b + new Vector3(150, 60, -148), b + new Vector3(150, 220, -148), b + new Vector3(-150, 220, -148));
            HotelKit.Face(m, new Finish(6 * 16 + 2, 1f), Vector3.Normalize(new Vector3(0, 1, 1)), b + new Vector3(-150, 220, 150), b + new Vector3(150, 220, 150), b + new Vector3(150, 330, 260), b + new Vector3(-150, 330, 260));
        }
        // the boxes stacked by the table's east end
        for (var k = 0; k < 3; k++)
            GrowBox(m, new Vector3(1100 + (k % 2) * 30, 150 + k * 300, -100 + k * 20), new Vector3(400 - k * 20, 300, 360), 10, new Finish(6 * 16 + 3, 0.95f));
        GrowLit(m, 3 * 16 + 12, new Vector3(1100, 160, 81), CropZ, CropX, 160, 80);
        // (each box's tape along its top's seam and down its south face)
        for (var k = 0; k < 3; k++)
        {
            var bc = new Vector3(1100 + (k % 2) * 30, 150 + k * 300, -100 + k * 20);
            GrowLit(m, 6 * 16 + 7, bc + new Vector3(0, 0, 181), CropZ, CropX, 44, 150 - 20 + 150);
            if (k == 2) GrowLit(m, 6 * 16 + 7, bc + new Vector3(0, 151, 0), CropY, CropX, 44, 300);
        }
        return GrowDone(m, header, name);
    }

    // ---- the totes: two IBCs (a pallet, the white tank, the galvanised cage of bars round it, its cap, its bottom valve, its label A or B),
    // a blue drum beside them with its pump
    private static Body BuildGrowTotes(byte[] header)
    {
        const string name = "the nutrient totes";
        var m = GrowMesh(name);
        foreach (var (cx, letter) in new[] { (-560f, 'A'), (560f, 'B') })
        {
            // (a pallet, not a slab: its deck on nine blocks over three skids, daylight between them; the cage's steel base frame on it)
            var pallet = new Finish(3 * 16 + 2, 1f);
            GrowBox(m, new Vector3(cx, 122, 0), new Vector3(1000, 36, 1200), 10, pallet, new Finish(3 * 16 + 3, 1f));
            foreach (var bx in new[] { -430f, 0f, 430f })
            {
                GrowBox(m, new Vector3(cx + bx, 12, 0), new Vector3(140, 24, 1200), 0, pallet);
                foreach (var bz in new[] { -530f, 0f, 530f })
                    if (bx > 0 || bz > 0) GrowBox(m, new Vector3(cx + bx, 64, bz), new Vector3(140, 80, 140), 0, new Finish(3 * 16 + 1, 1f));
            }
            GrowBeam(m, new Vector3(cx - 490, 160, 586), new Vector3(cx + 490, 160, 586), CropZ, 36, 44, 10, GrowGalv);
            GrowBeam(m, new Vector3(cx + 486, 160, -586), new Vector3(cx + 486, 160, 586), CropX, 36, 44, 10, GrowGalv);
            GrowBox(m, new Vector3(cx, 140 + 500, 0), new Vector3(920, 1000, 1120), 60, new Finish(3 * 16 + 6, 0.95f));
            // the cage: uprights on the south and east faces, three hoops round
            for (var k = 0; k < 5; k++)
            {
                var x = cx - 460 + k * 230;
                CropTube(m, new Vector3(x, 140, 580), new Vector3(x, 1170, 580), 14, 14, GrowGalv, 4);
            }
            for (var k = 0; k < 5; k++)
            {
                var z = -560 + k * 280;
                CropTube(m, new Vector3(cx + 480, 140, z), new Vector3(cx + 480, 1170, z), 14, 14, GrowGalv, 4);
            }
            foreach (var y in new[] { 420f, 800f, 1170f })
                CropTube(m, new[] { new Vector3(cx - 480, y, 580), new Vector3(cx + 480, y, 580), new Vector3(cx + 480, y, -580) }, 16, 16, GrowGalv, 4);
            GrowLathe(m, new Vector3(cx, 1140, 0), CropY, new[] { (0f, 0f), (150f, 0f), (150f, 60f), (130f, 80f), (0f, 82f) }, 8, new Finish(3 * 16 + 2, 1f));
            GrowValve(m, new Vector3(cx + 100, 230, 640), CropZ, CropY, 30, GrowBlue, false);
            // the label: a white sheet on the cage's south side, its letter in black strokes
            var l = new Vector3(cx - 150, 720, 600);
            GrowLit(m, 3 * 16 + 12, l, CropZ, CropX, 300, 300);
            if (letter == 'A')
            {
                CropGlow(m, GrowInk, CropZ, l + new Vector3(-90, -110, 2), l + new Vector3(-50, -110, 2), l + new Vector3(10, 110, 2), l + new Vector3(-30, 110, 2));
                CropGlow(m, GrowInk, CropZ, l + new Vector3(50, -110, 2), l + new Vector3(90, -110, 2), l + new Vector3(30, 110, 2), l + new Vector3(-10, 110, 2));
                CropGlow(m, GrowInk, CropZ, l + new Vector3(-50, -30, 2), l + new Vector3(50, -30, 2), l + new Vector3(45, 0, 2), l + new Vector3(-45, 0, 2));
            }
            else
            {
                CropGlow(m, GrowInk, CropZ, l + new Vector3(-80, -110, 2), l + new Vector3(-45, -110, 2), l + new Vector3(-45, 110, 2), l + new Vector3(-80, 110, 2));
                foreach (var (y0, y1) in new[] { (-110f, -10f), (10f, 110f) })
                {
                    CropGlow(m, GrowInk, CropZ, l + new Vector3(-45, y1 - 30, 2), l + new Vector3(50, y1 - 30, 2), l + new Vector3(50, y1, 2), l + new Vector3(-45, y1, 2));
                    CropGlow(m, GrowInk, CropZ, l + new Vector3(-45, y0, 2), l + new Vector3(50, y0, 2), l + new Vector3(50, y0 + 30, 2), l + new Vector3(-45, y0 + 30, 2));
                    CropGlow(m, GrowInk, CropZ, l + new Vector3(50, y0, 2), l + new Vector3(85, y0 + 25, 2), l + new Vector3(85, y1 - 25, 2), l + new Vector3(50, y1, 2));
                }
            }
        }
        CropMark(m, "totes");
        // the drum and its hand pump
        var d = new Vector3(1380, 0, 200);
        GrowLathe(m, d, CropY, new[] { (0f, 0f), (270f, 0f), (290f, 30f), (290f, 300f), (300f, 320f), (290f, 340f), (290f, 620f), (300f, 640f), (290f, 660f), (290f, 900f), (270f, 920f), (0f, 925f) }, 12, GrowBlue);
        GrowPipe(m, d + new Vector3(80, 900, 0), d + new Vector3(80, 1250, 0), 26, GrowGrey, 6);
        GrowBeam(m, d + new Vector3(80, 1240, 0), d + new Vector3(330, 1300, 0), CropZ, 40, 30, 0, GrowRed);
        CropTube(m, new[] { d + new Vector3(80, 1150, 0), d + new Vector3(250, 1100, 120), d + new Vector3(320, 600, 260) }, 16, 16, GrowBlack, 4);
        GrowLit(m, 3 * 16 + 12, d + new Vector3(0, 480, 292), CropZ, CropX, 260, 200);
        return GrowDone(m, header, name);
    }
}

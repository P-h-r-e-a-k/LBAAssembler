using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow floor's water-grown crops: the aeroponic towers on their tiled plinth in the north-east corner (109, 110: three towers each --
// a white column out of its black tub, pockets up it each with its plant, its crown on top, the feed line up its side -- between LED poles
// glowing magenta) and the deep-water raft tank sunk in the floor (111-113, a third of it each: white foam rafts afloat, their heads in
// rows in the rafts' holes, an LED gantry over them; the main's drop into the west end). Each body placed at beta 0: the towers' origin
// their middle on the plinth's top, the rafts' their third's middle at the water.
internal static partial class FarmProps
{
    public const int GrowTowersGreens = 109, GrowTowersHerbs = 110, GrowRaftsLettuce = 111, GrowRaftsBasil = 112, GrowRaftsRed = 113;

    // the towers' spacing, a raft third's half sizes (x, z), the water's depth under the floor
    private const float GrowTowerStep = 560, GrowRaftHalfX = 1024, GrowRaftHalfZ = 768, GrowTankDepth = 256;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GrowWaterBodies => new (int, string, Func<byte[], Body>)[]
    {
        (GrowTowersGreens, "the grow floor's aeroponic towers of lettuces and strawberries between LED poles", h => BuildGrowTowers(h, false)),
        (GrowTowersHerbs, "the grow floor's aeroponic towers of basil, chard and kale between LED poles", h => BuildGrowTowers(h, true)),
        (GrowRaftsLettuce, "the grow floor's raft tank, its west third: lettuces on foam rafts under an LED gantry, the main's drop in", h => BuildGrowRafts(h, 0)),
        (GrowRaftsBasil, "the grow floor's raft tank, its middle third: basil on foam rafts under an LED gantry", h => BuildGrowRafts(h, 1)),
        (GrowRaftsRed, "the grow floor's raft tank, its east third: red lettuces and pak choi on foam rafts under an LED gantry", h => BuildGrowRafts(h, 2)),
    };

    private static short[]? GrowWaterBox(int generic) => generic switch
    {
        GrowTowersGreens or GrowTowersHerbs => new short[] { -(short)(GrowTowerStep * 1.5f + 100), 0, -400, (short)(GrowTowerStep * 1.5f + 100), 2200, 400 },
        GrowRaftsLettuce or GrowRaftsBasil or GrowRaftsRed => new short[] { -(short)GrowRaftHalfX, 0, -(short)GrowRaftHalfZ, (short)GrowRaftHalfX, 1600, (short)(GrowRaftHalfZ + 180) },
        _ => null,
    };

    // =====================================================================================================================================
    // A tower: its tub (black, a lip round its top), the white column up out of it, pockets up the column (each a cup tilted out, its plant),
    // the crown of leaves on top, the feed line up its south side
    private static void GrowTower(CarMesh m, Vector3 foot, int seed, Func<int, int> plantBase, int fruit)
    {
        var tub = new Finish(3 * 16 + 2, 1f);
        GrowLathe(m, foot, CropY, new[] { (0f, 0f), (220f, 0f), (240f, 20f), (240f, 250f), (262f, 262f), (262f, 300f), (110f, 320f), (0f, 322f) }, 10, k => k >= 4 ? GrowGrey : tub);
        GrowLathe(m, foot + CropY * 300, CropY, new[] { (95f, 0f), (95f, 1700f), (70f, 1740f), (30f, 1770f), (0f, 1775f) }, 8, GrowWhite);
        CropTube(m, foot + new Vector3(150, 300, 150), foot + new Vector3(70, 2000, 70), 12, 12, GrowBlack, 3);
        for (var lv = 0; lv < 4; lv++)
            for (var j = 0; j < 3; j++)
            {
                var a = lv * 1.05f + j * MathF.Tau / 3 + seed * 0.3f;
                var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
                // (a pocket round the back is never seen)
                if (Vector3.Dot(dir, Vector3.Normalize(new Vector3(1, 0, 1))) < -0.35f) continue;
                var at = foot + new Vector3(0, 560 + lv * 360, 0) + dir * 85;
                var outUp = Vector3.Normalize(dir + CropY * 0.8f);
                GrowLathe(m, at, outUp, new[] { (0f, 0f), (40f, 0f), (58f, 80f), (52f, 92f) }, 5, GrowWhite);
                var p = at + outUp * 90;
                var b = plantBase(lv * 3 + j);
                GrowLump(m, p + dir * 60 + CropY * 40, 125, seed * 13 + lv * 3 + j, b, GrowLedTop, 0.85f, 0.15f);
                if (fruit >= 0 && (lv + j) % 2 == 0) GrowFruit(m, p + dir * 150 - CropY * 40, 40, fruit, 1.25f);
            }
        GrowLump(m, foot + CropY * 2150, 170, seed * 17, plantBase(99), GrowLedTop, 0.9f, 0.2f);
    }

    // 109, 110: three towers between LED poles (a pole at each end and between them: a square post, a magenta strip down its south and east
    // faces, a cap); a header pipe along the back feeding each tub
    private static Body BuildGrowTowers(byte[] header, bool herbs)
    {
        var name = herbs ? "the herb towers" : "the greens towers";
        var m = GrowMesh(name);
        for (var k = 0; k < 3; k++)
        {
            var x = (k - 1) * GrowTowerStep;
            Func<int, int> plants = herbs
                ? i => ((i + k) % 3) switch { 0 => GrowGreenBright, 1 => GrowGreen, _ => GrowGreenBlue + 1 }
                : i => (i + k) % 3 == 2 ? 4 * 16 + 2 : GrowGreenBright;
            GrowTower(m, new Vector3(x, 0, 0), 1100 + k + (herbs ? 10 : 0), plants, herbs ? -1 : 4 * 16 + 4);
        }
        CropMark(m, "towers");
        foreach (var x in new[] { -1.5f, -0.5f, 0.5f, 1.5f })
        {
            var px = x * GrowTowerStep;
            var pz = x is -0.5f or 0.5f ? -230f : 0f;
            GrowPost(m, new Vector3(px, 0, pz), 2250, 60, GrowGalv);
            GrowLit(m, GrowGlowMagenta, new Vector3(px, 1250, pz + 31), CropZ, CropX, 34, 1600);
            GrowLit(m, GrowGlowViolet, new Vector3(px + 31, 1250, pz), CropX, CropZ, 34, 1600);
        }
        GrowAlongX(m, -1.5f * GrowTowerStep, 1.5f * GrowTowerStep, 2260, 0, 50, 50, GrowGalv);
        CropMark(m, "poles");
        GrowPipe(m, new Vector3(-1.5f * GrowTowerStep - 60, 200, -300), new Vector3(1.5f * GrowTowerStep + 60, 200, -300), 30, GrowBlue, 6);
        for (var k = 0; k < 3; k++) GrowPipe(m, new[] { new Vector3((k - 1) * GrowTowerStep, 200, -300), new Vector3((k - 1) * GrowTowerStep, 200, -200), new Vector3((k - 1) * GrowTowerStep, 330, -150) }, 16, GrowBlack, 4);
        CropMark(m, "feed");
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // 111-113: a third of the raft tank -- three foam rafts afloat (white, their edges chamfered), heads in two rows down each in their net
    // pots; the LED gantry over it (a post on the floor at the tank's south rim, the beam cantilevered north, two LED bars across); air
    // stones' bubbles; the west third has the main's drop's outlet over the water, the east third the return's overflow
    private static Body BuildGrowRafts(byte[] header, int third)
    {
        var name = third switch { 0 => "the lettuce rafts", 1 => "the basil rafts", _ => "the red rafts" };
        var m = GrowMesh(name);
        var foam = new Finish(3 * 16 + 5, 1f);
        const float raft = 640, gap = 30, rz = GrowRaftHalfZ - 70;
        for (var k = 0; k < 3; k++)
        {
            var cx = (k - 1) * (raft + gap);
            // (a foam raft: its top edges and corners chamfered, so each raft has a lit rim and the gaps between them read)
            HotelKit.BevelBox(m, new Vector3(cx, 26, 0), new Vector3(raft, 52, 2 * rz), 20, foam, new Finish(3 * 16 + 6, 1f));
            for (var j = 0; j < (third == 1 ? 8 : 7); j++)
            {
                var seed = 1150 + third * 30 + k * 8 + j;
                var p = new Vector3(cx + (j % 2 == 0 ? -160 : 160), 44, -rz + 170 + (j / 2) * ((2 * rz - 340) / 3) + (j % 2) * 40);
                GrowFruit(m, p + CropY * 4, 48, 3 * 16 + 1, 0.3f, 5);
                switch (third)
                {
                    case 0: GrowHead(m, p, 160, seed, j % 3 == 0 ? GrowGreen + 1 : GrowGreenBright, GrowLeafLight); break;
                    case 1:
                        GrowLump(m, p + CropY * 170, 140, seed, GrowGreenBright, GrowLedTop, 1.1f, 0.12f);
                        CropLeaf(m, p + CropY * 200, new Vector3(1, 0.5f, 0.7f), 150, 100, 25, 30, GrowLeafLight);
                        break;
                    default:
                        if ((j + k) % 3 == 0)
                        {
                            var heart = CropPoint(m, p + CropY * 20, 1f);
                            foreach (var a in new[] { 0.3f + j * 0.4f, 1.9f + j * 0.3f, 3.6f + j * 0.2f })
                                CropBigLeaf(m, p + CropY * 20, new Vector3(MathF.Cos(a) * 0.45f, 1, MathF.Sin(a) * 0.45f), 270, 160, 25, 50, a < 1.2f ? GrowLeafLight : GrowLeaf, heart, new Finish(3 * 16 + 6, 0.9f));
                        }
                        else GrowHead(m, p, 150, seed, 4 * 16 + 2, new Finish(4 * 16 + 3, 1f));
                        break;
                }
            }
        }
        CropMark(m, "rafts");
        // the air stones' bubbles in the gaps between the rafts
        for (var k = 0; k < 4; k++)
        {
            var x = (k - 1.5f) * (raft + gap) * 0.98f;
            foreach (var z in new[] { -300f, 250f })
                GrowLit(m, 3 * 16 + 11, new Vector3(x + z * 0.05f, 2, z + k * 30), CropY, CropX, 22, 60);
        }
        // the LED gantry: a post on the floor at the tank's south rim (the north aisle kept clear), its beam cantilevered north over the
        // water on a knee brace, arms across it, the bars on their hangers
        const float top = 1250 + GrowTankDepth, rim = GrowRaftHalfZ + 120;
        GrowPost(m, new Vector3(0, GrowTankDepth, rim), top + 40, 80, GrowGalv);
        GrowAlongZ(m, -GrowRaftHalfZ + 120, rim + 40, top, 0, 60, 90, GrowGalv);
        GrowBeam(m, new Vector3(0, top - 520, rim - 30), new Vector3(0, top - 40, rim - 520), CropX, 44, 44, 6, GrowGalv);
        foreach (var z in new[] { -380f, 380f })
        {
            GrowAlongX(m, -760, 760, top - 60, z, 40, 40, GrowGalv);
            CropTube(m, new Vector3(-700, top - 40, z), new Vector3(-700, top - 220, z), 6, 6, GrowSteelDark, 3);
            CropTube(m, new Vector3(700, top - 40, z), new Vector3(700, top - 220, z), 6, 6, GrowSteelDark, 3);
            CropLedBarX(m, -GrowRaftHalfX + 80, GrowRaftHalfX - 80, top - 270, z, 90, 56);
        }
        CropMark(m, "LEDs");
        // the main's drop's outlet over the west end; the return's overflow standpipe at the east end
        if (third == 0)
        {
            var o = new Vector3(-GrowRaftHalfX + 40, 0, GrowRaftHalfZ + 60);
            GrowPipe(m, new[] { o + new Vector3(0, GrowTankDepth + 1500, 0), o + new Vector3(0, GrowTankDepth + 260, 0), o + new Vector3(0, GrowTankDepth + 260, -300), o + new Vector3(0, 160, -300) }, 40, GrowBlue, 6);
            GrowValve(m, o + new Vector3(0, GrowTankDepth + 700, 0), CropY, CropZ, 28, GrowRed);
            GrowLit(m, 3 * 16 + 11, o + new Vector3(0, 4, -300), CropY, CropX, 120, 120);
        }
        if (third == 2)
        {
            var o = new Vector3(GrowRaftHalfX - 60, 0, GrowRaftHalfZ - 120);
            GrowLathe(m, o - CropY * 100, CropY, new[] { (60f, 0f), (60f, 220f), (80f, 230f), (80f, 260f), (0f, 262f) }, 6, GrowGrey);
            GrowPipe(m, new[] { o + CropY * 200, o + new Vector3(0, 200, 190), o + new Vector3(0, GrowTankDepth + 40, 190) }, 55, GrowGrey, 6);
        }
        return GrowDone(m, header, name);
    }
}

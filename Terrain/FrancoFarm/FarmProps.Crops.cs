using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow room's bodies (80-119): crops under artificial lights (the user, 2026-12-08: "Let's also have some crops growing under artificial
// lights"). What a real indoor farm's grow room has (notes: E:\dump\TEMP\dec08\farm\crops\NOTES.md): multi-tier racks of NFT gutters with
// lettuces and herbs in net pots under magenta LED bars, raised soil beds in rows with walkways between, vining crops on trellis strings under
// sodium lamps in gull-wing reflectors hung on chains, ebb-and-flow tables, a nutrient tank with its pump, dosing pumps and controller,
// pipes and drip lines, a propagation cart of seedling trays, a potting bench, compost, harvest crates on a cart, a scale, a step ladder,
// circulation fans. Their places: FarmRoom.Crops.cs; the modelling kit: FarmProps.Crops.Kit.cs. Each body is placed at beta 0 (its front
// south, towards the camera's side) and makes only what the camera can see (CropView).
internal static partial class FarmProps
{
    public const int CropRackLettuce = 80, CropRackHerbs = 81, CropNutrients = 82, CropTomatoBed = 83, CropBeanBed = 84, CropCornBed = 85, CropZeelichBed = 86,
        CropLettuceBed = 87, CropRootBed = 88, CropSquashBed = 89, CropEbbTable = 90, CropSeedCart = 91, CropPottingBench = 92, CropHarvestCart = 93, CropWorkCorner = 94;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> CropBodies => new (int, string, Func<byte[], Body>)[]
    {
        (CropRackLettuce, "the grow room's lettuce rack: four tiers of NFT gutters under magenta LED bars", BuildCropRackLettuce),
        (CropRackHerbs, "the grow room's herb rack: chard, strawberries, basil and pea shoots under magenta LED bars", BuildCropRackHerbs),
        (CropNutrients, "the grow room's nutrient station: tank, pump, dosing pumps, controller, extraction duct", BuildCropNutrients),
        (CropTomatoBed, "the grow room's tomato bed: vines on strings under two sodium lamps", BuildCropTomatoBed),
        (CropBeanBed, "the grow room's bean bed: runner beans up an A-frame of canes under two sodium lamps", BuildCropBeanBed),
        (CropCornBed, "the grow room's corn bed: tall stalks with cobs and tassels under two sodium lamps", BuildCropCornBed),
        (CropZeelichBed, "the grow room's Zeelich bed: blue pod plants and spiral fruit under LED bars", BuildCropZeelichBed),
        (CropLettuceBed, "the grow room's salad bed: cabbages and lettuces under LED bars", BuildCropLettuceBed),
        (CropRootBed, "the grow room's root bed: carrots, beetroot and leeks under LED bars", BuildCropRootBed),
        (CropSquashBed, "the grow room's squash bed: pumpkins, butternuts and gourds on sprawling vines under sodium lamps", BuildCropSquashBed),
        (CropEbbTable, "the grow room's ebb-and-flow table: peppers and herbs in pots under LED bars", BuildCropEbbTable),
        (CropSeedCart, "the grow room's propagation cart: seedling trays, domes, LED tubes, misting line", BuildCropSeedCart),
        (CropPottingBench, "the grow room's potting bench and compost bin", BuildCropPottingBench),
        (CropHarvestCart, "the grow room's harvest cart of full crates and its platform scale", BuildCropHarvestCart),
        (CropWorkCorner, "the grow room's step ladder, circulation fan and hose reel", BuildCropWorkCorner),
    };

    // The boxes they stand in (at beta 0, the room's axes): the racks and the station their footprint, the beds their boards, the rest theirs
    private static short[]? CropBox(int generic) => generic switch
    {
        CropRackLettuce or CropRackHerbs => new short[] { -(short)(CropRackHalf + 60), 0, 0, (short)(CropRackHalf + 60), (short)CropRackTop, (short)CropRackDeep },
        CropNutrients => new short[] { -700, 0, 0, 760, 1500, 900 },
        _ => CropBedBox(generic) ?? CropWorkBox(generic),
    };

    // The body, or why not: its points over the engine's 1,100, and how many each part made (CropMark's notes along the way)
    private static Body CropBody(CarMesh m, byte[] header, string name)
    {
        var marks = CropMarks.TryGetValue(m, out var list) ? string.Join(", ", list.Select(t => $"{t.Label} {t.Count}")) : "";
        CropMarks.Remove(m);
        Body body;
        try { body = m.ToBody(header); }
        catch (InvalidDataException e) { throw new InvalidDataException($"{name}: {m.Count} points ({marks}) -- {e.Message}"); }
        // the engine sorts at most 1,100 polygons of a body (AFF_OBJ.CPP's sort list) and leaves the rest undrawn: every one of these faces
        // the camera, so every one counts
        var polygons = body.Faces.Count + body.Lines.Count + body.Spheres.Count;
        if (polygons > 1100) throw new InvalidDataException($"{name}: {polygons} polygons of the engine's 1,100 ({marks})");
        return body;
    }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CarMesh, List<(string Label, int Count)>> CropMarks = new();
    private static void CropMark(CarMesh m, string label)
    {
        var list = CropMarks.GetOrCreateValue(m);
        var before = list.Sum(t => t.Count);
        list.Add((label, m.Count - before));
    }

    // =====================================================================================================================================
    // The racks (80, 81): against the north rock, their backs on z 0, their fronts south. Aluminium uprights, four trays each carrying two NFT
    // gutters (a front one and a back one, the plants in net pots staggered along them), an LED bar under each tray over the tier below and
    // one under the top rail over the top tier, glowing magenta; the back a reflective sheet washed violet and magenta between the tiers; the
    // feed riser up the east end with a spur into each gutter, the return down the west end; a timer box on the east post.
    private const float CropRackHalf = 1200, CropRackDeep = 720, CropRackTop = 2300;
    private static readonly float[] CropTrayTops = { 270, 790, 1310, 1830 };
    private const float CropTray = 60, CropGutterFront = 500, CropGutterBack = 240;

    private static CarMesh CropRackFrame(string name, Action<CarMesh, int, float> tier)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        const float W = CropRackHalf, D = CropRackDeep;
        // the back sheet: per tier a violet band and, up under the next tray's lights, a magenta one (shared points: one row of each)
        for (var t = 0; t < CropTrayTops.Length; t++)
        {
            var y0 = CropTrayTops[t];
            var y1 = t + 1 < CropTrayTops.Length ? CropTrayTops[t + 1] - CropTray : CropRackTop - 70;
            var ym = y0 + (y1 - y0) * 0.55f;
            int P(float x, float y) => m.P(0, new Vector3(x, y, 24));
            int a = P(-W + 30, y0), b = P(W - 30, y0), c = P(W - 30, ym), d = P(-W + 30, ym), e = P(W - 30, y1), f = P(-W + 30, y1);
            m.In(new[] { a, b, c, d }, CropViolet, new Vector3(0, ym, 1000), unlit: true);
            m.In(new[] { d, c, e, f }, CropMagenta, new Vector3(0, ym, 1000), unlit: true);
        }
        CropMark(m, "back sheet");
        // the uprights: three at the front (a slot down each one's face)
        foreach (var x in new[] { -W + 25, 0f, W - 25 })
        {
            CropSlab(m, new Vector3(x, CropRackTop / 2, D - 25), new Vector3(50, CropRackTop, 50), CropAlu);
            CropFace(m, CropAluDark, CropZ, new(x - 6, 40, D + 1), new(x + 6, 40, D + 1), new(x + 6, CropRackTop - 40, D + 1), new(x - 6, CropRackTop - 40, D + 1));
        }
        CropMark(m, "uprights");
        // the trays, their gutters (white PVC: the top, the south side, a chamfer between), the tier's plants, the LED bar over each tier
        for (var t = 0; t < CropTrayTops.Length; t++)
        {
            var y = CropTrayTops[t];
            CropSlab(m, new Vector3(0, y - CropTray / 2, D / 2 + 10), new Vector3(2 * W - 60, CropTray, D - 60), CropAlu, CropAluDark);
            foreach (var gz in new[] { CropGutterBack, CropGutterFront })
            {
                float gx0 = -W + 60, gx1 = W - 60, g0 = gz - 60, g1 = gz + 60;
                CropFace(m, CropPvcGrey, CropY, new(gx0, y + 80, g0), new(gx1, y + 80, g0), new(gx1, y + 80, g1 - 16), new(gx0, y + 80, g1 - 16));
                CropFace(m, CropPvc, new(0, 1, 1), new(gx0, y + 80, g1 - 16), new(gx1, y + 80, g1 - 16), new(gx1, y + 64, g1), new(gx0, y + 64, g1));
                CropFace(m, CropPvc, CropZ, new(gx0, y, g1), new(gx1, y, g1), new(gx1, y + 64, g1), new(gx0, y + 64, g1));
            }
            // its label on the tray's lip
            CropGlow(m, CropWhite, CropZ, new(-W + 120, y - 50, D - 19), new(-W + 300, y - 50, D - 19), new(-W + 300, y - 12, D - 19), new(-W + 120, y - 12, D - 19));
            CropMark(m, $"tray {t}");
            tier(m, t, y + 80);
            CropMark(m, $"plants {t}");
            var lightY = (t + 1 < CropTrayTops.Length ? CropTrayTops[t + 1] - CropTray : CropRackTop - 60) - 46;
            CropLedBarX(m, -W + 70, W - 70, lightY - 40, D - 110, 80, 60);
            foreach (var x in new[] { -W * 0.5f, W * 0.5f }) CropFace(m, CropAluDark, CropZ, new(x - 10, lightY + 20, D - 100), new(x + 10, lightY + 20, D - 100), new(x + 10, lightY + 60, D - 100), new(x - 10, lightY + 60, D - 100));
        }
        CropMark(m, "LEDs");
        // the top rail along the front and its crosspiece over the back
        CropSlab(m, new Vector3(0, CropRackTop - 30, D - 25), new Vector3(2 * W, 60, 50), CropAlu);
        CropSlab(m, new Vector3(0, CropRackTop - 30, 45), new Vector3(2 * W, 60, 50), CropAluDark);
        // the feed riser up the east end, a spur into each tier's front gutter; the return down the west end
        CropTube(m, new Vector3(W + 50, 0, D - 120), new Vector3(W + 50, CropTrayTops[^1] + 120, D - 120), 30, CropPvc, 6);
        CropCap(m, new Vector3(W + 50, CropTrayTops[^1] + 120, D - 120), CropY, 30, CropPvc, 6);
        foreach (var y in CropTrayTops)
            CropTube(m, new Vector3(W + 50, y + 100, D - 120), new Vector3(W - 70, y + 70, CropGutterFront), 9, CropRubber, 3);
        CropTube(m, new Vector3(-W - 50, 0, D - 160), new Vector3(-W - 50, CropTrayTops[^1] + 40, D - 160), 36, CropPvcGrey, 6);
        foreach (var y in new[] { CropTrayTops[0], CropTrayTops[2] }) CropTube(m, new Vector3(-W + 60, y + 30, CropGutterFront), new Vector3(-W - 50, y - 10, D - 160), 18, CropPvcGrey, 4);
        CropMark(m, "plumbing");
        // the timer box on the east front upright: its lit face, a green lamp
        CropSlab(m, new Vector3(W + 25, 1150, D + 10), new Vector3(150, 220, 70), CropSteel, CropSteelDark);
        CropGlow(m, CropLampGreen, CropZ, new(W - 20, 1200, D + 46), new(W + 10, 1200, D + 46), new(W + 10, 1225, D + 46), new(W - 20, 1225, D + 46));
        CropGlow(m, CropScreen, CropZ, new(W - 30, 1080, D + 46), new(W + 70, 1080, D + 46), new(W + 70, 1160, D + 46), new(W - 30, 1160, D + 46));
        CropMark(m, "timer");
        return m;
    }

    // plants along a tier's two gutters: `back` in the back one, `front` in the front one, staggered, each made by `plant(at, index)`
    private static void CropAlongGutters(float y, int back, int front, Action<Vector3, int> plant)
    {
        var span = 2 * CropRackHalf - 300;
        var i = 0;
        for (var k = 0; k < back; k++) plant(new Vector3(-CropRackHalf + 150 + span * (k + 0.5f) / back, y, CropGutterBack), i++);
        for (var k = 0; k < front; k++) plant(new Vector3(-CropRackHalf + 150 + span * (k + 0.5f) / front, y, CropGutterFront), i++);
    }

    // A tier's heads as a canopy over both gutters (CropCanopy): `perRow` heads along the front gutter, as many staggered along the back,
    // each a bump `high` tall and `r` round, a little varied
    private static void CropHeads(CarMesh m, float y, int perRow, float high, float r, Func<int, int, int> colour, int seed, float light = 0.9f)
    {
        var span = 2 * CropRackHalf - 300;
        var step = span / perRow;
        var heads = new List<(float X, float Z, float H)>();
        for (var k = 0; k < perRow; k++)
        {
            heads.Add((-CropRackHalf + 150 + step * (k + 0.5f), CropGutterFront, high * (0.85f + 0.3f * CropRand(seed, k))));
            heads.Add((-CropRackHalf + 150 + step * k + (k == 0 ? step * 0.2f : 0), CropGutterBack, high * (0.8f + 0.3f * CropRand(seed, k + 20))));
        }
        CropCanopy(m, -CropRackHalf + 70, CropRackHalf - 70, CropGutterBack - 110, CropGutterFront + 70, y, 2 * perRow + 2, 4,
            (x, z) => 25 + heads.Max(h => CropBump(x, z, h.X, h.Z, r, h.H)), colour, light);
    }

    // a small rosette (a rack's lettuce): leaves of three points round a shared heart -- the outer spreading, the inner cupped upright
    private static void CropLettuce(CarMesh m, Vector3 c, float r, Finish outer, Finish inner, int seed, int leaves = 6, Finish? lit = null)
    {
        var heart = CropPoint(m, c + CropY * 20, outer.Light);
        var turn = CropRand(seed, 3) * MathF.Tau;
        for (var k = 0; k < leaves + 2; k++)
        {
            var isInner = k >= leaves;
            var a = turn + (isInner ? (k - leaves + 0.3f) * MathF.PI : k * MathF.Tau / leaves + (CropRand(seed, k) - 0.5f) * 0.6f);
            var dir = isInner ? new Vector3(MathF.Cos(a) * 0.5f, 1, MathF.Sin(a) * 0.5f) : new Vector3(MathF.Cos(a), 0.55f, MathF.Sin(a));
            var len = r * (isInner ? 0.7f : 0.85f + 0.3f * CropRand(seed, k + 9));
            var f = isInner ? (k == leaves && lit is { } l ? l : inner) : outer;
            var d = Vector3.Normalize(dir);
            var side = Vector3.Normalize(Vector3.Cross(CropY, new Vector3(d.X, 0.001f, d.Z)));
            var tip = c + CropY * 20 + d * len - CropY * (isInner ? 0 : len * 0.2f);
            var at = c + CropY * 20 + d * len * 0.5f + CropY * len * 0.12f;
            m.Light = f.Light;
            int pl = m.P(0, at + side * len * 0.42f + CropY * len * 0.12f), pt = m.P(0, tip), pr = m.P(0, at - side * len * 0.42f + CropY * len * 0.12f);
            CropSheet(m, f.Colour, heart, pl, pt); CropSheet(m, f.Colour, heart, pt, pr);
        }
    }

    // 80: lettuces -- butterhead on the bottom tier, red oak leaf over it, romaine (tall, upright) on the third, microgreen trays on top
    private static Body BuildCropRackLettuce(byte[] header)
    {
        const string name = "the lettuce rack";
        var m = CropRackFrame(name, (m, t, y) =>
        {
            switch (t)
            {
                case 0:
                    // butterheads: round heads packed along both gutters, pale hearts, the front row's outer leaves over the edge
                    CropHeads(m, y, 8, 150, 200, CropLeafTiles(800, 8 * 16 + 4, 13 * 16 + 5), 800);
                    CropAlongGutters(y, 0, 8, (p, i) => CropFrill(m, p + new Vector3(0, 60, 40), 170, 3, 0.1f, 2.4f, CropGreen, 800 + i, CropGreenPale));
                    break;
                case 1:
                    // red oak leaf: the heads bronze-red, a green one between, their frilled edges red
                    CropHeads(m, y, 8, 140, 190, (i, j) => CropRand(810 + i, j) < 0.25f ? 8 * 16 + 4 : CropLeafTiles(810, 4 * 16 + 3, 13 * 16 + 4, 2)(i, j), 810, 0.65f);
                    CropAlongGutters(y, 0, 8, (p, i) => CropFrill(m, p + new Vector3(0, 60, 40), 170, 3, 0.1f, 2.4f, i % 3 == 1 ? CropGreen : CropRedLeaf, 810 + i, CropLedLitDeep));
                    break;
                case 2:
                    // romaine: tall upright heads, their long leaves standing round the front row
                    CropHeads(m, y, 8, 250, 150, CropLeafTiles(820, 8 * 16 + 3, 13 * 16 + 5), 820);
                    CropAlongGutters(y, 0, 8, (p, i) =>
                    {
                        var heart = CropPoint(m, p + CropY * 10, CropGreen.Light);
                        foreach (var a in new[] { 0.5f + i * 0.4f, 2.2f + i * 0.3f })
                            CropLeaf(m, p + CropY * 10, new Vector3(MathF.Cos(a) * 0.35f, 1, MathF.Sin(a) * 0.35f), 300, 130, 30, 50, a > 2.4f ? CropGreenPale : CropGreen, heart);
                    });
                    break;
                default: CropMicrogreens(m, y, 990); break;
            }
        });
        return CropBody(m, header, name);
    }

    // trays of microgreens along a tier: black trays, each a carpet of tiny leaves (tiles in greens, a few catching the LEDs' lavender) and a
    // fringe of shoots standing out of it along its front
    private static void CropMicrogreens(CarMesh m, float y, int seed, bool peas = false)
    {
        for (var k = 0; k < 3; k++)
        {
            var x0 = -CropRackHalf + 120 + k * 740;
            var x1 = x0 + 680;
            var zc = (CropGutterBack + CropGutterFront) / 2 + 20;
            CropSlab(m, new Vector3((x0 + x1) / 2, y + 10, zc), new Vector3(x1 - x0, 60, 440), CropBlack);
            var z0 = zc - 210;
            HotelKit.Tiles(m, CropGreen, CropY, new(x0 + 15, y + 50, z0), new(x1 - 15, y + 50, z0), new(x1 - 15, y + 70, z0 + 420), new(x0 + 15, y + 70, z0 + 420), 4, 2,
                (i, j) => (CropRand(seed + k, i * 5 + j) * 10) switch { < 2 => 8 * 16 + 5, < 5 => 8 * 16 + 6, < 7 => 8 * 16 + 7, < 8.5f => 7 * 16 + 7, _ => 13 * 16 + 8 });
            for (var s = 0; s < 3; s++)
            {
                var x = x0 + 90 + s * 200 + CropRand(seed + k, s + 40) * 40;
                var b = new Vector3(x, y + 60, z0 + 400);
                var f = peas ? (s % 2 == 0 ? CropGreenPale : CropLedLit) : (s % 3 == 0 ? CropLedLit : CropGreen);
                CropLeaf(m, b, new Vector3(0.3f, 1, 0.5f), 110, 70, 8, 14, f);
            }
        }
    }

    // 81: herbs -- rainbow chard on the bottom tier (big leaves on red and yellow stems), strawberries over it (their trusses of berries hanging
    // over the gutters' edges), basil bushes on the third, pea shoots on top
    private static Body BuildCropRackHerbs(byte[] header)
    {
        const string name = "the herb rack";
        var m = CropRackFrame(name, (m, t, y) =>
        {
            switch (t)
            {
                case 0:
                    // rainbow chard: a dark canopy, big crinkled leaves standing out of it on red, yellow and crimson stems
                    CropHeads(m, y, 5, 120, 240, CropLeafTiles(830, 8 * 16 + 2, 13 * 16 + 3), 830, 0.85f);
                    CropAlongGutters(y, 2, 3, (p, i) =>
                    {
                        var heart = CropPoint(m, p + CropY * 60, CropGreenDark.Light);
                        var stem = i % 3 == 0 ? CropBeetStem : i % 3 == 1 ? CropPepperYellow : CropValveRed;
                        foreach (var a in i < 2 ? new[] { 4.2f, 5.4f } : new[] { 0.3f, 1.5f, 2.6f })
                            CropBigLeaf(m, p + CropY * 60, new Vector3(MathF.Cos(a) * 0.7f, 1, MathF.Sin(a) * 0.7f), 340, 210, 40, 90, a > 2.5f ? CropLedLit : CropGreen, heart, stem);
                    });
                    break;
                case 1:
                    // strawberries: a low leafy canopy, berries red on it, trusses hanging over the front gutter's edge
                    CropHeads(m, y, 7, 90, 170, (i, j) => CropRand(840 + i, j + 3) < 0.1f ? 4 * 16 + 5 : CropLeafTiles(840, 8 * 16 + 3, 13 * 16 + 4)(i, j), 840);
                    CropAlongGutters(y, 0, 7, (p, i) =>
                    {
                        var over = p + new Vector3(20, 20, 120);
                        CropTube(m, new[] { p + CropY * 60, p + new Vector3(10, 70, 70), over }, 6, 5, CropStem, 3);
                        CropOrb(m, over + new Vector3(-28, -50, 10), 36, CropBerry, 5, 2, 1.3f);
                        CropOrb(m, over + new Vector3(34, -72, 0), 32, i % 3 == 2 ? CropFlowerWhite : CropBerry, 5, 2, 1.3f);
                    });
                    break;
                case 2:
                    // basil: tall bright bushes, the front row's leaf pairs showing their shape
                    CropHeads(m, y, 7, 230, 170, CropLeafTiles(850, 8 * 16 + 5, 13 * 16 + 5, 2), 850);
                    CropAlongGutters(y, 0, 7, (p, i) =>
                    {
                        var node = p + CropY * 130;
                        var nh = CropPoint(m, node, CropGreen.Light);
                        var turn = 0.3f + CropRand(850 + i, 1) * 0.6f;
                        CropLeaf(m, node, new Vector3(MathF.Cos(turn), 0.4f, MathF.Sin(turn)), 170, 120, 30, 40, CropGreen, nh);
                        CropLeaf(m, node, new Vector3(MathF.Cos(turn + 1.4f), 0.4f, MathF.Sin(turn + 1.4f)), 160, 115, 30, 40, i % 2 == 0 ? CropLedLit : CropGreenPale, nh);
                    });
                    break;
                default: CropMicrogreens(m, y, 870, true); break;
            }
        });
        return CropBody(m, header, name);
    }

    // =====================================================================================================================================
    // The nutrient station (82), in the north-west corner against the rock (its back on z 0): the reservoir (a big blue tank, ribbed, its
    // domed lid and screw cap, a sight tube up its front showing the level), the white mixing tank with its stirrer's motor, the pump on its
    // plinth between them (the motor's fins, the red volute, its pipes), the filter canister, the dosing board (four peristaltic pumps over
    // their jugs: nutrient A, nutrient B, pH down, pH up), the controller (its readouts, timer dial, lamps, switches), the supply main out to
    // the floor with its valves, and the extraction: a carbon filter, the inline fan and the silver duct up into the rock.
    private static Body BuildCropNutrients(byte[] header)
    {
        const string name = "the nutrient station";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        // the reservoir
        var tank = new Vector3(-330, 0, 430);
        const float tr = 340;
        CropTurned(m, tank, new[] { (tr - 20, 0f), (tr, 30f), (tr, 300f), (tr + 16, 320f), (tr + 16, 380f), (tr, 400f),
            (tr, 900f), (tr - 40, 990f), (tr - 130, 1060f), (150f, 1075f), (150f, 1120f), (0f, 1140f) }, 10,
            k => k >= 9 ? CropBlack : CropTankBlue);
        // its sight tube and the water in it, a scale of ticks beside it; its label
        var face = tank + new Vector3(tr * 0.72f, 0, tr * 0.72f);
        var outward = Vector3.Normalize(new Vector3(1, 0, 1));
        var across = Vector3.Normalize(new Vector3(1, 0, -1));
        CropTube(m, face + outward * 30 + CropY * 120, face + outward * 30 + CropY * 960, 18, CropPvc, 5);
        foreach (var yy in new[] { 120f, 960f }) CropTurned(m, face + outward * 30 + CropY * (yy - 15), new[] { (26f, 0f), (26f, 30f), (0f, 30f) }, 5, CropAluDark);
        CropGlow(m, CropLampCyan, outward, face + outward * 50 - across * 8 + CropY * 140, face + outward * 50 + across * 8 + CropY * 140, face + outward * 50 + across * 8 + CropY * 700, face + outward * 50 - across * 8 + CropY * 700);
        for (var k = 0; k < 4; k++)
        {
            var yy = 220 + k * 160f;
            CropGlow(m, CropBlack.Colour, outward, face + outward * 4 + across * 40 + CropY * yy, face + outward * 4 + across * 90 + CropY * yy, face + outward * 4 + across * 90 + CropY * (yy + 10), face + outward * 4 + across * 40 + CropY * (yy + 10));
        }
        CropGlow(m, CropWhite, outward, face + outward * 3 - across * 260 + CropY * 680, face + outward * 3 - across * 80 + CropY * 680, face + outward * 3 - across * 80 + CropY * 830, face + outward * 3 - across * 260 + CropY * 830);
        CropGlow(m, CropValveBlue.Colour + 4, outward, face + outward * 4 - across * 240 + CropY * 760, face + outward * 4 - across * 100 + CropY * 760, face + outward * 4 - across * 100 + CropY * 810, face + outward * 4 - across * 240 + CropY * 810);

        CropMark(m, "tank");
        // the mixing tank (white), its stirrer's motor and red cap on the lid
        var mix = new Vector3(420, 0, 330);
        CropTurned(m, mix, new[] { (200f, 0f), (220f, 30f), (220f, 700f), (200f, 760f), (90f, 780f), (90f, 800f), (0f, 800f) }, 10, k => k >= 4 ? CropPvcGrey : CropPvc);
        CropTurned(m, mix + CropY * 800, new[] { (70f, 0f), (70f, 170f), (30f, 190f), (30f, 220f), (0f, 220f) }, 8, k => k >= 2 ? CropValveRed : CropSteel);
        CropGlow(m, CropWhite, CropZ, mix + new Vector3(-80, 400, 221), mix + new Vector3(80, 400, 221), mix + new Vector3(80, 520, 221), mix + new Vector3(-80, 520, 221));
        CropGlow(m, CropPepperYellow.Colour + 4, CropZ, mix + new Vector3(-60, 470, 222), mix + new Vector3(60, 470, 222), mix + new Vector3(60, 500, 222), mix + new Vector3(-60, 500, 222));

        CropMark(m, "mix tank");
        // the pump on its plinth in front, between them: the motor along x (its cooling fins), the red volute, its suction from the
        // reservoir's foot, its delivery up to the main
        var pump = new Vector3(110, 0, 760);
        CropBlock(m, pump + new Vector3(0, 50, 0), new Vector3(420, 100, 260), 14, CropPvcGrey);
        var motor = pump + new Vector3(-60, 200, 0);
        CropLathe(m, motor - CropX * 110, CropX, CropY, CropZ, new[] { (0f, 0f), (70f, 0f), (90f, 25f), (98f, 50f), (84f, 80f), (98f, 110f), (84f, 140f), (90f, 200f), (40f, 230f) }, 8, _ => CropSteel);
        CropLathe(m, motor + CropX * 120, CropX, CropY, CropZ, new[] { (40f, 0f), (100f, 20f), (110f, 70f), (90f, 110f), (0f, 120f) }, 8, _ => CropValveRed);
        CropTube(m, new[] { pump + new Vector3(230, 200, 0), pump + new Vector3(260, 200, -60), tank + new Vector3(tr * 0.5f, 120, tr * 0.6f) }, 30, 30, CropPvc, 6);
        CropTube(m, new[] { motor + new Vector3(170, 100, 0), motor + new Vector3(170, 360, 0), motor + new Vector3(170, 420, -60), new Vector3(pump.X + 170, 620, 130) }, 28, 28, CropPvc, 6);
        CropMark(m, "pump");
        // the main: along the wall at 620 high east to the corner, a valve with a red handle, then down into the floor (the buried main to the beds)
        CropTube(m, new Vector3(pump.X + 170, 620, 130), new Vector3(700, 620, 130), 32, CropPvc, 6);
        CropTube(m, new[] { new Vector3(700, 620, 130), new Vector3(730, 600, 130), new Vector3(740, 560, 130), new Vector3(740, 0, 130) }, 32, 32, CropPvc, 6);
        foreach (var (vx, handle) in new[] { (560f, CropValveRed), (pump.X + 170 + 90, CropValveBlue) })
        {
            CropOrb(m, new Vector3(vx, 620 - 50, 130), 50, CropBrass, 5, 3);
            CropTube(m, new Vector3(vx, 670, 130), new Vector3(vx, 720, 130), 10, CropSteel, 4);
            CropSlab(m, new Vector3(vx + 60, 730, 130), new Vector3(150, 22, 36), handle);
        }

        CropMark(m, "main");
        // the filter canister by the tank, on the suction
        CropTurned(m, new Vector3(-20, 0, 650), new[] { (95f, 0f), (95f, 420f), (110f, 440f), (110f, 480f), (0f, 500f) }, 8, k => k >= 2 ? CropCharcoal : CropPvcGrey);

        CropMark(m, "canister");
        // the dosing board on the wall over the mixing tank's west: the board, four pumps (their heads, a tube looping down each to its jug on
        // the shelf), the jugs -- A blue, B red, pH down yellow, pH up white
        var board = new Vector3(-80 + 330, 1150, 40);
        CropBlock(m, board, new Vector3(640, 420, 30), 8, CropPvc);
        CropSlab(m, new Vector3(board.X, 830, 140), new Vector3(640, 30, 220), CropPlank);
        var jugs = new[] { CropCrateBlue, CropCrateRed, CropPepperYellow, CropPvc };
        for (var k = 0; k < 4; k++)
        {
            var x = board.X - 240 + k * 160;
            CropSlab(m, new Vector3(x, 1210, 90), new Vector3(110, 120, 70), CropSteelDark, CropSteel);
            CropLathe(m, new Vector3(x, 1210, 126), CropZ, CropX, CropY, new[] { (0f, 0f), (44f, 0f), (40f, 22f), (0f, 24f) }, 6, _ => CropAlu);
            CropGlow(m, k % 2 == 0 ? CropLampGreen : CropAmber, CropZ, new(x + 30, 1250, 126), new(x + 45, 1250, 126), new(x + 45, 1262, 126), new(x + 30, 1262, 126));
            var jug = new Vector3(x, 845, 150);
            CropSlab(m, jug + CropY * 80, new Vector3(110, 160, 110), jugs[k]);
            CropFace(m, jugs[k], new(0, 1, 1), jug + new Vector3(-55, 160, 55), jug + new Vector3(55, 160, 55), jug + new Vector3(55, 185, 25), jug + new Vector3(-55, 185, 25));
            CropFace(m, jugs[k], new(1, 1, 0), jug + new Vector3(55, 160, 55), jug + new Vector3(55, 160, -55), jug + new Vector3(25, 185, -55), jug + new Vector3(25, 185, 25));
            CropTurned(m, jug + CropY * 180, new[] { (30f, 0f), (30f, 40f), (0f, 40f) }, 6, CropBlack);
            CropTube(m, new[] { new Vector3(x - 20, 1160, 126), new Vector3(x - 30, 1060, 150), jug + CropY * 220 }, 6, 6, CropRubber, 3);
        }

        CropMark(m, "dosing");
        // the controller: a grey steel cabinet on the wall east of the board -- two readouts (EC and pH), the timer's dial, three lamps, a row
        // of switches; its conduit up the rock
        var ctl = new Vector3(600, 1180, 110);
        CropBlock(m, ctl, new Vector3(260, 560, 160), 16, CropSteel, null, CropSteel);
        var front = ctl.Z + 80 + 1;
        foreach (var (yy, colour) in new[] { (1370f, CropLampGreen), (1290f, CropLampRed) })
        {
            CropGlow(m, CropScreen, CropZ, new(ctl.X - 100, yy - 30, front), new(ctl.X + 20, yy - 30, front), new(ctl.X + 20, yy + 30, front), new(ctl.X - 100, yy + 30, front));
            for (var d = 0; d < 2; d++)
                CropGlow(m, colour, CropZ, new(ctl.X - 92 + d * 36, yy - 18, front + 1), new(ctl.X - 68 + d * 36, yy - 18, front + 1), new(ctl.X - 68 + d * 36, yy + 18, front + 1), new(ctl.X - 92 + d * 36, yy + 18, front + 1));
        }
        CropLathe(m, new Vector3(ctl.X + 70, 1330, front - 1), CropZ, CropX, CropY, new[] { (0f, 0f), (50f, 0f), (54f, 8f), (46f, 16f), (0f, 18f) }, 10, _ => CropPvc);
        CropGlow(m, CropBlack.Colour, CropZ, new(ctl.X + 68, 1325, front + 19), new(ctl.X + 108, 1345, front + 19), new(ctl.X + 106, 1350, front + 19), new(ctl.X + 66, 1332, front + 19));
        foreach (var (k, lamp) in new[] { (0, CropLampGreen), (1, CropAmber), (2, CropLampRed) })
            CropOrb(m, new Vector3(ctl.X - 80 + k * 60, 1200, front + 4), 16, new Finish(lamp, 0), 5, 2);
        CropGlow(m, CropCharcoal.Colour, CropZ, new(ctl.X - 120, 1010, front), new(ctl.X + 110, 1010, front), new(ctl.X + 110, 1100, front), new(ctl.X - 120, 1100, front));
        for (var k = 0; k < 3; k++)
            CropSlab(m, new Vector3(ctl.X - 70 + k * 70, 1055 + (k % 2 == 0 ? 15 : -15), front + 15), new Vector3(18, 34, 30), CropPvc);
        CropTube(m, new Vector3(ctl.X, 1460, 60), new Vector3(ctl.X, 2600, 60), 24, CropPvcGrey, 4);

        CropMark(m, "controller");
        // the extraction: the carbon filter hung on the rock (black, its mesh rings), the inline fan, the silver duct up into the rock
        var filter = new Vector3(-330, 1600, 220);
        CropLathe(m, filter - CropX * 260, CropX, CropY, CropZ, new[] { (0f, 0f), (150f, 0f), (160f, 20f), (160f, 190f), (146f, 205f), (160f, 220f), (160f, 400f), (90f, 440f), (90f, 480f) }, 10,
            k => k is 3 or 4 ? CropCharcoal : CropBlack);
        CropLathe(m, filter + CropX * 220, CropX, CropY, CropZ, new[] { (90f, 0f), (130f, 10f), (130f, 150f), (90f, 160f) }, 10, _ => CropSteel);
        CropMark(m, "filter+fan");
        var duct = new List<Vector3>();
        for (var k = 0; k <= 6; k++) duct.Add(filter + CropX * 380 + new Vector3(k * 26, k * 160, -k * 16));
        // (a flexible duct: its rings alternately fat and thin, each band its own light)
        for (var k = 0; k + 1 < duct.Count; k++) CropTube(m, new[] { duct[k], duct[k + 1] }, k % 2 == 0 ? 95 : 85, k % 2 == 0 ? 85 : 95, CropAlu, 8);
        return CropBody(m, header, name);
    }
}

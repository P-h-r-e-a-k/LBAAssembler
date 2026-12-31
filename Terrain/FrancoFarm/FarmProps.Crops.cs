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
    public const int CropRackLettuce = 80, CropRackHerbs = 81, CropRackGreens = 82, CropTomatoBed = 83, CropBeanBed = 84, CropCornBed = 85, CropZeelichBed = 86,
        CropLettuceBed = 87, CropRootBed = 88, CropSquashBed = 89, CropEbbTable = 90, CropSeedCart = 91, CropPottingBench = 92, CropHarvestCart = 93, CropWorkCorner = 94;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> CropBodies => new (int, string, Func<byte[], Body>)[]
    {
        (CropRackLettuce, "the grow room's lettuce rack: four tiers of NFT gutters under magenta LED bars", BuildCropRackLettuce),
        (CropRackHerbs, "the grow room's herb rack: chard, strawberries, basil and pea shoots under magenta LED bars", BuildCropRackHerbs),
        (CropRackGreens, "the grow floor's greens rack: pak choi, spinach, baby kale and microgreens under magenta LED bars", BuildCropRackGreens),
        (CropEbbTable, "the grow room's ebb-and-flow table: peppers and herbs in pots under LED bars", BuildCropEbbTable),
        (CropSeedCart, "the grow room's propagation cart: seedling trays, domes, LED tubes, misting line", BuildCropSeedCart),
        (CropPottingBench, "the grow room's potting bench and compost bin", BuildCropPottingBench),
        (CropHarvestCart, "the grow room's harvest cart of full crates and its platform scale", BuildCropHarvestCart),
        (CropWorkCorner, "the grow room's step ladder, circulation fan and hose reel", BuildCropWorkCorner),
    }.Concat(GrowPlantBodies).Concat(GrowBedBodies).Concat(GrowWaterBodies).Concat(GrowPipeBodies).Concat(GrowWorkBodies);

    // The boxes they stand in (at beta 0, the room's axes): the racks and the station their footprint, the beds their boards, the rest theirs
    private static short[]? CropBox(int generic) => generic switch
    {
        CropRackLettuce or CropRackHerbs => new short[] { -(short)(CropRackHalf + 60), 0, 0, (short)(CropRackHalf + 60), (short)CropRackTop, (short)CropRackDeep },
        CropRackGreens => new short[] { -(short)(CropGreensHalf + 60), 0, 0, (short)(CropGreensHalf + 60), (short)CropRackTop, (short)CropRackDeep },
        _ => GrowBedBox(generic) ?? CropWorkBox(generic) ?? GrowPlantBox(generic) ?? GrowWaterBox(generic) ?? GrowPipeBox(generic) ?? GrowWorkBox(generic),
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
        if (polygons > BodyMax) throw new InvalidDataException($"{name}: {polygons} polygons of the {BodyMax} a body may have ({marks})");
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
    // (the greens rack half as long, 2026-12-31: at full length its front and the first post of the stairwell's rail left Twinsen no way
    // through to the head of the stairs from the west)
    private const float CropRackHalf = 1200, CropGreensHalf = 600, CropRackDeep = 720, CropRackTop = 2300;
    private static readonly float[] CropTrayTops = { 270, 790, 1310, 1830 };
    private const float CropTray = 60, CropGutterFront = 500, CropGutterBack = 240;

    private static CarMesh CropRackFrame(string name, Action<CarMesh, int, float> tier, float half = CropRackHalf)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float D = CropRackDeep;
        var W = half;
        var full = half == CropRackHalf;
        // The back: a reflective sheet in four quilted bays between the rear posts and three battens -- each bay of each tier a raised panel
        // (drawn as it is: the lights' wash must read): its face magenta up under the next tray's lights and violet below, its top bevel
        // catching them pale, its east bevel blue-violet. (2026-12-11, the user: "A lot of the farm models look flat and need revisiting" --
        // it was two flat bands a tier, the rack's whole height and width.)
        float[] bays = full ? new[] { -W + 55, -600, 0, 600, W - 55 } : new[] { -W + 55, 0, W - 55 };
        for (var t = 0; t < CropTrayTops.Length; t++)
        {
            var y0 = CropTrayTops[t] + 70;
            var y1 = (t + 1 < CropTrayTops.Length ? CropTrayTops[t + 1] - CropTray : CropRackTop - 70) - 8;
            var ym = y0 + (y1 - y0) * 0.5f;
            const float b = 44, zb = 22, zf = 54;
            for (var k = 0; k + 1 < bays.Length; k++)
            {
                float x0 = bays[k] + 22, x1 = bays[k + 1] - 22;
                int P(float x, float y, float z) => m.P(0, new Vector3(x, y, z));
                int o0 = P(x0, y1, zb), o1 = P(x1, y1, zb), o2 = P(x1, y0, zb);
                int i0 = P(x0 + b, y1 - b, zf), i1 = P(x1 - b, y1 - b, zf), i2 = P(x1 - b, y0 + b, zf), i3 = P(x0 + b, y0 + b, zf), mL = P(x0 + b, ym, zf), mR = P(x1 - b, ym, zf);
                var to = new Vector3((x0 + x1) / 2, ym, 4000);
                m.In(new[] { o0, o1, i1, i0 }, CropLavender, to + CropY * 4000, unlit: true);
                m.In(new[] { i0, i1, mR, mL }, CropMagenta, to, unlit: true);
                m.In(new[] { mL, mR, i2, i3 }, CropViolet, to, unlit: true);
                m.In(new[] { i1, o1, o2, i2 }, CropBlueViolet, to + CropX * 4000, unlit: true);
            }
        }
        // (the battens between the bays, and the rear posts at its ends)
        foreach (var x in bays[1..^1])
            CropSlab(m, new Vector3(x, (CropTrayTops[0] + CropRackTop - 60) / 2, 44), new Vector3(40, CropRackTop - 60 - CropTrayTops[0], 44), CropAluDark, south: CropAlu);
        foreach (var x in new[] { -W + 30, W - 30 }) GrowPost(m, new Vector3(x, 0, 40), CropRackTop - 60, 60, CropAluDark, 12);
        CropMark(m, "back sheet");
        // the uprights: three at the front (a half rack's two), chamfered (a slot down each one's face), each on a foot plate
        var uprights = full ? new[] { -W + 30, 0f, W - 30 } : new[] { -W + 30, W - 30 };
        foreach (var x in uprights)
        {
            GrowPost(m, new Vector3(x, 0, D - 30), CropRackTop - 60, 60, CropAlu, 13);
            CropFace(m, CropAluDark, CropZ, new(x - 6, 60, D + 1), new(x + 6, 60, D + 1), new(x + 6, CropRackTop - 80, D + 1), new(x - 6, CropRackTop - 80, D + 1));
            CropSlab(m, new Vector3(x, 12, D - 30), new Vector3(130, 24, 130), CropAluDark, CropAlu);
        }
        // (the east end's braces, front to back between the tiers: the rack is a frame, not a face)
        for (var t = 0; t + 1 < CropTrayTops.Length; t++)
        {
            float ya = CropTrayTops[t] + 10, yb = CropTrayTops[t + 1] - CropTray - 10;
            var (za, zb2) = t % 2 == 0 ? (70f, D - 60) : (D - 60, 70f);
            CropTube(m, new Vector3(W - 2, ya, za), new Vector3(W - 2, yb, zb2), 11, CropAluDark, 3);
        }
        CropMark(m, "uprights");
        // the trays, their gutters (white PVC: the top, the south side, a chamfer between), the tier's plants, the LED bar over each tier
        for (var t = 0; t < CropTrayTops.Length; t++)
        {
            var y = CropTrayTops[t];
            // (the tray a pan: its floor dark, its bevelled lip round it catching the light)
            CropBlock(m, new Vector3(0, y - CropTray / 2, D / 2 + 10), new Vector3(2 * W - 70, CropTray, D - 60), 18, CropAlu, CropAluDark);
            foreach (var gz in new[] { CropGutterBack, CropGutterFront })
            {
                float gx0 = -W + 60, gx1 = W - 60, g0 = gz - 60, g1 = gz + 60;
                CropFace(m, CropPvcGrey, CropY, new(gx0, y + 80, g0), new(gx1, y + 80, g0), new(gx1, y + 80, g1 - 16), new(gx0, y + 80, g1 - 16));
                CropFace(m, CropPvc, new(0, 1, 1), new(gx0, y + 80, g1 - 16), new(gx1, y + 80, g1 - 16), new(gx1, y + 64, g1), new(gx0, y + 64, g1));
                CropFace(m, CropPvc, CropZ, new(gx0, y, g1), new(gx1, y, g1), new(gx1, y + 64, g1), new(gx0, y + 64, g1));
                // (its east end's cap)
                CropFace(m, CropPvcGrey, CropX, new(gx1, y, g0), new(gx1, y + 80, g0), new(gx1, y + 80, g1 - 16), new(gx1, y + 64, g1));
                CropFace(m, CropPvcGrey, CropX, new(gx1, y, g0), new(gx1, y + 64, g1), new(gx1, y, g1));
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
        // the top frame: chamfered rails along the front and the back, across at each end and the middle
        GrowAlongX(m, -W, W, CropRackTop - 30, D - 30, 60, 60, CropAlu, 13);
        GrowAlongX(m, -W, W, CropRackTop - 30, 40, 60, 60, CropAluDark, 13);
        foreach (var x in uprights) GrowAlongZ(m, 70, D - 60, CropRackTop - 30, x, 56, 56, CropAlu, 11);
        // the feed riser up the east end, a spur into each tier's front gutter; the return down the west end
        CropTube(m, new Vector3(W + 50, 0, D - 120), new Vector3(W + 50, CropTrayTops[^1] + 120, D - 120), 30, CropPvc, 6);
        CropCap(m, new Vector3(W + 50, CropTrayTops[^1] + 120, D - 120), CropY, 30, CropPvc, 6);
        foreach (var y in CropTrayTops)
            CropTube(m, new Vector3(W + 50, y + 100, D - 120), new Vector3(W - 70, y + 70, CropGutterFront), 9, CropRubber, 3);
        CropTube(m, new Vector3(-W - 50, 0, D - 160), new Vector3(-W - 50, CropTrayTops[^1] + 40, D - 160), 36, CropPvcGrey, 6);
        foreach (var y in new[] { CropTrayTops[0], CropTrayTops[2] }) CropTube(m, new Vector3(-W + 60, y + 30, CropGutterFront), new Vector3(-W - 50, y - 10, D - 160), 18, CropPvcGrey, 4);
        CropMark(m, "plumbing");
        // the timer box on the east front upright: its lit face, a green lamp
        CropBlock(m, new Vector3(W + 25, 1150, D + 10), new Vector3(150, 220, 70), 16, CropSteel, CropSteelDark);
        CropTube(m, new Vector3(W + 40, 1040, D + 10), new Vector3(W + 40, 0, D + 10), 10, CropRubber, 3);
        CropGlow(m, CropLampGreen, CropZ, new(W - 20, 1200, D + 46), new(W + 10, 1200, D + 46), new(W + 10, 1225, D + 46), new(W - 20, 1225, D + 46));
        CropGlow(m, CropScreen, CropZ, new(W - 30, 1080, D + 46), new(W + 70, 1080, D + 46), new(W + 70, 1160, D + 46), new(W - 30, 1160, D + 46));
        CropMark(m, "timer");
        return m;
    }

    // plants along a tier's two gutters: `back` in the back one, `front` in the front one, staggered, each made by `plant(at, index)`
    private static void CropAlongGutters(float y, int back, int front, Action<Vector3, int> plant, float half = CropRackHalf)
    {
        var span = 2 * half - 300;
        var i = 0;
        for (var k = 0; k < back; k++) plant(new Vector3(-half + 150 + span * (k + 0.5f) / back, y, CropGutterBack), i++);
        for (var k = 0; k < front; k++) plant(new Vector3(-half + 150 + span * (k + 0.5f) / front, y, CropGutterFront), i++);
    }

    // A tier's heads as a canopy over both gutters (CropCanopy): `perRow` heads along the front gutter, as many staggered along the back,
    // each a bump `high` tall and `r` round, a little varied
    private static void CropHeads(CarMesh m, float y, int perRow, float high, float r, Func<int, int, int> colour, int seed, float light = 0.9f, float half = CropRackHalf)
    {
        var span = 2 * half - 300;
        var step = span / perRow;
        var heads = new List<(float X, float Z, float H)>();
        for (var k = 0; k < perRow; k++)
        {
            heads.Add((-half + 150 + step * (k + 0.5f), CropGutterFront, high * (0.85f + 0.3f * CropRand(seed, k))));
            heads.Add((-half + 150 + step * k + (k == 0 ? step * 0.2f : 0), CropGutterBack, high * (0.8f + 0.3f * CropRand(seed, k + 20))));
        }
        CropCanopy(m, -half + 70, half - 70, CropGutterBack - 110, CropGutterFront + 70, y, 2 * perRow + 2, 4,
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
    private static void CropMicrogreens(CarMesh m, float y, int seed, bool peas = false, float half = CropRackHalf)
    {
        // (three to a rack; two shorter ones to a half rack)
        var (trays, wide, pitch) = half == CropRackHalf ? (3, 680, 740) : (2, 460, 510);
        for (var k = 0; k < trays; k++)
        {
            var x0 = -half + 120 + k * pitch;
            var x1 = x0 + wide;
            var zc = (CropGutterBack + CropGutterFront) / 2 + 20;
            CropBlock(m, new Vector3((x0 + x1) / 2, y + 10, zc), new Vector3(x1 - x0, 60, 440), 14, CropCharcoal, CropBlack);
            var z0 = zc - 210;
            // (the carpet a lumpy sheet, its points shared: each tuft its own slope and shade)
            var kk = k;
            CropCanopy(m, x0 + 18, x1 - 18, z0 + 14, z0 + 406, y + 44, 5, 3,
                (x, z) => 14 + 34 * CropRand(seed + kk * 13 + (int)x, (int)z),
                (i, j) => (CropRand(seed + kk, i * 5 + j) * 10) switch { < 2 => 8 * 16 + 4, < 5 => 8 * 16 + 5, < 7 => 8 * 16 + 6, < 8.5f => 7 * 16 + 6, _ => 13 * 16 + 6 });
            for (var s = 0; s < 3; s++)
            {
                var x = x0 + 90 + s * ((wide - 280) / 2) + CropRand(seed + k, s + 40) * 40;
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
    // 82: greens -- pak choi on the bottom tier (upright spoons of leaves on white stems), spinach over it (dark, glossy), baby kale on the
    // third (blue-green frills), microgreens on top
    private static Body BuildCropRackGreens(byte[] header)
    {
        const string name = "the greens rack";
        var m = CropRackFrame(name, (m, t, y) =>
        {
            switch (t)
            {
                case 0:
                    CropHeads(m, y, 3, 200, 170, CropLeafTiles(880, 8 * 16 + 4, 13 * 16 + 5), 880, half: CropGreensHalf);
                    CropAlongGutters(y, 0, 3, (p, i) =>
                    {
                        var heart = CropPoint(m, p + CropY * 20, 1f);
                        foreach (var a in new[] { 0.4f + i * 0.3f, 1.9f + i * 0.2f })
                            CropBigLeaf(m, p + CropY * 20, new Vector3(MathF.Cos(a) * 0.4f, 1, MathF.Sin(a) * 0.4f), 300, 170, 30, 50, a > 2 ? new Finish(8 * 16 + 5, 1f) : new Finish(8 * 16 + 3, 1f), heart, new Finish(3 * 16 + 6, 0.9f));
                    }, CropGreensHalf);
                    break;
                case 1:
                    CropHeads(m, y, 4, 120, 190, CropLeafTiles(885, 8 * 16 + 2, 13 * 16 + 4), 885, half: CropGreensHalf);
                    CropAlongGutters(y, 0, 4, (p, i) => CropFrill(m, p + new Vector3(0, 60, 40), 170, 3, 0.1f, 2.4f, new Finish(8 * 16 + 2, 1f), 885 + i, new Finish(13 * 16 + 3, 1f)), CropGreensHalf);
                    break;
                case 2:
                    CropHeads(m, y, 3, 170, 180, CropLeafTiles(890, 9 * 16 + 3, 13 * 16 + 5), 890, half: CropGreensHalf);
                    CropAlongGutters(y, 0, 3, (p, i) => CropFrill(m, p + new Vector3(0, 80, 40), 190, 3, 0.2f, 2.3f, new Finish(9 * 16 + 3, 1f), 890 + i, new Finish(9 * 16 + 5, 1f)), CropGreensHalf);
                    break;
                default: CropMicrogreens(m, y, 895, half: CropGreensHalf); break;
            }
        }, CropGreensHalf);
        return CropBody(m, header, name);
    }
}

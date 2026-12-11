using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The grow floor's beds' crops (83-89, 104-108): the beds themselves are the floor's own -- brick-sided cells of soil, two wide and nine long
// (the tall crops, a brick high) or eight long (the low ones, two bricks high, waist high: FarmRoom.Grow.cs) -- and each body is what grows
// in one, its origin the bed's middle on its soil, placed at beta 0. The tall crops stand under sodium lamps hung from a rail on two posts
// at the bed's ends: tomatoes on strings, runner beans up their canes, corn, cucumbers up a net, sweet peppers on stakes; the Zeelich pods
// and the low beds under LED bars. Every plant is lumps and leaves at angles of their own (FarmProps.Grow.Kit.cs): a vine three lumps up
// its stem, a head a lump with its outer leaves round it, a fruit two cones on a ring -- each lit from its top to its shaded east side.
internal static partial class FarmProps
{
    public const int GrowCucumberBed = 104, GrowPepperBed = 105, GrowStrawberryBed = 106, GrowBrassicaBed = 107, GrowHerbBed = 108;

    // a bed's soil: half its width, half its length (tall, low); the lamps' rails' heights over it
    private const float GrowBedX = 512, GrowTallZ = 2304, GrowLowZ = 2048, GrowSodiumY = 2350, GrowLedY = 1250;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GrowBedBodies => new (int, string, Func<byte[], Body>)[]
    {
        (CropTomatoBed, "the grow floor's tomato bed: vines up their strings under two sodium lamps", BuildGrowTomatoBed),
        (CropBeanBed, "the grow floor's runner bean bed: an A-frame of canes, the beans' flowers and pods, two sodium lamps", BuildGrowBeanBed),
        (CropCornBed, "the grow floor's corn bed: stalks, cobs and tassels under two sodium lamps", BuildGrowCornBed),
        (CropZeelichBed, "the grow floor's Zeelich bed: pod plants with their glowing pods and spiral fruit under LED bars", BuildGrowZeelichBed),
        (GrowCucumberBed, "the grow floor's cucumber bed: vines up a net, cucumbers hanging, two sodium lamps", BuildGrowCucumberBed),
        (GrowPepperBed, "the grow floor's pepper bed: bushes on stakes, red, yellow and green peppers, two sodium lamps", BuildGrowPepperBed),
        (CropLettuceBed, "the grow floor's salad bed: butterheads, oak leaf, lollo rosso and romaine under LED bars", BuildGrowSaladBed),
        (CropRootBed, "the grow floor's root bed: carrots, beetroot and leeks under LED bars", BuildGrowRootBed),
        (CropSquashBed, "the grow floor's squash bed: big leaves, pumpkins and butternuts spilling over its sides, two sodium lamps", BuildGrowSquashBed),
        (GrowStrawberryBed, "the grow floor's strawberry bed: plants and runners of berries over its sides under LED bars", BuildGrowStrawberryBed),
        (GrowBrassicaBed, "the grow floor's brassica bed: cabbages, kale, cauliflowers and broccoli under LED bars", BuildGrowBrassicaBed),
        (GrowHerbBed, "the grow floor's herb bed: rosemary, thyme, sage, chives, parsley and basil, their labels, under LED bars", BuildGrowHerbBed),
    };

    // (the tomatoes', the corn's and the squash's out to their leaves over the aisles -- zvcheck had him 176 to 323 into them; the aisles
    // between the beds stay 696 wide at the least)
    private static short[]? GrowBedBox(int generic) => generic switch
    {
        CropTomatoBed => new short[] { -560, 0, -(short)GrowTallZ, 690, 2200, (short)GrowTallZ },
        CropCornBed => new short[] { -840, 0, -(short)GrowTallZ, 826, 2200, (short)GrowTallZ },
        CropSquashBed => new short[] { -770, 0, -(short)GrowLowZ, 760, 1300, (short)GrowLowZ },
        CropBeanBed or GrowCucumberBed => new short[] { -(short)GrowBedX, 0, -(short)GrowTallZ, (short)GrowBedX, 2200, (short)GrowTallZ },
        CropZeelichBed or GrowPepperBed => new short[] { -(short)GrowBedX, 0, -(short)GrowTallZ, (short)GrowBedX, 1600, (short)GrowTallZ },
        CropLettuceBed or CropRootBed or GrowStrawberryBed or GrowBrassicaBed or GrowHerbBed
            => new short[] { -(short)GrowBedX, 0, -(short)GrowLowZ, (short)GrowBedX, 1300, (short)GrowLowZ },
        _ => null,
    };

    // ---- the crops' finishes: stems, canes, strings
    private static readonly Finish GrowStemGreen = new(7 * 16 + 3, 1f), GrowCane = new(6 * 16 + 4, 1f), GrowTwine = new(6 * 16 + 5, 0.9f),
        GrowBlueStem = new(9 * 16 + 2, 1f), GrowStake = new(1 * 16 + 4, 1f);
    // the greens' bases (lumps: a step up and down round them) and what the lamps make of a leaf's top
    private const int GrowGreen = 8 * 16 + 2, GrowGreenBright = 8 * 16 + 4, GrowGreenBlue = 9 * 16 + 2, GrowSodiumTop = 7 * 16 + 2, GrowLedTop = 13 * 16 + 1;

    // ---- the plants' kit

    // a lump of leaves: six round, three rings (GrowBlob), its greens round `base`, now and then a top lit by the lamps (`lit`)
    private static void GrowLump(CarMesh m, Vector3 c, float r, int seed, int @base, int lit = -1, float tall = 1f, float litShare = 0.15f)
        => GrowBlob(m, c, r, seed, GrowGreens(seed, @base, lit, litShare), tall, 1f, 6, 3, 0.22f);
    // a small fruit (a tomato, a berry, a bud): two cones on a ring of `n`
    private static void GrowFruit(CarMesh m, Vector3 c, float r, int colour, float tall = 1f, int n = 4)
        => GrowBlob(m, c, r, 0, _ => colour, tall, 1f, n, 2, 0);
    // a longer fruit (a pepper, a cucumber, a cob, a pod): three rings of four, upright or hanging (`tall` its length over its width)
    private static void GrowLongFruit(CarMesh m, Vector3 c, float r, float tall, int colour, int seed = 0)
        => GrowBlob(m, c, r, seed, i => colour + (i % 3 == 0 ? 1 : 0), tall, 1f, 4, 3, 0.08f);
    // a point a fraction `t` along a path
    private static Vector3 GrowAlong(Vector3[] path, float t)
    {
        var s = Math.Clamp(t, 0, 1) * (path.Length - 1);
        var i = Math.Min((int)s, path.Length - 2);
        return Vector3.Lerp(path[i], path[i + 1], s - i);
    }
    // the plants' places in a bed: `perRow` down each row at xs, the rows staggered, `margin` clear at each end
    private static IEnumerable<(Vector3 At, int I)> GrowRows(float L, int perRow, float[] xs, float margin = 300)
    {
        var i = 0;
        var step = (2 * L - 2 * margin) / perRow;
        for (var r = 0; r < xs.Length; r++)
            for (var k = 0; k < perRow; k++)
                yield return (new Vector3(xs[r], 0, -L + margin + step * (k + (r % 2 == 0 ? 0.3f : 0.75f))), i++);
    }
    // a flower: three petals round a heart, facing up and out to the camera (`colour` lit)
    private static void GrowFlower(CarMesh m, Vector3 c, float r, int colour, int seed)
    {
        m.Light = 1f;
        var heart = m.P(0, c);
        var turn = CropRand(seed, 5) * MathF.Tau;
        var ring = Enumerable.Range(0, 3).Select(k => m.P(0, c + new Vector3(MathF.Cos(turn + k * 2.1f) * r, r * 0.35f, MathF.Sin(turn + k * 2.1f) * r))).ToArray();
        CropSheet(m, colour, heart, ring[0], ring[1]);
        CropSheet(m, colour, heart, ring[1], ring[2]);
    }

    // ---- the lights over a bed

    // A sodium lamp (cheap): its hanger, the hood (a top, four sloping sides, each its own corners), the bulb glowing under its rim
    private static void GrowSodium(CarMesh m, Vector3 hook, float drop, float len = 480, float wide = 320)
    {
        var top = hook - CropY * drop;
        CropTube(m, hook, top, 8, 8, GrowSteelDark, 3);
        float a = len * 0.34f, b = wide * 0.28f, A = len / 2, B = wide / 2;
        const float d = 120;
        Vector3 T(float x, float z) => top + new Vector3(x, 0, z);
        Vector3 R(float x, float z) => top + new Vector3(x, -d, z);
        HotelKit.Face(m, GrowGalv, CropY, T(-b, -a), T(b, -a), T(b, a), T(-b, a));
        HotelKit.Face(m, GrowGalv, Vector3.Normalize(new Vector3(0, A - a, d)), T(-b, a), T(b, a), R(B, A), R(-B, A));
        HotelKit.Face(m, GrowSteelDark, Vector3.Normalize(new Vector3(d, B - b, 0)), T(b, -a), T(b, a), R(B, A), R(B, -A));
        HotelKit.Face(m, GrowGalv, Vector3.Normalize(new Vector3(0, A - a, -d)), T(b, -a), T(-b, -a), R(-B, -A), R(B, -A));
        HotelKit.Face(m, GrowGalv, Vector3.Normalize(new Vector3(-d, B - b, 0)), T(-b, a), T(-b, -a), R(-B, -A), R(-B, A));
        // the glass under the rim, lit from the bulb inside: its south side yellow to an orange foot, its east side amber
        const float g = 60;
        Vector3 G(float x, float z, float y) => top + new Vector3(x * 0.96f, -d - y, z * 0.96f);
        CropGlow(m, GrowGlowYellow, CropZ, G(-B, A, 0), G(B, A, 0), G(B, A, g * 0.55f), G(-B, A, g * 0.55f));
        CropGlow(m, GrowGlowOrange + 1, CropZ, G(-B, A, g * 0.55f), G(B, A, g * 0.55f), G(B, A, g), G(-B, A, g));
        CropGlow(m, GrowGlowAmber, CropX, G(B, -A, 0), G(B, A, 0), G(B, A, g), G(B, -A, g));
    }

    // The tall beds' lamp rail: a post at each end of the bed (on its middle line), the rail along the top, the lamps hung from it at `lamps`;
    // the ballast box on the south post with its lamp
    private static void GrowSodiumRail(CarMesh m, float L, float[] lamps, float y = GrowSodiumY)
    {
        foreach (var z in new[] { -L + 90, L - 90 }) GrowPost(m, new Vector3(0, 0, z), y + 50, 70, GrowGalv);
        GrowAlongZ(m, -L + 40, L - 40, y, 0, 64, 90, GrowGalv);
        foreach (var z in lamps) GrowSodium(m, new Vector3(0, y - 45, z), 130);
        GrowBox(m, new Vector3(0, 1250, L - 30), new Vector3(170, 240, 90), 0, GrowSteelDark);
        CropGlow(m, GrowGlowGreen, CropZ, new(-50, 1300, L + 16), new(-20, 1300, L + 16), new(-20, 1325, L + 16), new(-50, 1325, L + 16));
        CropGlow(m, GrowGlowAmber, CropZ, new(0, 1300, L + 16), new(30, 1300, L + 16), new(30, 1325, L + 16), new(0, 1325, L + 16));
    }
    // the strings' wires: a cross arm on each post at `wire`, a wire along each row (xs) between them
    private static void GrowWires(CarMesh m, float L, float wire, float[] xs)
    {
        foreach (var z in new[] { -L + 90, L - 90 }) GrowAlongX(m, xs.Min() - 60, xs.Max() + 60, wire, z, 44, 44, GrowGalv);
        foreach (var x in xs) CropTube(m, new Vector3(x, wire, -L + 90), new Vector3(x, wire, L - 90), 7, 7, GrowSteelDark, 3);
    }

    // The low beds' (and the Zeelich bed's) LED rail: a post at each end, the spine along the top, arms across, an LED bar along each side
    private static void GrowLedRail(CarMesh m, float L, float y = GrowLedY, float bars = 250)
    {
        foreach (var z in new[] { -L + 80, L - 80 }) GrowPost(m, new Vector3(0, 0, z), y + 70, 60, GrowGalv);
        GrowAlongZ(m, -L + 40, L - 40, y + 40, 0, 56, 56, GrowGalv);
        foreach (var z in new[] { -L + 220, 0f, L - 220 }) GrowAlongX(m, -bars - 50, bars + 50, y + 20, z, 40, 36, GrowGalv);
        foreach (var x in new[] { -bars, bars }) CropLedBarZ(m, -L + 160, L - 160, y - 50, x, 80, 50);
        GrowBox(m, new Vector3(0, 780, L - 30), new Vector3(140, 190, 70), 0, GrowSteelDark);
        CropGlow(m, GrowGlowGreen, CropZ, new(-40, 830, L + 6), new(-12, 830, L + 6), new(-12, 852, L + 6), new(-40, 852, L + 6));
    }

    // =====================================================================================================================================
    // The tall beds

    // A tomato vine: its stem zigzagging up to its string (up to the wire), three lumps of leaves up it (the lowest the biggest), a leaf out
    // on the lit side, two trusses on the camera's side -- the lower ripe red, the upper turning
    private static void GrowTomatoVine(CarMesh m, Vector3 foot, float h, int seed, float wire)
    {
        float R(int s) => CropRand(seed, s) - 0.5f;
        var path = new[] { foot, foot + new Vector3(R(1) * 90, h * 0.35f, R(2) * 90), foot + new Vector3(R(3) * 100, h * 0.68f, R(4) * 100), foot + new Vector3(R(5) * 60, h, R(6) * 60) };
        CropTube(m, path, 26, 14, GrowStemGreen, 3);
        CropTube(m, path[^1], new Vector3(foot.X, wire, foot.Z), 5, 5, GrowTwine, 3);
        var lumps = new[] { (T: 0.3f, R: 250f), (T: 0.6f, R: 230f), (T: 0.88f, R: 190f) };
        for (var k = 0; k < lumps.Length; k++)
            GrowLump(m, GrowAlong(path, lumps[k].T) + new Vector3(R(10 + k) * 140, 0, R(20 + k) * 140), lumps[k].R, seed * 7 + k, GrowGreen, GrowSodiumTop, 1.15f);
        var la = 0.2f + R(40) * 1.2f;
        CropLeaf(m, GrowAlong(path, 0.45f) + new Vector3(120, 0, 120), new Vector3(MathF.Cos(la), 0.25f, MathF.Sin(la)), 300, 170, 30, 90, GrowLeaf);
        int red = 4 * 16 + 4, orange = 5 * 16 + 5, green = 8 * 16 + 4;
        foreach (var (t, ripe) in new[] { (0.36f, true), (0.66f, false) })
        {
            var c = GrowAlong(path, t) + Vector3.Normalize(new Vector3(1, 0, 0.9f + R(30 + (ripe ? 1 : 2)))) * 220 - CropY * 40;
            GrowFruit(m, c, 62, ripe ? red : orange);
            GrowFruit(m, c + new Vector3(-55, -70, 45), 56, ripe ? red : green);
            GrowFruit(m, c + new Vector3(50, -105, -15), 52, ripe ? orange : green);
        }
    }

    // 83: tomatoes -- two rows of vines up their strings to the wires, the rail's two sodium lamps over them
    private static Body BuildGrowTomatoBed(byte[] header)
    {
        const string name = "the tomato bed";
        var m = GrowMesh(name);
        const float L = GrowTallZ, wire = 2000;
        var rows = new[] { -250f, 250f };
        GrowWires(m, L, wire, rows);
        CropMark(m, "wires");
        foreach (var (p, i) in GrowRows(L, 5, rows))
            GrowTomatoVine(m, p, 1550 + CropRand(830, i) * 250, 830 + i, wire);
        CropMark(m, "vines");
        GrowSodiumRail(m, L, new[] { -1150f, 1150f });
        CropMark(m, "lamps");
        return GrowDone(m, header, name);
    }

    // 84: runner beans -- an A-frame of canes (pairs leaning in to a ridge cane), the beans climbing each cane in lumps, their scarlet flowers,
    // their pods hanging; the rail's two lamps over them
    private static Body BuildGrowBeanBed(byte[] header)
    {
        const string name = "the runner bean bed";
        var m = GrowMesh(name);
        const float L = GrowTallZ, ridge = 2080;
        const int pairs = 6;
        CropTube(m, new Vector3(0, ridge, -L + 260), new Vector3(0, ridge, L - 260), 15, 15, GrowCane, 3);
        for (var k = 0; k < pairs; k++)
        {
            var z = -L + 380 + k * (2 * L - 760) / (pairs - 1);
            foreach (var s in new[] { -1f, 1f })
            {
                var seed = 840 + k * 2 + (s > 0 ? 1 : 0);
                float R(int t) => CropRand(seed, t) - 0.5f;
                Vector3 foot = new(s * 380, 0, z + R(1) * 80), top = new(-s * 70, ridge + 120, z + R(2) * 60);
                CropTube(m, foot, top, 15, 15, GrowCane, 3);
                var cane = new[] { foot, top };
                var lumps = new[] { (T: 0.22f, R: 215f), (T: 0.5f, R: 200f), (T: 0.78f, R: 175f) };
                for (var j = 0; j < lumps.Length; j++)
                    GrowLump(m, GrowAlong(cane, lumps[j].T) + new Vector3(s * 40 + R(10 + j) * 80, 0, R(20 + j) * 120), lumps[j].R, seed * 5 + j, GrowGreen, GrowSodiumTop, 1.2f);
                // the flowers on the camera's side, the pods hanging under the lumps
                foreach (var t in new[] { 0.36f + R(30) * 0.1f, 0.66f + R(31) * 0.1f })
                    GrowFlower(m, GrowAlong(cane, t) + new Vector3(150, 40, 110), 55, 4 * 16 + 5, seed + (int)(t * 100));
                foreach (var t in new[] { 0.3f, 0.6f })
                {
                    var at = GrowAlong(cane, t) + new Vector3(120 + R(40) * 60, -110, 130);
                    CropTube(m, new[] { at, at + new Vector3(10, -170, 15), at + new Vector3(30, -330, 10) }, 15, 8, new Finish(8 * 16 + 3, 1f), 3);
                }
            }
        }
        CropMark(m, "beans");
        GrowSodiumRail(m, L, new[] { -1150f, 1150f }, 2450);
        CropMark(m, "lamps");
        return GrowDone(m, header, name);
    }

    // 85: corn -- two rows of stalks, each its long blades arching out at angles of their own, a cob in its husk with its silk, the tassel on top
    private static Body BuildGrowCornBed(byte[] header)
    {
        const string name = "the corn bed";
        var m = GrowMesh(name);
        const float L = GrowTallZ;
        foreach (var (p, i) in GrowRows(L, 6, new[] { -260f, 260f }))
        {
            var seed = 850 + i;
            float R(int t) => CropRand(seed, t) - 0.5f;
            var h = 1950 + R(1) * 300;
            var path = new[] { p, p + new Vector3(R(2) * 60, h * 0.5f, R(3) * 60), p + new Vector3(R(4) * 90, h, R(5) * 90) };
            CropTube(m, path, 34, 16, GrowStemGreen, 4);
            for (var k = 0; k < 4; k++)
            {
                var a = seed * 1.7f + k * 2.4f;
                var b = GrowAlong(path, 0.22f + k * 0.18f);
                CropBlade(m, b, new Vector3(MathF.Cos(a), 0.6f, MathF.Sin(a)), 680 - k * 60, 120, 300, k % 2 == 0 ? GrowLeaf : GrowLeafLight, 2, 0.5f);
            }
            // the cob on the camera's side, its husk and silk
            var cob = GrowAlong(path, 0.5f) + new Vector3(70, 0, 60);
            GrowLongFruit(m, cob, 58, 2.6f, i % 3 == 0 ? 6 * 16 + 4 : 8 * 16 + 4, seed);
            CropLeaf(m, cob + CropY * 140, new Vector3(0.3f, 1, 0.4f), 120, 50, 0, 40, new Finish(5 * 16 + 3, 1f));
            // the tassel
            var top = path[^1];
            for (var k = 0; k < 3; k++)
            {
                var a = seed + k * 2.1f;
                CropBlade(m, top, new Vector3(MathF.Cos(a) * 0.5f, 1, MathF.Sin(a) * 0.5f), 300, 36, 120, GrowStraw, 1, 0.2f);
            }
        }
        CropMark(m, "corn");
        GrowSodiumRail(m, L, new[] { -1150f, 1150f }, 2550);
        CropMark(m, "lamps");
        return GrowDone(m, header, name);
    }

    // 86: the Zeelich crops -- pod plants (a fleshy blue stem, a crown of broad blue-green leaves, blue pods hanging under it, their tips
    // glowing) and between them the low spiral-fruit plants (violet corkscrews on their stalks); LED bars over them
    private static Body BuildGrowZeelichBed(byte[] header)
    {
        const string name = "the Zeelich bed";
        var m = GrowMesh(name);
        const float L = GrowTallZ;
        var podLeaf = new Finish(9 * 16 + 3, 1f);
        var podLeafLit = new Finish(13 * 16 + 4, 1f);
        foreach (var (p, i) in GrowRows(L, 4, new[] { -240f, 240f }, 420))
        {
            var seed = 860 + i;
            float R(int t) => CropRand(seed, t) - 0.5f;
            var h = 1150 + R(1) * 200;
            var top = p + new Vector3(R(2) * 120, h, R(3) * 120);
            CropTube(m, new[] { p, p + new Vector3(R(4) * 80, h * 0.5f, R(5) * 80), top }, 48, 30, GrowBlueStem, 4);
            var heart = CropPoint(m, top, 1f);
            for (var k = 0; k < 4; k++)
            {
                var a = seed * 0.9f + k * MathF.Tau / 4;
                CropBigLeaf(m, top, new Vector3(MathF.Cos(a), 0.15f, MathF.Sin(a)), 430, 280, 50, 170, k == 1 ? podLeafLit : podLeaf, heart, new Finish(12 * 16 + 4, 1f));
            }
            // the pods under the crown on the camera's side, their tips glowing
            for (var k = 0; k < 3; k++)
            {
                var a = 0.1f + k * 0.75f + R(10 + k) * 0.3f;
                var c = top + new Vector3(MathF.Cos(a) * 190, -260 - k * 40, MathF.Sin(a) * 190);
                CropTube(m, top + new Vector3(MathF.Cos(a) * 120, -60, MathF.Sin(a) * 120), c + CropY * 120, 10, 10, GrowBlueStem, 3);
                GrowLongFruit(m, c, 62, 2.1f, 12 * 16 + 3, seed + k);
                GrowFruit(m, c - CropY * 150, 30, GrowGlowCyan);
            }
        }
        CropMark(m, "pod plants");
        // the spiral fruit plants between them down the middle
        for (var k = 0; k < 4; k++)
        {
            var seed = 870 + k;
            var foot = new Vector3(0, 0, -L + 900 + k * (2 * L - 1800) / 3);
            CropTube(m, foot, foot + new Vector3(0, 420, 0), 20, 14, GrowStemGreen, 3);
            CropSpiral(m, foot + new Vector3(0, 400, 0), new Vector3(0.3f, 1, 0.3f), 520, 70, 2.5f, 34, new Finish(13 * 16 + 3, 1f), 8, k);
            CropLeaf(m, foot + CropY * 160, new Vector3(1, 0.4f, 0.6f), 260, 140, 30, 60, GrowLeafBlue);
            CropLeaf(m, foot + CropY * 240, new Vector3(-0.4f, 0.5f, 1), 240, 130, 30, 60, podLeafLit);
        }
        CropMark(m, "spirals");
        GrowLedRail(m, L, 1650, 260);
        CropMark(m, "LEDs");
        return GrowDone(m, header, name);
    }

    // 104: cucumbers -- a net along the bed's middle (its top bar on the rail's posts, wires along, strings up), the vines climbing both sides
    // of it, their big leaves, yellow flowers, the cucumbers hanging; two sodium lamps
    private static Body BuildGrowCucumberBed(byte[] header)
    {
        const string name = "the cucumber bed";
        var m = GrowMesh(name);
        const float L = GrowTallZ, net = 1900;
        GrowAlongZ(m, -L + 90, L - 90, net, 0, 50, 50, GrowGalv);
        foreach (var y in new[] { 500f, 950f, 1400f }) CropTube(m, new Vector3(20, y, -L + 90), new Vector3(20, y, L - 90), 6, 6, GrowTwine, 3);
        for (var k = 0; k < 8; k++)
        {
            var z = -L + 400 + k * (2 * L - 800) / 7;
            CropTube(m, new Vector3(20, 60, z), new Vector3(20, net - 20, z), 5, 5, GrowTwine, 3);
        }
        CropMark(m, "net");
        for (var i = 0; i < 8; i++)
        {
            var seed = 880 + i;
            float R(int t) => CropRand(seed, t) - 0.5f;
            var side = i % 2 == 0 ? 1f : -1f;
            var foot = new Vector3(side * 160, 0, -L + 450 + i * (2 * L - 900) / 7);
            var path = new[] { foot, foot + new Vector3(-side * 80, 500, R(1) * 160), foot + new Vector3(-side * 110, 1000, R(2) * 200), foot + new Vector3(-side * 120, 1500, R(3) * 200), foot + new Vector3(-side * 100, 1850, R(4) * 160) };
            CropTube(m, path, 20, 12, GrowStemGreen, 3);
            for (var k = 0; k < 5; k++)
            {
                var b = GrowAlong(path, 0.15f + k * 0.19f);
                var a = (k % 2 == 0 ? 0.3f : 1.3f) + R(10 + k) * 0.8f + (side < 0 ? MathF.PI * 0.5f : 0);
                CropBigLeaf(m, b, new Vector3(MathF.Cos(a), 0.3f, MathF.Sin(a)), 330, 300, 40, 120, k % 3 == 1 ? GrowLeafSodium : GrowLeaf, -1, GrowLeafDeep);
            }
            foreach (var t in new[] { 0.35f, 0.62f })
            {
                var c = GrowAlong(path, t) + new Vector3(160, -150, 130);
                GrowLongFruit(m, c, 44, 3.3f, 8 * 16 + 2, seed);
                GrowFlower(m, GrowAlong(path, t + 0.12f) + new Vector3(180, 0, 150), 50, 6 * 16 + 5, seed + 3);
            }
        }
        CropMark(m, "vines");
        GrowSodiumRail(m, L, new[] { -1150f, 1150f });
        CropMark(m, "lamps");
        return GrowDone(m, header, name);
    }

    // 105: sweet peppers -- two rows of bushes (two lumps on a stake each), peppers hanging red, yellow, green and the odd purple; the lamps
    // lower over them
    private static Body BuildGrowPepperBed(byte[] header)
    {
        const string name = "the pepper bed";
        var m = GrowMesh(name);
        const float L = GrowTallZ;
        int[] colours = { 4 * 16 + 4, 6 * 16 + 4, 8 * 16 + 3, 4 * 16 + 4, 13 * 16 + 2 };
        foreach (var (p, i) in GrowRows(L, 6, new[] { -250f, 250f }))
        {
            var seed = 890 + i;
            float R(int t) => CropRand(seed, t) - 0.5f;
            CropTube(m, p + new Vector3(-60, 0, -40), p + new Vector3(-60, 1050, -40), 12, 12, GrowStake, 3);
            GrowLump(m, p + new Vector3(R(1) * 80, 420, R(2) * 80), 255, seed * 3, GrowGreen, GrowSodiumTop, 1.1f);
            GrowLump(m, p + new Vector3(R(3) * 80, 790, R(4) * 80), 205, seed * 3 + 1, GrowGreen + 1, GrowSodiumTop, 1.0f);
            for (var k = 0; k < 3; k++)
            {
                var a = 0.2f + k * 0.6f + R(10 + k) * 0.4f;
                var c = p + new Vector3(MathF.Cos(a) * 230, 380 + k * 140, MathF.Sin(a) * 230);
                GrowLongFruit(m, c, 62, 1.5f, colours[(i + k) % colours.Length], seed + k);
            }
        }
        CropMark(m, "peppers");
        GrowSodiumRail(m, L, new[] { -1150f, 1150f }, 1950);
        CropMark(m, "lamps");
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The low beds (waist high): their soil at the origin, the LED rail over them

    // a head of lettuce: a lump (squat), its outer leaves round it frilled over the soil
    private static void GrowHead(CarMesh m, Vector3 c, float r, int seed, int @base, Finish outer, float tall = 0.55f)
    {
        GrowBlob(m, c + CropY * r * tall * 0.8f, r, seed, GrowGreens(seed, @base, GrowLedTop, 0.12f), tall, 1f, 7, 4, 0.2f);
        CropFrill(m, c + CropY * 30, r * 1.05f, 3, -0.3f + CropRand(seed, 1), 2.0f + CropRand(seed, 2), outer, seed);
    }

    // 87: salads -- three rows of heads: butterheads, red oak leaf, lollo rosso (green and red), romaine standing tall
    private static Body BuildGrowSaladBed(byte[] header)
    {
        const string name = "the salad bed";
        var m = GrowMesh(name);
        const float L = GrowLowZ;
        var redLeaf = new Finish(4 * 16 + 3, 1f);
        foreach (var (p, i) in GrowRows(L, 8, new[] { -320f, 0f, 320f }, 200))
        {
            var seed = 900 + i;
            switch ((i + i / 8) % 4)
            {
                case 0: GrowHead(m, p, 175, seed, GrowGreenBright, GrowLeafLight); break;
                case 1: GrowHead(m, p, 165, seed, 4 * 16 + 2, redLeaf); break;
                case 2: GrowHead(m, p, 160, seed, i % 2 == 0 ? 4 * 16 + 3 : GrowGreen + 1, i % 2 == 0 ? GrowLeaf : redLeaf, 0.6f); break;
                default:
                    GrowLump(m, p + CropY * 190, 130, seed, GrowGreen + 1, GrowLedTop, 1.6f);
                    CropLeaf(m, p + CropY * 20, new Vector3(0.5f, 1, 0.6f), 330, 140, 30, 40, GrowLeafLight);
                    break;
            }
        }
        CropMark(m, "heads");
        GrowLedRail(m, L);
        CropMark(m, "LEDs");
        return GrowDone(m, header, name);
    }

    // 88: roots -- carrots (feathery tops, their orange shoulders), beetroot (dark leaves on red stems, the roots' tops), leeks (blue-green
    // blades fanned over white shanks); a label at each
    private static Body BuildGrowRootBed(byte[] header)
    {
        const string name = "the root bed";
        var m = GrowMesh(name);
        const float L = GrowLowZ;
        // carrots: the north third
        for (var k = 0; k < 15; k++)
        {
            var seed = 910 + k;
            var p = new Vector3(-320 + (k % 3) * 320 + (CropRand(seed, 1) - 0.5f) * 60, 0, -L + 230 + (k / 3) * 270);
            GrowBlob(m, p + CropY * 150, 120, seed, GrowGreens(seed, GrowGreenBright, GrowLedTop, 0.12f), 1.15f, 1f, 5, 3, 0.3f);
            GrowFruit(m, p + CropY * 10, 40, 5 * 16 + 5, 0.6f);
        }
        CropMark(m, "carrots");
        // beetroot: the middle
        for (var k = 0; k < 8; k++)
        {
            var seed = 930 + k;
            var p = new Vector3(k % 2 == 0 ? -230 : 230, 0, -L + 1650 + (k / 2) * 230 + (k % 2) * 110);
            var heart = CropPoint(m, p + CropY * 40, 1f);
            for (var j = 0; j < 4; j++)
            {
                var a = seed + j * 1.57f;
                CropLeaf(m, p + CropY * 40, new Vector3(MathF.Cos(a) * 0.6f, 1, MathF.Sin(a) * 0.6f), 300, 150, 25, 70, j == 0 ? new Finish(4 * 16 + 2, 1f) : GrowLeafDeep, heart);
            }
            GrowFruit(m, p + CropY * 30, 75, 4 * 16 + 2, 0.8f, 5);
        }
        CropMark(m, "beetroot");
        // leeks: the south third
        for (var k = 0; k < 10; k++)
        {
            var seed = 950 + k;
            var p = new Vector3(k % 2 == 0 ? -240 : 240, 0, L - 1500 + (k / 2) * 300 + (k % 2) * 150);
            CropTube(m, p, p + CropY * 330, 42, 36, new Finish(3 * 16 + 6, 0.9f), 4);
            for (var j = 0; j < 4; j++)
            {
                var a = seed * 0.7f + j * 1.6f;
                CropBlade(m, p + CropY * 300, new Vector3(MathF.Cos(a) * 0.45f, 1, MathF.Sin(a) * 0.45f), 420, 70, 170, j % 2 == 0 ? GrowLeafBlue : new Finish(9 * 16 + 4, 1f), 2, 0.3f);
            }
        }
        CropMark(m, "leeks");
        // the rows' labels: white tags on stakes along the east edge
        foreach (var z in new[] { -L + 120, -L + 1580, L - 1580 })
        {
            CropTube(m, new Vector3(440, 0, z), new Vector3(440, 220, z), 8, 8, GrowStake, 3);
            GrowLit(m, 3 * 16 + 12, new Vector3(446, 230, z), Vector3.Normalize(new Vector3(1, 0.4f, 0.6f)), CropZ, 110, 70);
        }
        GrowLedRail(m, L);
        CropMark(m, "LEDs");
        return GrowDone(m, header, name);
    }

    // 89: squash -- three plants of big leaves on their stalks, pumpkins and butternuts among them, a vine over the bed's east side and one
    // over its south end hanging down the bricks, a pumpkin on its own by the bed; two sodium lamps on a low rail
    private static Body BuildGrowSquashBed(byte[] header)
    {
        const string name = "the squash bed";
        var m = GrowMesh(name);
        const float L = GrowLowZ;
        for (var k = 0; k < 3; k++)
        {
            var seed = 970 + k;
            var c = new Vector3((CropRand(seed, 1) - 0.5f) * 200, 0, -L + 700 + k * 1350);
            for (var j = 0; j < 7; j++)
            {
                var a = seed + j * MathF.Tau / 7;
                var foot = c + new Vector3(MathF.Cos(a) * 90, 40, MathF.Sin(a) * 90);
                var stalkTop = c + new Vector3(MathF.Cos(a) * 260, 330 + (j % 3) * 70, MathF.Sin(a) * 260);
                CropTube(m, foot, stalkTop, 18, 14, GrowStemGreen, 3);
                CropBigLeaf(m, stalkTop, new Vector3(MathF.Cos(a), 0.05f, MathF.Sin(a)), 430, 400, 60, 150, j % 3 == 0 ? GrowLeafSodium : GrowLeaf, -1, GrowLeafLight);
            }
            GrowFlower(m, c + new Vector3(250, 420, 200), 70, 6 * 16 + 5, seed);
        }
        CropMark(m, "plants");
        // the fruit: pumpkins (ribbed, orange), butternuts (bottles, buff)
        void Pumpkin(Vector3 at, float r)
        {
            GrowLathe(m, at, CropY, new[] { (0f, 0f), (r * 0.7f, r * 0.08f), (r, r * 0.5f), (r * 0.85f, r * 1.0f), (r * 0.25f, r * 1.12f), (0f, r * 1.05f) }, 8, k => k % 2 == 0 ? new Finish(5 * 16 + 4, 1f) : new Finish(5 * 16 + 5, 1f));
            CropTube(m, at + CropY * r * 1.05f, at + new Vector3(20, r * 1.3f, 10), 16, 12, GrowStemGreen, 3);
        }
        void Butternut(Vector3 at, Vector3 dir)
        {
            GrowLathe(m, at, dir, new[] { (0f, 0f), (90f, 30f), (110f, 120f), (70f, 250f), (60f, 360f), (30f, 400f), (0f, 405f) }, 6, new Finish(6 * 16 + 4, 1f));
        }
        Pumpkin(new Vector3(260, 0, -L + 1200), 230);
        Pumpkin(new Vector3(-150, 0, 350), 200);
        Butternut(new Vector3(300, 60, 900), new Vector3(0.2f, 0.25f, 1));
        Butternut(new Vector3(200, 60, L - 500), new Vector3(1, 0.3f, 0.2f));
        CropMark(m, "fruit");
        // the vines over the sides: down the east bricks, down the south end
        foreach (var (a, b, seed) in new[] { (new Vector3(380, 30, -300), new Vector3(1, 0, 0), 990), (new Vector3(100, 30, L - 300), new Vector3(0, 0, 1), 991) })
        {
            var path = new[] { a, a + b * 220 + CropY * 20, a + b * 330 - CropY * 200, a + b * 360 - CropY * 450 };
            CropTube(m, path, 14, 10, GrowStemGreen, 3);
            for (var k = 1; k < 4; k++) CropBigLeaf(m, path[k], b + new Vector3(0.3f, -0.5f, 0.3f), 280, 260, 30, 60, GrowLeaf);
        }
        // a pumpkin on the floor by the bed's south end
        Pumpkin(new Vector3(-250, -512, L + 330), 260);
        CropMark(m, "vines");
        GrowSodiumRail(m, L, new[] { -1000f, 1000f }, 1500);
        CropMark(m, "lamps");
        return GrowDone(m, header, name);
    }

    // 106: strawberries -- three rows of low plants (their berries ripe and white flowers among them), runners hung with berries over the
    // bed's east side and its south end
    private static Body BuildGrowStrawberryBed(byte[] header)
    {
        const string name = "the strawberry bed";
        var m = GrowMesh(name);
        const float L = GrowLowZ;
        foreach (var (p, i) in GrowRows(L, 7, new[] { -330f, 0f, 330f }, 200))
        {
            var seed = 1000 + i;
            GrowBlob(m, p + CropY * 90, 160, seed, GrowGreens(seed, GrowGreen + 1, GrowLedTop, 0.12f), 0.6f, 1f, 7, 4, 0.22f);
            var a = CropRand(seed, 3) * 1.5f;
            GrowFruit(m, p + new Vector3(MathF.Cos(a) * 150, 40, MathF.Sin(a) * 150), 44, 4 * 16 + 4, 1.2f);
            if (i % 3 == 0) GrowFlower(m, p + new Vector3(60, 150, 90), 40, 3 * 16 + 9, seed);
            else GrowFruit(m, p + new Vector3(MathF.Cos(a + 1) * 140, 60, MathF.Sin(a + 1) * 140), 40, i % 2 == 0 ? 4 * 16 + 5 : 8 * 16 + 6, 1.2f);
        }
        CropMark(m, "plants");
        // runners over the sides, berries hanging off them
        var hangs = new List<(Vector3 A, Vector3 Out)>();
        for (var k = 0; k < 5; k++) hangs.Add((new Vector3(470, 20, -L + 400 + k * 800), CropX));
        hangs.Add((new Vector3(-200, 20, L - 40), CropZ));
        hangs.Add((new Vector3(250, 20, L - 40), CropZ));
        for (var k = 0; k < hangs.Count; k++)
        {
            var (a, o) = hangs[k];
            var path = new[] { a - o * 80, a + o * 60 + CropY * 10, a + o * 110 - CropY * 160 };
            CropTube(m, path, 9, 7, GrowStemGreen, 3);
            GrowFruit(m, path[2] - CropY * 40, 46, 4 * 16 + 4, 1.25f);
            GrowFruit(m, path[2] + o * 30 - CropY * 110 + new Vector3(0, 0, 40) * (o.X > 0 ? 1 : 0), 42, k % 2 == 0 ? 4 * 16 + 5 : 4 * 16 + 4, 1.25f);
            CropLeaf(m, path[1], o + CropY * 0.4f, 170, 120, 20, 40, GrowLeaf);
        }
        CropMark(m, "runners");
        GrowLedRail(m, L);
        CropMark(m, "LEDs");
        return GrowDone(m, header, name);
    }

    // 107: brassicas -- cabbages (blue-green heads in their wrapper leaves), kale (tall frilly stems), cauliflowers (white curds in leaves
    // folded up round them), broccoli (dark florets)
    private static Body BuildGrowBrassicaBed(byte[] header)
    {
        const string name = "the brassica bed";
        var m = GrowMesh(name);
        const float L = GrowLowZ;
        var wrapper = new Finish(9 * 16 + 3, 1f);
        var k0 = 0;
        foreach (var (p, i) in GrowRows(L, 7, new[] { -250f, 250f }, 260))
        {
            var seed = 1020 + i;
            switch ((i + k0) % 4)
            {
                case 0:
                    GrowLump(m, p + CropY * 170, 200, seed, GrowGreenBlue + 1, 9 * 16 + 5, 0.8f, 0.2f);
                    for (var j = 0; j < 3; j++)
                    {
                        var a = seed + j * 2.1f;
                        CropBigLeaf(m, p + CropY * 40, new Vector3(MathF.Cos(a), 0.35f, MathF.Sin(a)), 340, 300, 60, 80, wrapper, -1, new Finish(9 * 16 + 4, 1f));
                    }
                    break;
                case 1:
                    CropTube(m, p, p + CropY * 520, 26, 18, GrowBlueStem, 3);
                    for (var j = 0; j < 4; j++)
                        GrowLump(m, p + new Vector3((CropRand(seed, j) - 0.5f) * 160, 240 + j * 130, (CropRand(seed, j + 5) - 0.5f) * 160), 140 - j * 12, seed * 4 + j, GrowGreenBlue, GrowLedTop, 0.9f, 0.1f);
                    break;
                case 2:
                    GrowBlob(m, p + CropY * 200, 150, seed, i2 => 3 * 16 + 5 + (i2 % 3 == 0 ? 1 : 0), 0.6f, 1f, 7, 4, 0.15f);
                    for (var j = 0; j < 4; j++)
                    {
                        var a = seed + j * 1.57f;
                        CropBigLeaf(m, p + CropY * 30, new Vector3(MathF.Cos(a) * 0.55f, 1, MathF.Sin(a) * 0.55f), 380, 260, 40, 50, wrapper, -1, new Finish(9 * 16 + 4, 1f));
                    }
                    break;
                default:
                    CropTube(m, p, p + CropY * 260, 30, 24, new Finish(8 * 16 + 4, 1f), 4);
                    for (var j = 0; j < 3; j++)
                        GrowLump(m, p + new Vector3(MathF.Cos(j * 2.1f) * 80, 300, MathF.Sin(j * 2.1f) * 80), 100, seed * 3 + j, 9 * 16 + 1, -1, 0.8f);
                    for (var j = 0; j < 3; j++)
                    {
                        var a = seed + j * 2.1f;
                        CropLeaf(m, p + CropY * 90, new Vector3(MathF.Cos(a), 0.6f, MathF.Sin(a)), 300, 170, 25, 70, wrapper);
                    }
                    break;
            }
        }
        CropMark(m, "plants");
        GrowLedRail(m, L);
        CropMark(m, "LEDs");
        return GrowDone(m, header, name);
    }

    // 108: herbs -- six patches down the bed, a label at each: rosemary (dark upright lumps, blue flowers), thyme (low grey mounds, pink
    // flowers), sage (grey-green leaves), chives (blades and violet flower heads), parsley (bright curly lumps), basil (lush lumps)
    private static Body BuildGrowHerbBed(byte[] header)
    {
        const string name = "the herb bed";
        var m = GrowMesh(name);
        const float L = GrowLowZ;
        const float patch = 2 * L / 6;
        var sage = new Finish(9 * 16 + 4, 0.95f);
        for (var s = 0; s < 6; s++)
        {
            var z0 = -L + s * patch;
            for (var k = 0; k < 3; k++)
            {
                var seed = 1050 + s * 5 + k;
                var p = new Vector3(-280 + k * 280, 0, z0 + patch * (k == 1 ? 0.62f : 0.38f));
                switch (s)
                {
                    case 0:
                        GrowLump(m, p + CropY * 230, 120, seed, 9 * 16 + 1, -1, 1.7f);
                        GrowLump(m, p + new Vector3(70, 160, 60), 100, seed + 1, 9 * 16 + 2, -1, 1.4f);
                        GrowFlower(m, p + new Vector3(90, 400, 60), 30, 12 * 16 + 6, seed);
                        break;
                    case 1:
                        GrowBlob(m, p + CropY * 60, 165, seed, GrowGreens(seed, 14 * 16 + 3, 13 * 16 + 6, 0.2f), 0.45f, 1f, 6, 3, 0.25f);
                        break;
                    case 2:
                        var heart = CropPoint(m, p + CropY * 40, 1f);
                        for (var j = 0; j < 6; j++)
                        {
                            var a = seed + j * 1.05f;
                            CropLeaf(m, p + CropY * 40, new Vector3(MathF.Cos(a), 0.7f, MathF.Sin(a)), 210, 110, 20, 40, sage, heart);
                        }
                        break;
                    case 3:
                        for (var j = 0; j < 5; j++)
                        {
                            var a = seed + j * 1.25f;
                            CropBlade(m, p, new Vector3(MathF.Cos(a) * 0.25f, 1, MathF.Sin(a) * 0.25f), 330, 26, 60, GrowLeaf, 1, 0.1f);
                        }
                        for (var j = 0; j < 2; j++) GrowFruit(m, p + new Vector3(30 - j * 60, 320 + j * 40, 20), 34, 13 * 16 + 5, 1f, 4);
                        break;
                    case 4:
                        GrowLump(m, p + CropY * 110, 120, seed, GrowGreenBright, -1, 0.9f);
                        GrowLump(m, p + new Vector3(80, 90, 70), 95, seed + 1, GrowGreenBright + 1, -1, 0.9f);
                        break;
                    default:
                        GrowLump(m, p + CropY * 150, 150, seed, GrowGreenBright + 1, GrowLedTop, 0.9f, 0.2f);
                        CropLeaf(m, p + CropY * 200, new Vector3(1, 0.4f, 0.6f), 160, 110, 30, 30, GrowLeafLight);
                        break;
                }
            }
            // the patch's label on its stake at the east edge
            CropTube(m, new Vector3(450, 0, z0 + 90), new Vector3(450, 220, z0 + 90), 8, 8, GrowStake, 3);
            GrowLit(m, 3 * 16 + 12, new Vector3(456, 230, z0 + 90), Vector3.Normalize(new Vector3(1, 0.4f, 0.6f)), CropZ, 110, 70);
        }
        CropMark(m, "herbs");
        GrowLedRail(m, L);
        CropMark(m, "LEDs");
        return GrowDone(m, header, name);
    }
}

using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farmyard's bodies (160-199), each standing on the floor at its origin, its front towards +z:
//   - HayBales: six straw bales stacked three, two, one, each a rounded block tied with two bands of twine, loose stalks on the floor;
//   - Wheelbarrow: a red steel tray on a spoked wheel, two timber handles and iron legs, full of dark soil with a trowel stuck in it;
//   - ChurnCart: a timber handcart on two big spoked wheels, its pull handle out front, three milk churns on its bed (steel, brass lids);
//   - FeedSacks: three sacks of ant feed slumped on a pallet, tied at the neck, the ant painted on the front one, a scoop leaning on it;
//   - PumpTrough: a stone trough of water (a glossy blue-green surface) with a cast-iron hand pump at its end, its handle up;
//   - BellPost: a post with a brass bell hung from a bracket, its rope down to a cleat -- the milker's bell ("ring the bell");
//   - ToolRack: a rack against a wall (its back on z 0): a pitchfork, a rake, a shovel and a hoe hung on pegs, a coil of hose below.
internal static partial class FarmProps
{
    public const int HayBales = 160, Wheelbarrow = 161, ChurnCart = 162, FeedSacks = 163, PumpTrough = 164, BellPost = 165, ToolRack = 166;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> DressingBodies => new (int, string, Func<byte[], Body>)[]
    {
        (HayBales, "the farm's stack of straw bales", BuildHayBales),
        (Wheelbarrow, "the farm's wheelbarrow of soil", BuildWheelbarrow),
        (ChurnCart, "the farm's churn cart", BuildChurnCart),
        (FeedSacks, "the farm's sacks of ant feed", BuildFeedSacks),
        (PumpTrough, "the farm's pump and trough", BuildPumpTrough),
        (BellPost, "the milking parlour's bell", BuildBellPost),
        (ToolRack, "the farm's tool rack", BuildToolRack),
    };
    private static short[]? DressingBox(int generic) => generic switch
    {
        HayBales => new short[] { -1100, 0, -420, 1100, 1250, 420 },
        Wheelbarrow => new short[] { -380, 0, -700, 380, 750, 700 },
        ChurnCart => new short[] { -760, 0, -640, 760, 1000, 1100 },
        FeedSacks => new short[] { -620, 0, -480, 620, 750, 480 },
        PumpTrough => new short[] { -900, 0, -340, 1000, 1500, 340 },
        BellPost => new short[] { -90, 0, -90, 90, 2600, 90 },
        ToolRack => new short[] { -560, 0, 0, 560, 2100, 260 },
        _ => null,
    };

    // (a finish's light runs its colour up to light x 9 steps of its ramp: its colour + that stays within the ramp's 16, or the brightest
    // faces turn the next ramp's darkest)
    private static readonly Finish Straw = new(6 * 16 + 8, 0.7f), StrawDark = new(6 * 16 + 6, 0.7f), Twine = new(1 * 16 + 4, 0.6f),
        RedPaint = new(4 * 16 + 8, 0.7f), Rubber = new(3 * 16 + 2, 0.5f), Soil = new(1 * 16 + 4, 0.5f), Steel = new(3 * 16 + 8, 0.75f),
        Hessian = new(14 * 16 + 9, 0.6f), HessianDark = new(14 * 16 + 7, 0.5f), Stone = new(14 * 16 + 6, 0.6f), StoneTop = new(14 * 16 + 8, 0.6f),
        CastIron = new(8 * 16 + 2, 0.7f), Bronze = new(6 * 16 + 5, 0.9f), Rope = new(6 * 16 + 6, 0.6f), Hose = new(8 * 16 + 6, 0.8f);
    private const int Water = 10 * 16 + 9, WaterLight = 10 * 16 + 12;

    // ---- straw bales: three, two, one
    private const float BaleL = 760, BaleH = 380, BaleD = 400;
    private static Body BuildHayBales(byte[] header)
    {
        var m = new CarMesh("the farm's stack of straw bales", new[] { -1 }) { Limit = 1100 };
        void Bale(float x, float layer, float z, float lean)
        {
            var c = new Vector3(x, BaleH * layer + BaleH / 2, z);
            HotelKit.Cushion(m, c, new Vector3(BaleL / 2, BaleH / 2, BaleD / 2), 6, (int)(x + layer) % 2 == 0 ? Straw : StrawDark, 10, 5);
            // (two bands of twine round it, across its length: a thin ring standing proud of each side but the bottom)
            foreach (var t in new[] { -0.28f, 0.28f })
            {
                var bx = x + t * BaleL + lean;
                float y0 = c.Y - BaleH / 2 + 30, y1 = c.Y + BaleH / 2 + 4, z0 = z - BaleD / 2 - 4, z1 = z + BaleD / 2 + 4;
                HotelKit.Face(m, Twine, Y, new Vector3(bx - 14, y1, z0 + 20), new Vector3(bx + 14, y1, z0 + 20), new Vector3(bx + 14, y1, z1 - 20), new Vector3(bx - 14, y1, z1 - 20));
                HotelKit.Face(m, Twine, Z, new Vector3(bx - 14, y0, z1), new Vector3(bx + 14, y0, z1), new Vector3(bx + 14, y1 - 20, z1), new Vector3(bx - 14, y1 - 20, z1));
                HotelKit.Face(m, Twine, -Z, new Vector3(bx + 14, y0, z0), new Vector3(bx - 14, y0, z0), new Vector3(bx - 14, y1 - 20, z0), new Vector3(bx + 14, y1 - 20, z0));
            }
            // (the cut stalks on its ends: a few darker strokes)
            foreach (var s in new[] { -1f, 1f })
                for (var k = 0; k < 4; k++)
                {
                    var ex = x + s * (BaleL / 2 + 6);
                    float ky = c.Y - BaleH / 2 + 70 + k * 75, kz = z - BaleD / 2 + 70 + (k * 97 % 260);
                    HotelKit.Unlit(m, 6 * 16 + 4, X * s, new Vector3(ex, ky, kz), new Vector3(ex, ky + 16, kz + 60), new Vector3(ex, ky + 30, kz + 50));
                }
        }
        Bale(-790, 0, 0, 0); Bale(0, 0, 20, 0); Bale(790, 0, -10, 0);
        Bale(-400, 1, 10, 10); Bale(400, 1, 0, -10);
        Bale(30, 2, 0, 0);
        // (loose straw on the floor round the stack)
        for (var k = 0; k < 9; k++)
        {
            float x = -1000 + k * 250, z = 260 + (k * 53 % 120), a = k * 0.9f;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 110;
            var p = new Vector3(x, 6, z);
            HotelKit.Unlit(m, 6 * 16 + 9, Y, p - d, p + new Vector3(-d.Z, 0, d.X) * 0.12f, p + d, p - new Vector3(-d.Z, 0, d.X) * 0.12f);
        }
        return m.ToBody(header);
    }

    // ---- a wheelbarrow: the wheel out front (+z), the handles back (-z)
    private static Body BuildWheelbarrow(byte[] header)
    {
        var m = new CarMesh("the farm's wheelbarrow of soil", new[] { -1 }) { Limit = 1100 };
        // the tray: a box wider at the top, its front sloping out over the wheel
        float yb = 300, yt = 620;
        Vector3 B(float x, float y, float z) => new(x, y, z);
        var bot = new[] { B(-210, yb, -380), B(210, yb, -380), B(210, yb, 200), B(-210, yb, 200) };
        var top = new[] { B(-320, yt, -460), B(320, yt, -460), B(320, yt, 470), B(-320, yt, 470) };
        HotelKit.Face(m, RedPaint, Vector3.Normalize(new Vector3(0, -0.25f, -1)), bot[1], bot[0], top[0], top[1]);
        HotelKit.Face(m, RedPaint, Vector3.Normalize(new Vector3(0, -0.8f, 1)), bot[3], bot[2], top[2], top[3]);
        HotelKit.Face(m, RedPaint, Vector3.Normalize(new Vector3(-1, -0.35f, 0)), bot[0], bot[3], top[3], top[0]);
        HotelKit.Face(m, RedPaint, Vector3.Normalize(new Vector3(1, -0.35f, 0)), bot[2], bot[1], top[1], top[2]);
        HotelKit.Face(m, RedPaint, -Y, bot[0], bot[1], bot[2], bot[3]);
        // (its rolled rim)
        for (var k = 0; k < 4; k++) HotelKit.Rod(m, top[k], top[(k + 1) % 4], 18, new Finish(4 * 16 + 7, 0.8f), 4);
        // the soil heaped in it, and a trowel stuck in the heap
        HotelKit.Cushion(m, new Vector3(0, yt - 20, 0), new Vector3(300, 110, 450), 3, Soil, 10, 4);
        HotelKit.Rod(m, new Vector3(110, yt + 40, 120), new Vector3(170, yt + 300, 60), 16, Timber, 4);
        HotelKit.Face(m, Steel, Vector3.Normalize(new Vector3(1, 0, 1)), new Vector3(70, yt - 60, 170), new Vector3(140, yt - 70, 100), new Vector3(120, yt + 60, 120), new Vector3(90, yt + 60, 150));
        // the wheel: a tyre, a hub, spokes; on an axle between the handles' front ends
        var hub = new Vector3(0, 230, 560);
        HotelKit.Lathe(m, hub - X * 60, X, Y, Z, new[] { (150f, 0f), (210f, 10f), (230f, 60f), (210f, 110f), (150f, 120f), (150f, 120f), (150f, 0f) }, 14, _ => Rubber);
        HotelKit.Lathe(m, hub - X * 70, X, Y, Z, new[] { (0f, 0f), (40f, 0f), (40f, 140f), (0f, 140f) }, 6, _ => Iron);
        for (var k = 0; k < 6; k++)
        {
            var a = k * MathF.Tau / 6;
            HotelKit.Rod(m, hub, hub + new Vector3(0, MathF.Cos(a), MathF.Sin(a)) * 150, 12, Iron, 4);
        }
        // the handles: from the axle back under the tray and out behind it, grips at their ends; the legs
        foreach (var s in new[] { -1f, 1f })
        {
            var front = new Vector3(s * 90, 230, 560);
            var under = new Vector3(s * 230, 290, -300);
            var grip = new Vector3(s * 280, 520, -900);
            HotelKit.Rod(m, front, under, 30, Timber, 6);
            HotelKit.Rod(m, under, grip, 30, Timber, 6);
            HotelKit.Rod(m, grip - Vector3.Normalize(grip - under) * 10, grip + Vector3.Normalize(grip - under) * 150, 36, TimberDark, 6);
            HotelKit.Rod(m, new Vector3(s * 230, 300, -260), new Vector3(s * 250, 0, -330), 20, IronDark, 4);
            HotelKit.HardBox(m, new Vector3(s * 250, 12, -330), new Vector3(60, 24, 110), IronDark);
        }
        return m.ToBody(header);
    }

    // a churn: steel, a shoulder, a neck, a brass lid, two handles at the shoulder
    private static void Churn(CarMesh m, Vector3 at, float k = 1)
    {
        HotelKit.Turned(m, at, new[] { (0f, 0f), (140f * k, 0f), (150f * k, 20f * k), (150f * k, 170f * k), (158f * k, 185f * k), (150f * k, 220f * k), (148f * k, 380f * k), (110f * k, 450f * k), (70f * k, 500f * k), (72f * k, 560f * k) }, 8, Steel);
        HotelKit.Turned(m, at + Y * 560 * k, new[] { (92f * k, 0f), (92f * k, 30f * k), (60f * k, 55f * k), (25f * k, 60f * k), (25f * k, 90f * k), (0f, 95f * k) }, 8, BrassF);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Rod(m, at + new Vector3(s * 120 * k, 440 * k, 0), at + new Vector3(s * 175 * k, 400 * k, 0), 14 * k, Steel, 3);
    }

    // a spoke as two flat strips back to back (its sides, seen by the camera: a wheel's spokes are many)
    private static void Spoke(CarMesh m, Vector3 hub, Vector3 tip, float w, Finish f)
    {
        var d = Vector3.Normalize(tip - hub);
        var side = Vector3.Normalize(Vector3.Cross(d, X)) * (w / 2);
        foreach (var n in new[] { X, -X })
            HotelKit.Face(m, f, n, hub - side + n * 12, tip - side + n * 12, tip + side + n * 12, hub + side + n * 12);
    }

    // ---- the churn cart: the handle out front (+z)
    private static Body BuildChurnCart(byte[] header)
    {
        var m = new CarMesh("the farm's churn cart", new[] { -1 }) { Limit = 1100 };
        const float deckY = 420, wheelR = 380;
        // the bed: a deck of planks (one block, its joints painted) on two runners, low rails along its sides
        HotelKit.BevelBox(m, new Vector3(0, deckY, 0), new Vector3(1000, 50, 1000), 10, Plank);
        for (var k = 1; k < 5; k++)
        {
            var gx = -500 + k * 200f;
            HotelKit.Unlit(m, Groove, Y, new Vector3(gx - 5, deckY + 26, -490), new Vector3(gx + 5, deckY + 26, -490), new Vector3(gx + 5, deckY + 26, 490), new Vector3(gx - 5, deckY + 26, 490));
        }
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, new Vector3(s * 420, deckY - 60, 0), new Vector3(70, 80, 1040), TimberDark);
            HotelKit.Rod(m, new Vector3(s * 500, deckY + 200, -500), new Vector3(s * 500, deckY + 200, 500), 20, Iron, 4);
            foreach (var z in new[] { -480f, 480f })
                HotelKit.Rod(m, new Vector3(s * 500, deckY + 20, z), new Vector3(s * 500, deckY + 210, z), 16, Iron, 3);
            // the wheel: a rim, a hub, six spokes
            var hub = new Vector3(s * 600, wheelR, -120);
            HotelKit.Lathe(m, hub - X * 40, X, Y, Z, new[] { (wheelR - 50, 0f), (wheelR, 0f), (wheelR, 80f), (wheelR - 50, 80f), (wheelR - 50, 0f) }, 12, _ => IronDark);
            HotelKit.Lathe(m, hub - X * 60, X, Y, Z, new[] { (0f, 0f), (60f, 0f), (70f, 60f), (60f, 120f), (0f, 120f) }, 8, _ => TimberDark);
            for (var k = 0; k < 6; k++)
            {
                var a = k * MathF.Tau / 6 + 0.26f;
                Spoke(m, hub, hub + new Vector3(0, MathF.Cos(a), MathF.Sin(a)) * (wheelR - 40), 40, Timber);
            }
            // the shafts forward to the handle; a prop leg at the back
            HotelKit.Rod(m, new Vector3(s * 330, deckY - 30, 480), new Vector3(s * 280, 640, 1000), 26, Timber, 6);
            HotelKit.Rod(m, new Vector3(s * 400, deckY - 60, -460), new Vector3(s * 400, 0, -500), 22, IronDark, 3);
        }
        HotelKit.Rod(m, new Vector3(-320, 640, 1000), new Vector3(320, 640, 1000), 34, TimberDark, 6);
        HotelKit.Lathe(m, new Vector3(-660, wheelR, -120), X, Y, Z, new[] { (0f, 0f), (30f, 0f), (30f, 1320f), (0f, 1320f) }, 6, _ => IronDark);
        // three churns on the bed
        Churn(m, new Vector3(-220, deckY + 25, -280), 0.95f);
        Churn(m, new Vector3(200, deckY + 25, -250), 0.95f);
        Churn(m, new Vector3(0, deckY + 25, 230), 0.95f);
        return m.ToBody(header);
    }

    // ---- feed sacks on a pallet
    private static Body BuildFeedSacks(byte[] header)
    {
        var m = new CarMesh("the farm's sacks of ant feed", new[] { -1 }) { Limit = 1100 };
        // the pallet: three bearers, five top boards
        foreach (var z in new[] { -380f, 0f, 380f })
            HotelKit.HardBox(m, new Vector3(0, 50, z), new Vector3(1100, 100, 90), TimberDark);
        for (var k = 0; k < 5; k++)
            HotelKit.BevelBox(m, new Vector3(-440 + k * 220, 120, 0), new Vector3(190, 40, 880), 6, Plank);
        void Sack(Vector3 c, Vector3 half, Finish f, float lean)
        {
            HotelKit.Cushion(m, c, half, 2.6f, f, 10, 5);
            // (its neck tied off at the top, the cut end flopped over)
            var neck = c + new Vector3(lean, half.Y - 30, 0);
            HotelKit.Turned(m, neck, new[] { (0f, 0f), (80f, 0f), (40f, 50f), (40f, 80f), (70f, 120f), (50f, 150f), (0f, 155f) }, 6, f);
            HotelKit.Turned(m, neck + Y * 55, new[] { (44f, 0f), (46f, 10f), (46f, 24f), (44f, 34f) }, 6, Twine);
        }
        Sack(new Vector3(-280, 380, -60), new Vector3(240, 260, 190), Hessian, 10);
        Sack(new Vector3(290, 360, -80), new Vector3(250, 240, 200), HessianDark, -15);
        Sack(new Vector3(0, 330, 230), new Vector3(260, 210, 170), Hessian, 0);
        // (the front sack's printed ant, on its belly facing +z)
        var face = 230 + 170 + 2f;
        AntSign(m, new Vector2(0, 330), 0.7f, face);
        // a tin scoop leaning on the pallet's front
        HotelKit.Lathe(m, new Vector3(420, 40, 500), Vector3.Normalize(new Vector3(0, 0.3f, -1)), X, Y, new[] { (0f, 0f), (80f, 0f), (80f, 160f), (70f, 170f) }, 8, _ => Steel);
        HotelKit.Rod(m, new Vector3(420, 80, 520), new Vector3(420, 140, 700), 18, Timber, 4);
        return m.ToBody(header);
    }

    // ---- the pump and the trough: the trough along x, the pump at its east end
    private static Body BuildPumpTrough(byte[] header)
    {
        var m = new CarMesh("the farm's pump and trough", new[] { -1 }) { Limit = 1100 };
        const float tx0 = -900, tx1 = 600, tz = 300, th = 480, wall = 80;
        // the trough: a stone floor and four walls, bevelled, the water's surface glossy inside them
        float ix0 = tx0 + wall, ix1 = tx1 - wall, iz = tz - wall, wy = th - 70;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        HotelKit.BevelBox(m, new Vector3((tx0 + tx1) / 2, 60, 0), new Vector3(tx1 - tx0 - 20, 120, 2 * tz - 20), 16, Stone);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3((tx0 + tx1) / 2, th / 2, s * (tz - wall / 2)), new Vector3(tx1 - tx0, th, wall), 18, Stone, StoneTop);
            HotelKit.BevelBox(m, new Vector3(s > 0 ? tx1 - wall / 2 : tx0 + wall / 2, th / 2, 0), new Vector3(wall, th, 2 * iz + 2), 18, Stone, StoneTop);
        }
        HotelKit.Unlit(m, Water, Y, V(ix0, wy, -iz), V(ix1, wy, -iz), V(ix1, wy, iz), V(ix0, wy, iz));
        // (light on the water: two streaks)
        HotelKit.Unlit(m, WaterLight, Y, V(ix0 + 200, wy + 2, -60), V(ix0 + 700, wy + 2, -100), V(ix0 + 700, wy + 2, -70), V(ix0 + 200, wy + 2, -30));
        HotelKit.Unlit(m, WaterLight, Y, V(ix0 + 500, wy + 2, 80), V(ix0 + 1000, wy + 2, 40), V(ix0 + 1000, wy + 2, 66), V(ix0 + 500, wy + 2, 106));
        // the pump on its plinth at the east end: a fluted column, a cap, the spout over the trough, the handle up and back
        var px = tx1 + 200f;
        HotelKit.BevelBox(m, new Vector3(px, 120, 0), new Vector3(320, 240, 320), 20, Stone, StoneTop);
        HotelKit.Turned(m, new Vector3(px, 240, 0), new[] { (0f, 0f), (110f, 0f), (110f, 40f), (80f, 80f), (75f, 700f), (95f, 740f), (95f, 800f), (80f, 820f), (80f, 980f), (110f, 1000f), (110f, 1040f), (40f, 1100f), (0f, 1110f) }, 8, CastIron);
        HotelKit.Rod(m, new Vector3(px - 60, 960, 0), new Vector3(px - 330, 900, 0), 34, CastIron, 6);
        HotelKit.Turned(m, new Vector3(px - 330, 820, 0), new[] { (0f, 0f), (36f, 0f), (40f, 40f), (34f, 90f), (0f, 90f) }, 6, CastIron);
        HotelKit.Rod(m, new Vector3(px, 1250, -20), new Vector3(px + 60, 1100, -20), 30, CastIron, 6);
        HotelKit.Rod(m, new Vector3(px + 50, 1110, -20), new Vector3(px + 360, 1420, -20), 24, CastIron, 6);
        HotelKit.Orb(m, new Vector3(px + 380, 1440, -20), 40, CastIron, 6, 3);
        // (a drip falling from the spout)
        HotelKit.Turned(m, new Vector3(px - 330, 660, 0), new[] { (0f, 0f), (14f, 14f), (8f, 40f), (0f, 50f) }, 6, new Finish(WaterLight, 0));
        return m.ToBody(header);
    }

    // ---- the bell post: the bell on a bracket out towards +z
    private static Body BuildBellPost(byte[] header)
    {
        var m = new CarMesh("the milking parlour's bell", new[] { -1 });
        HotelKit.HardBox(m, new Vector3(0, 70, 0), new Vector3(200, 140, 200), IronDark);
        HotelKit.BevelBox(m, new Vector3(0, 1250, 0), new Vector3(130, 2500, 130), 16, Timber);
        HotelKit.Turned(m, new Vector3(0, 2500, 0), new[] { (0f, 0f), (95f, 0f), (0f, 80f) }, 4, TimberDark, 0.5f);
        // the bracket: an arm out and a scroll under it
        HotelKit.Rod(m, new Vector3(0, 2300, 40), new Vector3(0, 2300, 560), 26, IronDark, 6);
        HotelKit.Rod(m, new Vector3(0, 2000, 60), new Vector3(0, 2290, 380), 18, IronDark, 4);
        // the bell: a yoke, the bell's waist and lip, its clapper's ball under the lip
        var hang = new Vector3(0, 2270, 480);
        HotelKit.HardBox(m, hang - Y * 40, new Vector3(160, 60, 60), TimberDark);
        HotelKit.Turned(m, hang - Y * 400, new[] { (0f, 0f), (165f, 0f), (172f, 14f), (150f, 45f), (122f, 110f), (112f, 240f), (100f, 310f), (66f, 345f), (0f, 355f) }, 12, Bronze);
        HotelKit.Orb(m, hang - Y * 420, 36, Iron, 6, 3);
        // the rope down to a cleat on the post
        HotelKit.Rod(m, hang - Y * 300 + Z * 20, new Vector3(0, 1150, 110), 12, Rope, 4);
        HotelKit.Rod(m, new Vector3(0, 1150, 110), new Vector3(0, 900, 110), 12, Rope, 4);
        HotelKit.HardBox(m, new Vector3(0, 1100, 80), new Vector3(40, 160, 40), IronDark);
        return m.ToBody(header);
    }

    // ---- the tool rack: its back on z 0, the tools hung on its front
    private static Body BuildToolRack(byte[] header)
    {
        var m = new CarMesh("the farm's tool rack", new[] { -1 }) { Limit = 1100 };
        // two uprights and two rails, pegs on the top rail
        foreach (var s in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(s * 500, 1000, 50), new Vector3(110, 2000, 100), 12, Timber);
        foreach (var y in new[] { 1700f, 500f })
            HotelKit.BevelBox(m, new Vector3(0, y, 70), new Vector3(1120, 150, 60), 10, TimberDark);
        // (west to east: the rake, the pitchfork, the hoe, the shovel)
        float[] pegs = { -380, -130, 130, 380 };
        foreach (var x in pegs) HotelKit.Rod(m, new Vector3(x, 1730, 90), new Vector3(x, 1760, 220), 16, IronDark, 4);
        Vector3 Hang(float x) => new(x, 1770, 180);
        // the pitchfork: a shaft down from the peg, a crosspiece and four tines
        var f = Hang(pegs[1]);
        HotelKit.Rod(m, f + Y * 300, f - Y * 1000, 24, Plank, 6);
        HotelKit.Rod(m, f - Y * 1000 + X * -110, f - Y * 1000 + X * 110, 18, Iron, 4);
        for (var k = 0; k < 4; k++)
            HotelKit.Rod(m, f + new Vector3(-90 + k * 60, -1000, 0), f + new Vector3(-100 + k * 66, -1480, 20), 10, Iron, 4);
        // the rake: a shaft, a head with teeth
        var r = Hang(pegs[0]);
        HotelKit.Rod(m, r + Y * 300, r - Y * 1100, 22, Plank, 6);
        HotelKit.HardBox(m, r - Y * 1110, new Vector3(400, 36, 40), IronDark);
        for (var k = 0; k < 8; k++) HotelKit.Rod(m, r + new Vector3(-180 + k * 51, -1120, 0), r + new Vector3(-180 + k * 51, -1210, 30), 8, IronDark, 3);
        // the shovel: a D-handle, the shaft, the blade
        var sh = Hang(pegs[3]);
        HotelKit.Rod(m, sh + Y * 250, sh - Y * 900, 24, Plank, 6);
        HotelKit.Rod(m, sh + new Vector3(-70, 320, 0), sh + new Vector3(70, 320, 0), 16, TimberDark, 4);
        HotelKit.Rod(m, sh + new Vector3(-70, 320, 0), sh + new Vector3(-20, 230, 0), 14, TimberDark, 4);
        HotelKit.Rod(m, sh + new Vector3(70, 320, 0), sh + new Vector3(20, 230, 0), 14, TimberDark, 4);
        var blade = sh - Y * 900;
        var bn = Vector3.Normalize(new Vector3(0, 0.1f, 1));
        HotelKit.Face(m, Steel, bn, blade + new Vector3(-150, 0, 10), blade + new Vector3(150, 0, 10), blade + new Vector3(140, -380, 40), blade + new Vector3(-140, -380, 40));
        HotelKit.Face(m, Steel, bn, blade + new Vector3(-140, -380, 40), blade + new Vector3(140, -380, 40), blade + new Vector3(0, -440, 44));
        HotelKit.Face(m, Iron, -Z, blade + new Vector3(150, 0, -10), blade + new Vector3(-150, 0, -10), blade + new Vector3(-140, -380, 20), blade + new Vector3(140, -380, 20));
        HotelKit.Face(m, Iron, -Z, blade + new Vector3(140, -380, 20), blade + new Vector3(-140, -380, 20), blade + new Vector3(0, -440, 24));
        // the hoe: a shaft and its blade turned in
        var h = Hang(pegs[2]);
        HotelKit.Rod(m, h + Y * 300, h - Y * 1150, 20, Plank, 6);
        HotelKit.HardBox(m, h - Y * 1170 + Z * 60, new Vector3(220, 120, 20), Steel);
        // a coil of green hose on the bottom rail
        HotelKit.Lathe(m, new Vector3(0, 280, 130), Z, X, Y, new[] { (200f, 0f), (240f, 20f), (240f, 80f), (200f, 100f), (160f, 80f), (160f, 20f), (200f, 0f) }, 12, _ => Hose);
        return m.ToBody(header);
    }
}

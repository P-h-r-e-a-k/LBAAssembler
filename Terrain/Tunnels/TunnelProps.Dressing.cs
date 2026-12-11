using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The tunnels' dressing (60-99): what a working mine's passages and their dead ends hold -- tub carts on the railway (one full of the farm's
// mechanical eggs by its gate, one with sacks of feed at the buffer stop), stacked crates, barrels, sacks, a pile of spare props and
// lagging, a sump pump with its hose, a tool rack (shovels, picks, a sledge, a lantern), a cable drum, the mine telephone on its post, a
// bench, a wheelbarrow, the fire point. Each built where it stands (beta 0), its front to the camera.
internal static partial class TunnelProps
{
    public const int CartEggs = 60, CartSacks = 61, Crates = 62, Barrels = 63, BarrelsTwo = 64, Sacks = 65, Pump = 66, ToolRack = 67,
        CableDrum = 68, Telephone = 69, Bench = 70, Barrow = 71, TimberPile = 72, FirePoint = 73, ToolRackEast = 74, FirePointEast = 75;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> DressingBodies => new (int, string, Func<byte[], Body>)[]
    {
        (CartEggs, "a tub cart of the farm's mechanical eggs", h => Done(BuildCart(true), h)),
        (CartSacks, "a tub cart of sacks of feed", h => Done(BuildCart(false), h)),
        (Crates, "a stack of crates", h => Done(BuildCrates(), h)),
        (Barrels, "barrels, one on its side", h => Done(BuildBarrels(true), h)),
        (BarrelsTwo, "two barrels", h => Done(BuildBarrels(false), h)),
        (Sacks, "a pile of sacks", h => Done(BuildSacks(), h)),
        (Pump, "the sump pump and its hose", h => Done(BuildPump(), h)),
        (ToolRack, "the tool rack", h => Done(BuildToolRack(), h)),
        (ToolRackEast, "the tool rack, on a west wall", h => Done(BuildToolRack(), h, true)),
        (CableDrum, "a cable drum", h => Done(BuildCableDrum(), h)),
        (Telephone, "the mine telephone", h => Done(BuildTelephone(), h)),
        (Bench, "a bench", h => Done(BuildBench(), h)),
        (Barrow, "a wheelbarrow", h => Done(BuildBarrow(), h)),
        (TimberPile, "a pile of spare props and lagging", h => Done(BuildTimberPile(), h)),
        (FirePoint, "the fire point", h => Done(BuildFirePoint(), h)),
        (FirePointEast, "the fire point, on a west wall", h => Done(BuildFirePoint(), h, true)),
    };

    // a piece finished: built against a north wall facing south (+z), or turned a quarter to stand against a west wall facing east (+x)
    private static Body Done(CarMesh m, byte[] header, bool facingEast = false)
    {
        if (facingEast) m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X));
        return Culled(m).ToBody(header);
    }

    public static short[]? DressingBox(int generic) => generic switch
    {
        CartEggs or CartSacks => new short[] { -330, 0, -560, 330, 760, 560 },
        Crates => new short[] { -520, 0, -330, 520, 1000, 330 },
        Barrels => new short[] { -520, 0, -420, 560, 820, 420 },
        BarrelsTwo => new short[] { -500, 0, -260, 500, 820, 260 },
        Sacks => new short[] { -480, 0, -360, 480, 560, 360 },
        Pump => new short[] { -360, 0, -300, 360, 900, 300 },
        ToolRack => new short[] { -620, 0, -150, 620, 1500, 150 },
        ToolRackEast => new short[] { -150, 0, -620, 150, 1500, 620 },
        CableDrum => new short[] { -420, 0, -330, 420, 840, 330 },
        Telephone => new short[] { -140, 0, -140, 140, 1500, 140 },
        Bench => new short[] { -620, 0, -200, 620, 460, 200 },
        Barrow => new short[] { -280, 0, -560, 280, 600, 560 },
        TimberPile => new short[] { -900, 0, -330, 900, 620, 330 },
        FirePoint => new short[] { -380, 0, -90, 380, 1500, 90 },
        // (the one on a west wall out to the fire buckets hung on it, at his chest -- zvcheck had him 170 into them)
        FirePointEast => new short[] { -90, 0, -380, 266, 1500, 380 },
        _ => null,
    };

    private static readonly Finish CartRed = new(4 * 16 + 2, 0.95f), CartRim = new(4 * 16 + 1, 0.8f), Brass = new(6 * 16 + 5, 1f),
        Chrome = new(3 * 16 + 5, 1f), Hessian = new(6 * 16 + 3, 0.9f), HessianDark = new(1 * 16 + 4, 0.9f), PhoneRed = new(4 * 16 + 4, 0.9f),
        Canvas = new(14 * 16 + 4, 0.9f);

    // ---- a tub cart along z, its wheels on the rails (the gauge's): the tub's sides splayed out, a lip round its top, iron bands and rivets,
    // the frame and axle boxes, four flanged wheels, couplings at its ends; full of mechanical eggs (brass and chrome, a band round each) or
    // sacks
    private static CarMesh BuildCart(bool eggs)
    {
        var m = new CarMesh("a tub cart", new[] { -1 }) { Limit = 1100 };
        const float wheelR = 140, axleY = wheelR + SleeperTop + 70, floorY = axleY + 90, top = floorY + 430;
        const float hl0 = 380, hw0 = 230, hl1 = 470, hw1 = 300;   // the tub's half length and width at its floor, at its top
        // the wheels and axles
        foreach (var sz in new[] { -1f, 1f })
        {
            foreach (var sx in new[] { -1f, 1f })
            {
                var hub = new Vector3(sx * Gauge / 2, axleY, sz * 250);
                var n = X * sx;
                HotelKit.Lathe(m, hub - n * 40, n, Z, Y, new[] { (0f, 0f), (wheelR + 24, 0f), (wheelR + 24, 16f), (wheelR, 22f), (wheelR, 62f), (56f, 66f), (0f, 70f) }, 8, k => k < 3 ? Steel : Iron);
            }
            Beam(m, new Vector3(-Gauge / 2, axleY, sz * 250), new Vector3(Gauge / 2, axleY, sz * 250), Y, 36, 36, 6, Iron);
            // the axle boxes under the frame
            foreach (var sx in new[] { -1f, 1f }) HotelKit.HardBox(m, new Vector3(sx * (Gauge / 2 - 70), axleY + 40, sz * 250), new Vector3(70, 90, 110), IronLight);
        }
        // the frame: two side bars along it, the couplings
        foreach (var sx in new[] { -1f, 1f }) Beam(m, new Vector3(sx * 170, floorY - 50, -hl0 - 90), new Vector3(sx * 170, floorY - 50, hl0 + 90), Y, 60, 80, 8, IronLight);
        foreach (var sz in new[] { -1f, 1f })
        {
            Beam(m, new Vector3(-200, floorY - 50, sz * (hl0 + 90)), new Vector3(200, floorY - 50, sz * (hl0 + 90)), Z, 70, 90, 10, Iron);
            Beam(m, new Vector3(0, floorY - 50, sz * (hl0 + 120)), new Vector3(0, floorY - 50, sz * (hl0 + 230)), Y, 50, 40, 8, Iron);
            HotelKit.Lathe(m, new Vector3(0, floorY - 50, sz * (hl0 + 230)), Y, X, Z, new[] { (0f, -25f), (40f, -25f), (40f, 25f), (0f, 25f) }, 6, _ => IronLight);
        }
        // the tub: its floor, four splayed sides (each its own plane), a rolled lip round its top, iron bands down its sides with rivets
        Vector3 B(float sx, float sz) => new(sx * hw0, floorY, sz * hl0);
        Vector3 T(float sx, float sz) => new(sx * hw1, top, sz * hl1);
        Face(m, CartRim, Y, B(-1, -1), B(1, -1), B(1, 1), B(-1, 1));
        foreach (var (a, b, n) in new[] { ((1f, -1f), (1f, 1f), X), ((-1f, 1f), (-1f, -1f), -X), ((-1f, 1f), (1f, 1f), Z), ((1f, -1f), (-1f, -1f), -Z) })
        {
            var normal = Vector3.Normalize(Vector3.Cross(T(b.Item1, b.Item2) - B(b.Item1, b.Item2), B(a.Item1, a.Item2) - B(b.Item1, b.Item2)));
            if (Vector3.Dot(normal, n) < 0) normal = -normal;
            Face(m, CartRed, normal, B(a.Item1, a.Item2), B(b.Item1, b.Item2), T(b.Item1, b.Item2), T(a.Item1, a.Item2));
            // (its inside, seen over the lip)
            Face(m, CartRim, -normal, B(a.Item1, a.Item2) + normal * -6, B(b.Item1, b.Item2) + normal * -6, T(b.Item1, b.Item2) + normal * -6, T(a.Item1, a.Item2) + normal * -6);
        }
        // the lip
        foreach (var sz in new[] { -1f, 1f }) Beam(m, new Vector3(-hw1 - 20, top, sz * (hl1 + 10)), new Vector3(hw1 + 20, top, sz * (hl1 + 10)), Z, 50, 50, 12, IronLight);
        foreach (var sx in new[] { -1f, 1f }) Beam(m, new Vector3(sx * (hw1 + 10), top, -hl1 - 30), new Vector3(sx * (hw1 + 10), top, hl1 + 30), X, 50, 50, 12, IronLight);
        // the bands down its sides (+x side and the ends), rivets on them
        foreach (var f in new[] { -0.45f, 0.45f })
        {
            var b0 = Vector3.Lerp(B(1, f), B(1, f), 0.5f); var t0 = T(1, f);
            Beam(m, b0 + X * 8, t0 + X * 8 - Y * 20, Z, 60, 14, 0, Iron);
            foreach (var t in new[] { 0.3f, 0.75f }) Bolt(m, Vector3.Lerp(b0, t0, t) + X * 16, Vector3.Normalize(new Vector3(1, -0.15f, 0)), 13, IronLight);
        }
        foreach (var fx in new[] { -0.5f, 0.5f })
        {
            var b0 = B(fx, 1); var t0 = T(fx, 1);
            Beam(m, b0 + Z * 8, t0 + Z * 8 - Y * 20, X, 60, 14, 0, Iron);
        }
        // the load, heaped over the lip
        if (eggs)
        {
            // (two rows along the tub, a third between them on top: what shows over the lip)
            var k = 0;
            foreach (var (x, y, zs) in new[] { (-120f, top + 10, new[] { -320f, -110f, 100f, 310f }), (120f, top + 10, new[] { -300f, -90f, 120f, 330f }), (0f, top + 110, new[] { -210f, 0f, 210f }) })
                foreach (var z in zs)
                {
                    var c = new Vector3(x, y, z);
                    var f = (k++ % 3) == 1 ? Chrome : Brass;
                    HotelKit.Orb(m, c, 92, f, 6, 4, 1.3f);
                    if (k % 2 == 0) HotelKit.Lathe(m, c - Y * 10, Y, X, Z, new[] { (96f, 0f), (96f, 22f) }, 6, _ => Iron);
                }
        }
        else
        {
            for (var i = 0; i < 3; i++)
                for (var j = 0; j < 2; j++)
                    HotelKit.Cushion(m, new Vector3((j - 0.5f) * 270, top + 40 + (i % 2) * 40, (i - 1) * 300), new Vector3(140, 110, 170), 3f, (i + j) % 2 == 0 ? Hessian : HessianDark, 8, 4);
        }
        return m;
    }

    // ---- crates: slatted boards round a frame, the corners' posts, iron corner plates, a stencilled mark
    private static void Crate(CarMesh m, Vector3 foot, Vector3 size, int seed)
    {
        var h = size / 2;
        var c = foot + Y * h.Y;
        var wood = seed % 2 == 0 ? Board : BoardOld;
        // the crate's boarded core, the slats over it on the sides the camera sees (south, east: three bands each), the frame's posts at the
        // corners it sees, its top boards
        HotelKit.HardBox(m, c, size - new Vector3(30, 30, 30), BoardOld);
        foreach (var (n, u, half, across) in new[] { (Z, X, h.Z, h.X), (X, Z, h.X, h.Z) })
            for (var k = 0; k < 3; k++)
            {
                var y0 = foot.Y + 20 + k * (size.Y - 40) / 3; var y1 = y0 + (size.Y - 40) / 3 - 24;
                var mid = c + n * half;
                Beam(m, new Vector3(0, (y0 + y1) / 2, 0) + new Vector3(mid.X, 0, mid.Z) - u * (across - 40), new Vector3(0, (y0 + y1) / 2, 0) + new Vector3(mid.X, 0, mid.Z) + u * (across - 40), n, y1 - y0, 30, 5, wood, EndGrain);
            }
        foreach (var (sx, sz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f) })
            Post(m, foot + new Vector3(sx * (h.X - 30), 0, sz * (h.Z - 30)), foot.Y + size.Y, 70, 70, 10, TimberDark);
        for (var k = 0; k < 4; k++)
        {
            var x0 = -h.X + 20 + k * (size.X - 40) / 4; var x1 = x0 + (size.X - 40) / 4 - 16;
            Beam(m, new Vector3(foot.X + (x0 + x1) / 2, foot.Y + size.Y + 14, foot.Z - h.Z + 20), new Vector3(foot.X + (x0 + x1) / 2, foot.Y + size.Y + 14, foot.Z + h.Z - 20), X, x1 - x0, 28, 0, wood, EndGrain);
        }
        // the stencil on its front: a dark circle and a bar
        var front = c + Z * (h.Z + 20);
        Glow(m, 1 * 16 + 0, Z, front + new Vector3(-90, -40, 0), front + new Vector3(90, -40, 0), front + new Vector3(90, 40, 0), front + new Vector3(-90, 40, 0));
    }
    private static CarMesh BuildCrates()
    {
        var m = new CarMesh("crates", new[] { -1 }) { Limit = 1100 };
        Crate(m, new Vector3(-240, 0, 0), new Vector3(460, 420, 460), 1);
        Crate(m, new Vector3(250, 0, 40), new Vector3(420, 380, 420), 2);
        Crate(m, new Vector3(-170, 460, 10), new Vector3(400, 360, 400), 3);
        return m;
    }

    // ---- barrels: staves (a lathe of many sides, bellied), three iron hoops, the lid's rim; one lying on its side on chocks
    private static void Barrel(CarMesh m, Vector3 foot, Vector3 axis, Vector3 u, Vector3 v, float r, float tall, Finish wood)
    {
        var profile = new[] { (0f, 0f), (r * 0.86f, 0f), (r * 0.92f, tall * 0.15f), (r, tall * 0.5f), (r * 0.92f, tall * 0.85f), (r * 0.86f, tall), (r * 0.74f, tall), (r * 0.74f, tall - 20), (0f, tall - 20) };
        HotelKit.Lathe(m, foot, axis, u, v, profile, 10, k => k == 6 ? EndGrain : k == 7 ? TimberDark : wood);
        foreach (var t in new[] { 0.12f, 0.36f, 0.64f, 0.88f })
        {
            var rr = t < 0.5f ? r * (0.86f + (1 - 0.86f) * t * 2) : r * (1 - (1 - 0.86f) * (t - 0.5f) * 2);
            HotelKit.Lathe(m, foot + axis * (tall * t - 18), axis, u, v, new[] { (rr + 10, 0f), (rr + 10, 36f) }, 10, _ => Iron);
        }
    }
    private static CarMesh BuildBarrels(bool lying)
    {
        var m = new CarMesh("barrels", new[] { -1 }) { Limit = 1100 };
        Barrel(m, new Vector3(-250, 0, -60), Y, X, Z, 230, 780, BoardOld);
        Barrel(m, new Vector3(230, 0, 60), Y, X, Z, 215, 740, Board);
        if (lying)
        {
            // (on its side in front, along x, on two chocks)
            var foot = new Vector3(-120, 230, 300);
            foreach (var dx in new[] { 80f, 560f }) HotelKit.BevelBox(m, foot + new Vector3(dx, -190, 0), new Vector3(90, 80, 360), 10, TimberDark);
            Barrel(m, foot, X, Z, Y, 215, 720, Board);
        }
        return m;
    }

    // ---- sacks of feed: hessian, soft (cushions), their necks tied, piled three and two
    private static CarMesh BuildSacks()
    {
        var m = new CarMesh("sacks", new[] { -1 }) { Limit = 1100 };
        var places = new[] { (-260f, 0f, -80f, 0), (60f, 0f, -110f, 1), (330f, 0f, 60f, 2), (-120f, 200f, -60f, 3), (200f, 200f, -40f, 4), (-300f, 0f, 220f, 5) };
        foreach (var (x, y, z, k) in places)
        {
            var c = new Vector3(x, y + 110, z);
            HotelKit.Cushion(m, c, new Vector3(170, 110, 230), 2.6f, k % 2 == 0 ? Hessian : HessianDark, 10, 5);
            HotelKit.Lathe(m, c + new Vector3(0, 40, 220), Z, X, Y, new[] { (50f, 0f), (36f, 40f), (46f, 60f), (0f, 70f) }, 6, _ => HessianDark);
        }
        return m;
    }

    // ---- the sump pump: a cast iron body on its skid, its motor's ribbed drum, the outlet pipe up, a hose coiled on the floor by it
    private static CarMesh BuildPump()
    {
        var m = new CarMesh("the sump pump", new[] { -1 }) { Limit = 1100 };
        var green = new Finish(8 * 16 + 2, 0.9f);
        // the skid
        foreach (var sz in new[] { -1f, 1f }) Beam(m, new Vector3(-330, 50, sz * 180), new Vector3(330, 50, sz * 180), Y, 100, 100, 14, TimberDark, EndGrain);
        HotelKit.BevelBox(m, new Vector3(0, 115, 0), new Vector3(560, 30, 420), 6, Iron);
        // the motor: a ribbed drum along x, its end caps, the terminal box
        HotelKit.Lathe(m, new Vector3(-280, 330, 0), X, Z, Y, new[] { (0f, 0f), (120f, 0f), (150f, 30f), (150f, 60f), (165f, 70f), (150f, 80f), (165f, 130f), (150f, 140f), (165f, 190f), (150f, 200f), (150f, 260f), (120f, 280f), (0f, 280f) }, 10, k => k < 2 || k > 9 ? Iron : green);
        HotelKit.BevelBox(m, new Vector3(-140, 520, 0), new Vector3(130, 70, 110), 12, green);
        // the pump's volute and its outlet pipe up and over
        HotelKit.Lathe(m, new Vector3(30, 330, 0), X, Z, Y, new[] { (0f, 0f), (190f, 0f), (210f, 40f), (210f, 130f), (180f, 170f), (0f, 170f) }, 10, _ => green);
        // (up from it and back to the wall, where the main runs)
        Tube(m, new[] { new Vector3(110, 420, 0), new Vector3(110, 700, 0), new Vector3(110, 820, -40), new Vector3(110, 880, -160), new Vector3(110, 890, -300) }, 52, Iron, 6);
        HotelKit.Lathe(m, new Vector3(110, 400, 0), Y, X, Z, new[] { (0f, 0f), (82f, 0f), (82f, 40f), (0f, 40f) }, 8, _ => IronLight);
        // the hose: from the volute's foot out and round on the floor in a loose coil
        var coil = Enumerable.Range(0, 22).Select(i =>
        {
            var a = i * 0.5f;
            var r = 260 - i * 5f;
            return new Vector3(-60 + MathF.Cos(a) * r * 0.9f, 40 + i * 1.5f, 140 + MathF.Sin(a) * r * 0.6f);
        }).Prepend(new Vector3(120, 240, 120)).ToArray();
        Tube(m, coil, 34, Rubber, 5);
        return m;
    }

    // ---- the tool rack against the far wall: two uprights, a rail with pegs, shovels, picks, a sledge hammer, a lantern on its peg; a
    // shelf with a bucket at its foot
    private static CarMesh BuildToolRack()
    {
        var m = new CarMesh("the tool rack", new[] { -1 }) { Limit = 1100 };
        foreach (var sx in new[] { -1f, 1f }) Post(m, new Vector3(sx * 560, 0, -60), 1480, 110, 110, 14, Timber);
        AlongX(m, -620, 620, 1300, -40, 120, 60, 10, Timber);
        AlongX(m, -620, 620, 260, -30, 40, 260, 8, BoardOld);
        // the tools, leant on the rail: handles, their iron heads
        var tools = new[] { (-430f, 0), (-260f, 1), (-90f, 0), (80f, 2), (250f, 1), (420f, 3) };
        foreach (var (x, kind) in tools)
        {
            var foot = new Vector3(x - 60, 300, 60);
            var top = new Vector3(x, 1420, -20);
            Beam(m, foot, top, Z, 36, 36, 8, Board, EndGrain);
            switch (kind)
            {
                case 0:   // a shovel: its blade at the foot
                    Face(m, Steel, Vector3.Normalize(new Vector3(0, 0.1f, 1)), foot + new Vector3(-90, -10, 14), foot + new Vector3(90, -10, 14), foot + new Vector3(70, 230, 10), foot + new Vector3(-70, 230, 10));
                    Beam(m, top - Y * 10, top + Y * 70, Z, 90, 30, 6, Board, EndGrain);
                    break;
                case 1:   // a pick: its head across the top
                    Beam(m, top + new Vector3(-260, -60, 8), top + new Vector3(0, 30, 8), Z, 40, 50, 8, Iron);
                    Beam(m, top + new Vector3(0, 30, 8), top + new Vector3(260, -60, 8), Z, 40, 50, 8, Iron);
                    break;
                case 2:   // a sledge hammer
                    HotelKit.BevelBox(m, top + new Vector3(0, 40, 10), new Vector3(240, 100, 100), 16, Iron);
                    break;
                default:  // a crowbar beside its handle
                    Beam(m, foot + new Vector3(60, -40, 40), top + new Vector3(30, 40, 30), Z, 30, 30, 6, Iron);
                    break;
            }
        }
        // the lantern on a peg at the rail's end, its glass glowing; the bucket on the shelf
        var lan = new Vector3(560, 1100, 60);
        Beam(m, lan + Y * 200 - Z * 80, lan + Y * 200, X, 24, 24, 0, Iron);
        HotelKit.Lathe(m, lan + Y * 120, -Y, X, Z, new[] { (0f, -40f), (30f, -30f), (75f, 10f), (65f, 20f) }, 6, _ => Iron);
        GlowOrb(m, lan, 54, Bulb, BulbHot, 6, 1.5f);
        HotelKit.Turned(m, lan - Y * 100, new[] { (0f, 0f), (58f, 0f), (58f, 24f), (0f, 24f) }, 6, Iron);
        HotelKit.Turned(m, new Vector3(-300, 280, -20), new[] { (0f, 0f), (110f, 0f), (140f, 220f), (128f, 222f), (118f, 40f), (0f, 40f) }, 10, IronLight);
        return m;
    }

    // ---- a cable drum: two wooden flanges (their boards, an iron rim), the barrel between wound with black cable, standing on its rim
    // across x, a chock either side
    private static CarMesh BuildCableDrum()
    {
        var m = new CarMesh("a cable drum", new[] { -1 }) { Limit = 1100 };
        const float r = 400, w = 300;
        var hub = new Vector3(0, r + 10, 0);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Lathe(m, hub + X * s * (w / 2), X * s, Z, Y, new[] { (0f, 0f), (r, 0f), (r, 50f), (90f, 50f), (70f, 70f), (0f, 70f) }, 12, k => k == 0 ? Board : k == 1 ? EndGrain : k < 4 ? BoardOld : Iron);
            HotelKit.Lathe(m, hub + X * s * (w / 2 + 2), X * s, Z, Y, new[] { (r + 6, 0f), (r + 6, 54f) }, 12, _ => Iron);
        }
        HotelKit.Lathe(m, hub - X * (w / 2), X, Z, Y, new[] { (300f, 0f), (330f, 30f), (335f, w / 2), (330f, w - 30), (300f, w) }, 12, _ => Rubber);
        // the cable's loose end off the drum and down to the floor
        Tube(m, new[] { hub + new Vector3(80, -250, 260), new Vector3(120, 60, 420), new Vector3(220, 24, 560), new Vector3(420, 24, 600) }, 18, Rubber, 4);
        foreach (var s in new[] { -1f, 1f }) HotelKit.BevelBox(m, new Vector3(0, 50, s * 330), new Vector3(w + 80, 100, 110), 14, TimberDark);
        return m;
    }

    // ---- the mine telephone: a post, the oak box on it (its bell, its crank, the handset on its hook), a weatherproof hood over it
    private static CarMesh BuildTelephone()
    {
        var m = new CarMesh("the mine telephone", new[] { -1 }) { Limit = 1100 };
        HotelKit.BevelBox(m, new Vector3(0, 30, 0), new Vector3(240, 60, 240), 18, Stone);
        Post(m, new Vector3(0, 60, 0), 1480, 130, 130, 18, Timber);
        var box = new Vector3(0, 1050, 120);
        HotelKit.BevelBox(m, box, new Vector3(300, 420, 120), 22, PhoneRed);
        HotelKit.BevelBox(m, box + new Vector3(0, 280, -10), new Vector3(380, 40, 200), 10, Iron);
        // the twin bells on its front, the crank at its side, the handset hung on its hook
        foreach (var sx in new[] { -1f, 1f }) HotelKit.Lathe(m, box + new Vector3(sx * 70, 120, 60), Z, X, Y, new[] { (0f, 0f), (55f, 0f), (55f, 18f), (30f, 34f), (0f, 38f) }, 8, _ => Brass);
        Beam(m, box + new Vector3(150, 0, 0), box + new Vector3(210, 0, 0), Z, 26, 26, 0, Iron);
        Beam(m, box + new Vector3(210, 0, 0), box + new Vector3(210, -110, 0), Z, 24, 24, 0, Iron);
        HotelKit.Lathe(m, box + new Vector3(210, -110, -10), Z, X, Y, new[] { (0f, 0f), (22f, 0f), (22f, 60f), (0f, 60f) }, 6, _ => Rubber);
        Beam(m, box + new Vector3(-190, 150, 40), box + new Vector3(-190, -150, 40), Z, 50, 50, 14, Rubber);
        foreach (var sy in new[] { -1f, 1f }) HotelKit.Lathe(m, box + new Vector3(-190, sy * 170, 40), Y * sy, X, Z, new[] { (0f, 0f), (58f, 0f), (58f, 30f), (0f, 34f) }, 6, _ => Rubber);
        // a small notice under it
        HotelKit.BevelBox(m, box + new Vector3(0, -310, 0), new Vector3(220, 140, 20), 4, new Finish(2 * 16 + 4, 0.7f));
        Glow(m, PhoneRed.Colour + 4, Z, box + new Vector3(-80, -350, 12), box + new Vector3(80, -350, 12), box + new Vector3(80, -320, 12), box + new Vector3(-80, -320, 12));
        return m;
    }

    // ---- a bench: a thick plank on two trestles
    private static CarMesh BuildBench()
    {
        var m = new CarMesh("a bench", new[] { -1 }) { Limit = 1100 };
        AlongX(m, -600, 600, 410, 0, 60, 320, 12, BoardOld);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Beam(m, new Vector3(sx * 420, 0, sz * 150), new Vector3(sx * 460, 380, sz * 60), X, 70, 70, 10, Timber, EndGrain);
        foreach (var sx in new[] { -1f, 1f }) Beam(m, new Vector3(sx * 440, 200, -120), new Vector3(sx * 440, 200, 120), X, 60, 50, 8, TimberDark, EndGrain);
        return m;
    }

    // ---- a wheelbarrow along z: its steel tray, the wheel at its nose, legs, handles, a shovelful of earth in it
    private static CarMesh BuildBarrow()
    {
        var m = new CarMesh("a wheelbarrow", new[] { -1 }) { Limit = 1100 };
        var tray = new Finish(12 * 16 + 3, 0.9f);
        HotelKit.Lathe(m, new Vector3(0, 160, 430), X, Z, Y, new[] { (0f, -40f), (150f, -40f), (160f, -20f), (160f, 20f), (150f, 40f), (0f, 40f) }, 10, k => k == 1 || k == 3 ? Rubber : k == 2 ? Rubber : IronLight);
        foreach (var sx in new[] { -1f, 1f })
        {
            Beam(m, new Vector3(sx * 60, 160, 430), new Vector3(sx * 220, 420, -560), Y, 40, 40, 8, Timber, EndGrain);
            Beam(m, new Vector3(sx * 190, 330, -260), new Vector3(sx * 200, 0, -300), X, 34, 34, 6, Iron);
        }
        // the tray: a splayed box, open, its rolled rim
        Vector3 B(float sx, float sz) => new(sx * 160, 260 + (sz > 0 ? 40 : 0), sz * (sz > 0 ? 200 : 250) - 60);
        Vector3 T(float sx, float sz) => new(sx * 270, 480, sz * (sz > 0 ? 360 : 330) - 60);
        Face(m, tray, Y, B(-1, -1), B(1, -1), B(1, 1), B(-1, 1));
        foreach (var (a, b, n) in new[] { ((1f, -1f), (1f, 1f), X), ((-1f, 1f), (-1f, -1f), -X), ((-1f, 1f), (1f, 1f), Z), ((1f, -1f), (-1f, -1f), -Z) })
        {
            Face(m, tray, n + Y * 0.3f, B(a.Item1, a.Item2), B(b.Item1, b.Item2), T(b.Item1, b.Item2), T(a.Item1, a.Item2));
            Face(m, new Finish(12 * 16 + 1, 0.7f), -n + Y * 0.6f, B(a.Item1, a.Item2) - n * 8, B(b.Item1, b.Item2) - n * 8, T(b.Item1, b.Item2) - n * 8, T(a.Item1, a.Item2) - n * 8);
        }
        HotelKit.Cushion(m, new Vector3(0, 440, -50), new Vector3(200, 70, 260), 2.2f, new Finish(1 * 16 + 3, 0.9f), 8, 4);
        return m;
    }

    // ---- a pile of spare timber by the wall: props (round logs, their ends sawn) stacked along x in a pyramid, lagging boards on top
    private static CarMesh BuildTimberPile()
    {
        var m = new CarMesh("spare timber", new[] { -1 }) { Limit = 1100 };
        const float r = 85;
        for (var row = 0; row < 3; row++)
            for (var k = 0; k < 4 - row; k++)
            {
                var z = (k - (3 - row) / 2f) * (2 * r + 6);
                var y = r + row * r * 1.7f;
                var x0 = -820 + (Hash(row, k) % 80); var x1 = 820 - (Hash(k, row) % 90);
                HotelKit.Lathe(m, new Vector3(x0, y, z), X, Z, Y, new[] { (0f, 0f), (r - 8, 0f), (r, 10f), (r, x1 - x0 - 10), (r - 8, x1 - x0), (0f, x1 - x0) }, 7, i => i == 0 || i == 4 ? EndGrain : (row + k) % 2 == 0 ? Timber : TimberDark);
            }
        for (var k = 0; k < 3; k++)
            AlongX(m, -760 + k * 30, 720 - k * 40, r + 2 * r * 1.7f + r + 20 + k * 38, -120 + k * 110, 36, 190, 6, k % 2 == 0 ? Board : BoardOld);
        foreach (var sx in new[] { -1f, 1f }) Post(m, new Vector3(sx * 600, 0, 310), 380, 70, 70, 8, TimberDark);
        return m;
    }

    // ---- the fire point on the far wall: a red board, two buckets on hooks, an extinguisher, a sign
    private static CarMesh BuildFirePoint()
    {
        var m = new CarMesh("the fire point", new[] { -1 }) { Limit = 1100 };
        var red = new Finish(4 * 16 + 3, 0.9f);
        foreach (var sx in new[] { -1f, 1f }) Post(m, new Vector3(sx * 330, 0, -40), 1420, 90, 90, 12, Timber);
        HotelKit.BevelBox(m, new Vector3(0, 900, -20), new Vector3(760, 900, 40), 12, red);
        foreach (var sx in new[] { -1f, 1f })
        {
            var hook = new Vector3(sx * 200, 1200, 20);
            Beam(m, hook - Z * 20, hook + Z * 40, X, 24, 24, 0, Iron);
            HotelKit.Lathe(m, hook - Y * 330 + Z * 120, Y, X, Z, new[] { (0f, 0f), (90f, 0f), (120f, 280f), (112f, 282f), (104f, 40f), (0f, 40f) }, 8, _ => red);
            Sagging(m, hook + Z * 40 + X * -100, hook + Z * 40 + X * 100, -60, 8, Iron, 4, 3);
        }
        HotelKit.Turned(m, new Vector3(0, 480, 90), new[] { (0f, 0f), (80f, 0f), (90f, 20f), (90f, 360f), (60f, 420f), (30f, 430f), (30f, 470f), (0f, 470f) }, 8, red);
        Beam(m, new Vector3(30, 930, 90), new Vector3(130, 900, 150), Y, 30, 30, 6, Rubber);
        // its sign over it: a white bar on the red (unlit)
        Glow(m, 3 * 16 + 13, Z, new Vector3(-250, 1260, 4), new Vector3(250, 1260, 4), new Vector3(250, 1320, 4), new Vector3(-250, 1320, 4));
        return m;
    }
}

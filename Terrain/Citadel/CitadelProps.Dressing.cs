using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Stella Entities' dressing room behind the catwalk's door (StellaRooms.Backstage -- the user, 2026-11-16: "The doorway at the end of the
// catwalk needs to go into an area where the performers get changed, it currently connects to the office. It doesn't appear that we've
// created a back stage changing area yet so we'll have to do so"): its furniture, each body standing on the floor at its origin, its front
// towards +z (an actor's beta 0 looks along +z):
//   - a dressing table (DressingTable): a long top on its legs, three tall mirrors along its back each ringed with bulbs, make-up and
//     bottles before them;
//   - a costume rail (CostumeRail): two uprights on feet, a bar, the performers' costumes hanging from it, sequins and feathers;
//   - a folding screen (FoldingScreen): three panels zig-zag, red velvet in gilt frames, a garment thrown over its top;
//   - a row of lockers (Lockers): four steel doors, vents and handles.
internal static partial class CitadelProps
{
    public const int DressingTable = 162, CostumeRail = 163, FoldingScreen = 164, Lockers = 165;
    private const int DressWood = 1 * 16 + 4, DressWoodDark = 1 * 16 + 1, MirrorGlass = 3 * 16 + 3, Frame = 6 * 16 + 6, MirrorBulb = 6 * 16 + 15,
        Velvet = 4 * 16 + 4, LockerSteel = 3 * 16 + 8, LockerDark = 3 * 16 + 3;
    // (the costumes' colours: a red, a pink, the gold, a teal, a purple, a white)
    private static readonly int[] CostumeColours = { 4 * 16 + 8, 4 * 16 + 13, 6 * 16 + 10, 10 * 16 + 8, 13 * 16 + 6, 0 * 16 + 14 };

    // (its half length; and its box the scene's way round, the actor turned 1024 against the west wall -- the body's own square box, the
    // average of its length and depth, reached a cell out into the room)
    public const float DressTableHalf = 1700;
    // (and the room's other furniture the same: each one's own footprint, the scene's way round as each stands -- the costume rail along x
    // (beta 0), the folding screen's panels along z (3072), the lockers along x (0). The bodies' square boxes, as deep as they were long,
    // took in the performer standing before the rail: the sort drew its upright over her legs -- the user, 2026-11-17, "the latest stripper
    // is still partly transparent")
    private static short[]? DressingBox(int generic) => generic switch
    {
        DressingTable => new short[] { -300, 0, -(short)(DressTableHalf + 20), 300, 1600, (short)(DressTableHalf + 20) },
        CostumeRail => new short[] { -690, 0, -220, 690, 1550, 220 },
        FoldingScreen => new short[] { -200, 0, -800, 200, 1600, 800 },
        Lockers => new short[] { -820, 0, -250, 820, 1800, 250 },
        _ => null,
    };

    // (remodelled 2026-12-03, the club's total revisit -- E:/dump/TEMP/dec03/club/CLUB_REMODEL_SPEC.md: the same footprints and heights,
    // modelled the Imperial Hotel's way, HotelKit)
    private static readonly Finish DressWoodF = new(20, 1f), DressWoodTopF = new(21, 1f), DressWoodDarkF = new(18, 0.9f), DressGiltF = new(100, 1f),
        DressMirrorF = new(185, 0.7f), DressChromeF = new(52, 1f), DressSteelF = new(179, 0.9f), DressSteelTopF = new(180, 0.95f);
    // (the costumes' finishes: a red, a pink, the gold, a teal, a vivid purple, a white)
    private static readonly Finish[] CostumeF = { new(66, 1f), new(70, 0.9f), new(99, 1f), new(161, 0.95f), new(3, 1f), new(39, 0.8f) };

    public static Body BuildDressingTable(byte[] header)
    {
        var m = new CarMesh("the dressing table", new[] { -1 }) { Limit = 1100 };
        const float W = DressTableHalf, D = 280, Top = 720, Slab = 50, Apron = 140;
        // the top, its edges bevelled; under it an apron, its front four raised drawer fronts with brass knobs
        HotelKit.BevelBox(m, new Vector3(0, Top - Slab / 2, 0), new Vector3(2 * W, Slab, 2 * D), 16, DressWoodF, DressWoodTopF);
        HotelKit.HardBox(m, new Vector3(0, Top - Slab - Apron / 2, -20), new Vector3(2 * W - 100, Apron, 2 * D - 80), DressWoodDarkF);
        foreach (var k in Enumerable.Range(0, 4))
        {
            var x = -W + 50 + (2 * W - 100) * (k + 0.5f) / 4;
            ClubRaised(m, new Vector3(x, Top - Slab - Apron / 2, D - 60), (2 * W - 100) / 8 - 6, Apron / 2 - 8, 16, 14, DressWoodF);
            HotelKit.Orb(m, new Vector3(x, Top - Slab - Apron / 2, D - 60 + 34), 18, ClubBrassF, 6, 3);
        }
        // four turned legs, tapering to a bulb foot
        (float, float)[] leg = { (0, 0), (20, 0), (27, 18), (18, 52), (24, 80), (34, 400), (40, 430), (32, 456), (36, Top - Slab - Apron), (0, Top - Slab - Apron) };
        foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                HotelKit.Turned(m, new Vector3(sx * (W - 90), 0, sz * (D - 90)), leg, 6, DressWoodDarkF);
        // the four mirrors along its back: a gilt frame moulded round the glass, bulbs round its top and sides -- and before each, the
        // performers' things: scent, powder, a lipstick
        const float MirrorW = 300, MirrorH = 780, Back = -D + 50;
        (float, float)[] frame = { (0, 0), (0, 22), (20, 40), (48, 34), (62, 0) };
        var k2 = 0;
        foreach (var mx in new[] { -3 * W / 4, -W / 4, W / 4, 3 * W / 4 })
        {
            ClubFrame(m, new Vector3(mx, Top + 62 + MirrorH / 2, Back), MirrorW, MirrorH / 2, frame, DressGiltF, DressMirrorF);
            for (var k = 0; k <= 4; k++)
            {
                var y = Top + 120 + k * (MirrorH - 120) / 4f;
                m.Sphere(m.P(0, new Vector3(mx - MirrorW - 30, y, Back + 52)), 26, MirrorBulb);
                m.Sphere(m.P(0, new Vector3(mx + MirrorW + 30, y, Back + 52)), 26, MirrorBulb);
            }
            for (var k = 1; k <= 3; k++)
                m.Sphere(m.P(0, new Vector3(mx - MirrorW + k * MirrorW / 2, Top + 80 + MirrorH + 30, Back + 52)), 26, MirrorBulb);
            // a bottle of scent with a ball stopper, and by turns a powder box or a lipstick
            var bottle = k2 % 2 == 0 ? new Finish(161, 0.7f) : new Finish(69, 0.8f);
            HotelKit.Turned(m, new Vector3(mx + 170, Top, 10), new[] { (0f, 0f), (42f, 0f), (48f, 14f), (48f, 92f), (34f, 114f), (14f, 124f), (14f, 146f), (0f, 146f) }, 6, bottle);
            HotelKit.Orb(m, new Vector3(mx + 170, Top + 146, 10), 24, DressGiltF, 6, 3);
            if (k2 % 2 == 0)
                HotelKit.Turned(m, new Vector3(mx - 150, Top, 50), new[] { (0f, 0f), (74f, 0f), (80f, 14f), (74f, 34f), (0f, 38f) }, 8, new Finish(72, 0.8f));
            else
                HotelKit.Lathe(m, new Vector3(mx - 90, Top, 60), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (0f, 0f), (18f, 0f), (18f, 64f), (13f, 68f), (13f, 96f), (0f, 108f) },
                               6, k => k < 2 ? DressGiltF : new Finish(66, 1f));
            k2++;
        }
        return m.ToBody(header);
    }

    public static Body BuildCostumeRail(byte[] header)
    {
        var m = new CarMesh("the costume rail", new[] { -1 }) { Limit = 1100 };
        const float W = 650, High = 1500;
        // chrome: two upright tubes on feet with ball casters, the bar across their tops, ball ends past them
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.Rod(m, new Vector3(sx * W, 56, 0), new Vector3(sx * W, High + 10, 0), 22, DressChromeF);
            HotelKit.Rod(m, new Vector3(sx * W, 56, -205), new Vector3(sx * W, 56, 205), 20, DressChromeF);
            foreach (var sz in new[] { -1f, 1f }) HotelKit.Orb(m, new Vector3(sx * W, 0, sz * 190) + new Vector3(0, 28, 0), 28, new Finish(48, 0.6f), 6, 3);
            HotelKit.Orb(m, new Vector3(sx * (W + 34), High, 0), 32, DressChromeF, 6, 3);
        }
        HotelKit.Rod(m, new Vector3(-W - 10, High, 0), new Vector3(W + 10, High, 0), 20, DressChromeF);
        // the costumes: each a short dress on a hanger -- a turned shape, oval across, its bodice, a gold belt, the skirt flaring to a gold
        // hem -- turned a little each way, sequins on it
        (float, float)[] dress = { (0, 0), (60, 4), (104, 40), (98, 150), (80, 300), (76, 352), (96, 432), (150, 630), (196, 790), (200, 824) };
        for (var k = 0; k < 6; k++)
        {
            var x = -W + 170 + k * (2 * W - 340) / 5f;
            var z = (k % 2 == 0 ? 1 : -1) * 30;
            var turn = (k % 3 - 1) * 0.22f;
            var u = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn));
            var v = new Vector3(-MathF.Sin(turn), 0, MathF.Cos(turn)) * 0.42f;
            var neck = High - 120;
            HotelKit.Rod(m, new Vector3(x, High + 26, z), new Vector3(x, neck + 26, z), 8, ClubBrassF, 4);
            HotelKit.Rod(m, new Vector3(x, neck + 16, z) - u * 112, new Vector3(x, neck + 16, z) + u * 112, 14, DressWoodF, 4);
            var f = CostumeF[k];
            HotelKit.Lathe(m, new Vector3(x, neck, z), -Vector3.UnitY, u, v, dress, 8, b => b is 4 or 8 ? DressGiltF : f);
            for (var q = 0; q < 5; q++)
            {
                var a = q * 1.3f + k;
                var down = 200 + q * 110f;
                var r = down < 300 ? 100 : down < 430 ? 80 : 80 + (down - 430) * 0.3f;
                m.Sphere(m.P(0, new Vector3(x, neck - down, z) + u * (MathF.Cos(a) * r * 0.8f) + Vector3.Normalize(v) * (r * 0.42f + 6)), 12, k == 2 ? 111 : 15);
            }
        }
        // a pink feather boa slung over the bar, its loop hanging
        for (var k = 0; k < 16; k++)
        {
            var t = k / 15f;
            m.Sphere(m.P(0, new Vector3(-W + 80 + t * 560, High - 20 - 200 * MathF.Sin(MathF.PI * t), 50)), 42, k % 2 == 0 ? 79 : 78);
        }
        return m.ToBody(header);
    }

    public static Body BuildFoldingScreen(byte[] header)
    {
        var m = new CarMesh("the folding screen", new[] { -1 }) { Limit = 1100 };
        const float Panel = 520, High = 1600, Zig = 160;
        // three panels zig-zag along x: each padded red velvet, deep-buttoned, between gilt rails; turned gilt posts at the hinges with
        // finials; a pink silk robe thrown over its top, a black stocking hung on it
        var xs = new[] { -1.5f * Panel, -0.5f * Panel, 0.5f * Panel, 1.5f * Panel };
        var zs = new[] { 0f, Zig, 0f, Zig };
        for (var k = 0; k < 3; k++)
        {
            var a = new Vector3(xs[k], 0, zs[k]);
            var b = new Vector3(xs[k + 1], 0, zs[k + 1]);
            var d = Vector3.Normalize(b - a);
            var len = (b - a).Length();
            var kk = k;
            ClubPlace(m, (a + b) / 2, new Vector3(-d.Z, 0, d.X), () =>
            {
                HotelKit.Cushion(m, new Vector3(0, 810, 0), new Vector3(len / 2 - 44, 640, 30), 8, ClubVelvetF, 12, 5);
                for (var row = 0; row < 5; row++)
                    for (var col = 0; col < 3 - row % 2; col++)
                        m.Sphere(m.P(0, new Vector3((col - (2 - row % 2) / 2f) * len / 3.4f, 330 + row * 240, 34)), 12, 65);
                HotelKit.Rod(m, new Vector3(-len / 2, 140, 0), new Vector3(len / 2, 140, 0), 24, DressGiltF);
                HotelKit.Rod(m, new Vector3(-len / 2, High - 100, 0), new Vector3(len / 2, High - 100, 0), 24, DressGiltF);
                if (kk == 0)
                {
                    var silk = new Finish(89, 0.7f);
                    HotelKit.Rod(m, new Vector3(-150, High - 66, 0), new Vector3(130, High - 66, 0), 36, silk);
                    HotelKit.Drape(m, new Vector3(-150, High - 66, 34), new Vector3(130, High - 66, 34), 460, 3, 30, Vector3.UnitZ, silk, new[] { 1f, 0.94f, 0.86f });
                    HotelKit.Drape(m, new Vector3(130, High - 66, -34), new Vector3(-150, High - 66, -34), 320, 3, 30, -Vector3.UnitZ, silk, new[] { 1f, 0.94f });
                }
                if (kk == 2)
                {
                    var nylon = new Finish(48, 0.5f);
                    HotelKit.Rod(m, new Vector3(-40, High - 70, 32), new Vector3(-10, High - 560, 40), 17, nylon, 4);
                    HotelKit.Rod(m, new Vector3(-10, High - 560, 40), new Vector3(60, High - 610, 44), 19, nylon, 4);
                }
            });
        }
        for (var k = 0; k < 4; k++) HotelKit.Post(m, new Vector3(xs[k], 0, zs[k]), High - 60, 22, 1, DressGiltF);
        return m.ToBody(header);
    }

    public static Body BuildLockers(byte[] header)
    {
        var m = new CarMesh("the lockers", new[] { -1 }) { Limit = 1100 };
        const float Each = 400, High = 1800, D = 220;
        var w = 2 * Each;
        // painted steel: a recessed plinth, the sides, a bevelled top; four doors filling its front, each a raised panel with louvres at
        // its head, a chrome handle, a brass-framed name card -- one locked with a padlock
        HotelKit.HardBox(m, new Vector3(0, 40, -20), new Vector3(2 * w - 40, 80, 2 * D - 60), new Finish(48, 0.5f));
        foreach (var s in new[] { -1f, 1f }) HotelKit.HardBox(m, new Vector3(s * (w - 15), High / 2, -12), new Vector3(30, High - 40, 2 * D - 24), DressSteelF);
        HotelKit.BevelBox(m, new Vector3(0, High - 25, 0), new Vector3(2 * w + 20, 50, 2 * D), 14, DressSteelF, DressSteelTopF);
        const float DoorLow = 80, DoorHigh = High - 50, Face = D - 24;
        for (var k = 0; k < 4; k++)
        {
            var x = -w + 30 + (k + 0.5f) * (2 * w - 60) / 4;
            var hw = (2 * w - 60) / 8;
            ClubRaised(m, new Vector3(x, (DoorLow + DoorHigh) / 2, Face), hw - 3, (DoorHigh - DoorLow) / 2 - 3, 14, 10, DressSteelF);
            for (var v = 0; v < 5; v++)
            {
                var y = DoorHigh - 200 - v * 46;
                var z = Face + 14;
                HotelKit.Unlit(m, 48, Vector3.UnitZ, new Vector3(x - hw + 60, y - 12, z + 1), new Vector3(x + hw - 60, y - 12, z + 1), new Vector3(x + hw - 60, y + 10, z + 1), new Vector3(x - hw + 60, y + 10, z + 1));
                HotelKit.Face(m, DressSteelTopF, new Vector3(0, 1, 1.2f), new Vector3(x - hw + 60, y + 10, z + 1), new Vector3(x + hw - 60, y + 10, z + 1), new Vector3(x + hw - 60, y + 22, z + 14), new Vector3(x - hw + 60, y + 22, z + 14));
            }
            HotelKit.Rod(m, new Vector3(x + hw - 60, 840, Face + 34), new Vector3(x + hw - 60, 990, Face + 34), 13, DressChromeF);
            ClubFrame(m, new Vector3(x, DoorHigh - 110, Face + 17), 70, 26, new[] { (0f, 0f), (0f, 8f), (10f, 8f), (12f, 0f) }, ClubBrassF, new Finish(41, 0.6f));
            if (k == 2)
            {
                HotelKit.BevelBox(m, new Vector3(x + hw - 60, 720, Face + 40), new Vector3(70, 80, 30), 8, ClubBrassF);
                HotelKit.Lathe(m, new Vector3(x + hw - 60, 760, Face + 40), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (0f, 0f), (26f, 0f), (26f, 30f), (16f, 52f), (0f, 60f) }, 6, _ => DressChromeF);
            }
        }
        return m.ToBody(header);
    }
}

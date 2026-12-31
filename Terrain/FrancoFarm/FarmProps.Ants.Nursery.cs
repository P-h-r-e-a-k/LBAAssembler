using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.AntKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The ant floor's nursery and hatchling pens (the east, FarmRoom.Ants.cs's plan) -- the farm's calf hutches and calving pens, for ants:
// the brood's cribs (raised timber tubs on legs, straw in them, the fat cream larvae curled in the straw, a honey bowl on each rim) under a
// gantry of red heat lamps; the egg incubator (its window full of trays of eggs, its display and dials); south of them the hatchlings'
// pens on straw, an L of rails round them (a body to each side of it, its box a thin slice along it: he walks behind both, the young ants
// stand in front of both -- one body drawn into the background until 2026-12-31, he was drawn over its rails) and a fence between the two
// pens (its box a thin slice too) with a rack of honey-soaked straw, a bowl, a lamp post with two heat lamps.
internal static class AntNursery
{
    public const int Crib = 75, Incubator = 76, HatchFence = 77, HatchDivider = 78, HatchFenceWest = 203;

    // ---- the plan (the room's units): the cribs' gantries' middles, the incubator's, the hatchling pens' corner (their north-west: the L
    // of rails from it east and south) and their divider's middle
    public static readonly (int X, int Z)[] CribsAt = { (23200, 10300), (26000, 10300), (23200, 13000) };
    public static readonly (int X, int Z) IncubatorAt = (26300, 12900), PensCorner = (42 * 512, 32 * 512), DividerAt = (48 * 512, 32 * 512 + 3328);
    public const int PensEast = 54 * 512, PensSouth = 45 * 512, DividerHalf = 3328;
    // the heat lamps (x, z): two over each gantry's cribs, two on the pens' divider
    public const int CribOut = 680, HeatOut = 640;
    public static IEnumerable<(int X, int Z)> HeatLamps =>
        CribsAt.SelectMany(c => new[] { (c.X - CribOut, c.Z), (c.X + CribOut, c.Z) })
            .Concat(new[] { (DividerAt.X - HeatOut, DividerAt.Z), (DividerAt.X + HeatOut, DividerAt.Z) });

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies => new (int, string, Func<byte[], Body>)[]
    {
        (Crib, "the nursery's cribs and their heat lamps", BuildCribs),
        (Incubator, "the nursery's egg incubator", BuildIncubator),
        (HatchFence, "the hatchling pens' rails, north", h => BuildPensFence(h, false)),
        (HatchFenceWest, "the hatchling pens' rails, west, and their gate", h => BuildPensFence(h, true)),
        (HatchDivider, "the hatchling pens' divider", BuildPensDivider),
    };

    // (the cribs' box to the last of them south)
    public static short[]? Box(int generic) => generic switch
    {
        Crib => new short[] { -1460, 0, -420, 1460, 760, 540 },
        Incubator => new short[] { -540, 0, -380, 540, 1900, 380 },
        HatchFence => new short[] { -40, 0, -40, PensEast - 42 * 512, 1100, 40 },
        HatchFenceWest => new short[] { -40, 0, 40, 40, 1100, PensSouth - 32 * 512 },
        HatchDivider => new short[] { -50, 0, -DividerHalf, 50, 1100, DividerHalf },
        _ => null,
    };

    // ================================================================================================================================
    // Two cribs under a gantry (the origin the gantry's middle on the floor): each crib a timber tub on four legs -- its floor, its four
    // walls bevelled, a groove along the front, its rim capped -- straw in it, two larvae curled in the straw (fat cream grubs in bands, a
    // little brown head), a honey bowl hooked on its rim; the gantry's two posts and beam over both, a red heat lamp hung over each.
    private static Body BuildCribs(byte[] header)
    {
        const string name = "the nursery's cribs";
        var m = Mesh(name);
        const float Hx = 560, Hz = 360, Floor = 300, Rim = 680;
        foreach (var s in new[] { -1f, 1f })
        {
            var c = new Vector3(s * CribOut, 0, 0);
            foreach (var (lx, lz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                Hard(m, c + new Vector3(lx * (Hx - 50), Floor / 2, lz * (Hz - 50)), new Vector3(70, Floor, 70), 4, TimberDark);
            Hard(m, c + new Vector3(0, Floor + 25, 0), new Vector3(2 * Hx, 50, 2 * Hz), 4, TimberDark);
            // its walls
            Hard(m, c + new Vector3(0, (Floor + Rim) / 2, Hz - 25), new Vector3(2 * Hx, Rim - Floor, 50), 12, Board);
            Hard(m, c + new Vector3(0, (Floor + Rim) / 2, -Hz + 25), new Vector3(2 * Hx, Rim - Floor, 50), 12, Board);
            Hard(m, c + new Vector3(Hx - 25, (Floor + Rim) / 2, 0), new Vector3(50, Rim - Floor, 2 * Hz - 100), 12, Board);
            Hard(m, c + new Vector3(-Hx + 25, (Floor + Rim) / 2, 0), new Vector3(50, Rim - Floor, 2 * Hz - 100), 12, Board);
            Bar(m, c + new Vector3(-Hx + 30, (Floor + Rim) / 2, Hz + 2), c + new Vector3(Hx - 30, (Floor + Rim) / 2, Hz + 2), Y, 22, 10, 0, TimberDark);
            Bar(m, c + new Vector3(Hx + 2, (Floor + Rim) / 2, -Hz + 40), c + new Vector3(Hx + 2, (Floor + Rim) / 2, Hz - 40), Y, 22, 10, 0, TimberDark);
            // the straw in it, two larvae curled in it
            Face(m, Straw, Y, c + new Vector3(-Hx + 50, Floor + 120, -Hz + 50), c + new Vector3(Hx - 50, Floor + 120, -Hz + 50), c + new Vector3(Hx - 50, Floor + 120, Hz - 50), c + new Vector3(-Hx + 50, Floor + 120, Hz - 50));
            CurledLarva(m, c + new Vector3(-220, Floor + 200, -40), 0.4f + s * 0.3f);
            CurledLarva(m, c + new Vector3(230, Floor + 200, 40), 3.3f - s * 0.4f);
            // a honey bowl hooked on its south rim
            HotelKit.Lathe(m, c + new Vector3(s * 280, Rim - 90, Hz + 60), Y, X, Z, new[] { (0f, 0f), (70f, 0f), (110f, 90f), (116f, 110f) }, 8, _ => Steel);
            Face(m, Honey, Y, c + new Vector3(s * 280 - 80, Rim + 4, Hz - 20), c + new Vector3(s * 280 + 80, Rim + 4, Hz - 20), c + new Vector3(s * 280 + 80, Rim + 4, Hz + 140), c + new Vector3(s * 280 - 80, Rim + 4, Hz + 140));
        }
        // the gantry and its heat lamps
        foreach (var s in new[] { -1f, 1f }) Upright(m, new Vector3(s * 1400, 0, 0), 2000, 80, GalvDark);
        Bar(m, new Vector3(-1460, 2000, 0), new Vector3(1460, 2000, 0), Z, 90, 90, 14, Galv);
        foreach (var s in new[] { -1f, 1f })
            HangingLamp(m, new Vector3(s * CribOut, 1250, 0), 640, RedDark, HeatGlow, HeatHot, 150);
        return Done(m, header, name);
    }

    // a larva curled in the straw at c, turned `turn` (radians) about the up axis: a fat grub along a half circle, its segments in bands,
    // its little head at one end
    private static void CurledLarva(CarMesh m, Vector3 c, float turn)
    {
        var path = Enumerable.Range(0, 5).Select(i =>
        {
            var a = turn + i * 0.85f;
            return c + new Vector3(MathF.Cos(a) * 170, i == 0 || i == 4 ? -20 : 0, MathF.Sin(a) * 170);
        }).ToArray();
        DairyAnt.Tube(m, 0, path, new[] { 72f, 112f, 124f, 112f, 84f }, 7, i => i % 2 == 0 ? Larva.Colour : LarvaShade.Colour, Larva.Light, start: 40, end: 50);
        var d = Vector3.Normalize(path[0] - path[1]);
        DairyAnt.Ellipsoid(m, 0, path[0] + d * 70, new Vector3(-d.Z, 0, d.X) * 52, Y * 48, d * 50, 6, 3, _ => Timber.Colour + 1, Timber.Light);
    }

    // ================================================================================================================================
    // The egg incubator (its middle the origin on the floor): a cream enamelled cabinet on feet, built as its walls round an open window at
    // its front (its door's frame, the handle): inside, its back dark, five trays of eggs; on its head the control panel -- the display
    // (30, red), the lamps, two knobs -- and a vent grille on its east side
    private static Body BuildIncubator(byte[] header)
    {
        const string name = "the nursery's egg incubator";
        var m = Mesh(name);
        const float Hx = 500, Hz = 340, Bottom = 80, Top = 1880;
        foreach (var (fx, fz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            Hard(m, new Vector3(fx * (Hx - 60), Bottom / 2, fz * (Hz - 60)), new Vector3(80, Bottom, 80), 4, SteelDark);
        // the walls: its sides, its head, its foot, its back (the inside dark)
        Hard(m, new Vector3(-Hx + 30, (Bottom + Top) / 2, 0), new Vector3(60, Top - Bottom, 2 * Hz), 14, Enamel);
        Hard(m, new Vector3(Hx - 30, (Bottom + Top) / 2, 0), new Vector3(60, Top - Bottom, 2 * Hz), 14, Enamel);
        Hard(m, new Vector3(0, Top - 170, 0), new Vector3(2 * Hx, 340, 2 * Hz), 20, Enamel);
        Hard(m, new Vector3(0, Bottom + 60, 0), new Vector3(2 * Hx, 120, 2 * Hz), 10, Enamel);
        Face(m, HousingDark, Z, new Vector3(-Hx + 60, Bottom + 120, -Hz + 40), new Vector3(Hx - 60, Bottom + 120, -Hz + 40), new Vector3(Hx - 60, Top - 340, -Hz + 40), new Vector3(-Hx + 60, Top - 340, -Hz + 40));
        // the door's frame round the window, its handle
        var wz = Hz + 20;
        Bar(m, new Vector3(-Hx + 40, Bottom + 140, wz), new Vector3(-Hx + 40, Top - 350, wz), Z, 70, 40, 10, SteelDark);
        Bar(m, new Vector3(Hx - 40, Bottom + 140, wz), new Vector3(Hx - 40, Top - 350, wz), Z, 70, 40, 10, SteelDark);
        Bar(m, new Vector3(-Hx + 10, Top - 355, wz), new Vector3(Hx - 10, Top - 355, wz), Z, 70, 40, 10, SteelDark);
        Bar(m, new Vector3(-Hx + 10, Bottom + 135, wz), new Vector3(Hx - 10, Bottom + 135, wz), Z, 70, 40, 10, SteelDark);
        Pipe(m, 16, Steel, 6, 30, 6, new Vector3(Hx - 40, 850, wz + 20), new Vector3(Hx - 40, 850, wz + 70), new Vector3(Hx - 40, 1150, wz + 70), new Vector3(Hx - 40, 1150, wz + 20));
        // the trays of eggs
        for (var t = 0; t < 5; t++)
        {
            var ty = Bottom + 260 + t * 240;
            Hard(m, new Vector3(0, ty, 0), new Vector3(2 * Hx - 140, 24, 2 * Hz - 100), 4, Steel);
            for (var e = 0; e < 4; e++)
                DairyAnt.Ellipsoid(m, 0, new Vector3(-300 + e * 200 + (t % 2) * 50, ty + 70, 120), X * 52, Y * 56, Z * 52, 6, 3, _ => Larva.Colour, Larva.Light);
        }
        // the control panel on its head: the display, two lamps, two knobs
        var p = new Vector3(0, Top - 170, Hz + 2);
        Hard(m, p, new Vector3(2 * Hx - 120, 240, 20), 6, Housing);
        Lit(m, 3 * 16 + 1, Z, p + new Vector3(-300, -60, 12), p + new Vector3(0, -60, 12), p + new Vector3(0, 70, 12), p + new Vector3(-300, 70, 12));
        Text(m, "30", p + new Vector3(-240, 50, 14), X, -Y, 22, Z, LedRed);
        foreach (var (lx, c) in new[] { (80f, LedGreen), (170f, GlowAmber) })
            Lit(m, c, Z, p + new Vector3(lx - 20, 30, 12), p + new Vector3(lx + 20, 30, 12), p + new Vector3(lx + 20, 70, 12), p + new Vector3(lx - 20, 70, 12));
        foreach (var kx in new[] { 110f, 290f })
            HotelKit.Lathe(m, p + new Vector3(kx, -40, 10), Z, X, Y, new[] { (0f, 0f), (40f, 0f), (40f, 30f), (28f, 44f), (0f, 46f) }, 8, _ => RubberLight);
        // the vent grille on its east side
        for (var v = 0; v < 4; v++)
            Bar(m, new Vector3(Hx + 6, 1300 + v * 70, -200), new Vector3(Hx + 6, 1300 + v * 70, 200), Y, 30, 14, 0, SteelDark);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The hatchling pens' rails (the origin their north-west corner on the floor): along the north from it east to the room's rim, and (the
    // other body) down the west from it south to the rim -- posts, three rails -- a gate in the west side, the pens' board on the north
    // rails facing in
    private static Body BuildPensFence(byte[] header, bool west)
    {
        var name = west ? "the hatchling pens' rails, west" : "the hatchling pens' rails, north";
        var m = Mesh(name);
        float east = PensEast - PensCorner.X - 40, south = PensSouth - PensCorner.Z - 40;
        if (!west)
        {
            for (var x = 40f; x < east; x += 1020) Post(m, new Vector3(x, 0, 0), 1080, 36, Galv, 6);
            foreach (var rh in new[] { 340f, 660f, 980f }) Pipe(m, 22, Galv, 6, 0, -1, new Vector3(east, rh, 0), new Vector3(0, rh, 0));
            Sign(m, new Vector3(2600, 1200, 30), Z, 1100, 220, Board, "HATCHLINGS", 22, 4 * 16 + 2, TimberDark);
            return Done(m, header, name);
        }
        for (var z = 1060f; z < south; z += 1100) Post(m, new Vector3(0, 0, z), 1080, 36, Galv, 6);
        foreach (var rh in new[] { 340f, 660f, 980f }) Pipe(m, 22, Galv, 6, 0, -1, new Vector3(0, rh, 0), new Vector3(0, rh, 2000));
        // the west side's gate (shut), the rails on south of it
        const float G0 = 2100, G1 = 3300;
        Pipe(m, 20, RedPaint, 6, 50, 8, new Vector3(20, 140, G0), new Vector3(20, 960, G0), new Vector3(20, 960, G1), new Vector3(20, 140, G1), new Vector3(20, 140, G0 + 20));
        foreach (var rh in new[] { 410f, 690f }) Pipe(m, 15, RedPaint, 5, 0, -1, new Vector3(20, rh, G0), new Vector3(20, rh, G1));
        Post(m, new Vector3(0, 0, G0 - 60), 1080, 36, Galv, 6);
        Post(m, new Vector3(0, 0, G1 + 60), 1080, 36, Galv, 6);
        foreach (var rh in new[] { 340f, 660f, 980f }) Pipe(m, 22, Galv, 6, 0, -1, new Vector3(0, rh, G1 + 60), new Vector3(0, rh, south));
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The fence between the two hatchling pens (its middle the origin, x = 0 its line): posts, three rails; a rack of honey-soaked straw on
    // it, a drinking bowl on a post, the lamp post in its middle with a heat lamp out over each pen
    private static Body BuildPensDivider(byte[] header)
    {
        const string name = "the hatchling pens' divider";
        var m = Mesh(name);
        const float H = DividerHalf;
        for (var z = -H + 1100; z < H - 40; z += 1100) Post(m, new Vector3(0, 0, z), 1080, 36, Galv, 6);
        Post(m, new Vector3(0, 0, H - 40), 1080, 36, Galv, 6);
        foreach (var rh in new[] { 340f, 660f, 980f }) Pipe(m, 22, Galv, 6, 0, -1, new Vector3(0, rh, -H + 40), new Vector3(0, rh, H - 30));
        // the rack (a V of bars on the fence, the straw in it, honey on it)
        var r = new Vector3(70, 0, 1650);
        for (var k = -2; k <= 2; k++) Pipe(m, 10, GalvDark, 4, 0, -1, r + new Vector3(0, 560, k * 140), r + new Vector3(220, 940, k * 160));
        Pipe(m, 14, GalvDark, 5, 0, -1, r + new Vector3(220, 940, -360), r + new Vector3(220, 940, 360));
        HotelKit.Cushion(m, r + new Vector3(120, 840, 0), new Vector3(110, 110, 330), 2.2f, Straw, 8, 4);
        Hard(m, r + new Vector3(140, 940, 60), new Vector3(90, 30, 120), 4, Honey);
        // the drinking bowl on a post
        HotelKit.Lathe(m, new Vector3(90, 380, -1700), Y, X, Z, new[] { (0f, 0f), (80f, 0f), (150f, 120f), (156f, 140f) }, 8, _ => Galv);
        Face(m, Water, Y, new Vector3(-30, 510, -1810), new Vector3(210, 510, -1810), new Vector3(210, 510, -1590), new Vector3(-30, 510, -1590));
        // the lamp post, its cross arm, a heat lamp over each pen
        Pipe(m, 30, Galv, 6, 0, 8, new Vector3(0, 0, 0), new Vector3(0, 2600, 0));
        Bar(m, new Vector3(-HeatOut - 100, 2520, 0), new Vector3(HeatOut + 100, 2520, 0), Z, 60, 80, 10, Galv);
        foreach (var s in new[] { -1f, 1f })
            HangingLamp(m, new Vector3(s * HeatOut, 1500, 0), 1000, RedDark, HeatGlow, HeatHot, 150);
        return Done(m, header, name);
    }
}

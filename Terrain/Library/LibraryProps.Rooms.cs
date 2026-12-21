using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Library;

// The room's furniture and things: the fireside chairs, the footstool, the coffee table, the standard lamp; the reading table, what is on
// it, its chairs; the globe, the fern, the doorway's posts; THE book; the hall's plaque.
internal static partial class LibraryProps
{
    // the betas the room places them at (DottieLibrary), the faces the camera never sees there left out
    public const int WingBeta = 1536, ClubBeta = 2560, ChairNorthBeta = 0, ChairWestBeta = 1024;

    // ---- the fireside chairs: a wing chair in buttoned oxblood leather, a club chair in green velvet; each on short turned feet, its seat's
    // base, its cushion, its arms rolled, its back (the wing chair's high, its wings either side of it)
    public static Body BuildWingChair(byte[] header) => Armchair(header, "the wing chair", true, Oxblood, OxbloodDark, WingBeta);
    public static Body BuildClubChair(byte[] header) => Armchair(header, "the club chair", false, Velvet, VelvetDark, ClubBeta);
    private static Body Armchair(byte[] header, string name, bool wing, Finish cover, Finish dark, int beta)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 2000 };
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            HotelKit.Turned(m, V(sx * 240, 0, sz * 230), new[] { (0f, 0f), (26f, 0f), (30f, 20f), (24f, 60f), (32f, 95f), (34f, 115f), (0f, 115f) }, 8, WalnutDark);
        var half = wing ? 290f : 320f;
        HotelKit.Cushion(m, V(0, 255, 0), V(half, 145, 290), wing ? 6 : 8, dark, 12, 5);
        HotelKit.Cushion(m, V(0, 440, 40), V(half - 70, 52, 235), 5, cover, 10, 5);
        float backY = wing ? 740 : 620, backH = wing ? 380 : 250;
        HotelKit.Cushion(m, V(0, backY, -225), V(half - 20, backH, 75), wing ? 5 : 7, cover, 12, 5);
        foreach (var s in new[] { -1f, 1f })
        {
            var armX = s * (half - 35);
            HotelKit.Cushion(m, V(armX, wing ? 520 : 545, 10), V(wing ? 55 : 80, wing ? 110 : 140, 285), 5, cover, 10, 5);
            // (the arm's scroll at its front)
            HotelKit.Lathe(m, V(armX - (wing ? 55 : 80), wing ? 590 : 640, 275), X, Y, Z,
                new[] { (0f, 0f), (wing ? 44f : 60f, 0f), (wing ? 46f : 62f, wing ? 110f : 160f), (0f, wing ? 110f : 160f) }, 10, _ => dark);
            if (wing) HotelKit.Cushion(m, V(s * (half - 30), 880, -150), V(48, 260, 135), 4, cover, 8, 5);
        }
        if (wing)
        {
            // the back's buttons: rows of dark points, each a little diamond, in the leather's folds
            for (var r = 0; r < 3; r++)
                for (var k = 0; k < 4 - (r & 1); k++)
                {
                    var x = -165 + k * 110 + (r & 1) * 55;
                    var y = backY - 160 + r * 150;
                    U(m, 4 * 16 + 0, Z, V(x, y - 14, -148), V(x + 12, y, -148), V(x, y + 14, -148), V(x - 12, y, -148));
                }
        }
        else
            // a gold cushion in its corner
            HotelKit.Cushion(m, V(-150, 560, -120), V(110, 110, 45), 3, Gold, 10, 5);
        return Finish(m, beta, header);
    }

    // ---- the footstool: a leather pouffe on turned feet
    public static Body BuildFootstool(byte[] header)
    {
        var m = new CarMesh("the footstool", new[] { -1 }) { Limit = 2000 };
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            HotelKit.Turned(m, V(sx * 160, 0, sz * 115), new[] { (0f, 0f), (22f, 0f), (26f, 18f), (18f, 60f), (28f, 100f), (28f, 140f), (0f, 140f) }, 8, Walnut);
        HotelKit.Cushion(m, V(0, 160, 0), V(215, 40, 165), 8, WalnutDark, 10, 4);
        HotelKit.Cushion(m, V(0, 250, 0), V(205, 75, 155), 5, Oxblood, 12, 5);
        return Finish(m, 0, header);
    }

    // ---- the coffee table between the chairs: a round tripod table; on it Dottie's coffee pot, two cups on their saucers, the sugar bowl
    public static Body BuildSideTable(byte[] header)
    {
        var m = new CarMesh("the coffee table", new[] { -1 }) { Limit = 2000 };
        const float top = 500;
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.5f;
            var d = V(MathF.Cos(a), 0, MathF.Sin(a));
            ModelKit.Tube(m, new[] { d * 40 + V(0, 150, 0), d * 150 + V(0, 70, 0), d * 230 + V(0, 14, 0) }, 16, 6, Walnut, false, true);
        }
        HotelKit.Turned(m, V(0, 0, 0), new[] { (0f, 90f), (48f, 90f), (52f, 140f), (34f, 190f), (26f, 300f), (40f, 380f), (30f, 440f), (60f, 470f), (0f, 470f) }, 10, Walnut);
        HotelKit.Turned(m, V(0, top - 32, 0), new[] { (0f, 0f), (248f, 0f), (262f, 14f), (258f, 32f), (0f, 32f) }, 16, Walnut);
        // the pot: tall, silver, its spout and handle, its lid's knob
        var pot = V(-70, top, -50);
        HotelKit.Turned(m, pot, new[] { (0f, 0f), (62f, 0f), (66f, 10f), (70f, 60f), (60f, 150f), (46f, 200f), (50f, 214f), (34f, 222f), (12f, 236f), (16f, 252f), (0f, 262f) }, 10, Steel);
        ModelKit.Tube(m, new[] { pot + V(60, 60, 0), pot + V(110, 120, 0), pot + V(130, 190, 0), pot + V(150, 205, 0) }, 11, 5, Steel, false, true);
        ModelKit.Tube(m, new[] { pot + V(-58, 180, 0), pot + V(-110, 175, 0), pot + V(-118, 110, 0), pot + V(-68, 50, 0) }, 10, 5, WalnutDark, false, false);
        // the cups
        foreach (var c in new[] { V(140, top, 70), V(-120, top, 140) })
        {
            HotelKit.Turned(m, c, new[] { (0f, 0f), (70f, 0f), (76f, 8f), (40f, 12f), (0f, 12f) }, 10, China);
            HotelKit.Turned(m, c + V(0, 10, 0), new[] { (0f, 0f), (28f, 0f), (40f, 20f), (50f, 64f), (44f, 66f), (0f, 60f) }, 10, China);
            U(m, 1 * 16 + 1, Y, c + V(-36, 72, -36), c + V(36, 72, -36), c + V(36, 72, 36), c + V(-36, 72, 36));
            ModelKit.Tube(m, new[] { c + V(48, 58, 0), c + V(76, 50, 0), c + V(74, 28, 0), c + V(44, 22, 0) }, 7, 4, China, false, false);
        }
        HotelKit.Turned(m, V(130, top, -150), new[] { (0f, 0f), (34f, 0f), (54f, 40f), (50f, 74f), (30f, 80f), (14f, 96f), (0f, 100f) }, 10, China);
        return Finish(m, 0, header);
    }

    // ---- the standard lamp: a brass column on its round foot, a fringed silk shade, lit
    public static Body BuildFloorLamp(byte[] header)
    {
        var m = new CarMesh("the standard lamp", new[] { -1 }) { Limit = 2000 };
        HotelKit.Turned(m, V(0, 0, 0), new[] { (0f, 0f), (150f, 0f), (154f, 16f), (120f, 34f), (60f, 60f), (36f, 90f), (26f, 140f) , (22f, 1180f), (34f, 1210f), (20f, 1240f), (16f, 1330f), (0f, 1330f) }, 10, Brass);
        // the shade: its silk lit from inside (glowing: the light in it), its top ring, the fringe round its hem
        const int sides = 12;
        float y0 = 1280, y1 = 1560, r0 = 250, r1 = 140;
        var lo = RingAt(V(0, y0, 0), X, Z, r0, sides);
        var hi = RingAt(V(0, y1, 0), X, Z, r1, sides);
        for (var k = 0; k < sides; k++)
        {
            var k2 = (k + 1) % sides;
            var mid = (lo[k] + lo[k2] + hi[k] + hi[k2]) / 4;
            var n = Vector3.Normalize(new Vector3(mid.X, 0, mid.Z)) * (y1 - y0) + Y * (r0 - r1);
            U(m, k % 2 == 0 ? GlowWarm : 6 * 16 + 12, n, lo[k], lo[k2], hi[k2], hi[k]);
            // (the fringe: a little tassel under each side)
            var f0 = Vector3.Lerp(lo[k], lo[k2], 0.2f);
            var f1 = Vector3.Lerp(lo[k], lo[k2], 0.8f);
            U(m, 6 * 16 + 7, n, f0, f1, f1 + V(0, -45, 0) + (f1 - f0) * -0.2f, f0 + V(0, -45, 0) + (f1 - f0) * 0.2f);
        }
        Disc(m, V(0, y1, 0), Y, X, r1, sides, Glow, true);
        HotelKit.Turned(m, V(0, y1, 0), new[] { (0f, 0f), (14f, 0f), (14f, 40f), (24f, 60f), (0f, 90f) }, 6, Brass);
        return Finish(m, 0, header);
    }

    // ---- the reading table: a walnut library table on turned legs, its apron panelled, a drawer each side with its brass knob; its top
    // inset with green leather, a gilt line tooled round it; a stretcher low between its legs
    public static Body BuildReadingTable(byte[] header)
    {
        var m = new CarMesh("the reading table", new[] { -1 }) { Limit = 2000 };
        const float hx = TableHalfX, hz = TableHalfZ, top = TableHigh;
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            HotelKit.Turned(m, V(sx * (hx - 90), 0, sz * (hz - 80)),
                new[] { (0f, 0f), (40f, 0f), (44f, 20f), (32f, 60f), (36f, 110f), (50f, 170f), (44f, 220f), (30f, 300f), (34f, 380f), (38f, 400f), (38f, top - 160), (0f, top - 160) }, 8, Walnut);
        // the apron: a box under the top, its long sides panelled, its drawers
        Box(m, V(0, top - 100, 0), V(2 * hx - 120, 140, 2 * hz - 100), 8, Walnut, WalnutTop);
        foreach (var s in new[] { -1f, 1f })
        {
            for (var k = -1; k <= 1; k += 2)
            {
                HotelKit.RaisedPanel(m, V(k * 380, top - 100, s * (hz - 50)), X, Y, V(0, 0, s), 260, 52, 10, 8, 6, Walnut, WalnutTop);
                HotelKit.Orb(m, V(k * 380, top - 100, s * (hz - 50 + 20)), 16, Brass, 6, 3);
            }
        }
        // the stretcher between the legs, along its length
        ModelKit.Beam(m, V(-(hx - 90), 110, 0), V(hx - 90, 110, 0), Z, 50, 40, 8, WalnutDark);
        foreach (var sx in new[] { -1f, 1f }) ModelKit.Beam(m, V(sx * (hx - 90), 110, -(hz - 80)), V(sx * (hx - 90), 110, hz - 80), X, 44, 36, 8, WalnutDark);
        // the top: its walnut slab, its leather, the gilt line
        Box(m, V(0, top - 20, 0), V(2 * hx, 40, 2 * hz), 10, Walnut, WalnutTop);
        const float inset = 70;
        F(m, new Finish(8 * 16 + 1, 0.75f), Y, V(-hx + inset, top + 1, -hz + inset), V(hx - inset, top + 1, -hz + inset), V(hx - inset, top + 1, hz - inset), V(-hx + inset, top + 1, hz - inset));
        float g = inset + 18, t = 5;
        foreach (var (a, b) in new[] { (V(-hx + g, 0, -hz + g), V(hx - g, 0, -hz + g)), (V(-hx + g, 0, hz - g), V(hx - g, 0, hz - g)) })
            U(m, GiltBand, Y, a + V(0, top + 2, -t), b + V(0, top + 2, -t), b + V(0, top + 2, t), a + V(0, top + 2, t));
        foreach (var x in new[] { -hx + g, hx - g })
            U(m, GiltBand, Y, V(x - t, top + 2, -hz + g), V(x + t, top + 2, -hz + g), V(x + t, top + 2, hz - g), V(x - t, top + 2, hz - g));
        return Finish(m, 0, header);
    }

    // ---- what is on the reading table (its origin the table's, its things on the top; the book's end, x over BookDX - 200, left clear):
    // the banker's lamp -- brass, its green glass shade, its pool of light on the leather -- a pile of books, one open, the inkwell and its
    // quill, a magnifying glass, a rolled map tied with a red ribbon
    public static Body BuildTableTop(byte[] header)
    {
        var m = new CarMesh("what is on the reading table", new[] { -1 }) { Limit = 2000 };
        const float t = TableHigh + 2;
        // the lamp's light on the leather: an oval pool, the light's colour, under the shade
        var pool = V(-480, t + 1, -150);
        var poolRing = Enumerable.Range(0, 14).Select(k => { var a = k * MathF.Tau / 14; return pool + V(MathF.Cos(a) * 260, 0, MathF.Sin(a) * 170); }).ToArray();
        for (var k = 0; k < 14; k++) U(m, k % 2 == 0 ? 8 * 16 + 7 : 8 * 16 + 6, Y, pool, poolRing[k], poolRing[(k + 1) % 14]);
        var lamp = V(-560, t, -260);
        Hard(m, lamp + V(0, 18, 0), V(200, 36, 120), Brass, Gold);
        HotelKit.Turned(m, lamp + V(0, 36, 0), new[] { (0f, 0f), (26f, 0f), (14f, 30f), (12f, 360f), (20f, 380f), (0f, 390f) }, 8, Brass);
        HotelKit.Lathe(m, lamp + V(-170, 400, 40), X, Y, Z, new[] { (0f, 0f), (40f, 6f), (70f, 30f), (82f, 60f), (82f, 280f), (70f, 310f), (40f, 334f), (0f, 340f) }, 10, _ => GreenGlass);
        // the pile of books
        var pile = V(-200, t, 160);
        float py = 0;
        foreach (var (len, th, deep, cloth, turn) in new[] { (300f, 50f, 220f, Cloths[2], 0f), (270f, 40f, 200f, Cloths[0], 0.12f), (250f, 46f, 190f, Cloths[6], -0.08f) })
        {
            FlatBookTurned(m, pile + V(0, py + th / 2, 0), len, th, deep, cloth, turn);
            py += th;
        }
        // the open book: its two halves of pages rising a little from the spine, the lines of print, the boards under them
        var open = V(60, t, -40);
        Hard(m, open + V(0, 6, 0), V(430, 12, 300), Cloths[4]);
        foreach (var s in new[] { -1f, 1f })
        {
            var spine = open + V(0, 24, 0);
            var edge = open + V(s * 200, 40, 0);
            var n = Vector3.Normalize(V(-s * 0.1f, 1, 0));
            F(m, Paper, n, spine + V(0, 0, -140), edge + V(0, 0, -140), edge + V(0, 0, 140), spine + V(0, 0, 140));
            for (var line = 0; line < 9; line++)
            {
                var z = -110 + line * 26;
                float a0 = 0.15f, a1 = line == 8 ? 0.55f : 0.88f;
                var p0 = Vector3.Lerp(spine, edge, a0) + V(0, 1.5f, z);
                var p1 = Vector3.Lerp(spine, edge, a1) + V(0, 1.5f, z);
                U(m, 14 * 16 + 3, n, p0, p1, p1 + V(0, 0, 8), p0 + V(0, 0, 8));
            }
        }
        // the inkwell and its quill
        var ink = V(-180, t, -230);
        HotelKit.Turned(m, ink, new[] { (0f, 0f), (46f, 0f), (50f, 30f), (40f, 60f), (18f, 70f), (22f, 84f), (0f, 84f) }, 8, new Finish(12 * 16 + 1, 0.9f));
        U(m, 2 * 16 + 15, Z, ink + V(0, 80, 0), ink + V(30, 160, -20), ink + V(70, 300, -60), ink + V(20, 200, -30));
        U(m, 2 * 16 + 15, X, ink + V(0, 80, 0), ink + V(20, 200, -30), ink + V(70, 300, -60), ink + V(30, 160, -20));
        // the magnifying glass, lying by the open book
        var mag = V(-10, t + 8, 230);
        Disc(m, mag, Y, X, 70, 12, 12 * 16 + 12, true);
        HotelKit.Lathe(m, mag + V(0, -8, 0), Y, X, Z, new[] { (70f, 0f), (82f, 0f), (82f, 16f), (70f, 16f) }, 12, _ => Brass);
        HotelKit.Rod(m, mag + V(80, 0, 20), mag + V(240, 0, 70), 14, WalnutDark, 6);
        // the rolled map, its ribbon
        HotelKit.Rod(m, V(-700, t + 40, 140), V(-640, t + 40, 330), 40, Paper, 8);
        HotelKit.Rod(m, V(-675, t + 40, 230), V(-673, t + 40, 240), 43, new Finish(4 * 16 + 4, 0.8f), 8);
        return Finish(m, 0, header);
    }

    // a book lying flat, turned `turn` radians about its middle
    private static void FlatBookTurned(CarMesh m, Vector3 c, float len, float th, float deep, Finish cloth, float turn)
    {
        float cs = MathF.Cos(turn), sn = MathF.Sin(turn);
        Vector3 P(float x, float y, float z) => c + V(x * cs + z * sn, y, z * cs - x * sn);
        Vector3 Dir(float x, float z) => V(x * cs + z * sn, 0, z * cs - x * sn);
        float hx = len / 2, hy = th / 2, hz = deep / 2;
        F(m, cloth, Y, P(-hx, hy, -hz), P(hx, hy, -hz), P(hx, hy, hz), P(-hx, hy, hz));
        F(m, cloth, Dir(0, 1), P(-hx, -hy, hz), P(hx, -hy, hz), P(hx, hy, hz), P(-hx, hy, hz));
        F(m, Pages, Dir(1, 0), P(hx, -hy + 4, -hz), P(hx, hy - 4, -hz), P(hx, hy - 4, hz - 6), P(hx, -hy + 4, hz - 6));
        F(m, Pages, Dir(0, -1), P(-hx + 6, -hy + 4, -hz), P(hx - 6, -hy + 4, -hz), P(hx - 6, hy - 4, -hz), P(-hx + 6, hy - 4, -hz));
        F(m, cloth, Dir(-1, 0), P(-hx, -hy, -hz), P(-hx, hy, -hz), P(-hx, hy, hz), P(-hx, -hy, hz));
    }

    // ---- a library chair: walnut, its seat cushioned in oxblood, a curved top rail on its back posts, spindles between
    public static Body BuildTableChair(byte[] header) => TableChairAt(header, ChairNorthBeta);
    public static Body BuildTableChairWest(byte[] header) => TableChairAt(header, ChairWestBeta);
    private static Body TableChairAt(byte[] header, int beta)
    {
        var m = new CarMesh("a library chair", new[] { -1 }) { Limit = 2000 };
        const float seat = 380, hw = 200, hd = 190;
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.Turned(m, V(sx * (hw - 25), 0, hd - 25), new[] { (0f, 0f), (20f, 0f), (24f, 30f), (17f, 120f), (24f, 200f), (20f, seat - 40), (0f, seat - 40) }, 6, Walnut);
            // (the back legs run on up into the back's posts, leaning back a little)
            ModelKit.Beam(m, V(sx * (hw - 25), 0, -(hd - 25)), V(sx * (hw - 30), seat - 30, -(hd - 20)), Z, 38, 38, 6, Walnut);
            ModelKit.Beam(m, V(sx * (hw - 30), seat - 30, -(hd - 20)), V(sx * (hw - 34), 900, -(hd + 30)), Z, 38, 38, 6, Walnut);
        }
        Box(m, V(0, seat - 25, 0), V(2 * hw, 50, 2 * hd), 8, Walnut, WalnutTop);
        HotelKit.Cushion(m, V(0, seat + 18, 10), V(hw - 30, 22, hd - 30), 6, Oxblood, 10, 4);
        // the top rail, curved, and the spindles
        var rail = Enumerable.Range(0, 7).Select(k => { var u = k / 6f * 2 - 1; return V(u * (hw - 30), 860 + 18 * (1 - u * u), -(hd + 28) + 30 * (1 - u * u)); }).ToArray();
        ModelKit.Tube(m, rail, 28, 6, WalnutTop, true, true);
        for (var k = -2; k <= 2; k++)
            HotelKit.Rod(m, V(k * 60, seat + 30, -(hd - 18)), V(k * 60, 850, -(hd + 26)), 10, Walnut, 5);
        return Finish(m, beta, header);
    }

    // ---- the globe: on a walnut tripod, the horizon ring brass on its four posts, the earth in its meridian, tilted
    public static Body BuildGlobe(byte[] header)
    {
        var m = new CarMesh("the globe", new[] { -1 }) { Limit = 2000 };
        const float mid = 700, r = 240;
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.3f;
            var d = V(MathF.Cos(a), 0, MathF.Sin(a));
            ModelKit.Tube(m, new[] { d * 30 + V(0, 330, 0), d * 120 + V(0, 220, 0), d * 220 + V(0, 90, 0), d * 250 + V(0, 10, 0) }, 18, 6, Walnut, false, true);
            HotelKit.Rod(m, d * 260 + V(0, 430, 0), d * 290 + V(0, mid, 0), 14, Walnut, 6);
        }
        HotelKit.Turned(m, V(0, 300, 0), new[] { (0f, 0f), (40f, 0f), (54f, 40f), (34f, 90f), (26f, 150f), (14f, 200f), (0f, 200f) }, 8, Walnut);
        HotelKit.Lathe(m, V(0, mid - 12, 0), Y, X, Z, new[] { (260f, 0f), (300f, 0f), (300f, 24f), (260f, 24f), (260f, 0f) }, 16, _ => Brass);
        // the earth: lands (tans and greens) on the blue, by longitude and latitude, the poles white; its axis tilted towards +x
        var tilt = 0.4f;
        var axis = V(MathF.Sin(tilt), MathF.Cos(tilt), 0);
        var u = V(MathF.Cos(tilt), -MathF.Sin(tilt), 0);
        var w = Z;
        var centre = V(0, mid, 0);
        const int lon = 14, lat = 8;
        var rows = new int[lat + 1][];
        m.Light = 0.85f;
        for (var i = 0; i <= lat; i++)
        {
            var th = MathF.PI * i / lat;
            if (i == 0 || i == lat) { rows[i] = new[] { m.P(0, centre + axis * (r * (i == 0 ? 1 : -1))) }; continue; }
            rows[i] = Enumerable.Range(0, lon).Select(j => { var p = MathF.Tau * j / lon; return m.P(0, centre + axis * (r * MathF.Cos(th)) + (u * MathF.Cos(p) + w * MathF.Sin(p)) * (r * MathF.Sin(th))); }).ToArray();
        }
        int Earth(int i, int j)
        {
            if (i == 0 || i == lat - 1) return 2 * 16 + 9;
            // (continents: a few blobs of cells)
            var land = (i, j) switch
            {
                (2 or 3, 1 or 2 or 3) or (4, 2) or (2, 6 or 7) or (3, 6 or 7 or 8) or (4 or 5, 7) or (5, 11 or 12) or (3 or 4, 11) or (6, 3) => true,
                _ => false,
            };
            return land ? (Hash(i, j) % 3 == 0 ? 8 * 16 + 4 : 2 * 16 + 4) : 12 * 16 + 3;
        }
        for (var i = 0; i < lat; i++)
            for (var j = 0; j < lon; j++)
            {
                var j2 = (j + 1) % lon;
                int[] hs = i == 0 ? new[] { rows[0][0], rows[1][j2], rows[1][j] }
                    : i == lat - 1 ? new[] { rows[i][j], rows[i][j2], rows[lat][0] }
                    : new[] { rows[i][j], rows[i][j2], rows[i + 1][j2], rows[i + 1][j] };
                m.Out(hs, Earth(i, j), centre);
            }
        // the meridian: a brass half-ring round it in the axis' plane, its ends on the horizon ring's posts... and its pin at the top
        var meridian = Enumerable.Range(0, 11).Select(k => { var a = -MathF.PI / 2 + MathF.PI * k / 10; return centre + (axis * MathF.Sin(a) - u * MathF.Cos(a)) * (r + 22); }).ToArray();
        ModelKit.Tube(m, meridian, 10, 5, Brass, true, true);
        HotelKit.Orb(m, centre + axis * (r + 30), 14, Brass, 6, 3);
        return Finish(m, 0, header);
    }

    // ---- the fern on its stand: a tall walnut jardiniere stand, a blue and white pot, the fronds arching out and down
    public static Body BuildPlant(byte[] header)
    {
        var m = new CarMesh("the fern", new[] { -1 }) { Limit = 2000 };
        HotelKit.Turned(m, V(0, 0, 0), new[] { (0f, 0f), (130f, 0f), (134f, 20f), (90f, 40f), (50f, 70f), (34f, 120f), (44f, 200f), (30f, 300f), (28f, 480f), (46f, 520f), (120f, 560f), (124f, 590f), (0f, 590f) }, 10, Walnut);
        HotelKit.Turned(m, V(0, 590, 0), new[] { (0f, 0f), (80f, 0f), (110f, 40f), (128f, 120f), (134f, 200f), (146f, 214f), (124f, 220f), (0f, 220f) }, 12, Enamel);
        Disc(m, V(0, 806, 0), Y, X, 120, 10, 1 * 16 + 1, true);
        const int fronds = 13;
        for (var k = 0; k < fronds; k++)
        {
            var a = k * MathF.Tau / fronds + 0.3f * Rand(k, 1);
            var d = V(MathF.Cos(a), 0, MathF.Sin(a));
            var side = V(-d.Z, 0, d.X);
            float reach = 320 + 120 * Rand(k, 2), rise = 220 + 160 * Rand(k, 3);
            var path = Enumerable.Range(0, 6).Select(i =>
            {
                var s = i / 5f;
                return V(0, 800, 0) + d * (reach * s) + Y * (rise * MathF.Sin(MathF.PI * s * 0.8f) - 140 * s * s);
            }).ToArray();
            var f = k % 2 == 0 ? Fern : FernDark;
            ModelKit.Tube(m, path, i => 4, 4, _ => f, false, false, first: side, across: i => (60 * (1 - i / 5f) + 8, 5));
        }
        return Finish(m, 0, header);
    }

    // ---- the doorway's posts: an oak newel either side of the gap in the east rim, a brass ball on each
    public static Body BuildDoorPost(byte[] header)
    {
        var m = new CarMesh("the doorway's post", new[] { -1 }) { Limit = 2000 };
        Box(m, V(0, 40, 0), V(220, 80, 220), 10, WalnutDark, Walnut);
        Box(m, V(0, 600, 0), V(170, 1040, 170), 10, Oak, OakPale);
        foreach (var n in new[] { X, Z })
        {
            var along = n == X ? Z : X;
            HotelKit.RaisedPanel(m, V(0, 600, 0) + n * 85, along, Y, n, 60, 400, 10, 10, 6, Oak, OakPale);
        }
        Box(m, V(0, 1140, 0), V(210, 50, 210), 10, WalnutDark, Walnut);
        HotelKit.Turned(m, V(0, 1165, 0), new[] { (0f, 0f), (40f, 0f), (24f, 30f), (20f, 50f), (0f, 50f) }, 8, Brass);
        HotelKit.Orb(m, V(0, 1290, 0), 80, Brass, 10, 5);
        return Finish(m, 0, header);
    }

    // ---- THE book: "Rally Pace Notes for Beginners", lying on the reading table a little askew -- pale cloth, a red spine, its title and a
    // little chequered flag on its cover, a coffee cup's ring on it (and a fainter one where the cup was put down once before); with the
    // note, its corner of white paper showing from its pages towards the room. Its origin under it on the floor (DottieLibrary puts it where
    // the table's end is: its box is the table's, BookDX, BookDZ from the table's middle), the book on the table's top.
    public const int BookDX = 520, BookDZ = 40;
    public static Body BuildCoffeeBook(byte[] header, bool withNote)
    {
        var m = new CarMesh(withNote ? "the book with the coffee ring" : "the book with the coffee ring, read", new[] { -1 }) { Limit = 2000 };
        const float len = 430, deep = 300, th = 64, turn = -0.22f;
        var c = V(0, TableHigh + 2 + th / 2, 0);
        float cs = MathF.Cos(turn), sn = MathF.Sin(turn);
        Vector3 P(float x, float y, float z) => c + V(x * cs + z * sn, y, z * cs - x * sn);
        Vector3 Dir(float x, float z) => V(x * cs + z * sn, 0, z * cs - x * sn);
        float hx = len / 2, hy = th / 2, hz = deep / 2;
        var cover = new Finish(2 * 16 + 8, 0.55f);
        var spine = new Finish(4 * 16 + 3, 0.8f);
        // the boards and the pages between them
        F(m, cover, Y, P(-hx + 30, hy, -hz), P(hx, hy, -hz), P(hx, hy, hz), P(-hx + 30, hy, hz));
        F(m, spine, Y, P(-hx, hy, -hz), P(-hx + 30, hy, -hz), P(-hx + 30, hy, hz), P(-hx, hy, hz));
        F(m, spine, Dir(-1, 0), P(-hx, -hy, -hz), P(-hx, hy, -hz), P(-hx, hy, hz), P(-hx, -hy, hz));
        foreach (var y in new[] { -hy, hy - 8 })
        {
            F(m, cover, Dir(0, 1), P(-hx + 30, y, hz), P(hx, y, hz), P(hx, y + 8, hz), P(-hx + 30, y + 8, hz));
            F(m, cover, Dir(1, 0), P(hx, y, -hz), P(hx, y + 8, -hz), P(hx, y + 8, hz), P(hx, y, hz));
        }
        F(m, spine, Dir(0, 1), P(-hx, -hy, hz), P(-hx + 30, -hy, hz), P(-hx + 30, hy, hz), P(-hx, hy, hz));
        F(m, Pages, Dir(0, 1), P(-hx + 30, -hy + 8, hz - 8), P(hx - 8, -hy + 8, hz - 8), P(hx - 8, hy - 8, hz - 8), P(-hx + 30, hy - 8, hz - 8));
        F(m, Pages, Dir(1, 0), P(hx - 8, -hy + 8, -hz + 8), P(hx - 8, hy - 8, -hz + 8), P(hx - 8, hy - 8, hz - 8), P(hx - 8, -hy + 8, hz - 8));
        // the cover's print: the title's two lines, the author's under them, the flag (a chequer of 4 by 3) with its pole
        var top = hy + 1.5f;
        void Bar(float x0, float z0, float x1, float z1, int colour) => U(m, colour, Y, P(x0, top, z0), P(x1, top, z0), P(x1, top, z1), P(x0, top, z1));
        Bar(-120, -100, 150, -82, 1 * 16 + 1);
        Bar(-120, -70, 90, -54, 1 * 16 + 1);
        Bar(-120, -36, 30, -28, 4 * 16 + 3);
        for (var i = 0; i < 4; i++)
            for (var j = 0; j < 3; j++)
                Bar(60 + i * 20, 70 + j * 18, 80 + i * 20, 88 + j * 18, (i + j) % 2 == 0 ? 3 * 16 + 1 : 2 * 16 + 15);
        Bar(52, 70, 60, 130, 3 * 16 + 1);
        // the coffee's ring: a brown band round where the cup stood (thicker on one side, where it ran), a little gap where the cup was
        // lifted; a fainter part-ring overlapping it
        void Ring(float cx, float cz, float r, float w, int colour, int from, int to, float y)
        {
            const int n = 20;
            for (var k = from; k < to; k++)
            {
                float a0 = k * MathF.Tau / n, a1 = (k + 1) * MathF.Tau / n;
                float w0 = w * (1 + 0.6f * MathF.Max(0, MathF.Cos(a0 - 0.8f))), w1 = w * (1 + 0.6f * MathF.Max(0, MathF.Cos(a1 - 0.8f)));
                var p0 = P(cx + MathF.Cos(a0) * r, y, cz + MathF.Sin(a0) * r);
                var p1 = P(cx + MathF.Cos(a1) * r, y, cz + MathF.Sin(a1) * r);
                var q1 = P(cx + MathF.Cos(a1) * (r - w1), y, cz + MathF.Sin(a1) * (r - w1));
                var q0 = P(cx + MathF.Cos(a0) * (r - w0), y, cz + MathF.Sin(a0) * (r - w0));
                U(m, colour, Y, p0, p1, q1, q0);
            }
        }
        Ring(20, 20, 78, 13, 1 * 16 + 8, 0, 18, top + 0.5f);
        Ring(-40, 60, 74, 8, 2 * 16 + 4, 6, 15, top + 0.3f);
        if (withNote)
        {
            // the note: its corner out of the pages at the front, a line of her writing on it
            var y = -2f;
            U(m, 2 * 16 + 15, Y, P(70, y, hz - 30), P(180, y, hz - 30), P(200, y, hz + 46), P(96, y, hz + 60));
            U(m, 2 * 16 + 15, Dir(0, 1), P(96, y, hz + 60), P(200, y, hz + 46), P(200, y - 3, hz + 46), P(96, y - 3, hz + 60));
            U(m, 12 * 16 + 4, Y, P(110, y + 1, hz + 22), P(180, y + 1, hz + 14), P(181, y + 1, hz + 20), P(111, y + 1, hz + 28));
        }
        return Finish(m, 0, header);
    }

    // ---- the plaque in the hall by the room's door (beta 1024: its back on the hall's west wall): a brass plate, its edge bevelled, four
    // screws, the room's name engraved on it in two lines and a little open book over them
    public static Body BuildPlaque(byte[] header)
    {
        var m = new CarMesh("the reading room's plaque", new[] { -1 }) { Limit = 2000 };
        var c = V(0, 1260, 10);
        Box(m, c, V(400, 240, 20), 8, Brass, Gold);
        var f = c.Z + 10.5f;
        void Line(float x0, float y0, float x1, float y1, int colour) => U(m, colour, Z, V(x0, c.Y + y0, f), V(x1, c.Y + y0, f), V(x1, c.Y + y1, f), V(x0, c.Y + y1, f));
        // (the engraving: the name's words as runs of strokes, the second line shorter)
        var x = -150f;
        foreach (var word in new[] { 70f, 90f, 60f })
        {
            for (var s = 0f; s < word; s += 12) Line(x + s, -6, x + s + 8, 30, 6 * 16 + 1);
            Line(x, -6, x + word - 4, -2, 6 * 16 + 1);
            x += word + 24;
        }
        x = -90;
        foreach (var word in new[] { 60f, 110f })
        {
            for (var s = 0f; s < word; s += 12) Line(x + s, -66, x + s + 8, -36, 6 * 16 + 1);
            x += word + 24;
        }
        // the little open book over the name
        U(m, 6 * 16 + 1, Z, V(-30, c.Y + 50, f), V(0, c.Y + 46, f), V(0, c.Y + 90, f), V(-30, c.Y + 96, f));
        U(m, 6 * 16 + 1, Z, V(0, c.Y + 46, f), V(30, c.Y + 50, f), V(30, c.Y + 96, f), V(0, c.Y + 90, f));
        foreach (var (sx, sy) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            Disc(m, V(sx * 172, c.Y + sy * 92, f + 0.5f), Z, X, 9, 6, 6 * 16 + 2, true);
        return Finish(m, 1024, header);
    }
}

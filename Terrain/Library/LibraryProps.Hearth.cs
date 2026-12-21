using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Library;

// The fireplace and the window: the room's two wall pieces that aren't shelves.
internal static partial class LibraryProps
{
    // ---- the fireplace (beta 0, its back on the north wall, its middle x 0): the chimney breast, plaster, its skirting and cornice the
    // room's; the walnut surround -- its panelled pilasters on plinths, the frieze, the mantel shelf on its moulding; the slate slips round
    // the fire's opening, the firebox splayed back to its sooty back, the grate, the logs and the fire; the brass fender on the hearth (the
    // hearth's stone is the floor's, DottieLibrary.Floors); the fire irons on their stand; on the mantel a carriage clock, two candlesticks,
    // Dottie's rally cup and a photograph; over it her rally map in its gilt frame.
    private const float BreastDeep = 230, SurroundFront = 380, OpeningHalf = 360, OpeningTop = 800, FenderZ = 640;
    public static Body BuildFireplace(byte[] header)
    {
        var m = new CarMesh("the fireplace", new[] { -1 }) { Limit = 2000 };
        const float hw = FireHalf, wall = 2560;
        // the chimney breast
        // (its face round the fire's opening, not over it)
        F(m, Plaster, Z, V(-hw, 0, BreastDeep), V(-OpeningHalf, 0, BreastDeep), V(-OpeningHalf, wall, BreastDeep), V(-hw, wall, BreastDeep));
        F(m, Plaster, Z, V(OpeningHalf, 0, BreastDeep), V(hw, 0, BreastDeep), V(hw, wall, BreastDeep), V(OpeningHalf, wall, BreastDeep));
        F(m, Plaster, Z, V(-OpeningHalf, OpeningTop, BreastDeep), V(OpeningHalf, OpeningTop, BreastDeep), V(OpeningHalf, wall, BreastDeep), V(-OpeningHalf, wall, BreastDeep));
        F(m, Plaster, X, V(hw, 0, 0), V(hw, wall, 0), V(hw, wall, BreastDeep), V(hw, 0, BreastDeep));
        F(m, Plaster, -X, V(-hw, 0, 0), V(-hw, wall, 0), V(-hw, wall, BreastDeep), V(-hw, 0, BreastDeep));
        F(m, Plaster, Y, V(-hw, wall, 0), V(hw, wall, 0), V(hw, wall, BreastDeep), V(-hw, wall, BreastDeep));
        Box(m, V(0, wall - 40, BreastDeep + 14), V(2 * hw + 40, 80, 28), 8, Cream);
        Box(m, V(0, 2350, BreastDeep + 8), V(2 * hw + 16, 36, 16), 5, Cream);
        // the surround: pilasters on their plinths, the frieze between them, the shelf
        foreach (var s in new[] { -1f, 1f })
        {
            Hard(m, V(s * 560, 80, (BreastDeep + SurroundFront) / 2 + 10), V(230, 160, SurroundFront - BreastDeep + 20), WalnutDark, Walnut);
            Box(m, V(s * 560, 600, (BreastDeep + SurroundFront) / 2), V(190, 880, SurroundFront - BreastDeep), 8, Walnut);
            HotelKit.RaisedPanel(m, V(s * 560, 600, SurroundFront), X, Y, Z, 64, 360, 14, 12, 9, Walnut, WalnutTop);
            Hard(m, V(s * 560, 1050, (BreastDeep + SurroundFront) / 2 + 6), V(220, 60, SurroundFront - BreastDeep + 12), Walnut, WalnutTop);
        }
        Hard(m, V(0, 930, (BreastDeep + SurroundFront) / 2), V(930, 200, SurroundFront - BreastDeep), Walnut);
        HotelKit.RaisedPanel(m, V(0, 930, SurroundFront), X, Y, Z, 300, 70, 12, 10, 8, Walnut, WalnutTop);
        Box(m, V(0, MantelY - 70, SurroundFront - 20), V(1340, 40, 120), 6, Walnut, WalnutTop);
        Box(m, V(0, MantelY - 25, (BreastDeep + SurroundFront) / 2 + 40), V(1480, 50, SurroundFront - BreastDeep + 140), 10, Walnut, WalnutTop);
        // the slips round the opening, slate; the firebox inside it, its sides splayed back to a narrower back
        var slipZ = BreastDeep + 40;
        F(m, Slate, Z, V(-465, 0, slipZ), V(-OpeningHalf, 0, slipZ), V(-OpeningHalf, OpeningTop, slipZ), V(-465, OpeningTop, slipZ));
        F(m, Slate, Z, V(OpeningHalf, 0, slipZ), V(465, 0, slipZ), V(465, OpeningTop, slipZ), V(OpeningHalf, OpeningTop, slipZ));
        F(m, Slate, Z, V(-465, OpeningTop, slipZ), V(465, OpeningTop, slipZ), V(465, 830, slipZ), V(-465, 830, slipZ));
        const float backZ = 40, backHalf = 230;
        F(m, new Finish(3 * 16 + 1, 0.4f), V(1, 0, 0.6f), V(-OpeningHalf, 0, slipZ), V(-backHalf, 0, backZ), V(-backHalf, OpeningTop, backZ), V(-OpeningHalf, OpeningTop, slipZ));
        F(m, new Finish(3 * 16 + 1, 0.4f), V(-1, 0, 0.6f), V(OpeningHalf, 0, slipZ), V(backHalf, 0, backZ), V(backHalf, OpeningTop, backZ), V(OpeningHalf, OpeningTop, slipZ));
        // (the back: the fire's glow low on it, soot over it)
        var bands = new[] { (0f, 120f, Ember), (120f, 260f, 4 * 16 + 4), (260f, 420f, 1 * 16 + 2), (420f, OpeningTop, Soot) };
        foreach (var (y0, y1, c) in bands) U(m, c, Z, V(-backHalf, y0, backZ), V(backHalf, y0, backZ), V(backHalf, y1, backZ), V(-backHalf, y1, backZ));
        U(m, Ember, Y, V(-OpeningHalf, 2, slipZ), V(OpeningHalf, 2, slipZ), V(backHalf, 2, backZ), V(-backHalf, 2, backZ));
        // the grate: its basket's bars, its legs
        for (var k = -2; k <= 2; k++) HotelKit.Rod(m, V(k * 95, 40, 250), V(k * 95, 230, 250), 9, Iron, 4);
        HotelKit.Rod(m, V(-250, 100, 252), V(250, 100, 252), 10, Iron, 5);
        HotelKit.Rod(m, V(-250, 220, 252), V(250, 220, 252), 10, Iron, 5);
        // the logs, the fire: tongues of flame, red and orange behind, yellow in front, each two crossed faces
        HotelKit.Rod(m, V(-230, 120, 150), V(220, 135, 205), 46, new Finish(1 * 16 + 2, 0.6f), 7);
        HotelKit.Rod(m, V(-180, 175, 210), V(210, 150, 150), 40, new Finish(1 * 16 + 1, 0.6f), 7);
        HotelKit.Rod(m, V(-60, 200, 130), V(120, 230, 230), 34, new Finish(1 * 16 + 3, 0.6f), 6);
        for (var k = 0; k < 9; k++)
        {
            float x = -200 + 50 * k + 20 * (Rand(k, 1) - 0.5f), hgt = 170 + 220 * Rand(k, 2), wid = 55 + 50 * Rand(k, 3), z = 165 + 60 * Rand(k, 4);
            var front = k % 3 == 1;
            var colour = front ? FlameYellow : k % 2 == 0 ? FlameOrange : FlameRed;
            if (front) { hgt *= 0.7f; z += 50; }
            var foot = V(x, 170, z);
            U(m, colour, Z, foot + V(-wid / 2, 20, 0), foot + V(0, -10, 0), foot + V(wid / 2, 20, 0), foot + V(wid * 0.1f, hgt, 0));
            U(m, colour, X, foot + V(0, 20, -wid / 2), foot + V(0, -10, 0), foot + V(0, 20, wid / 2), foot + V(0, hgt * 0.85f, wid * 0.1f));
        }
        // the brass fender on the hearth's edge, its ends back to the plinths
        foreach (var y in new[] { 30f, 120f })
        {
            HotelKit.Rod(m, V(-680, y, FenderZ), V(680, y, FenderZ), y > 100 ? 16 : 20, Brass, 6);
            foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, V(s * 680, y, FenderZ), V(s * 680, y, SurroundFront + 10), y > 100 ? 16 : 20, Brass, 6);
        }
        for (var k = -4; k <= 4; k++) HotelKit.Rod(m, V(k * 150, 30, FenderZ), V(k * 150, 120, FenderZ), 6, BrassDark, 4);
        // the fire irons on their stand, by the right-hand plinth
        var irons = V(720, 0, 560);
        HotelKit.Turned(m, irons, new[] { (0f, 0f), (70f, 0f), (70f, 14f), (40f, 30f), (14f, 46f), (11f, 600f), (22f, 610f), (0f, 640f) }, 8, BrassDark);
        HotelKit.Rod(m, irons + V(-50, 560, 0), irons + V(50, 560, 0), 7, Brass, 5);
        HotelKit.Rod(m, irons + V(-40, 90, 10), irons + V(-44, 560, 2), 8, Iron, 5);
        HotelKit.Rod(m, irons + V(42, 110, -6), irons + V(46, 560, 0), 8, Iron, 5);
        HotelKit.Cushion(m, irons + V(-40, 110, 12), V(28, 60, 18), 3, new Finish(1 * 16 + 2, 0.6f), 8, 4);
        // on the mantel (its top MantelY): a carriage clock in the middle, candlesticks at the ends, the rally cup, a photograph
        var shelf = MantelY;
        Hard(m, V(0, shelf + 100, 330), V(160, 200, 110), Brass, Gold);
        Disc(m, V(0, shelf + 105, 386), Z, X, 48, 12, 2 * 16 + 13, true);
        U(m, 3 * 16 + 1, Z, V(-3, shelf + 105, 388), V(3, shelf + 105, 388), V(3, shelf + 140, 388), V(-3, shelf + 140, 388));
        U(m, 3 * 16 + 1, Z, V(0, shelf + 102, 388), V(30, shelf + 98, 388), V(30, shelf + 104, 388), V(0, shelf + 108, 388));
        HotelKit.Rod(m, V(-50, shelf + 230, 330), V(50, shelf + 230, 330), 9, Brass, 5);
        foreach (var s in new[] { -1f, 1f })
        {
            var c = V(s * 600, shelf, 330);
            HotelKit.Turned(m, c, new[] { (0f, 0f), (60f, 0f), (60f, 12f), (30f, 30f), (16f, 60f), (22f, 110f), (14f, 160f), (20f, 230f), (40f, 245f), (24f, 255f), (0f, 255f) }, 8, Brass);
            HotelKit.Turned(m, c + V(0, 250, 0), new[] { (0f, 0f), (16f, 0f), (16f, 140f), (0f, 145f) }, 6, Cream);
            U(m, FlameYellow, Z, c + V(-9, 405, 0), c + V(0, 395, 0), c + V(9, 405, 0), c + V(0, 450, 0));
            U(m, FlameYellow, X, c + V(0, 405, -9), c + V(0, 395, 0), c + V(0, 405, 9), c + V(0, 450, 0));
        }
        var cup = V(-300, shelf, 320);
        Hard(m, cup + V(0, 40, 0), V(140, 80, 120), WalnutDark);
        HotelKit.Turned(m, cup + V(0, 80, 0), new[] { (0f, 0f), (50f, 0f), (50f, 14f), (18f, 26f), (12f, 90f), (24f, 110f), (66f, 150f), (78f, 250f), (70f, 252f), (0f, 190f) }, 12, Gold);
        foreach (var s in new[] { -1f, 1f })
            ModelKit.Tube(m, new[] { cup + V(s * 74, 315, 0), cup + V(s * 120, 300, 0), cup + V(s * 118, 240, 0), cup + V(s * 66, 215, 0) }, 10, 5, Gold, false, false);
        Hard(m, V(330, shelf + 100, 300), V(190, 200, 20), Gold);
        U(m, 2 * 16 + 5, Z, V(260, shelf + 30, 311), V(400, shelf + 30, 311), V(400, shelf + 170, 311), V(260, shelf + 170, 311));
        U(m, 3 * 16 + 9, Z, V(300, shelf + 50, 312), V(350, shelf + 50, 312), V(350, shelf + 150, 312), V(300, shelf + 150, 312));
        // her rally map over it: its gilt frame, the land and the sea, the route's stages in red, the flags at its start and finish
        var mapC = V(0, 1800, BreastDeep + 20);
        const float mw = 980, mh = 620;
        Box(m, mapC, V(mw + 90, mh + 90, 36), 14, Gold, Gold);
        Picture(m, mapC + V(-mw / 2, -mh / 2, 20), X, Y, mw, mh, 14, 9, RallyMap);
        return Finish(m, 0, header);
    }

    // the map: the land (pale, its hills a shade darker), the sea in the bottom left and along the left, the route winding over it in red
    // stages, a chequered flag at each end
    private static int RallyMap(int i, int j)
    {
        float u = (i + 0.5f) / 14, v = (j + 0.5f) / 9;
        if (u + 0.6f * v < 0.42f || (u < 0.18f && v < 0.85f)) return 12 * 16 + 9 + (i + j) % 2;
        if ((i == 2 && j == 7) || (i == 12 && j == 1)) return (i + j) % 2 == 0 ? 3 * 16 + 1 : 2 * 16 + 15;
        var route = new[] { (2, 7), (3, 6), (4, 6), (5, 5), (6, 5), (7, 4), (8, 5), (9, 4), (10, 3), (11, 2), (12, 1) };
        if (route.Contains((i, j))) return 4 * 16 + 9;
        return Hash(i, j * 7) % 5 == 0 ? 2 * 16 + 9 : 2 * 16 + 12;
    }

    // A picture: a w by h grid of unlit tiles (nu by nv, sharing their points) from `origin` along u and v, facing u x v, each tile
    // colour(i, j)
    private static void Picture(CarMesh m, Vector3 origin, Vector3 u, Vector3 v, float w, float h, int nu, int nv, Func<int, int, int> colour)
    {
        var n = Vector3.Cross(u, v);
        var g = new int[nu + 1, nv + 1];
        for (var i = 0; i <= nu; i++)
            for (var j = 0; j <= nv; j++) g[i, j] = m.P(0, origin + u * (w * i / nu) + v * (h * j / nv));
        for (var i = 0; i < nu; i++)
            for (var j = 0; j < nv; j++)
            {
                var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                m.In(hs, colour(i, j), origin + u * (w * (i + 0.5f) / nu) + v * (h * (j + 0.5f) / nv) + n * 1000, unlit: true);
            }
    }

    // ---- the window (beta 1024, its back on the west wall): a tall leaded window -- panes of pale amber and cream glass in their lead, the
    // School's eight-pointed star in a blue roundel in its middle (the hall's own windows have it) -- in a moulded cream architrave on a
    // sill; red velvet curtains from a pelmet, tied back either side; a seat under it, panelled, its green cushion and two scatter cushions
    public static Body BuildWindow(byte[] header)
    {
        var m = new CarMesh("the window", new[] { -1 }) { Limit = 2000 };
        const float half = 400, y0 = 760, y1 = 2120;
        // the glass: panes in a grid (4 across, 8 up), each its own glass, the roundel over the middle four
        const int across = 4, up = 8;
        float pw = 2 * half / across, ph = (y1 - y0) / up;
        var mid = V(0, (y0 + y1) / 2, 10);
        for (var i = 0; i < across; i++)
            for (var j = 0; j < up; j++)
            {
                float x0 = -half + i * pw, yy = y0 + j * ph;
                var c = (i + j) % 2 == 0 ? 6 * 16 + 12 : 2 * 16 + 13;
                if (Hash(i, j) % 5 == 0) c = 7 * 16 + 12;
                U(m, c, Z, V(x0, yy, 8), V(x0 + pw, yy, 8), V(x0 + pw, yy + ph, 8), V(x0, yy + ph, 8));
            }
        // (the lead between the panes)
        for (var i = 1; i < across; i++) Hard(m, V(-half + i * pw, (y0 + y1) / 2, 14), V(10, y1 - y0, 8), Iron);
        for (var j = 1; j < up; j++) Hard(m, V(0, y0 + j * ph, 14), V(2 * half, 10, 8), Iron);
        // the roundel: a lead ring, the blue, the teal, the star
        Disc(m, mid + V(0, 0, 12), Z, X, 250, 16, 3 * 16 + 1, true);
        Disc(m, mid + V(0, 0, 14), Z, X, 232, 16, 12 * 16 + 8, true);
        Disc(m, mid + V(0, 0, 16), Z, X, 150, 16, 10 * 16 + 10, true);
        var star = Enumerable.Range(0, 16).Select(k => mid + V(0, 0, 18) + (X * MathF.Cos(k * MathF.PI / 8) + Y * MathF.Sin(k * MathF.PI / 8)) * (k % 2 == 0 ? 200 : 70)).ToArray();
        for (var k = 0; k < 16; k += 2)
            U(m, k % 4 == 0 ? 2 * 16 + 15 : 15 * 16 + 5, Z, mid + V(0, 0, 18), star[(k + 15) % 16], star[k], star[(k + 1) % 16]);
        // the architrave, the sill
        foreach (var s in new[] { -1f, 1f }) Box(m, V(s * (half + 55), (y0 + y1) / 2 + 40, 30), V(110, y1 - y0 + 200, 60), 12, Cream, Plaster);
        Box(m, V(0, y1 + 90, 34), V(2 * half + 240, 120, 68), 14, Cream, Plaster);
        Box(m, V(0, y0 - 30, 70), V(2 * half + 200, 60, 140), 10, Cream, Plaster);
        // the curtains: from under the pelmet to the floor, tied back towards the sides; the pelmet over them, its gold trim
        const float top = 2330;
        foreach (var s in new[] { -1f, 1f })
        {
            var outer = V(s * (half + 230), top, 90);
            var inner = V(s * (half - 60), top, 90);
            HotelKit.Drape(m, outer, inner, top - 30, 5, 46, Z, Curtain, new[] { 1f, 0.95f, 0.7f, 0.42f, 0.4f, 0.55f, 0.72f, 0.8f }, perPleat: 4);
            HotelKit.Rod(m, V(s * (half + 120), 1180, 130), V(s * (half + 230), 1190, 120), 18, Gold, 5);
        }
        Box(m, V(0, top + 70, 100), V(2 * half + 520, 180, 80), 10, Curtain);
        Box(m, V(0, top - 14, 142), V(2 * half + 524, 24, 10), 4, Gold);
        // the seat: a panelled box, its cushion, two cushions at its ends
        var seatTop = 420f;
        Box(m, V(0, seatTop / 2, SeatDeep / 2), V(2 * half + 200, seatTop, SeatDeep), 10, Oak, OakPale);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.RaisedPanel(m, V(s * 250, seatTop / 2 - 10, SeatDeep), X, Y, Z, 200, 130, 16, 14, 8, Oak, OakPale);
        HotelKit.Cushion(m, V(0, seatTop + 40, SeatDeep / 2 + 10), V(half + 80, 42, SeatDeep / 2 - 20), 6, Velvet, 14, 5);
        HotelKit.Cushion(m, V(-half + 40, seatTop + 170, 150), V(120, 120, 44), 3, Oxblood, 10, 5);
        HotelKit.Cushion(m, V(half - 60, seatTop + 160, 140), V(110, 110, 44), 3, Gold, 10, 5);
        return Finish(m, 1024, header);
    }

    // a body made: the faces the camera never sees where it stands (`beta`) left out
    private static Body Finish(CarMesh m, int beta, byte[] header)
    {
        Seen(m, beta);
        return m.ToBody(header);
    }
}

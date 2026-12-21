using System;
using System.Linq;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's old camp's furniture (cave 184): her tin chest (shut, half open, open and empty), the map table she planned her stages on, a
// folding chair, her gramophone on a crate, the little stove with its coffee pot, a camp bed, pennants and a poster from her rally days,
// jerry cans and a spare tyre.
internal static partial class DottieCaveProps
{
    // ---- the tin chest: a trunk of green-enamelled tin, brass corners, two timber battens round it, its lid hinged at the back.
    // `open` 0 shut, 1 half open, 2 open (its inside empty, its red lining showing)
    private const float ChestW = 900, ChestD = 560, ChestH = 430;
    private static Body BuildChest(byte[] header, int open)
    {
        var m = Mesh("Dottie's tin chest");
        float w = ChestW / 2, d = ChestD / 2, h = ChestH;
        // its walls outside, each its own face, and inside (seen when open): the lining
        HotelKit.Face(m, Tin, Z, V(-w, 0, d), V(w, 0, d), V(w, h, d), V(-w, h, d));
        HotelKit.Face(m, Tin, -Z, V(-w, 0, -d), V(w, 0, -d), V(w, h, -d), V(-w, h, -d));
        HotelKit.Face(m, Tin, X, V(w, 0, -d), V(w, h, -d), V(w, h, d), V(w, 0, d));
        HotelKit.Face(m, Tin, -X, V(-w, 0, -d), V(-w, h, -d), V(-w, h, d), V(-w, 0, d));
        const float t = 24;
        HotelKit.Face(m, Blanket, -Z, V(-w + t, 60, d - t), V(w - t, 60, d - t), V(w - t, h, d - t), V(-w + t, h, d - t));
        HotelKit.Face(m, Blanket, Z, V(-w + t, 60, -d + t), V(w - t, 60, -d + t), V(w - t, h, -d + t), V(-w + t, h, -d + t));
        HotelKit.Face(m, Blanket, -X, V(w - t, 60, -d + t), V(w - t, h, -d + t), V(w - t, h, d - t), V(w - t, 60, d - t));
        HotelKit.Face(m, Blanket, X, V(-w + t, 60, -d + t), V(-w + t, h, -d + t), V(-w + t, h, d - t), V(-w + t, 60, d - t));
        HotelKit.Face(m, new Finish(4 * 16 + 1, 0.7f), Y, V(-w + t, 60, -d + t), V(w - t, 60, -d + t), V(w - t, 60, d - t), V(-w + t, 60, d - t));
        // (the rim: the walls' tops)
        HotelKit.Face(m, TinDark, Y, V(-w, h, d - t), V(w, h, d - t), V(w, h, d), V(-w, h, d));
        HotelKit.Face(m, TinDark, Y, V(-w, h, -d), V(w, h, -d), V(w, h, -d + t), V(-w, h, -d + t));
        HotelKit.Face(m, TinDark, Y, V(w - t, h, -d + t), V(w, h, -d + t), V(w, h, d - t), V(w - t, h, d - t));
        HotelKit.Face(m, TinDark, Y, V(-w, h, -d + t), V(-w + t, h, -d + t), V(-w + t, h, d - t), V(-w, h, d - t));
        // two timber battens round it, a skid under it, brass corner caps, handles at its ends
        foreach (var x in new[] { -w * 0.55f, w * 0.55f })
        {
            HotelKit.HardBox(m, V(x, h / 2, d + 10), V(70, h - 10, 20), Wood);
            HotelKit.HardBox(m, V(x, h / 2, -d - 10), V(70, h - 10, 20), Wood);
        }
        HotelKit.HardBox(m, V(0, 15, 0), V(ChestW + 20, 30, ChestD + 20), WoodDark);
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            HotelKit.BevelBox(m, V(sx * (w - 30), 70, sz * (d - 30)), V(80, 110, 80), 12, Brass, BrassDark);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, V(s * (w + 10), h * 0.6f, 0), V(20, 50, 200), Iron);
            HotelKit.Rod(m, V(s * (w + 40), h * 0.6f + 20, -80), V(s * (w + 40), h * 0.6f + 20, 80), 16, Iron, 5);
        }
        // the hasp's staple on its front
        HotelKit.BevelBox(m, V(0, h - 70, d + 12), V(90, 70, 24), 6, Brass, BrassDark);

        // the lid: hinged along the back's top edge, turned up `open` -- 0, 52 and 108 degrees
        var angle = open switch { 0 => 0f, 1 => 52f, _ => 108f } * MathF.PI / 180;
        var hinge = V(0, h, -d);
        Vector3 T(Vector3 p) => hinge + V(p.X, p.Y * MathF.Cos(angle) + p.Z * MathF.Sin(angle), p.Z * MathF.Cos(angle) - p.Y * MathF.Sin(angle));
        Vector3 N(Vector3 n) => Vector3.Normalize(V(n.X, n.Y * MathF.Cos(angle) + n.Z * MathF.Sin(angle), n.Z * MathF.Cos(angle) - n.Y * MathF.Sin(angle)));
        void F(Finish f, Vector3 n, params Vector3[] c) => HotelKit.Face(m, f, N(n), c.Select(T).ToArray());
        void U(int colour, Vector3 n, params Vector3[] c) => HotelKit.Unlit(m, colour, N(n), c.Select(T).ToArray());
        // (its shape in the hinge's frame: z 0 at the hinge to ChestD at the front, a low arch over the top, 90 to 150 high)
        float D = ChestD + 10, e = 90, crown = 150;
        float[] zs = { -5, D * 0.2f, D * 0.5f, D * 0.8f, D + 5 };
        float Hgt(float z) => e + (crown - e) * MathF.Sin(MathF.PI * (z + 5) / (D + 10));
        for (var k = 0; k + 1 < zs.Length; k++)
        {
            float z0 = zs[k], z1 = zs[k + 1], y0 = Hgt(z0), y1 = Hgt(z1);
            var n = Vector3.Normalize(V(0, z1 - z0, -(y1 - y0)));
            F(Tin, n, V(-w - 5, y0, z0), V(w + 5, y0, z0), V(w + 5, y1, z1), V(-w - 5, y1, z1));
        }
        foreach (var s in new[] { -1f, 1f })
            for (var k = 0; k + 1 < zs.Length; k++)
                F(TinDark, X * s, V(s * (w + 5), 0, zs[k]), V(s * (w + 5), Hgt(zs[k]), zs[k]), V(s * (w + 5), Hgt(zs[k + 1]), zs[k + 1]), V(s * (w + 5), 0, zs[k + 1]));
        F(TinDark, Z, V(-w - 5, 0, D + 5), V(w + 5, 0, D + 5), V(w + 5, Hgt(D + 5), D + 5), V(-w - 5, Hgt(D + 5), D + 5));
        F(TinDark, -Z, V(-w - 5, 0, -5), V(w + 5, 0, -5), V(w + 5, Hgt(-5), -5), V(-w - 5, Hgt(-5), -5));
        // (its underside, the lining, seen when it is up; a pocket sewn in it, empty)
        F(Blanket, -Y, V(-w + 10, 2, 10), V(w - 10, 2, 10), V(w - 10, 2, D - 10), V(-w + 10, 2, D - 10));
        F(new Finish(4 * 16 + 1, 0.7f), -Y, V(-w * 0.5f, -1, D * 0.3f), V(w * 0.5f, -1, D * 0.3f), V(w * 0.5f, -1, D * 0.75f), V(-w * 0.5f, -1, D * 0.75f));
        // the battens over the lid, the hasp down its front, and her initials painted on top in white: D. R.
        foreach (var x in new[] { -w * 0.55f, w * 0.55f })
            for (var k = 0; k + 1 < zs.Length; k++)
            {
                float z0 = zs[k], z1 = zs[k + 1], y0 = Hgt(z0) + 10, y1 = Hgt(z1) + 10;
                var n = Vector3.Normalize(V(0, z1 - z0, -(y1 - y0)));
                F(Wood, n, V(x - 35, y0, z0), V(x + 35, y0, z0), V(x + 35, y1, z1), V(x - 35, y1, z1));
            }
        F(Brass, Z, V(-40, -90, D + 16), V(40, -90, D + 16), V(40, Hgt(D) - 10, D + 16), V(-40, Hgt(D) - 10, D + 16));
        var top = crown + 4;
        void Mark(float ax, float az, float bx, float bz)
        {
            var dd = Vector3.Normalize(V(bx - ax, 0, bz - az));
            var sd = Vector3.Cross(Y, dd) * 14;
            U(PaintWhite, Y, V(ax, top, az) - sd, V(bx, top, bz) - sd, V(bx, top, bz) + sd, V(ax, top, az) + sd);
        }
        // (D)
        Mark(-130, D * 0.35f, -130, D * 0.65f); Mark(-130, D * 0.35f, -70, D * 0.4f); Mark(-70, D * 0.4f, -50, D * 0.5f); Mark(-50, D * 0.5f, -70, D * 0.6f); Mark(-70, D * 0.6f, -130, D * 0.65f);
        // (R)
        Mark(40, D * 0.35f, 40, D * 0.65f); Mark(40, D * 0.35f, 110, D * 0.38f); Mark(110, D * 0.38f, 110, D * 0.48f); Mark(110, D * 0.48f, 40, D * 0.5f); Mark(60, D * 0.5f, 120, D * 0.65f);
        return m.ToBody(header);
    }

    // ---- the map table: a trestle table, its top at 720 -- her stage maps spread over it, a route in red, a compass, a mug, a pencil, a
    // stopwatch
    private static Body BuildMapTable(byte[] header)
    {
        var m = Mesh("Dottie's map table");
        const float top = 720, w = 700, d = 420;
        HotelKit.BevelBox(m, V(0, top - 30, 0), V(2 * w, 60, 2 * d), 14, WoodDark, Wood);
        // the trestles: an A of two legs at each end, a stretcher between them
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Rod(m, V(s * (w - 140), top - 60, -d + 60), V(s * (w - 100), 0, -d + 20), 34, WoodDark, 6);
            HotelKit.Rod(m, V(s * (w - 140), top - 60, d - 60), V(s * (w - 100), 0, d - 20), 34, WoodDark, 6);
            HotelKit.HardBox(m, V(s * (w - 130), 300, 0), V(60, 60, 2 * d - 120), Wood);
        }
        HotelKit.Rod(m, V(-w + 130, 300, 0), V(w - 130, 300, 0), 26, Wood, 6);
        // the maps: three sheets, each a pale face a hair over the last, slightly turned
        var rng = new Random(184);
        var sheets = new (float X, float Z, float W, float D, float A, int Colour)[]
        {
            (-200, 40, 520, 380, 0.12f, 2 * 16 + 9), (230, -60, 560, 400, -0.08f, 2 * 16 + 11), (60, 140, 480, 320, 0.25f, 7 * 16 + 10),
        };
        var y = top + 2f;
        foreach (var (sx, sz, sw, sd, a, colour) in sheets)
        {
            Vector3 P(float u, float v) => V(sx + u * MathF.Cos(a) - v * MathF.Sin(a), y, sz + u * MathF.Sin(a) + v * MathF.Cos(a));
            HotelKit.Unlit(m, colour, Y, P(-sw / 2, -sd / 2), P(sw / 2, -sd / 2), P(sw / 2, sd / 2), P(-sw / 2, sd / 2));
            // (contour lines in brown, a road in grey; on the top sheet the stage's route in red, its checkpoints dots)
            for (var k = 0; k < 3; k++)
            {
                float r = 50 + k * 45;
                for (var j = 0; j < 8; j++)
                {
                    float a0 = j * MathF.Tau / 8, a1 = (j + 1) * MathF.Tau / 8;
                    Vector3 p0 = P(-sw / 5 + r * MathF.Cos(a0), r * 0.7f * MathF.Sin(a0)), p1 = P(-sw / 5 + r * MathF.Cos(a1), r * 0.7f * MathF.Sin(a1));
                    Stroke(m, 1 * 16 + 7, Y, p0, p1, 6, 1);
                }
            }
            y += 2;
        }
        {
            var (sx, sz, sw, sd, a, _) = sheets[2];
            Vector3 P(float u, float v) => V(sx + u * MathF.Cos(a) - v * MathF.Sin(a), y + 1, sz + u * MathF.Sin(a) + v * MathF.Cos(a));
            var route = Enumerable.Range(0, 7).Select(k => P(-sw / 2 + 40 + k * (sw - 80) / 6, (float)(rng.NextDouble() - 0.5) * sd * 0.6f)).ToArray();
            for (var k = 0; k + 1 < route.Length; k++) Stroke(m, PaintRed, Y, route[k], route[k + 1], 12, 1);
            foreach (var p in new[] { route[0], route[3], route[6] }) Plate(m, p + Y * 2, Y, X, Z, 20, 6, null, PaintBlack);
        }
        // a compass (brass ring, pale face, red needle), a mug, a pencil, a stopwatch on its lanyard
        HotelKit.Turned(m, V(-480, top, -250), new (float, float)[] { (70, 0), (74, 10), (74, 26), (66, 30), (0, 30) }, 10, Brass);
        Stroke(m, PaintRed, Y, V(-480, top + 31, -300), V(-480, top + 31, -200), 14, 1);
        HotelKit.Lathe(m, V(500, top, 250), Y, X, Z, new (float, float)[] { (0, 0), (60, 0), (64, 140), (56, 140), (50, 20) }, 10, _ => Enamel);
        Plate(m, V(500, top + 120, 250), Y, X, Z, 52, 10, null, Roast.Colour + 1);
        HotelKit.Rod(m, V(570, top + 70, 250), V(610, top + 70, 250), 14, Enamel, 4);
        HotelKit.Rod(m, V(-120, top + 12, -280), V(120, top + 12, -330), 9, new Finish(6 * 16 + 9, 0.6f), 6);
        HotelKit.Turned(m, V(300, top + 4, -260), new (float, float)[] { (0, 0), (60, 0), (64, 14), (60, 26), (0, 28) }, 10, IronPale);
        Plate(m, V(300, top + 33, -260), Y, X, Z, 48, 10, null, PaintWhite);
        Stroke(m, PaintBlack, Y, V(300, top + 34, -260), V(330, top + 34, -290), 6, 1);
        return m.ToBody(header);
    }

    // ---- a folding camp chair: crossed timber legs, a canvas seat and back, arm rests; facing +z
    private static Body BuildCampChair(byte[] header)
    {
        var m = Mesh("Dottie's camp chair");
        const float w = 240, seat = 440;
        foreach (var s in new[] { -1f, 1f })
        {
            // (the X of its legs at each side, the arm rest over them, the back's upright)
            HotelKit.Rod(m, V(s * w, 0, -200), V(s * w, seat, 200), 18, Wood, 6);
            HotelKit.Rod(m, V(s * w, 0, 200), V(s * w, seat, -200), 18, Wood, 6);
            HotelKit.BevelBox(m, V(s * w, 640, 20), V(60, 34, 440), 8, Wood, WoodPale);
            HotelKit.Rod(m, V(s * w, seat, -200), V(s * w, 900, -260), 18, Wood, 6);
            HotelKit.Rod(m, V(s * w, seat, 200), V(s * w, 630, 200), 16, Wood, 6);
        }
        // the seat's canvas, sagging a little between its rails; the back's canvas band
        HotelKit.Face(m, Canvas, Y, V(-w, seat, -190), V(w, seat, -190), V(w, seat - 30, 0), V(-w, seat - 30, 0));
        HotelKit.Face(m, Canvas, Y, V(-w, seat - 30, 0), V(w, seat - 30, 0), V(w, seat, 190), V(-w, seat, 190));
        HotelKit.Face(m, CanvasDark, Vector3.Normalize(V(0, 0.15f, 1)), V(-w, 640, -225), V(w, 640, -225), V(w, 860, -255), V(-w, 860, -255));
        HotelKit.Face(m, CanvasDark, -Vector3.Normalize(V(0, 0.15f, 1)), V(-w, 640, -230), V(w, 640, -230), V(w, 860, -260), V(-w, 860, -260));
        // a rug folded over its arm
        HotelKit.Cushion(m, V(w, 660, 20), V(50, 40, 180), 3, Blanket, 8, 4);
        return m.ToBody(header);
    }

    // ---- the gramophone, on a crate: a box, its turntable and a record, the tone arm, the horn up and out to the front
    private static Body BuildGramophone(byte[] header)
    {
        var m = Mesh("Dottie's gramophone");
        Crate(m, V(0, 260, 0), V(520, 520, 520), false);
        const float b = 520;
        HotelKit.BevelBox(m, V(0, b + 90, 0), V(380, 180, 380), 16, WoodDark, Wood);
        HotelKit.Rod(m, V(190, b + 110, 60), V(260, b + 110, 60), 10, Brass, 5);
        HotelKit.Rod(m, V(260, b + 110, 60), V(260, b + 60, 100), 10, Brass, 5);
        // the turntable and its record (black with a red label)
        Plate(m, V(0, b + 182, 0), Y, X, Z, 160, 14, Black);
        Plate(m, V(0, b + 185, 0), Y, X, Z, 50, 8, null, PaintRed);
        HotelKit.Turned(m, V(0, b + 180, 0), new (float, float)[] { (8, 0), (8, 24), (0, 26) }, 4, IronPale);
        // the tone arm from the back corner, and the horn: a flared brass trumpet up and forward
        HotelKit.Turned(m, V(130, b + 180, -130), new (float, float)[] { (30, 0), (30, 40), (0, 46) }, 6, Brass);
        HotelKit.Rod(m, V(130, b + 210, -130), V(40, b + 200, 60), 12, Brass, 5);
        var axis = Vector3.Normalize(V(0, 0.75f, 0.66f));
        var u = X;
        var v = Vector3.Cross(axis, u);
        HotelKit.Lathe(m, V(130, b + 210, -130), axis, u, v, new (float, float)[] { (24, 0), (26, 140), (40, 260), (70, 360), (130, 440), (210, 490), (220, 500) }, 12, k => k < 5 ? Brass : BrassDark);
        HotelKit.Lathe(m, V(130, b + 210, -130), axis, -u, v, new (float, float)[] { (200, 492), (120, 450), (40, 380), (0, 340) }, 12, _ => new Finish(6 * 16 + 2, 0.5f));
        return m.ToBody(header);
    }

    // ---- the little stove: an iron box on legs, its ring burning; the coffee pot on it, two tin cups beside it on a shelf
    private static Body BuildStove(byte[] header)
    {
        var m = Mesh("Dottie's stove and coffee pot");
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            HotelKit.Rod(m, V(sx * 200, 0, sz * 150), V(sx * 200, 420, sz * 150), 18, Iron, 5);
        HotelKit.BevelBox(m, V(0, 520, 0), V(460, 200, 360), 14, Iron, IronPale);
        // its door with a window of fire, its top's ring glowing under the pot
        HotelKit.Face(m, IronPale, Z, V(-120, 450, 182), V(120, 450, 182), V(120, 590, 182), V(-120, 590, 182));
        HotelKit.Unlit(m, GlowHot, Z, V(-80, 470, 186), V(80, 470, 186), V(80, 520, 186), V(-80, 520, 186));
        HotelKit.Unlit(m, Glow, Z, V(-80, 520, 186), V(80, 520, 186), V(60, 560, 186), V(-60, 560, 186));
        HotelKit.Lathe(m, V(0, 620, 0), Y, X, Z, new (float, float)[] { (110, 0), (130, 6), (110, 12) }, 12, _ => new Finish(15 * 16 + 1, 0.2f));
        // the coffee pot: blue enamel, a domed lid, a glass knob, a spout, a handle
        HotelKit.Turned(m, V(0, 622, 0), new (float, float)[] { (0, 0), (120, 0), (130, 20), (120, 160), (95, 230), (70, 250), (72, 262), (60, 270) }, 12, Enamel);
        HotelKit.Turned(m, V(0, 890, 0), new (float, float)[] { (30, -20), (40, 0), (34, 30), (0, 40) }, 8, Glass);
        HotelKit.Rod(m, V(110, 700, 0), V(200, 820, 0), 18, Enamel, 6);
        HotelKit.Rod(m, V(-110, 830, 0), V(-190, 800, 0), 16, Black, 5);
        HotelKit.Rod(m, V(-190, 800, 0), V(-150, 660, 0), 16, Black, 5);
        // a shelf at its side, two tin cups on it
        HotelKit.HardBox(m, V(300, 560, 0), V(140, 20, 300), WoodDark);
        foreach (var z in new[] { -70f, 70f })
        {
            HotelKit.Lathe(m, V(300, 570, z), Y, X, Z, new (float, float)[] { (0, 0), (44, 0), (48, 100), (42, 100), (38, 10) }, 8, _ => IronPale);
            HotelKit.Rod(m, V(348, 620, z), V(370, 620, z), 10, IronPale, 4);
        }
        return m.ToBody(header);
    }

    // ---- a camp bed: canvas on a timber frame on folding legs, a grey blanket, a pillow, a book left open on it; lengthwise along x
    private static Body BuildCot(byte[] header)
    {
        var m = Mesh("Dottie's camp bed");
        const float w = 950, d = 340, top = 400;
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Rod(m, V(-w, top, s * d), V(w, top, s * d), 22, Wood, 6);
            foreach (var x in new[] { -w + 100, 0, w - 100 })
            {
                HotelKit.Rod(m, V(x, top, s * d), V(x - 60, 0, -s * d * 0.8f), 14, WoodDark, 5);
            }
        }
        foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, V(s * w, top, -d), V(s * w, top, d), 22, Wood, 6);
        HotelKit.Face(m, Canvas, Y, V(-w + 20, top - 10, -d + 10), V(w - 20, top - 10, -d + 10), V(w - 20, top - 10, d - 10), V(-w + 20, top - 10, d - 10));
        // the blanket over most of it, its edge folded back; the pillow at its west end
        HotelKit.Cushion(m, V(120, top + 30, 0), V(720, 50, d + 20), 6, Blanket, 12, 4);
        HotelKit.Cushion(m, V(-760, top + 60, 0), V(150, 60, d - 40), 3, Paper, 10, 4);
        HotelKit.Cushion(m, V(-500, top + 70, 0), V(60, 30, d + 30), 4, new Finish(4 * 16 + 5, 0.8f), 8, 3);
        // the book, open face down on the blanket
        var bk = V(300, top + 82, 80);
        HotelKit.Face(m, new Finish(8 * 16 + 3, 0.8f), Vector3.Normalize(V(-0.3f, 1, 0)), bk + V(-160, 0, -110), bk + V(0, 30, -110), bk + V(0, 30, 110), bk + V(-160, 0, 110));
        HotelKit.Face(m, new Finish(8 * 16 + 3, 0.8f), Vector3.Normalize(V(0.3f, 1, 0)), bk + V(0, 30, -110), bk + V(160, 0, -110), bk + V(160, 0, 110), bk + V(0, 30, 110));
        return m.ToBody(header);
    }

    // ---- rally pennants: a string sagging along the wall (its back on z 0), triangles in the rally's colours, a chequered one between
    private static Body BuildBunting(byte[] header)
    {
        var m = Mesh("rally pennants");
        const int n = 11;
        int[] colours = { PaintRed, 15 * 16 + 4, 12 * 16 + 8, PaintWhite, 8 * 16 + 9 };
        Vector3 At(float t) => V(-1100 + 2200 * t, 1880 - 260 * MathF.Sin(MathF.PI * t), 30);
        for (var k = 0; k < 20; k++) Stroke(m, PaintBlack, Z, At(k / 20f), At((k + 1) / 20f), 10, 6);
        HotelKit.Orb(m, At(0) + Y * 10, 24, Iron, 4, 2);
        HotelKit.Orb(m, At(1) + Y * 10, 24, Iron, 4, 2);
        for (var k = 0; k < n; k++)
        {
            float t0 = (k + 0.15f) / n, t1 = (k + 0.85f) / n;
            Vector3 a = At(t0), b = At(t1), tip = (a + b) / 2 - Y * 220 + Z * 10;
            if (k == n / 2)
            {
                // (the chequered one)
                for (var j = 0; j < 4; j++)
                {
                    float s0 = j / 4f, s1 = (j + 1) / 4f;
                    HotelKit.Unlit(m, j % 2 == 0 ? PaintBlack : PaintWhite, Z, Vector3.Lerp(a, tip, s0), Vector3.Lerp(b, tip, s0), Vector3.Lerp(b, tip, s1), Vector3.Lerp(a, tip, s1));
                }
                continue;
            }
            HotelKit.Unlit(m, colours[k % colours.Length], Z, a + Z * 4, b + Z * 4, tip);
        }
        return m.ToBody(header);
    }

    // ---- a rally poster on the rock: a framed print -- a sky, dunes, a car flying off a crest with its dust behind, a red title band
    private static Body BuildPoster(byte[] header)
    {
        var m = Mesh("a rally poster");
        const float x0 = -400, x1 = 400, y0 = 1020, y1 = 1880, z = 20;
        HotelKit.BevelBox(m, V(0, (y0 + y1) / 2, 12), V(x1 - x0, y1 - y0, 24), 8, WoodDark, Wood);
        HotelKit.Unlit(m, 12 * 16 + 9, Z, V(x0 + 40, 1380, z + 6), V(x1 - 40, 1380, z + 6), V(x1 - 40, y1 - 140, z + 6), V(x0 + 40, y1 - 140, z + 6));
        HotelKit.Unlit(m, 15 * 16 + 5, Z, V(200, 1600, z + 8), V(270, 1600, z + 8), V(270, 1670, z + 8), V(200, 1670, z + 8));
        // the dunes
        HotelKit.Unlit(m, 2 * 16 + 9, Z, V(x0 + 40, y0 + 160, z + 7), V(100, y0 + 160, z + 7), V(100, 1500, z + 7), V(x0 + 40, 1400, z + 7));
        HotelKit.Unlit(m, 2 * 16 + 9, Z, V(100, y0 + 160, z + 7), V(x1 - 40, y0 + 160, z + 7), V(x1 - 40, 1440, z + 7), V(100, 1500, z + 7));
        HotelKit.Unlit(m, 2 * 16 + 6, Z, V(x0 + 40, y0 + 160, z + 8), V(x1 - 40, y0 + 160, z + 8), V(x1 - 40, 1300, z + 8), V(x0 + 40, 1360, z + 8));
        // the car in the air: a body, a cab, two wheels, its dust trailing
        var c = V(60, 1560, z + 10);
        HotelKit.Unlit(m, PaintRed, Z, c + V(-130, -30, 0), c + V(130, -10, 0), c + V(120, 40, 0), c + V(-120, 30, 0));
        HotelKit.Unlit(m, PaintWhite, Z, c + V(-40, 30, 0), c + V(60, 40, 0), c + V(40, 90, 0), c + V(-30, 85, 0));
        foreach (var dx in new[] { -80f, 80f }) Plate(m, c + V(dx, -40, 1), Z, X, Y, 34, 8, null, PaintBlack);
        foreach (var (dx, dy, r) in new[] { (-200f, -40f, 40f), (-260f, -70f, 55f), (-330f, -100f, 60f) }) Plate(m, c + V(dx, dy, 0), Z, X, Y, r, 7, null, 2 * 16 + 11);
        // the title band: red, a line of white letters as strokes, the year in gold
        HotelKit.Unlit(m, PaintRed, Z, V(x0 + 40, y0 + 40, z + 7), V(x1 - 40, y0 + 40, z + 7), V(x1 - 40, y0 + 150, z + 7), V(x0 + 40, y0 + 150, z + 7));
        var rng = new Random(7);
        for (float x = x0 + 80; x < x1 - 140; x += 50) Stroke(m, PaintWhite, Z, V(x, y0 + 80, z + 7), V(x + 20 + rng.Next(14), y0 + 120, z + 7), 12);
        for (var k = 0; k < 4; k++) Stroke(m, 15 * 16 + 4, Z, V(x1 - 130 + k * 24, y0 + 70, z + 7), V(x1 - 130 + k * 24, y0 + 125, z + 7), 10);
        HotelKit.Unlit(m, 3 * 16 + 1, Z, V(x0 + 40, y1 - 140, z + 7), V(x1 - 40, y1 - 140, z + 7), V(x1 - 40, y1 - 40, z + 7), V(x0 + 40, y1 - 40, z + 7));
        for (float x = x0 + 80; x < x1 - 80; x += 60) Stroke(m, 15 * 16 + 4, Z, V(x, y1 - 110, z + 7), V(x + 30, y1 - 70, z + 7), 12);
        return m.ToBody(header);
    }

    // ---- two jerry cans side by side and a spare tyre leaning on them
    private static Body BuildCans(byte[] header)
    {
        var m = Mesh("jerry cans and a spare tyre");
        foreach (var (x, colour) in new[] { (-240f, new Finish(8 * 16 + 3, 0.8f)), (60f, Red) })
        {
            HotelKit.BevelBox(m, V(x, 230, 0), V(170, 460, 340), 22, colour);
            // (the X pressed into its side, its three handles and its spout)
            foreach (var s in new[] { -1f, 1f })
            {
                Stroke(m, colour.Colour - 1, X * s, V(x + s * 85, 60, -140), V(x + s * 85, 400, 140), 20, 2);
                Stroke(m, colour.Colour - 1, X * s, V(x + s * 85, 60, 140), V(x + s * 85, 400, -140), 20, 2);
            }
            foreach (var z in new[] { -90f, 0f, 90f }) HotelKit.Rod(m, V(x - 40, 490, z), V(x + 40, 490, z), 14, colour, 5);
            HotelKit.Turned(m, V(x, 460, -130), new (float, float)[] { (34, 0), (34, 50), (40, 56), (40, 70), (0, 72) }, 6, IronPale);
        }
        // the tyre: a fat ring, black, its tread, leaning on the cans' east end; its hub grey
        var centre = V(380, 300, 40);
        var axis = Vector3.Normalize(V(0.85f, 0.35f, 0.4f));
        var u = Vector3.Normalize(Vector3.Cross(axis, Y));
        var v = Vector3.Cross(axis, u);
        HotelKit.Lathe(m, centre, axis, u, v, new (float, float)[] { (170, -70), (240, -90), (290, -60), (300, 0), (290, 60), (240, 90), (170, 70), (170, -70) }, 14, _ => Black);
        HotelKit.Lathe(m, centre, axis, u, v, new (float, float)[] { (172, -40), (172, 40), (60, 40), (0, 50) }, 10, _ => IronPale);
        return m.ToBody(header);
    }
}

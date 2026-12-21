using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Library;

// The bookcases: walnut, CaseWide across, CaseDeep deep, CaseHigh high, back on z 0. A plinth, the sides, five shelves, a stepped cornice;
// the books -- every one its own: its thickness, height, depth and how far it sits back drawn from the case's seed, its cloth from the
// palette's ramps, gilt bands on some spines (a thick one's spine two faces, rounded), the pages' cream on its top; now and then a gap, a
// stack lying flat, a book leaning at a row's end, and on one shelf an ornament (a vase, a little globe, a photograph, a cup). The
// ladder's case has its brass rail and the ladder hooked on it, its foot out on the floor.
internal static partial class LibraryProps
{
    // the cloths, each a colour low on its ramp and its light
    private static readonly Finish[] Cloths =
    {
        new(4 * 16 + 2, 0.8f), new(4 * 16 + 4, 0.75f), new(12 * 16 + 2, 0.8f), new(12 * 16 + 4, 0.75f), new(8 * 16 + 2, 0.8f), new(9 * 16 + 2, 0.8f),
        new(1 * 16 + 3, 0.8f), new(5 * 16 + 2, 0.8f), new(2 * 16 + 3, 0.8f), new(6 * 16 + 3, 0.8f), new(13 * 16 + 3, 0.75f), new(11 * 16 + 2, 0.7f),
        new(7 * 16 + 3, 0.8f), new(10 * 16 + 2, 0.8f), new(3 * 16 + 2, 0.6f), new(4 * 16 + 1, 0.8f),
    };
    private static readonly Finish Pages = new(2 * 16 + 8, 0.45f);
    private const int ShelfFirst = 150, ShelfPitch = 350, Shelves = 5, CaseInner = 440;

    public static Body BuildBookcase(byte[] header, int seed, int beta, bool ladder)
    {
        var m = new CarMesh("a bookcase", new[] { -1 }) { Limit = 2000 };
        const float w = CaseWide, d = CaseDeep, h = CaseHigh, top = h - 180;
        // the plinth, its front a little back, the sides, the back's shadow
        Box(m, V(0, 60, d / 2 - 12), V(w - 20, 120, d - 24), 10, WalnutDark);
        foreach (var s in new[] { -1f, 1f })
            Box(m, V(s * (w / 2 - 32), (top + 10) / 2, d / 2), V(64, top + 10, d), 9, Walnut, WalnutTop);
        F(m, Shadow, Z, V(-CaseInner, ShelfFirst, 14), V(CaseInner, ShelfFirst, 14), V(CaseInner, top, 14), V(-CaseInner, top, 14));
        // the cornice: a frieze, two mouldings stepping out over it
        Box(m, V(0, top + 50, d / 2), V(w, 100, d), 8, Walnut, WalnutTop);
        Box(m, V(0, top + 118, d / 2 + 10), V(w + 36, 36, d + 20), 10, Walnut, WalnutTop);
        Box(m, V(0, top + 160, d / 2 + 18), V(w + 70, 46, d + 36), 14, WalnutDark, WalnutTop);
        // the shelves (each's top at ShelfFirst + k pitch), the bottom one on the plinth
        for (var k = 0; k < Shelves; k++)
        {
            var y = ShelfFirst + k * ShelfPitch;
            Hard(m, V(0, y - 15, d / 2 + 2), V(2 * CaseInner + 4, 30, d - 16), Walnut, WalnutTop);
        }
        // the books: each compartment from its shelf's top to the next's underside
        var ornamentShelf = 1 + (int)(Hash(seed, 77) % 3);
        for (var k = 0; k < Shelves; k++)
        {
            float yb = ShelfFirst + k * ShelfPitch, yt = k + 1 < Shelves ? ShelfFirst + (k + 1) * ShelfPitch - 30 : top;
            Row(m, seed * 7 + k, yb, yt - yb, d, k == ornamentShelf ? (int)(Hash(seed, k) % 4) : -1);
        }
        if (ladder) Ladder(m, h, d);
        Seen(m, beta);
        return m.ToBody(header);
    }

    // A shelf's row of books from x -CaseInner to CaseInner on `yb`, `clear` under the shelf over it; `ornament` 0-3 one of them in the row
    private static void Row(CarMesh m, int seed, float yb, float clear, float d, int ornament)
    {
        float x = -CaseInner + 2, end = CaseInner - 2;
        var ornamentAt = ornament >= 0 ? -CaseInner + 120 + Rand(seed, 991) * (2 * CaseInner - 420) : float.MaxValue;
        var stacked = false;
        float lastTop = 0;
        for (var i = 0; x < end - 20 && i < 60; i++)
        {
            var r = Rand(seed, i * 13 + 1);
            if (x >= ornamentAt)
            {
                Ornament(m, ornament, x + 100, yb, d);
                x += 210; ornamentAt = float.MaxValue; lastTop = 0;
                continue;
            }
            if (r < 0.05f && x < end - 120) { x += 40 + 50 * Rand(seed, i * 13 + 2); lastTop = 0; continue; }
            if (r < 0.13f && !stacked && x < end - 260)
            {
                // a stack lying flat, its spines to the front, each a little askew of the one under it
                stacked = true;
                var n = 3 + (int)(Hash(seed, i) % 3);
                var y = yb;
                for (var s = 0; s < n && y < yb + clear - 70; s++)
                {
                    float t = 36 + 16 * Rand(seed, i * 7 + s), len = 200 + 40 * Rand(seed, i * 5 + s), off = 12 * (Rand(seed, i * 3 + s) - 0.5f);
                    var cloth = Cloths[Hash(seed + s, i) % Cloths.Length];
                    var deep = 220 + 60 * Rand(seed, i + s * 11);
                    FlatBook(m, V(x + 125 + off, y + t / 2, d - 14 - deep / 2), len, t, deep, cloth);
                    y += t;
                }
                x += 255; lastTop = 0;
                continue;
            }
            var th = 34 + 42 * Rand(seed, i * 13 + 3);
            var ht = clear * (0.62f + 0.32f * Rand(seed, i * 13 + 4));
            if (x + th > end)
            {
                // a row's end: a book leaning on the last one, if there's room for it
                var lean = 0.2f + 0.12f * Rand(seed, i);
                var px = x + (lastTop > 0 ? MathF.Min(lastTop, ht) * MathF.Sin(lean) * 0.9f : 0);
                if (lastTop > 0 && px + th * MathF.Cos(lean) <= end) LeaningBook(m, px, yb, th, ht, d, lean, Cloths[Hash(seed, i * 17) % Cloths.Length], seed + i);
                break;
            }
            var deepB = MathF.Min(d - 30, 200 + 110 * Rand(seed, i * 13 + 5));
            var front = d - 10 - 26 * Rand(seed, i * 13 + 6);
            UprightBook(m, x, yb, th, ht, front, deepB, Cloths[Hash(seed, i * 17) % Cloths.Length], seed * 31 + i);
            x += th + 1.5f;
            lastTop = ht;
        }
    }

    // An upright book: its spine to the front at `front`, x0 to x0 + t, its foot on yb
    private static void UprightBook(CarMesh m, float x0, float yb, float t, float h, float front, float deep, Finish cloth, int seed)
    {
        float x1 = x0 + t, y1 = yb + h, back = front - deep;
        // the spine: a thick one rounded (two faces meeting down its middle, a little forward), a thin one flat
        if (t > 44)
        {
            var xm = (x0 + x1) / 2;
            F(m, cloth, V(-0.35f, 0, 1), V(x0, yb, front - 5), V(xm, yb, front + 3), V(xm, y1, front + 3), V(x0, y1, front - 5));
            F(m, cloth, V(0.35f, 0, 1), V(xm, yb, front + 3), V(x1, yb, front - 5), V(x1, y1, front - 5), V(xm, y1, front + 3));
        }
        else F(m, cloth, Z, V(x0, yb, front), V(x1, yb, front), V(x1, y1, front), V(x0, y1, front));
        // its top (the pages' cream within the boards' edges) and its sides
        F(m, Pages, Y, V(x0 + 3, y1, back), V(x1 - 3, y1, back), V(x1 - 3, y1, front - 4), V(x0 + 3, y1, front - 4));
        F(m, cloth, X, V(x1, yb, back), V(x1, y1, back), V(x1, y1, front - 4), V(x1, yb, front - 4));
        F(m, cloth, -X, V(x0, yb, back), V(x0, y1, back), V(x0, y1, front - 4), V(x0, yb, front - 4));
        // gilt bands across the spine near its head and foot; a label between them on some
        var r = Rand(seed, 5);
        if (r < 0.32f)
        {
            var z = front + (t > 44 ? 4.5f : 1.5f);
            foreach (var y in t > 44 ? new[] { y1 - 34, yb + 22 } : new[] { y1 - 34 })
                U(m, GiltBand, Z, V(x0 + 2, y, z), V(x1 - 2, y, z), V(x1 - 2, y + 9, z), V(x0 + 2, y + 9, z));
            if (r < 0.12f && h > 180)
                U(m, r < 0.11f ? 3 * 16 + 1 : 2 * 16 + 11, Z, V(x0 + 5, y1 - 110, z), V(x1 - 5, y1 - 110, z), V(x1 - 5, y1 - 70, z), V(x0 + 5, y1 - 70, z));
        }
    }

    // A book lying flat: its middle at c, `len` along x, `t` thick, `deep` back; its spine to the front
    private static void FlatBook(CarMesh m, Vector3 c, float len, float t, float deep, Finish cloth)
    {
        float x0 = c.X - len / 2, x1 = c.X + len / 2, y0 = c.Y - t / 2, y1 = c.Y + t / 2, z0 = c.Z - deep / 2, z1 = c.Z + deep / 2;
        F(m, cloth, Z, V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1));
        F(m, cloth, Y, V(x0, y1, z0), V(x1, y1, z0), V(x1, y1, z1), V(x0, y1, z1));
        F(m, Pages, X, V(x1, y0 + 3, z0), V(x1, y1 - 3, z0), V(x1, y1 - 3, z1 - 4), V(x1, y0 + 3, z1 - 4));
        F(m, Pages, -X, V(x0, y0 + 3, z0), V(x0, y1 - 3, z0), V(x0, y1 - 3, z1 - 4), V(x0, y0 + 3, z1 - 4));
        U(m, GiltBand, Z, V(x0 + 20, c.Y - 3, z1 + 1.5f), V(x1 - 20, c.Y - 3, z1 + 1.5f), V(x1 - 20, c.Y + 4, z1 + 1.5f), V(x0 + 20, c.Y + 4, z1 + 1.5f));
    }

    // A book leaning to the left (towards -x) by `lean` radians, its foot's left corner at (px, yb)
    private static void LeaningBook(CarMesh m, float px, float yb, float t, float h, float d, float lean, Finish cloth, int seed)
    {
        float s = MathF.Sin(lean), c = MathF.Cos(lean);
        Vector3 P(float u, float v, float z) => V(px + u * c - v * s, yb + u * s + v * c, z);
        float front = d - 14, back = front - 230;
        var across = V(c, s, 0);
        var up = V(-s, c, 0);
        F(m, cloth, Z, P(0, 0, front), P(t, 0, front), P(t, h, front), P(0, h, front));
        F(m, Pages, up, P(0, h, back), P(t, h, back), P(t, h, front - 4), P(0, h, front - 4));
        F(m, cloth, across, P(t, 0, back), P(t, h, back), P(t, h, front - 4), P(t, 0, front - 4));
        F(m, cloth, -across, P(0, 0, back), P(0, h, back), P(0, h, front - 4), P(0, 0, front - 4));
        if (Rand(seed, 3) < 0.6f)
            foreach (var v in new[] { h - 34, 22f })
                U(m, GiltBand, Z, P(2, v, front + 1.5f), P(t - 2, v, front + 1.5f), P(t - 2, v + 9, front + 1.5f), P(2, v + 9, front + 1.5f));
    }

    // An ornament on a shelf, its middle at x, on yb: 0 a vase, 1 a little globe, 2 a photograph in its frame, 3 a cup
    private static void Ornament(CarMesh m, int kind, float x, float yb, float d)
    {
        var at = V(x, yb, d / 2 + 40);
        switch (kind)
        {
            case 0:
                HotelKit.Turned(m, at, new[] { (0f, 0f), (40f, 0f), (46f, 10f), (70f, 60f), (76f, 110f), (60f, 160f), (34f, 200f), (30f, 225f), (42f, 245f), (0f, 245f) }, 10, Enamel);
                break;
            case 1:
                HotelKit.Turned(m, at, new[] { (0f, 0f), (55f, 0f), (55f, 14f), (14f, 24f), (10f, 60f), (0f, 60f) }, 8, BrassDark);
                HotelKit.Orb(m, at + V(0, 150, 0), 90, Ocean, 10, 5);
                HotelKit.Lathe(m, at + V(0, 150, 0), Z, X, Y, new[] { (100f, -6f), (108f, 0f), (100f, 6f) }, 14, _ => Brass);
                break;
            case 2:
                // (standing on its strut, leaning back a little)
                Box(m, at + V(0, 105, -10), V(170, 210, 22), 5, Gold);
                U(m, 2 * 16 + 6, Z, at + V(-62, 30, 2), at + V(62, 30, 2), at + V(62, 180, 2), at + V(-62, 180, 2));
                U(m, 3 * 16 + 9, Z, at + V(-30, 60, 3), at + V(20, 60, 3), at + V(20, 150, 3), at + V(-30, 150, 3));
                break;
            default:
                HotelKit.Turned(m, at, new[] { (0f, 0f), (60f, 0f), (60f, 20f), (24f, 30f), (16f, 90f), (30f, 110f), (75f, 150f), (80f, 215f), (70f, 215f), (0f, 160f) }, 10, Gold);
                foreach (var s in new[] { -1f, 1f })
                    HotelKit.Rod(m, at + V(s * 76, 200, 0), at + V(s * 112, 150, 0), 10, Gold, 5);
                break;
        }
    }

    // The library ladder: a brass rail along the case's front under its cornice, the ladder hooked on it, its foot LadderOut out on the floor
    // on two little wheels; its rails ModelKit beams, its rungs rods
    private static void Ladder(CarMesh m, float h, float d)
    {
        var railY = h - 260;
        HotelKit.Rod(m, V(-CaseWide / 2 + 10, railY, d + 44), V(CaseWide / 2 - 10, railY, d + 44), 13, Brass, 8);
        foreach (var x in new[] { -CaseWide / 2 + 40f, CaseWide / 2 - 40f })
            Hard(m, V(x, railY, d + 22), V(30, 30, 48), BrassDark);
        const float cx = 120, half = 180;
        var footZ = d + LadderOut - 40;
        foreach (var s in new[] { -1f, 1f })
        {
            var top = V(cx + s * half, railY - 20, d + 52);
            var foot = V(cx + s * half, 40, footZ);
            ModelKit.Beam(m, foot, top, X, 46, 30, 8, Oak);
            HotelKit.Lathe(m, top + V(0, 12, -2), X, Y, Z, new[] { (0f, -14f), (16f, -14f), (16f, 14f), (0f, 14f) }, 6, _ => Brass);
            HotelKit.Orb(m, foot + V(0, -8, 0), 34, Iron, 8, 3);
        }
        for (var k = 1; k <= 6; k++)
        {
            var t = k / 7f;
            var p = Vector3.Lerp(V(cx, 40, footZ), V(cx, railY - 20, d + 52), t);
            HotelKit.Rod(m, p + V(-half + 20, 0, 0), p + V(half - 20, 0, 0), 15, OakPale, 4);
        }
    }
}

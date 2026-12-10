using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Stella Entities' private booths (the user, 2026-11-17: "Some smaller booths, perhaps just one side, with curtains drawn that we can't see
// into" + "we should add a small waste paper bin that's overflowing with tissue to each booth"):
//   - BoothDrape: two curtains drawn right across a booth's way in -- heavy red velvet in deep folds to the floor, a gold band along the
//     hem, a swagged and fringed valance over them, a gold tassel on its cord at each side; 1,536 across (the three cells of a booth's
//     opening); its own +z out of the booth, its width along x (the actor turned to face the corridor)
//   - TissueBin: a small round bin, crumpled tissues heaped over its rim and a couple dropped by it
internal static partial class CitadelProps
{
    public const int TissueBin = 183, BoothDrape = 184;
    public const float DrapeHalf = 768, DrapeHigh = 1900;

    public static Body BuildBoothDrape(byte[] header)
    {
        // (remodelled 2026-12-03, the club's total revisit: the velvet hung in soft pleats from a brass pole, a swagged valance over it.
        // Again 2026-12-09, the quality sweep -- in the game it read as a flat red sheet, its soft pleats all lit alike: heavy velvet now,
        // two curtains drawn to meet in the middle, each in five deep folds whose faces are their own -- a fold's two shoulders, its lit
        // slope and its slope in shade each a strip of its own points and its own red, so the folds show whatever the light -- swelling
        // towards the hem, a gold band along it; over them the hall's swagged valance with its gold fringe on a brass pole, a gilt boss
        // and a pleated tail where the swags meet, and a tie-back's gold cord and tassel hanging at each side. All of it inside the
        // opening (DrapeHalf either side) and the wall's thickness (z 0 to 250), under the lintel)
        var m = new CarMesh("a booth's drawn curtain", new[] { -1 }) { Limit = 1100 };
        BoothCurtain(m, -DrapeHalf + 6, 34, 5, 0, 0);
        BoothCurtain(m, -34, DrapeHalf - 6, 5, 16, 3);
        const float Top = DrapeHigh + 82, Out = 150;
        HotelKit.Rod(m, new Vector3(-DrapeHalf + 12, Top + 6, Out - 8), new Vector3(DrapeHalf - 12, Top + 6, Out - 8), 22, ClubBrassF);
        ClubValance(m, new Vector3(-DrapeHalf + 14, Top, Out), new Vector3(DrapeHalf - 14, Top, Out), 300, 3, 64, Vector3.UnitZ);
        for (var k = 0; k <= 3; k++)
        {
            var x = -DrapeHalf + 60 + k * (2 * DrapeHalf - 120) / 3;
            var end = k is 0 or 3;
            // the tail: a little cascade of pleats, longer at the ends, a gold hem; the boss over it
            HotelKit.Drape(m, new Vector3(x - 62, Top - 10, Out + 26), new Vector3(x + 62, Top - 10, Out + 26), end ? 470 : 330, 3, 34, Vector3.UnitZ, ClubVelvetDeepF, new[] { 1f, 0.92f, 0.8f }, 26);
            HotelKit.Orb(m, new Vector3(x, Top - 6, Out + 44), 40, ClubBrassF, 6, 3);
        }
        // the tie-backs' cords and tassels, hanging free while the curtains are drawn
        var gilt = new Finish(100, 1f); var giltShade = new Finish(98, 0.9f);
        foreach (var s in new[] { -1f, 1f })
        {
            var hang = new Vector3(s * (DrapeHalf - 64), Top - 470, Out + 46);
            HotelKit.Rod(m, hang, hang - new Vector3(0, 300, 0), 10, gilt, 4);
            HotelKit.Lathe(m, hang - new Vector3(0, 290, 0), -Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
                new[] { (0f, 0f), (26f, 8f), (38f, 38f), (28f, 68f), (15f, 82f), (22f, 94f), (46f, 236f), (0f, 242f) }, 7, k => k >= 5 ? giltShade : gilt);
        }
        return m.ToBody(header);
    }

    // One drawn curtain from x0 to x1 in `folds` deep folds, its back on z `back`: each fold four strips from the top to the hem -- up its
    // left shoulder, over to its crest, down from it, back into the valley -- each strip its own points (lit as the plane it is) and its
    // own red, the light's side brighter, the far side in shade; the folds deeper towards the hem, swaying a little as cloth hangs; a
    // gold band along the hem, strip by strip
    private static void BoothCurtain(CarMesh m, float x0, float x1, int folds, float back, int seed)
    {
        float[] ys = { DrapeHigh, 1250, 620, 4 }, depth = { 64, 92, 112, 128 };
        float[] across = { 0, 0.2f, 0.5f, 0.8f, 1 }, bulge = { 0, 0.78f, 1, 0.78f, 0 };
        Finish[] reds = { new(67, 0.7f), new(69, 0.7f), new(67, 0.55f), new(65, 0.45f) };
        Finish[] golds = { new(100, 0.7f), new(102, 0.7f), new(99, 0.6f), new(97, 0.5f) };
        var wide = (x1 - x0) / folds;
        for (var i = 0; i < folds; i++)
        {
            // (this fold's corners, row by row: the valleys stay put, the crest sways)
            Vector3 At(int row, int c)
            {
                var sway = MathF.Sin((i + seed) * 1.7f + row * 0.9f) * 12 * bulge[c] * row / 3f;
                return new Vector3(x0 + (i + across[c]) * wide + sway, ys[row], back + depth[row] * bulge[c]);
            }
            for (var c = 0; c < 4; c++)
            {
                var f = reds[c];
                m.Light = f.Light;
                var a = Enumerable.Range(0, ys.Length).Select(r => m.P(0, At(r, c))).ToArray();
                var b = Enumerable.Range(0, ys.Length).Select(r => m.P(0, At(r, c + 1))).ToArray();
                var n = Vector3.Normalize(Vector3.Cross(At(1, c + 1) - At(1, c), Vector3.UnitY));
                if (n.Z < 0) n = -n;
                for (var r = 0; r + 1 < ys.Length; r++)
                    m.In(new[] { a[r], b[r], b[r + 1], a[r + 1] }, f.Colour, (At(r, c) + At(r + 1, c + 1)) / 2 + n * 1000);
                // the hem's gold band on this strip, just proud of it
                Vector3 Hem(int cc, float y) { var t = (ys[2] - y) / (ys[2] - ys[3]); return Vector3.Lerp(At(2, cc), At(3, cc), t) + n * 5; }
                HotelKit.Face(m, golds[c], n, Hem(c, 90), Hem(c + 1, 90), Hem(c + 1, 170), Hem(c, 170));
            }
        }
    }

    public static Body BuildTissueBin(byte[] header)
    {
        // (remodelled 2026-12-03: a turned bin in black lacquer, a brass band and a rolled brass rim, crumpled tissues heaped over it and two
        // dropped beside it -- each tissue a ball pushed in and out, ClubCrumple)
        var m = new CarMesh("a waste paper bin, overflowing", new[] { -1 });
        var lacquer = new Finish(49, 0.8f);
        (float, float)[] bin = { (0, 0), (112, 0), (120, 10), (132, 120), (138, 150), (146, 262), (158, 274), (160, 292), (150, 302), (0, 302) };
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, bin, 10, k => k is 3 or 5 or 6 or 7 ? ClubBrassF : k == 8 ? new Finish(48, 0.3f) : lacquer);
        var tissue = new Finish(42, 0.5f);
        (float X, float Y, float Z, float R)[] heap =
        {
            (0, 330, 0, 78), (-72, 318, 44, 64), (66, 320, -52, 66), (44, 372, 52, 58), (-54, 376, -42, 56),
            (6, 412, 8, 52), (96, 306, 58, 54), (-98, 300, -30, 56), (240, 40, 90, 48), (-180, 36, 210, 46),
        };
        for (var k = 0; k < heap.Length; k++) ClubCrumple(m, new Vector3(heap[k].X, heap[k].Y, heap[k].Z), heap[k].R, tissue, k);
        return m.ToBody(header);
    }
}

using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The refreshment table along the north wall east of the doors, before the pier glass there, in two halves (the waiter behind it, a guest
// before it -- BallroomRoom.GuestSpots): a white damask cloth to the floor in folds, a valance of crimson swags along its front with a gold
// fringe, gilt bosses at the joins;
//   - the west half: the tiered cake on its silver stand (white icing, pink piping, roses on its tiers), the pink punch in a crystal bowl
//     on its foot with a silver ladle, a row of crystal cups on a silver tray, a candelabrum;
//   - the east half: the champagne tower (coupes stacked three deep, the wine gold in them), the blue punch in its bowl and ladle, silver
//     trays of little cakes, a candelabrum.
// Each half's origin its middle on the floor, its box its own (the things on it over everyone's reach).
internal static partial class BallroomProps
{
    public const int RefreshmentsWest = 124, RefreshmentsEast = 125;

    // (a half's half length and half depth, its top; the table's back off the wall, its halves' middles)
    private const int TableHalf = 800, TableDepth = 350, TableTop = 780;
    private static int TableZ => NorthFace + 900 + TableDepth;
    private static readonly int[] TableXs = { 20700, 22300 };

    private static readonly Finish Icing = new(3 * 16 + 10, 0.55f), Piping = new(5 * 16 + 9, 0.6f);
    private const int PinkPunch = 4 * 16 + 12, BluePunch = 12 * 16 + 10, Champagne = 6 * 16 + 12;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> RefreshmentBodies => new (int, string, Func<byte[], Body>)[]
    {
        (RefreshmentsWest, "the refreshment table, its cake and the pink punch", h => BuildRefreshments(h, true)),
        (RefreshmentsEast, "the refreshment table, the champagne and the blue punch", h => BuildRefreshments(h, false)),
    };

    // (to what stands out over the table's front edge, south)
    private static short[]? RefreshmentBox(int generic) => generic is RefreshmentsWest or RefreshmentsEast
        ? new short[] { -TableHalf, 0, -TableDepth, TableHalf, TableTop, TableDepth + 185 } : null;

    private static IEnumerable<Placement> RefreshmentPlacements()
    {
        yield return new(Kind.Prop, RefreshmentsWest, TableXs[0], FloorY, TableZ);
        yield return new(Kind.Prop, RefreshmentsEast, TableXs[1], FloorY, TableZ);
    }

    private static Body BuildRefreshments(byte[] header, bool west)
    {
        var m = Mesh(west ? "the refreshment table, its cake and the pink punch" : "the refreshment table, the champagne and the blue punch");
        const float W = TableHalf, D = TableDepth, T = TableTop;
        // the cloth: its top, its front falling in folds to the floor, the east end's too; the valance of swags along its front edge
        HotelKit.Face(m, Linen, Y, new(-W, T, -D), new(W, T, -D), new(W, T, D), new(-W, T, D));
        HotelKit.Drape(m, new Vector3(-W, T, D), new Vector3(W, T, D), T - 10, 9, 36, Z, Linen, new[] { 1f, 1f }, 0, 2);
        if (!west) HotelKit.Drape(m, new Vector3(W, T, D), new Vector3(W, T, -D), T - 10, 4, 30, X, Linen, new[] { 1f, 1f }, 0, 2);
        Swags(m, new Vector3(-W, T + 6, D + 30), new Vector3(W, T + 6, D + 30), 230, 3, 50, Z, Velvet, Gilt, 4);
        for (var k = 0; k <= 3; k++) Bead(m, new Vector3(-W + k * 2 * W / 3, T - 10, D + 44), 30, Gilt, sparkle: k % 2 == 0);

        if (west)
        {
            // the cake on its stand, three tiers, its roses; a gilt bow on the top
            var c = new Vector3(-280, T, -40);
            HotelKit.Turned(m, c, new[] { (90f, 0f), (40f, 50f), (36f, 140f), (190f, 160f), (190f, 172f), (0f, 172f) }, 8, Silver);
            var y = T + 172;
            foreach (var (r, h) in new[] { (170f, 150f), (125f, 140f), (80f, 130f) })
            {
                HotelKit.Lathe(m, new Vector3(c.X, y, c.Z), Y, X, Z, new[] { (r, 0f), (r, h - 20), (r - 6, h), (0f, h + 4) }, 10, k => k == 1 ? Piping : Icing);
                Rose(m, new Vector3(c.X + r * 0.7f, y + h - 10, c.Z + r * 0.7f), Vector3.Normalize(new Vector3(1, 1.2f, 1)), 34, k1(r));
                y += h;
            }
            Bead(m, new Vector3(c.X, y + 40, c.Z), 34, GiltPale, sparkle: true);
            // the pink punch, its ladle; the cups on their tray
            PunchBowl(m, new Vector3(300, T, -60), PinkPunch);
            HotelKit.Turned(m, new Vector3(160, T, 200), new[] { (320f, 0f), (330f, 14f), (300f, 18f), (0f, 16f) }, 8, Silver);
            for (var k = 0; k < 5; k++) PunchCup(m, new Vector3(-20 + k * 110, T + 16, 200 + (k % 2) * 40));
            Candelabrum(m, new Vector3(-660, T, -120), 1);
        }
        else
        {
            // the champagne tower: six coupes, three on them, one on top, on a silver tray
            var c = new Vector3(-250, T, -40);
            HotelKit.Turned(m, c, new[] { (300f, 0f), (310f, 14f), (290f, 18f), (0f, 16f) }, 8, Silver);
            var level = new[] { (new[] { (-140f, -80f), (140f, -80f), (0f, 160f), (-280f, 160f), (280f, 160f), (0f, -320f) }, 0f), (new[] { (-70f, 40f), (70f, 40f), (0f, -150f) }, 140f), (new[] { (0f, -30f) }, 280f) };
            foreach (var (spots, up) in level)
                foreach (var (x, z) in spots.Take(up == 0 ? 3 : spots.Length))
                    Coupe(m, c + new Vector3(x, 16 + up, z * 0.8f));
            // the blue punch, the trays of little cakes, the candelabrum
            PunchBowl(m, new Vector3(320, T, -70), BluePunch);
            foreach (var (tx, tz) in new[] { (60f, 220f), (520f, 210f) })
            {
                HotelKit.Turned(m, new Vector3(tx, T, tz), new[] { (150f, 0f), (160f, 14f), (140f, 18f), (0f, 16f) }, 8, Silver);
                for (var k = 0; k < 4; k++)
                {
                    var a = k * MathF.Tau / 4 + 0.4f;
                    Bead(m, new Vector3(tx + MathF.Cos(a) * 80, T + 46, tz + MathF.Sin(a) * 70), 30, k % 2 == 0 ? Piping : new Finish(6 * 16 + 5, 0.9f));
                }
            }
            Candelabrum(m, new Vector3(660, T, -120), 2);
        }
        return Done(m, header);

        static Finish k1(float r) => r > 150 ? Velvet : r > 100 ? new Finish(5 * 16 + 9, 0.6f) : new Finish(2 * 16 + 11, 0.45f);
    }

    // A crystal punch bowl on its foot at `at`, the punch in it drawn as it glows (`punch`), a silver ladle leaning in it
    private static void PunchBowl(CarMesh m, Vector3 at, int punch)
    {
        HotelKit.Turned(m, at, new[] { (110f, 0f), (110f, 20f), (40f, 50f), (34f, 130f), (90f, 160f), (210f, 230f), (240f, 330f), (230f, 340f) }, 8, CrystalPale);
        m.Light = 0;
        var c = m.P(0, at + Y * 318);
        var ring = Enumerable.Range(0, 8).Select(k => { var a = (k + 0.5f) * MathF.Tau / 8; return m.P(0, at + new Vector3(MathF.Cos(a) * 222, 318, MathF.Sin(a) * 222)); }).ToArray();
        for (var k = 0; k < 8; k++) m.In(new[] { c, ring[k], ring[(k + 1) % 8] }, punch, m.At(c) + Y * 1000, unlit: true);
        Tube(m, new[] { at + new Vector3(40, 300, 30), at + new Vector3(170, 420, 90), at + new Vector3(260, 480, 120) }, 10, 3, Silver);
        HotelKit.Turned(m, at + new Vector3(30, 270, 20), new[] { (0f, 0f), (40f, 12f), (46f, 40f) }, 5, Silver);
    }

    // A crystal punch cup at its foot
    private static void PunchCup(CarMesh m, Vector3 at)
        => HotelKit.Turned(m, at, new[] { (36f, 0f), (40f, 14f), (46f, 80f), (40f, 84f), (0f, 70f) }, 5, CrystalPale);

    // A champagne coupe at its foot: a foot, a slender stem, the shallow bowl, the wine gold in it
    private static void Coupe(CarMesh m, Vector3 at)
    {
        HotelKit.Turned(m, at, new[] { (50f, 0f), (12f, 14f), (9f, 90f), (56f, 104f), (74f, 134f) }, 5, CrystalPale);
        m.Light = 0;
        var c = m.P(0, at + Y * 128);
        var ring = Enumerable.Range(0, 5).Select(k => { var a = (k + 0.5f) * MathF.Tau / 5; return m.P(0, at + new Vector3(MathF.Cos(a) * 66, 128, MathF.Sin(a) * 66)); }).ToArray();
        for (var k = 0; k < 5; k++) m.In(new[] { c, ring[k], ring[(k + 1) % 5] }, Champagne, m.At(c) + Y * 1000, unlit: true);
    }

    // A candelabrum at its foot: a gilt foot and stem, two arms scrolled out either side, three candles burning in their cups
    private static void Candelabrum(CarMesh m, Vector3 at, int seed)
    {
        HotelKit.Turned(m, at, new[] { (110f, 0f), (110f, 20f), (60f, 50f), (30f, 90f), (44f, 140f), (24f, 200f), (22f, 420f), (40f, 450f), (16f, 480f) }, 6, Gilt);
        var cups = new List<Vector3> { at + Y * 520 };
        foreach (var s in new[] { -1f, 1f })
        {
            var tip = at + new Vector3(s * 230, 470, 0);
            Tube(m, Curve(new[] { at + Y * 430, at + new Vector3(s * 120, 380, 0), at + new Vector3(s * 220, 400, 0), tip }, 1), 13, 3, Gilt);
            cups.Add(tip + Y * 20);
        }
        foreach (var c in cups)
        {
            HotelKit.Turned(m, c - Y * 30, new[] { (16f, 0f), (50f, 20f), (54f, 34f), (0f, 34f) }, 5, GiltPale);
            Candle(m, c, 200, 16, 4);
        }
    }
}

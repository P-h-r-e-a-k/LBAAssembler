using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The refinery's grille (120-129): across its tunnel at the tunnel's foot, so that what the yard's gate keeps in above ground isn't walked into
// from below (the plan approved 2026-12-28, for the user's "a key to access the refinery area that's fenced off", 2026-12-27) -- a frame of iron
// posts at the passage's edges with a header over Twinsen's head, on it the refinery's board and a lamp, red while the grille is shut and green
// once it is open; two leaves of wrought iron bars under the header, hinged at the posts, their tops dipping to the middle, the east one with
// the lock; and the stop that shuts the way while they are shut (a leaf's own box doesn't turn with it: the leaves are walked through).
// Placed and run by FrancoTunnels.Grille.cs.
internal static partial class TunnelProps
{
    public const int GrilleFrameShut = 120, GrilleFrameOpen = 121, GrilleWest = 122, GrilleEast = 123, StopGrille = 124;
    // the passage's half width, the leaves' hinges either side of its middle, a leaf's length, the header's underside; a leaf's foot (over
    // the railway's rails) and its top at the hinge and at the middle (low enough to clear the timber set's braces, swung open)
    public const float GrilleHalf = 1024, GrilleHinge = 968, GrilleLeaf = 950, GrilleHeader = 1340;
    private const float LeafFoot = 135, LeafTop = 1270, LeafDip = 1090;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GrilleBodies => new (int, string, Func<byte[], Body>)[]
    {
        (GrilleFrameShut, "the refinery's grille's frame, its sign, its lamp red", h => BuildGrilleFrame(h, false)),
        (GrilleFrameOpen, "the refinery's grille's frame, its lamp green", h => BuildGrilleFrame(h, true)),
        (GrilleWest, "the refinery's grille's west leaf", h => BuildGrilleLeaf(h, 1)),
        (GrilleEast, "the refinery's grille's east leaf, its lock", h => BuildGrilleLeaf(h, -1)),
        (StopGrille, "a stop at the refinery's grille, shut", BuildStop),
    };

    public static short[]? GrilleBox(int generic) => generic switch
    {
        // (the header's slab across the passage, from the floor up, as a timber set's: it sorts against Twinsen by where it stands)
        GrilleFrameShut or GrilleFrameOpen => new short[] { -1200, 0, -60, 1200, 1950, 60 },
        // (a leaf's: a thin slab at its hinge, just north of the frame's)
        GrilleWest => new short[] { 0, 0, -70, 300, 1300, -10 },
        GrilleEast => new short[] { -300, 0, -70, 0, 1300, -10 },
        StopGrille => new short[] { -1060, 0, -90, 1060, 1950, 90 },
        _ => null,
    };

    private static readonly Finish GrilleIron = new(9 * 16 + 1, 0.9f), GrilleBar = new(9 * 16 + 2, 1f), GrilleGold = new(6 * 16 + 4, 0.9f);

    // the frame: built across x, its front +z (south, whence he comes)
    private static Body BuildGrilleFrame(byte[] header, bool open)
    {
        var m = new CarMesh("the refinery's grille's frame", new[] { -1 }) { Limit = 1100 };
        const float post = GrilleHalf + 22, top = GrilleHeader + 330;
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3(sx * (post + 26), 45, 0), new Vector3(200, 90, 200), 20, Stone);
            Beam(m, new Vector3(sx * post, 90, 0), new Vector3(sx * post, top + 60, 0), X, 110, 110, 22, GrilleIron);
            // (its cap: a turned finial)
            HotelKit.Turned(m, new Vector3(sx * post, top + 60, 0), new[] { (84f, 0f), (84f, 26f), (40f, 44f), (52f, 90f), (0f, 130f) }, 8, GrilleGold);
            // the hinge pins, two to a leaf
            foreach (var y in new[] { 300f, 1130f }) Beam(m, new Vector3(sx * (post - 40), y, -20), new Vector3(sx * (GrilleHinge - 10), y, -20), Y, 60, 50, 12, IronLight);
        }
        // the header's two rails and the small bars between them, a ring in every other gap
        foreach (var y in new[] { GrilleHeader + 35, top - 35 }) Beam(m, new Vector3(-post, y, 0), new Vector3(post, y, 0), Y, 62, 62, 12, GrilleIron);
        for (var k = 0; k <= 12; k++)
        {
            var x = -900 + k * 150f;
            if (MathF.Abs(x) < 380) continue;
            Beam(m, new Vector3(x, GrilleHeader + 60, 0), new Vector3(x, top - 60, 0), X, 30, 30, 0, GrilleBar);
        }
        foreach (var x in new[] { -825f, -525f, 525f, 825f }) Ring(m, new Vector3(x, (GrilleHeader + top) / 2, 0), 62, 11);
        // the refinery's board over the middle: its picture, a bar across under it (no way but by the key)
        var board = new Vector3(0, (GrilleHeader + top) / 2, 44);
        HotelKit.BevelBox(m, board, new Vector3(700, 330, 44), 14, TimberDark);
        HotelKit.BevelBox(m, board + Z * 24, new Vector3(650, 282, 8), 4, new Finish(BoardPaint, 0.6f));
        Picture(m, board + new Vector3(-190, 0, 32), X * 118, Y * 118, Z, Sign.Refinery);
        // (the key on it, in cream: its bow, its stem, its bit)
        var key = board + new Vector3(130, 0, 38);
        for (var k = 0; k < 10; k++)
        {
            float a0 = MathF.Tau * k / 10, a1 = MathF.Tau * (k + 1) / 10;
            Vector3 P(float a, float r) => key + new Vector3(-90 + MathF.Cos(a) * r, MathF.Sin(a) * r, 0);
            Glow(m, Paint, Z, P(a0, 64), P(a1, 64), P(a1, 34), P(a0, 34));
        }
        void Bar(float x0, float y0, float x1, float y1) => Glow(m, Paint, Z, key + new Vector3(x0, y0, 0), key + new Vector3(x1, y0, 0), key + new Vector3(x1, y1, 0), key + new Vector3(x0, y1, 0));
        Bar(-30, -14, 160, 14); Bar(84, -62, 108, -14); Bar(134, -74, 160, -14);
        // the lamp on the header's top at the lock's side: its cup, the glass
        var lamp = new Vector3(560, top, 0);
        HotelKit.Turned(m, lamp, new[] { (70f, 0f), (74f, 30f), (60f, 52f), (0f, 54f) }, 8, Iron);
        GlowOrb(m, lamp + Y * 110, 62, open ? 8 * 16 + 9 : 4 * 16 + 9, open ? 15 * 16 + 7 : 15 * 16 + 9, 8, 1.15f);
        return Culled(m).ToBody(header);
    }

    // a ring of round iron, standing across x (its axis z)
    private static void Ring(CarMesh m, Vector3 c, float r, float thick)
    {
        const int n = 8;
        for (var k = 0; k < n; k++)
        {
            float a0 = MathF.Tau * k / n, a1 = MathF.Tau * (k + 1) / n;
            Vector3 P(float a, float q, float z) => c + new Vector3(MathF.Cos(a) * q, MathF.Sin(a) * q, z);
            foreach (var s in new[] { 1f, -1f }) Face(m, GrilleBar, Z * s, P(a0, r + thick, s * 12), P(a1, r + thick, s * 12), P(a1, r - thick, s * 12), P(a0, r - thick, s * 12));
        }
    }

    // a leaf, its hinge at the origin, running along `way` (+x or -x); its faces all there: it is seen from every side as it swings
    private static Body BuildGrilleLeaf(byte[] header, float way)
    {
        var m = new CarMesh("the refinery's grille's leaf", new[] { -1 }) { Limit = 1100 };
        const float z = -40;
        float Top(float t) => LeafTop - (LeafTop - LeafDip) * MathF.Sin(t * MathF.PI / 2);
        Vector3 At(float t, float y) => new(way * (20 + t * (GrilleLeaf - 40)), y, z);
        // the hinge's stile and the meeting one, a finial on the hinge's; the foot rail, the lock rail, the top rail dipping to the middle
        Beam(m, At(0, 90), At(0, LeafTop + 40), X, 62, 62, 14, GrilleIron);
        Beam(m, At(1, 90), At(1, LeafDip + 30), X, 54, 54, 12, GrilleIron);
        HotelKit.Turned(m, At(0, LeafTop + 40), new[] { (40f, 0f), (26f, 20f), (36f, 50f), (0f, 80f) }, 6, GrilleGold);
        HotelKit.Turned(m, At(1, LeafDip + 30), new[] { (36f, 0f), (22f, 18f), (32f, 46f), (0f, 72f) }, 6, GrilleGold);
        foreach (var y in new[] { LeafFoot, 640f }) Beam(m, At(0.03f, y), At(0.97f, y), Y, 50, 40, 10, GrilleIron);
        const int arc = 5;
        for (var k = 0; k < arc; k++) Beam(m, At((float)k / arc, Top((float)k / arc)), At((k + 1f) / arc, Top((k + 1f) / arc)), Y, 46, 40, 0, GrilleIron);
        // the bars, each through the rails and up past the top one to a point
        const int bars = 6;
        for (var k = 1; k <= bars; k++)
        {
            var t = k / (bars + 1f);
            var x = At(t, 0).X;
            Beam(m, new Vector3(x, LeafFoot, z), new Vector3(x, Top(t), z), X, 28, 28, 0, GrilleBar);
            // (its point: a spear's head)
            var tip = new Vector3(x, Top(t) + 20, z);
            m.Light = GrilleGold.Light;
            var ring = new[] { new Vector3(26, 26, 0), new Vector3(0, 26, 16), new Vector3(-26, 26, 0), new Vector3(0, 26, -16) }.Select(v => m.P(0, tip + v)).ToArray();
            int up = m.P(0, tip + Y * 104), low = m.P(0, tip);
            for (var j = 0; j < 4; j++)
            {
                m.Out(new[] { ring[j], ring[(j + 1) % 4], up }, GrilleGold.Colour, tip + Y * 40);
                m.Out(new[] { ring[j], ring[(j + 1) % 4], low }, GrilleGold.Colour, tip + Y * 40);
            }
        }
        // a scroll of rings along between the lock rail and the foot
        for (var k = 0; k < 3; k++) Ring(m, At((2 * k + 1.5f) / (bars + 1f), 390), 52, 10);
        // the lock on the meeting stile (the east leaf's): its box, a brass plate, the keyhole, on both sides
        if (way < 0)
        {
            var at = At(0.93f, 700);
            HotelKit.BevelBox(m, at, new Vector3(170, 230, 100), 16, Iron);
            foreach (var s in new[] { 1f, -1f })
            {
                HotelKit.BevelBox(m, at + Z * s * 52, new Vector3(104, 160, 12), 4, GrilleGold);
                var hole = at + new Vector3(0, 14, s * 60);
                Glow(m, Dark, Z * s, Enumerable.Range(0, 6).Select(k => hole + new Vector3(MathF.Cos(k * MathF.PI / 3) * 18, MathF.Sin(k * MathF.PI / 3) * 18, 0)).ToArray()[..4]);
                Glow(m, Dark, Z * s, Enumerable.Range(3, 4).Select(k => hole + new Vector3(MathF.Cos(k * MathF.PI / 3) * 18, MathF.Sin(k * MathF.PI / 3) * 18, 0)).ToArray());
                Glow(m, Dark, Z * s, hole + new Vector3(-7, 0, 0), hole + new Vector3(7, 0, 0), hole + new Vector3(14, -50, 0), hole + new Vector3(-14, -50, 0));
            }
        }
        if (m.Count > 1100) throw new InvalidDataException($"{m.Count} points, of the 1,100 a body may have");
        return m.ToBody(header);
    }
}

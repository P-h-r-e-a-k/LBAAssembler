using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The tunnels' signs (100-119): where the ways go, at each junction a signpost of arrow boards, each painted with its place's picture
// -- the refinery (a works, its chimney's flame), the huts (a hut), the farm (an egg and a sprout) -- the farm's gate in its branch's
// west wall: a timber bulkhead, its barn doors swung open (the farm's red, its white braces), a lantern each side as the farm's own door
// has, and over it FARM on a board under a little roof.
internal static partial class TunnelProps
{
    public const int SignpostHub = 100, SignpostHuts = 101, SignpostFarm = 102, FarmGate = 110, FarmGateDoors = 111;
    // an arrow board: the way it points (-x west, +x east, -z north, +z south) and its place's picture
    public sealed record Arrow(Vector3 Way, Sign To);
    // the signposts: the refinery tunnel's foot (north to the refinery, west to the huts, east to the farm), the huts' tunnel's head (south
    // to the huts, east to the refinery and the farm), the farm branch's head (south to the farm, west to the refinery and the huts)
    private static readonly (int Generic, string Name, Arrow[] Arrows)[] Signposts =
    {
        (SignpostHub, "the signpost at the refinery tunnel's foot", new[] { new Arrow(-Z, Sign.Refinery), new Arrow(-X, Sign.Hut), new Arrow(X, Sign.Farm) }),
        (SignpostHuts, "the signpost at the huts' tunnel's head", new[] { new Arrow(Z, Sign.Hut), new Arrow(X, Sign.Refinery), new Arrow(X, Sign.Farm) }),
        (SignpostFarm, "the signpost at the farm's branch", new[] { new Arrow(Z, Sign.Farm), new Arrow(-X, Sign.Refinery), new Arrow(-X, Sign.Hut) }),
    };

    // the gate: its opening (the farm's door zone's width, FrancoTunnels.FarmDoor), its posts' height, the tunnel's half width to its edges
    public const float GateHalf = 512, GateTall = 1900, GateEdge = 1164;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> SignBodies =>
        Signposts.Select(p => (p.Generic, p.Name, (Func<byte[], Body>)(h => BuildSignpost(h, p.Arrows))))
            .Append((FarmGate, "the farm's gate at its branch's end: its frame, its sign, its lanterns", h => BuildFarmGate(h, false)))
            .Append((FarmGateDoors, "the farm's gate's panels and its doors swung open", h => BuildFarmGate(h, true)));

    public static short[]? SignBox(int generic) => generic switch
    {
        // (out to their arms' ends, at his head: east, the farm's west -- zvcheck had him 144 to 204 into them)
        SignpostHub or SignpostHuts => new short[] { -110, 0, -110, 704, 1900, 110 },
        SignpostFarm => new short[] { -704, 0, -110, 110, 1900, 110 },
        // (the gate's slab across the tunnel's end: Twinsen behind it, north, is drawn under it, seen through its doorway; the grid's solid
        // cells either side of the doorway are its panels' walls -- the box itself walked through)
        // (against the branch's west wall, facing east; its doors in front of it: a slab of their own, so the two never overlap)
        FarmGate => new short[] { -140, 0, -1300, 0, 2500, 1300 },
        FarmGateDoors => new short[] { 1, 0, -1300, 260, 2000, 1300 },
        _ => null,
    };

    // ---- the pictures, painted (drawn as they are: cream and the flame's orange on a dark board), in a square of -1..1 each way
    private const int Paint = 2 * 16 + 11, PaintShade = 2 * 16 + 8, Flame = 15 * 16 + 1, Sprout = 8 * 16 + 9, BoardPaint = 1 * 16 + 1;

    // the picture of `sign` on a plane (its middle c, its right r and up u half the picture's size), in front of it by `lift`
    private static void Picture(CarMesh m, Vector3 c, Vector3 r, Vector3 u, Vector3 n, Sign sign)
    {
        Vector3 P(float a, float b) => c + r * a + u * b + n * 6;
        void Quad(int colour, float a0, float b0, float a1, float b1) => Glow(m, colour, n, P(a0, b0), P(a1, b0), P(a1, b1), P(a0, b1));
        void Tri(int colour, (float, float) p, (float, float) q, (float, float) s) => Glow(m, colour, n, P(p.Item1, p.Item2), P(q.Item1, q.Item2), P(s.Item1, s.Item2));
        void Disc(int colour, float a, float b, float ra, float rb, int k = 10)
        {
            for (var i = 0; i < k; i++)
            {
                float t0 = MathF.Tau * i / k, t1 = MathF.Tau * (i + 1) / k;
                Tri(colour, (a, b), (a + ra * MathF.Cos(t0), b + rb * MathF.Sin(t0)), (a + ra * MathF.Cos(t1), b + rb * MathF.Sin(t1)));
            }
        }
        switch (sign)
        {
            case Sign.Refinery:
                // a works: its long shed, a saw-tooth roof, its chimney, the flame at the chimney's top; the windows dark
                Quad(Paint, -0.85f, -0.75f, 0.55f, 0.0f);
                Tri(Paint, (-0.85f, 0f), (-0.38f, 0.38f), (-0.38f, 0f));
                Tri(Paint, (-0.38f, 0f), (0.09f, 0.38f), (0.09f, 0f));
                Quad(PaintShade, 0.2f, 0f, 0.45f, 0.62f);
                Tri(Flame, (0.2f, 0.66f), (0.45f, 0.66f), (0.36f, 0.98f));
                foreach (var a in new[] { -0.65f, -0.3f, 0.05f }) Quad(Dark, a, -0.45f, a + 0.2f, -0.2f);
                Quad(Dark, 0.3f, -0.75f, 0.48f, -0.35f);
                break;
            case Sign.Hut:
                // a hut: its walls, its roof, a door and a window, a chimney
                Quad(Paint, -0.55f, -0.75f, 0.55f, 0.05f);
                Tri(PaintShade, (-0.85f, 0.05f), (0.85f, 0.05f), (0f, 0.78f));
                Quad(PaintShade, 0.35f, 0.3f, 0.52f, 0.7f);
                Quad(Dark, -0.15f, -0.75f, 0.15f, -0.2f);
                Quad(Dark, 0.25f, -0.4f, 0.45f, -0.15f);
                break;
            case Sign.Farm:
                // an egg, a sprout beside it
                Disc(Paint, -0.25f, -0.1f, 0.42f, 0.58f, 12);
                Disc(PaintShade, -0.25f, -0.32f, 0.3f, 0.22f, 8);
                Quad(Sprout, 0.48f, -0.75f, 0.56f, 0.2f);
                Disc(Sprout, 0.34f, 0.08f, 0.18f, 0.09f, 6);
                Disc(Sprout, 0.7f, 0.3f, 0.18f, 0.09f, 6);
                break;
        }
    }

    // a sign: a board facing +z (its middle c, w by h), bevelled, the picture on it; two iron straps holding it up
    private static void SignBoard(CarMesh m, Vector3 c, float w, float h, Sign sign)
    {
        HotelKit.BevelBox(m, c, new Vector3(w, h, 40), 14, TimberDark);
        HotelKit.BevelBox(m, c + Z * 22, new Vector3(w - 50, h - 50, 8), 4, new Finish(BoardPaint, 0.6f));
        Picture(m, c + Z * 30, X * (h - 80) / 2, Y * (h - 80) / 2, Z, sign);
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, c + new Vector3(sx * (w / 2 - 70), 0, 26), new Vector3(36, h + 40, 10), Iron);
            Bolt(m, c + new Vector3(sx * (w / 2 - 70), h / 2 - 30, 32), Z, 14);
        }
    }

    // ---- a signpost: its stone, the post, the arrow boards up it (the way each points), each painted on its camera side
    private static Body BuildSignpost(byte[] header, Arrow[] arrows)
    {
        var m = new CarMesh("a signpost", new[] { -1 }) { Limit = 1100 };
        HotelKit.BevelBox(m, new Vector3(0, 40, 0), new Vector3(300, 80, 300), 22, Stone);
        Post(m, new Vector3(0, 80, 0), 1950, 150, 150, 22, Timber);
        // a little roof over the post's top
        HotelKit.Lathe(m, new Vector3(0, 1950, 0), Y, X, Z, new[] { (0f, 0f), (120f, 0f), (120f, 20f), (0f, 110f) }, 4, _ => TimberDark, 0.5f);
        for (var k = 0; k < arrows.Length; k++)
        {
            var a = arrows[k];
            var y = 1720 - k * 300;
            ArrowBoard(m, new Vector3(0, y, 0), a.Way, a.To);
        }
        return Culled(m).ToBody(header);
    }

    // an arrow board from the post (its root at `root`) out along `way`: a plank 680 long, 220 high, its end pointed; its face to the
    // camera (+z for a board along x, +x for one along z) painted with the place's picture and the arrow's head
    private static void ArrowBoard(CarMesh m, Vector3 root, Vector3 way, Sign to)
    {
        const float len = 700, high = 230, thick = 40, point = 120;
        var side = MathF.Abs(way.X) > 0.5f ? Z : X;            // the face's normal, the camera's side
        Vector3 P(float along, float up, float s) => root + way * along + Y * up + side * s;
        float[] alongs = { 70, len - point, len, len - point, 70 };
        float[] ups = { -high / 2, -high / 2, 0, high / 2, high / 2 };
        // the faces: front and back (each a quad and the head's triangle), the edges round it
        foreach (var s in new[] { thick / 2, -thick / 2 })
        {
            var n = side * MathF.Sign(s);
            Face(m, BoardOld, n, P(alongs[0], ups[0], s), P(alongs[1], ups[1], s), P(alongs[3], ups[3], s), P(alongs[4], ups[4], s));
            Face(m, BoardOld, n, P(alongs[1], ups[1], s), P(alongs[2], ups[2], s), P(alongs[3], ups[3], s));
        }
        for (var i = 0; i < 5; i++)
        {
            var j = (i + 1) % 5;
            var mid = (P(alongs[i], ups[i], 0) + P(alongs[j], ups[j], 0)) / 2;
            var centre = P(len / 2, 0, 0);
            var edge = P(alongs[j], ups[j], 0) - P(alongs[i], ups[i], 0);
            var n = Vector3.Normalize(Vector3.Cross(edge, side));
            if (Vector3.Dot(n, mid - centre) < 0) n = -n;
            Face(m, BoardOld, n, P(alongs[i], ups[i], thick / 2), P(alongs[j], ups[j], thick / 2), P(alongs[j], ups[j], -thick / 2), P(alongs[i], ups[i], -thick / 2));
        }
        // the painted face: a dark panel, the picture, the arrow's head in cream
        var front = thick / 2 + 3;
        Glow(m, BoardPaint, side, P(110, -high / 2 + 30, front), P(len - point - 10, -high / 2 + 30, front), P(len - point - 10, high / 2 - 30, front), P(110, high / 2 - 30, front));
        Glow(m, Paint, side, P(len - point + 5, -high / 2 + 40, front), P(len - 30, 0, front), P(len - point + 5, high / 2 - 40, front));
        // (the picture's right as the camera sees the face: +x on a face to +z, -z on a face to +x)
        var right = side == Z ? X : -Z;
        Picture(m, P((len - point + 110) / 2, 0, front), right * (high - 70) / 2, Y * (high - 70) / 2, side, to);
        // its two bolts into the post
        Bolt(m, P(60, 40, thick / 2), side, 14);
        Bolt(m, P(60, -40, thick / 2), side, 14);
    }

    // ---- the farm's gate: built across x facing +z, its middle the doorway's at the floor, z 0 its line, then turned a quarter to stand
    // against the branch's west wall facing east (the camera's side); two bodies (each body's points are few): its frame, sign and
    // lanterns, the dark beyond its doorway; its panels and its doors
    private static Body BuildFarmGate(byte[] header, bool doors)
    {
        var m = new CarMesh("the farm's gate", new[] { -1 }) { Limit = 1100 };
        var barnRed = new Finish(4 * 16 + 3, 1f);
        var barnRedDark = new Finish(4 * 16 + 2, 0.9f);
        var white = new Finish(3 * 16 + 8, 0.7f);
        if (!doors) GateFrame(m);
        else GateDoors(m, barnRed, barnRedDark, white);
        m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X));
        return Culled(m).ToBody(header);
    }

    private const float GatePost = 260, GateLintelTop = GateTall + 200;

    private static void GateFrame(CarMesh m)
    {
        const float post = GatePost, lintelUnder = GateTall, lintelTop = GateLintelTop;
        // the way through, dark, behind the doorway
        Glow(m, Dark, Z, new Vector3(-GateHalf, 0, -120), new Vector3(GateHalf, 0, -120), new Vector3(GateHalf, lintelUnder, -120), new Vector3(-GateHalf, lintelUnder, -120));
        // the gate's posts either side of the doorway, its side posts, their stones
        foreach (var x in new[] { -GateHalf - post / 2, GateHalf + post / 2, -GateEdge, GateEdge })
        {
            HotelKit.BevelBox(m, new Vector3(x, 35, 0), new Vector3(post + 110, 70, post + 110), 20, Stone);
            Post(m, new Vector3(x, 70, 0), lintelTop, post, post, 30, Timber);
        }
        // the lintel over the doorway and the head beam over all, iron plates on the joints
        AlongX(m, -GateHalf - post - 40, GateHalf + post + 40, (lintelUnder + lintelTop) / 2, 0, lintelTop - lintelUnder, post + 30, 28, Timber);
        AlongX(m, -GateEdge - 220, GateEdge + 220, lintelTop + 100, 0, 200, post + 40, 26, TimberDark);
        foreach (var x in new[] { -GateHalf - post / 2, GateHalf + post / 2 })
        {
            HotelKit.HardBox(m, new Vector3(x, lintelTop - 40, post / 2 + 30), new Vector3(post + 60, 320, 14), Iron);
            Bolt(m, new Vector3(x - 60, lintelTop + 30, post / 2 + 38), Z, 18);
            Bolt(m, new Vector3(x + 60, lintelTop - 110, post / 2 + 38), Z, 18);
        }
        // the sign over it all: FARM on a board under its little roof, the egg beside the word
        var signC = new Vector3(0, lintelTop + 420, 90);
        HotelKit.BevelBox(m, signC, new Vector3(1250, 380, 50), 16, TimberDark);
        HotelKit.BevelBox(m, signC + Z * 28, new Vector3(1190, 320, 8), 4, new Finish(8 * 16 + 1, 0.5f));
        Lettering(m, "FARM", signC + new Vector3(-90, -120, 36), 36, Paint);
        Picture(m, signC + new Vector3(430, 0, 36), X * 130, Y * 130, Z, Sign.Farm);
        // its roof: a board sloping back from a ridge over the sign, the ridge's beam
        var ridge = signC + new Vector3(0, 240, -20);
        Beam(m, ridge - X * 700, ridge + X * 700, Vector3.Normalize(new Vector3(0, -0.5f, 1)), 300, 40, 8, BoardOld, EndGrain);
        Beam(m, ridge + new Vector3(-700, 20, -60), ridge + new Vector3(700, 20, -60), Z, 80, 60, 10, TimberDark);
        // the lanterns either side of the doorway on the gate's posts, as at the farm's own door
        foreach (var sx in new[] { -1f, 1f })
        {
            var lan = new Vector3(sx * (GateHalf + post / 2), 1500, post / 2 + 110);
            Beam(m, lan - Z * 110 + Y * 130, lan + Y * 130, X, 26, 26, 0, Iron);
            HotelKit.Lathe(m, lan + Y * 130, -Y, X, Z, new[] { (0f, -40f), (30f, -30f), (80f, 10f), (70f, 20f) }, 6, _ => Iron);
            GlowOrb(m, lan, 60, Bulb, BulbHot, 6, 1.5f);
            HotelKit.Turned(m, lan - Y * 115, new[] { (0f, 0f), (64f, 0f), (64f, 26f), (0f, 26f) }, 6, Iron);
        }
    }

    private static void GateDoors(CarMesh m, Finish barnRed, Finish barnRedDark, Finish white)
    {
        const float post = GatePost, lintelTop = GateLintelTop;
        // the panels either side, barn boards up and down between the posts, a rail and a brace across them on the farm's side
        foreach (var sx in new[] { -1f, 1f })
        {
            float a = GateHalf + post, b = GateEdge - post / 2;
            var boards = 4;
            for (var k = 0; k < boards; k++)
            {
                float x0 = a + (b - a) * k / boards, x1 = a + (b - a) * (k + 1) / boards - 8;
                HotelKit.HardBox(m, new Vector3(sx * (x0 + x1) / 2, (70 + lintelTop) / 2, 0), new Vector3(x1 - x0, lintelTop - 70, 50), k % 2 == 0 ? barnRed : barnRedDark);
            }
        }
        // the doors, swung open out into the farm (160 degrees round their hinges at the doorway's sides), each its boards, its white Z
        // brace and frame, iron hinge straps, a handle
        foreach (var sx in new[] { -1f, 1f })
        {
            var hinge = new Vector3(sx * GateHalf, 0, 60);
            var theta = 160f * MathF.PI / 180;
            // (a leaf closed runs from its hinge towards the middle; open, turned out towards +z)
            var along = Vector3.Normalize(new Vector3(-sx * MathF.Cos(theta), 0, MathF.Sin(theta)));
            var face = Vector3.Normalize(Vector3.Cross(Y, along)) * (Vector3.Cross(Y, along).Z * sx < 0 ? -1 : 1);
            if (Vector3.Dot(face, Z) < 0) face = -face;
            const float leaf = GateHalf - 20, tall = GateTall - 120;
            Vector3 L(float s, float y, float o) => hinge + along * s + Y * y + face * o;
            var planks = 4;
            for (var k = 0; k < planks; k++)
            {
                float s0 = 20 + (leaf - 20) * k / planks, s1 = 20 + (leaf - 20) * (k + 1) / planks - 10;
                Beam(m, L((s0 + s1) / 2, 60, 0), L((s0 + s1) / 2, 60 + tall, 0), along, s1 - s0, 46, 6, k % 2 == 0 ? barnRed : barnRedDark, barnRedDark);
            }
            // the white frame and brace on its face
            Beam(m, L(30, 60 + tall - 70, 34), L(leaf - 10, 60 + tall - 70, 34), Y, 110, 30, 6, white);
            Beam(m, L(30, 130, 34), L(leaf - 10, 130, 34), Y, 110, 30, 6, white);
            Beam(m, L(30, 190, 36), L(leaf - 30, 60 + tall - 130, 36), Y, 100, 30, 6, white);
            // the hinge straps, the handle
            foreach (var y in new[] { 380f, 60 + tall - 300 })
            {
                Beam(m, L(-10, y, 40), L(leaf * 0.55f, y, 40), Y, 60, 14, 0, Iron);
                Bolt(m, L(leaf * 0.5f, y, 47), face, 14);
            }
            Beam(m, L(leaf - 90, 900, 50), L(leaf - 90, 1150, 50), along, 28, 28, 6, Iron);
        }
    }

    // letters in a 5 by 7 pixel face on a plane facing +z: its left end and foot at `at`, each pixel `px` square, joined into runs
    private static readonly Dictionary<char, string[]> Font = new()
    {
        ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
        ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
        ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
    };
    private static void Lettering(CarMesh m, string text, Vector3 at, float px, int colour)
    {
        var left = at.X - (text.Length * 6 - 1) * px / 2;
        for (var k = 0; k < text.Length; k++)
        {
            if (!Font.TryGetValue(text[k], out var g)) continue;
            // each row's runs, a run carried on down while the rows under it have the same one
            var done = new bool[7, 5];
            for (var r = 0; r < 7; r++)
                for (var c = 0; c < 5; c++)
                {
                    if (g[r][c] != '1' || done[r, c]) continue;
                    var c1 = c;
                    while (c1 + 1 < 5 && g[r][c1 + 1] == '1' && !done[r, c1 + 1]) c1++;
                    bool Same(int row) => (c == 0 || g[row][c - 1] != '1') && (c1 == 4 || g[row][c1 + 1] != '1') && Enumerable.Range(c, c1 - c + 1).All(q => g[row][q] == '1' && !done[row, q]);
                    var r1 = r;
                    while (r1 + 1 < 7 && Same(r1 + 1)) r1++;
                    for (var rr = r; rr <= r1; rr++) for (var q = c; q <= c1; q++) done[rr, q] = true;
                    float x0 = left + (k * 6 + c) * px, x1 = left + (k * 6 + c1 + 1) * px, y1 = at.Y + (7 - r) * px, y0 = at.Y + (6 - r1) * px;
                    Glow(m, colour, Z, new Vector3(x0, y0, at.Z), new Vector3(x1, y0, at.Z), new Vector3(x1, y1, at.Z), new Vector3(x0, y1, at.Z));
                }
        }
    }
}

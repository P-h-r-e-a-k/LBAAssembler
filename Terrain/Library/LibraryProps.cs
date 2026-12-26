using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Library;

// Dottie's Reading Room's own bodies (DottieLibrary places them), on an entity of their own (CitadelProps.InstallOwn). The room and its
// furniture are bricks (DottieLibrary.Room, DottieLibrary.Cases); these are what Twinsen has to do with:
//   - CoffeeBook: THE book -- "Rally Pace Notes for Beginners", pale cloth, a coffee ring on its cover, the corner of Dottie's note
//     showing from its pages (CoffeeBookRead: the note taken);
//   - Plaque: the brass plate by the hall's door to the room (scene 27): "Dottie's Reading Room".
internal static class LibraryProps
{
    private const string What = "Dottie's Reading Room";
    public const int CoffeeBook = 22, CoffeeBookRead = 23, Plaque = 24;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // the finishes (a colour near its ramp's start, the light carrying it up the ramp: RESS.HQR 42's ramps -- 1 dark browns, 2 tans to cream,
    // 4 reds, 6 olive-golds)
    private static readonly Finish Brass = new(6 * 16 + 5, 0.95f), Gold = new(6 * 16 + 6, 0.9f), Pages = new(2 * 16 + 8, 0.45f);

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (CoffeeBook, "the book with the coffee ring", h => BuildCoffeeBook(h, true)),
            (CoffeeBookRead, "the book with the coffee ring, its note taken", h => BuildCoffeeBook(h, false)),
            (Plaque, "the reading room's plaque", BuildPlaque),
        }.Select(b => (b.Item1, b.Item2, (Func<byte[], Body>)(h => { try { return b.Item3(h); } catch (Exception e) { throw new System.IO.InvalidDataException($"{b.Item2}: {e.Message}"); } })));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in: the book's its own on the table, the plaque's flat on its wall
    public static short[]? Box(int generic) => generic switch
    {
        CoffeeBook or CoffeeBookRead => new short[] { -260, 0, -200, 260, 90, 200 },
        Plaque => new short[] { 0, 0, -220, 30, 1600, 220 },
        _ => null,
    };

    // ---- shared pieces
    private static void F(CarMesh m, Finish f, Vector3 n, params Vector3[] c) => HotelKit.Face(m, f, n, c);
    private static void U(CarMesh m, int colour, Vector3 n, params Vector3[] c) => HotelKit.Unlit(m, colour, n, c);
    private static void Box(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null) => HotelKit.BevelBox(m, c, size, b, f, top);

    // The faces the camera never sees, left out: the game's camera looks down at the room from the south-east, along (-1, -0.8, -1) -- a face
    // whose normal, turned by the actor's beta (+z towards +x at 1024), points away from it is never drawn (CarMesh.CullUnseen: hard faces
    // only, a round thing's shared points stay)
    private static void Seen(CarMesh m, int beta)
    {
        var a = beta * MathF.Tau / 4096;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        m.CullUnseen(n =>
        {
            var len = n.Length();
            if (len < 1e-6f) return false;
            float wx = n.X * c + n.Z * s, wz = n.Z * c - n.X * s;
            return wx + wz + 0.8f * n.Y > 0.03f * len;
        });
    }

    // A flat disc facing `n`, unlit
    private static void Disc(CarMesh m, Vector3 c, Vector3 n, Vector3 u, float r, int sides, int colour)
    {
        var v = Vector3.Cross(Vector3.Normalize(n), u);
        var hs = Enumerable.Range(0, sides).Select(k => m.P(0, c + (u * MathF.Cos(k * MathF.Tau / sides) + v * MathF.Sin(k * MathF.Tau / sides)) * r)).ToArray();
        var mid = m.P(0, c);
        for (var k = 0; k < sides; k++) m.In(new[] { mid, hs[k], hs[(k + 1) % sides] }, colour, c + n * 1000, true);
    }
    // a body made: the faces the camera never sees where it stands (`beta`) left out
    private static Body Finish(CarMesh m, int beta, byte[] header)
    {
        Seen(m, beta);
        return m.ToBody(header);
    }

    // ---- THE book: "Rally Pace Notes for Beginners", lying on the reading table a little askew -- pale cloth, a red spine, its title and a
    // little chequered flag on its cover, a coffee cup's ring on it (and a fainter one where the cup was put down once before); with the
    // note, its corner of white paper showing from its pages towards the room. Its origin under its middle, on the table's top.
    public static Body BuildCoffeeBook(byte[] header, bool withNote)
    {
        var m = new CarMesh(withNote ? "the book with the coffee ring" : "the book with the coffee ring, read", new[] { -1 }) { Limit = 2000 };
        const float len = 430, deep = 300, th = 64, turn = -0.22f;
        var c = V(0, 2 + th / 2, 0);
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
            Disc(m, V(sx * 172, c.Y + sy * 92, f + 0.5f), Z, X, 9, 6, 6 * 16 + 2);
        return Finish(m, 1024, header);
    }
}

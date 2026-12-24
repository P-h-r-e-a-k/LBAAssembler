using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's dressing (M4.4, after the props -- the user, 2026-12-02: "neon park sign ... fences along lava ... board racks, plywood"):
//   - the park's sign: on the rock over the temple landing, facing the plaza and the Temple Steps -- "WANNIES MINE" over "SKATEPARK" in
//     neon tubes bent along the graffiti's letters (ParkGraffiti.Strokes), a purple tube round a dark board on brackets into the rock;
//   - fences at the lava trenches' ends, both edges: posts and two rails (the trenches' middles open -- they're jumped anywhere: the
//     kicker's line, the channel's run from the pit plaza);
//   - a board rack on the pit plaza between its benches: four boards leaning on a steel frame, graphics out;
//   - plywood sheets leaning on the long bank's wall south of its graffiti.
// The models collide with nothing; none stands in a skate line.
internal static partial class ParkModels
{
    // the sign's place (cells: its middle, the board's face) and its letters' height, its lines' middles over the landing (Upper)
    private const double SignX = 37, SignZ = 4.0;
    private const float SignLetter = 470, SignLine1 = 1960, SignLine2 = 1340, SignTube = 36, SignWordsOut = 300;
    // fences: (x0, x1, z) in cells along the trenches' edges, a post every FencePost or so, rails at these heights
    private const float FenceHigh = 560, FencePost = 520;
    private static readonly (double X0, double X1, double Z)[] Fences =
    {
        (26.4, 30.6, 35.75), (51.4, 55.6, 35.75), (26.4, 30.6, 39.25), (51.4, 55.6, 39.25),
        (74.4, 78.6, 40.75), (117.4, 121.6, 40.75), (74.4, 78.6, 44.25), (117.4, 121.6, 44.25),
    };
    private static readonly (double X, double Z, double FaceX, double FaceZ) Rack = (81.5, 39.2, 81.5, 30);
    private static readonly (double X, double Z0) Plywood = (13, 35.5);

    private static void ParkDressing(Dictionary<Tex, (int X, int Y)> place, byte[] palette, ParkDesign design, List<Piece> pieces, List<string> log)
    {
        int C(int r, int g, int b) => SnowColour.Nearest(palette, r, g, b);
        int steel = C(112, 114, 118), dark = C(28, 26, 30);
        void Put(string name, Body body, double cx, double cz, float y, int beta)
        {
            var west = cx < 64;
            pieces.Add(Place(name, body, (float)(cx * 512) - (west ? 0 : 64 * 512), y, (float)(cz * 512), beta, west));
        }
        int Beta(double x, double z, double fx, double fz) => (int)MathF.Round(MathF.Atan2((float)(fx - x), (float)(fz - z)) * 4096 / MathF.Tau) & 4095;

        // ---- the sign (beta 0: its front, +z, the south)
        var (board, upperWords, words) = Sign(place, dark, steel, C(252, 244, 200), C(214, 170, 40), C(150, 236, 170));
        Put("the park's sign", board, SignX, SignZ, (float)ParkDesign.Upper, 0);
        Put("the park's sign, its upper line", upperWords, SignX, SignZ + SignWordsOut / 512.0, (float)ParkDesign.Upper, 0);
        Put("the park's sign, its lower line", words, SignX, SignZ + SignWordsOut / 512.0, (float)ParkDesign.Upper, 0);
        // ---- the fences (along x: beta 0)
        var fenceBodies = new Dictionary<int, Body>();
        foreach (var (x0, x1, z) in Fences)
        {
            var length = (float)((x1 - x0) * 512);
            var key = (int)MathF.Round(length);
            if (!fenceBodies.TryGetValue(key, out var fence)) fence = fenceBodies[key] = Fence(place, steel, C(208, 168, 64), length);
            var cx = (x0 + x1) / 2;
            Put($"a fence by the lava at ({cx:0.#}, {z})", fence, cx, z, (float)GroundAt(design, cx, z), 0);
        }
        // ---- the board rack, the plywood
        var rack = BoardRack(place, steel, dark, new[] { C(176, 48, 40), C(210, 170, 70), C(70, 130, 96), C(150, 90, 150) }, C(226, 222, 210));
        Put("a board rack", rack, Rack.X, Rack.Z, (float)GroundAt(design, Rack.X, Rack.Z), Beta(Rack.X, Rack.Z, Rack.FaceX, Rack.FaceZ));
        var ply = PlywoodSheets(place, C(214, 180, 124), C(112, 78, 48));
        Put("plywood sheets against the long bank's wall", ply, Plywood.X, Plywood.Z0, (float)ParkDesign.Floor, 0);
        log.Add($"the park's dressing: its sign ({board.Vertices.Count} + {words.Vertices.Count} points) over the temple landing, {Fences.Length} fences at the lava's ends " +
                $"({string.Join(", ", fenceBodies.Values.Select(b => b.Vertices.Count))} points), a board rack ({rack.Vertices.Count}), plywood ({ply.Vertices.Count})");
    }

    // a word's neon: its letters' strokes (ParkGraffiti's, a 6 x 10 box, y down) `high` tall, the word's middle at (0, y), a tube each
    private static void Neon(Mesh m, string word, float y, float high, float z, int colour)
    {
        var s = high / 10;
        var strokes = new List<Vector2[]>();
        float x = 0;
        foreach (var ch in word)
        {
            if (ch == ' ') { x += 4; continue; }
            if (ParkGraffiti.Strokes(ch) is not { } g) continue;
            var all = g.SelectMany(p => p).ToArray();
            float gx0 = all.Min(p => p.X), gx1 = all.Max(p => p.X);
            foreach (var stroke in g) strokes.Add(stroke.Select(p => new Vector2(p.X - gx0 + x, p.Y)).ToArray());
            x += gx1 - gx0 + 2.4f;
        }
        var width = x - 2.4f;
        foreach (var stroke in strokes)
        {
            // (an arc's points every other one: the tube's rings are its points)
            var pts = stroke.Length > 6 ? stroke.Where((p, i) => i % 2 == 0 || i == stroke.Length - 1).ToArray() : stroke;
            Tube(m, pts.Select(p => new Vector3((p.X - width / 2) * s, y + (5 - p.Y) * s, z)).ToList(), SignTube, 6, colour, caps: false, glow: true, frontOnly: true);
        }
    }
    public static float NeonWidth(string word, float high)
    {
        float x = 0;
        foreach (var ch in word)
        {
            if (ch == ' ') { x += 4; continue; }
            if (ParkGraffiti.Strokes(ch) is not { } g) continue;
            var all = g.SelectMany(p => p).ToArray();
            x += all.Max(p => p.X) - all.Min(p => p.X) + 2.4f;
        }
        return (x - 2.4f) * high / 10;
    }

    // The sign, its own frame: x across (its middle 0), y up from the landing, z out from the board's face (+z its front) -- the board on
    // brackets back into the rock, a purple tube round it and the upper line; the lower line a body of its own (the points' limit)
    private static (Body Board, Body Upper, Body Words) Sign(Dictionary<Tex, (int X, int Y)> place, int dark, int steel, int border, int line1, int line2)
    {
        const string Upper = "WANNIES MINE", Lower = "SKATEPARK";
        var half = Math.Max(NeonWidth(Upper, SignLetter), NeonWidth(Lower, SignLetter)) / 2 + 300;
        float y0 = SignLine2 - SignLetter / 2 - 260, y1 = SignLine1 + SignLetter / 2 + 260;
        var m = new Mesh(place);
        Block(m, new Vector3(-half, y0, -70), new Vector3(half, y1, 0), dark, bottom: true);
        foreach (var bx in new[] { -half * 0.6f, half * 0.6f })
            foreach (var by in new[] { y0 + 200, y1 - 200 })
                Tube(m, new[] { new Vector3(bx, by, -70), new Vector3(bx, by - 120, -520) }, 26, 4, steel, caps: false);
        var board = m.Body();
        // (the tubes bodies of their own, and only their front halves: the upper line showed through the board's back, mirrored)
        m = new Mesh(place);
        float inset = 110, bz = 40 - SignWordsOut;
        Tube(m, new[] { new Vector3(-half + inset, y0 + inset, bz), new Vector3(half - inset, y0 + inset, bz), new Vector3(half - inset, y1 - inset, bz),
            new Vector3(-half + inset, y1 - inset, bz), new Vector3(-half + inset, y0 + inset, bz) }, SignTube, 6, border, caps: false, glow: true, frontOnly: true);
        Neon(m, Upper, SignLine1, SignLetter, 60 - SignWordsOut, line1);
        var upper = m.Body();
        var w = new Mesh(place);
        // (its own middle SignWordsOut in front of the board's: the game draws the nearer body last, and seen from behind the rock -- the
        // camera out past the hall's wall -- the board hides this line as it hides the upper one; it showed through it, mirrored)
        Neon(w, Lower, SignLine2, SignLetter, 60 - SignWordsOut, line2);
        return (board, upper, w.Body());
    }

    // A fence, its own frame: x along it (-length/2 .. +length/2), posts every FencePost or so, two rails
    private static Body Fence(Dictionary<Tex, (int X, int Y)> place, int steel, int paint, float length)
    {
        var m = new Mesh(place);
        float h = length / 2;
        var posts = Math.Max(2, (int)MathF.Round(length / FencePost) + 1);
        for (var i = 0; i < posts; i++)
        {
            var x = -h + length * i / (posts - 1);
            Tube(m, new[] { new Vector3(x, -30, 0), new Vector3(x, FenceHigh + 20, 0) }, 22, 6, steel);
        }
        foreach (var y in new[] { FenceHigh * 0.5f, FenceHigh })
            Tube(m, Line(new Vector3(-h, y, 0), new Vector3(h, y, 0)), 18, 6, paint);
        return m.Body();
    }

    // An oriented slab: from `o` along `a` and `b`, `t` thick along their cross -- each face its own corners; `tex`: its two big faces
    // textured (u along b, v along a, world units) in place of `face` and `back`
    private static void Slab(Mesh m, Vector3 o, Vector3 a, Vector3 b, float t, int face, int edge, int back, Tex? tex = null)
    {
        var n = Vector3.Normalize(Vector3.Cross(a, b)) * t;
        Vector3[] c = { o, o + a, o + a + b, o + b, o + n, o + a + n, o + a + b + n, o + b + n };
        int[] Q(params int[] i) => i.Select(k => m.P(c[k])).ToArray();
        var na = Vector3.Normalize(a); var nb = Vector3.Normalize(b); var nn = Vector3.Normalize(n);
        if (tex is { } tx)
        {
            float la = a.Length(), lb = b.Length();
            var uv = new[] { (0f, 0f), (0f, la), (lb, la), (lb, 0f) };
            m.Textured(Q(4, 5, 6, 7), uv, tx, nn);
            m.Textured(Q(0, 1, 2, 3), uv, tx, -nn);
        }
        else
        {
            m.Plain(Q(4, 5, 6, 7), face, nn);
            m.Plain(Q(0, 1, 2, 3), back, -nn);
        }
        m.Plain(Q(0, 1, 5, 4), edge, -nb);
        m.Plain(Q(3, 2, 6, 7), edge, nb);
        m.Plain(Q(0, 3, 7, 4), edge, -na);
        m.Plain(Q(1, 2, 6, 5), edge, na);
    }

    // A board rack, facing +z: two posts, a bar along the top and one low at the front; four boards leaning on it, their graphics out
    // (`decks`' colours), grip tape to the bar, trucks and wheels
    private static Body BoardRack(Dictionary<Tex, (int X, int Y)> place, int steel, int grip, int[] decks, int wheel)
    {
        var m = new Mesh(place);
        const float Half = 520, Bar = 540;
        foreach (var x in new[] { -Half, Half })
            Tube(m, new[] { new Vector3(x, -20, -10), new Vector3(x, Bar + 40, -10) }, 22, 6, steel);
        Tube(m, new[] { new Vector3(-Half, Bar, -10), new Vector3(Half, Bar, -10) }, 18, 6, steel);
        Tube(m, new[] { new Vector3(-Half, 70, 230), new Vector3(Half, 70, 230), }, 14, 4, steel);
        Tube(m, new[] { new Vector3(-Half, 70, 230), new Vector3(-Half, 70, -10) }, 14, 4, steel, caps: false);
        Tube(m, new[] { new Vector3(Half, 70, 230), new Vector3(Half, 70, -10) }, 14, 4, steel, caps: false);
        for (var i = 0; i < decks.Length; i++)
        {
            var x = -390 + 260 * i;
            // (the deck: its tail on the floor in front of the low bar, its nose against the top one)
            var foot = new Vector3(x, 14, 300);
            var up = Vector3.Normalize(new Vector3(0, Bar + 20 - foot.Y, 22 - foot.Z));
            var across = Vector3.UnitX;
            var outward = Vector3.Normalize(Vector3.Cross(up, across));
            if (outward.Z < 0) outward = -outward;
            const float Len = 600, W = 160, T = 16;
            // (the slab's thickness runs back towards the bar from its out side: grip there, the graphic on the out side)
            Slab(m, foot - across * (W / 2), up * Len, across * W, T, grip, decks[i], decks[i]);
            // (the trucks and wheels on its out side)
            foreach (var t in new[] { 120f, 480f })
            {
                var at = foot + up * t + outward * 18;
                Block(m, at - new Vector3(50, 16, 16), at + new Vector3(50, 16, 16), steel);
                Tube(m, new[] { at - across * 100 + outward * 10, at - across * 62 + outward * 10 }, 28, 5, wheel);
                Tube(m, new[] { at + across * 62 + outward * 10, at + across * 100 + outward * 10 }, 28, 5, wheel);
            }
        }
        return m.Body();
    }

    // A stack of three plywood sheets leaning on a wall at x 0 (its face; +x out from it) from z 0, staggered along it: the first against
    // the wall, each next one's foot further out and its top resting on the face of the one behind -- each at its own slope, so each
    // takes the light its own way; plywood faces (Tex.Ply), darker edges
    private static Body PlywoodSheets(Dictionary<Tex, (int X, int Y)> place, int face, int edge)
    {
        var m = new Mesh(place);
        const float W = 870, T = 26;
        var sheets = new (float High, float Foot)[] { (1720, 330), (1600, 470), (1660, 610) };
        float topX = 18, prevFoot = 0, prevTop = 0, prevHigh = 0, prevLen = 0;
        for (var i = 0; i < sheets.Length; i++)
        {
            var (high, foot) = sheets[i];
            // (its top on the face of the one behind at its height: that face's x there, out by the thickness across the slope)
            if (i > 0) topX = prevFoot + (prevTop - prevFoot) * high / prevHigh + (T + 3) * prevLen / prevHigh;
            var a = new Vector3(topX - foot, high, 0);
            Slab(m, new Vector3(foot, 0, i * 290), a, new Vector3(0, 0, W), T, face, edge, face, Tex.Ply);
            (prevFoot, prevTop, prevHigh, prevLen) = (foot, topX, high, a.Length());
        }
        return m.Body();
    }
}

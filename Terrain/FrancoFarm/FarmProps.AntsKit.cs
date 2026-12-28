using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The ant floor's modelling kit (its bodies: FarmProps.Parlour.cs, FarmProps.Ants*.cs). The user, 2026-12-08: "The whole scene seems very
// flat, most of the models seem very flat" -- so every body here is built to read solid from the room's camera (south-east, 30 degrees down):
//   - hard things (boxes, boards, bars) with every face its own corners and their edges chamfered (BevelBox, Bar): each face lit as the
//     plane it is, a bevel between catching the light;
//   - round things (pipes, rails, posts, tanks, bowls) as turned or swept tubes of six sides or more, their points shared: lit smoothly
//     round, a gradient across them -- never a flat strip;
//   - lit strongly: a finish's base low on its ramp and its light 0.9-1.0, so a face turned to the light runs nine steps up its ramp and
//     one turned away keeps its base: strong face-to-face shading (the base kept so (colour % 16) + light x 9 <= 15, or the brightest faces
//     wrap into the next ramp's darkest: reference_finish_ramp_overflow). Unlit only for what glows (lamps, LEDs, a display).
// Every body is built as it is placed (the engine never turns a box with its actor), and its hard faces the camera never sees (turned
// north, west or down) are left out (Culled: CarMesh.CullUnseen), to keep within the 1,100 points and polygons the engine draws.
internal static class AntKit
{
    public static Vector3 X => Vector3.UnitX;
    public static Vector3 Y => Vector3.UnitY;
    public static Vector3 Z => Vector3.UnitZ;

    // ---- the finishes (the interiors' palette, RESS.HQR 42: ramps of 16, dark to light)
    public static readonly Finish
        Steel = new(3 * 16 + 4, 1f),            // stainless: the dairy's tanks, the parlour's jars' lids, the bowls
        SteelBright = new(3 * 16 + 5, 1f),
        SteelDark = new(3 * 16 + 2, 1f),
        Galv = new(3 * 16 + 3, 1f),             // galvanised: the rails, gates, posts
        GalvDark = new(3 * 16 + 2, 0.9f),
        Tile = new(3 * 16 + 6, 1f),             // white glazed tile, enamel
        Enamel = new(3 * 16 + 6, 0.9f),
        Rubber = new(3 * 16 + 1, 0.9f),         // black rubber: mats, liners, tyres, hoses
        RubberLight = new(3 * 16 + 2, 0.9f),
        Hose = new(8 * 16 + 3, 1f),             // a green hose
        MilkTube = new(2 * 16 + 5, 1f),         // the clear milk tubes, milky
        Milk = new(2 * 16 + 6, 0.9f),
        Honey = new(6 * 16 + 4, 1f),            // honeydew, amber
        HoneyDark = new(6 * 16 + 2, 1f),
        Sugar = new(3 * 16 + 6, 1f),
        BluePaint = new(12 * 16 + 3, 1f),
        BlueDark = new(12 * 16 + 2, 1f),
        RedPaint = new(4 * 16 + 3, 1f),
        RedDark = new(4 * 16 + 2, 1f),
        GreenPaint = new(8 * 16 + 3, 1f),
        Yellow = new(6 * 16 + 6, 1f),
        Orange = new(5 * 16 + 5, 1f),
        Timber = new(1 * 16 + 3, 1f),           // weathered timber, earth browns
        TimberDark = new(1 * 16 + 2, 1f),
        Board = new(6 * 16 + 3, 1f),            // fresher boards, the golds
        Copper = new(5 * 16 + 4, 1f),
        Brass = new(6 * 16 + 4, 1f),
        Concrete = new(14 * 16 + 4, 0.9f),
        ConcreteDark = new(14 * 16 + 2, 0.9f),
        Straw = new(6 * 16 + 5, 1f),
        StrawDark = new(6 * 16 + 3, 1f),
        Dung = new(1 * 16 + 2, 0.9f),
        DungWet = new(1 * 16 + 3, 1f),
        Brick = new(5 * 16 + 3, 1f),
        Housing = new(11 * 16 + 3, 1f),         // a blue-grey cabinet
        HousingDark = new(11 * 16 + 2, 1f),
        Cardboard = new(6 * 16 + 4, 0.9f),
        Slate = new(9 * 16 + 1, 0.7f),
        Water = new(10 * 16 + 3, 0.9f),
        Larva = new(2 * 16 + 6, 1f),            // the ants' brood: cream-white grubs
        LarvaShade = new(2 * 16 + 4, 1f),
        Felt = new(13 * 16 + 3, 1f);
    // (drawn as they are: a lamp's glow and its hot middle, a heat lamp's, a display's green, the water's glint, glass, chalk)
    public const int Glow = 15 * 16 + 12, GlowWarm = 15 * 16 + 4, GlowAmber = 15 * 16 + 3, HeatGlow = 15 * 16 + 1, HeatHot = 15 * 16 + 9,
        Display = 15 * 16 + 7, Glint = 10 * 16 + 13, Glass = 10 * 16 + 11, Chalk = 3 * 16 + 13, Ink = 12 * 16 + 3, DialFace = 3 * 16 + 14, Needle = 4 * 16 + 8,
        LedRed = 15 * 16 + 9, LedGreen = 15 * 16 + 7;

    public static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = FarmProps.BodyMax };

    // (the camera's way: from the south-east and 30 degrees up -- a hard face turned away from it is never seen)
    private static Vector3 ToCamera => Vector3.Normalize(new Vector3(0.612f, 0.5f, 0.612f));
    public static bool Seen(Vector3 normal) => Vector3.Dot(Vector3.Normalize(normal), ToCamera) > -0.04f;
    // the body done: its hard faces the camera never sees left out, then made
    public static Body Done(CarMesh m, byte[] header, string name)
    {
        m.CullUnseen(Seen);
        if (m.Count > FarmProps.BodyMax) throw new InvalidDataException($"{name}: {m.Count} points, of the {FarmProps.BodyMax} a body may have");
        return m.ToBody(header);
    }

    public static void Face(CarMesh m, Finish f, Vector3 normal, params Vector3[] corners) => HotelKit.Face(m, f, normal, corners);
    public static void Lit(CarMesh m, int colour, Vector3 normal, params Vector3[] corners) => HotelKit.Unlit(m, colour, normal, corners);
    // a box, its top edges and its upright edges chamfered b (the bevels catch the light between its faces); a small one (b under 8) its
    // faces each its own corners, unbevelled
    public static void Hard(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null)
    {
        b = MathF.Min(b, MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * 0.3f);
        if (b < 8) HotelKit.HardBox(m, c, size, f, top);
        else HotelKit.BevelBox(m, c, size, b, f, top);
    }
    // the same from its foot's middle
    public static void HardOn(CarMesh m, Vector3 foot, Vector3 size, float b, Finish f, Finish? top = null) => Hard(m, foot + Y * size.Y / 2, size, b, f, top);

    // An open tank, sink or tray from `lo` to `hi`: its upright sides, a bevel round its top's outside, the rim's flat top `rim` wide, its
    // inner walls sloping down `depth` to its floor or what is in it -- each face its own corners, so the rim, the walls inside and the
    // liquid are each lit apart and it reads as a hollow thing, not a painted lid (the user, 2026-12-11: "A lot of the farm models look
    // flat and need revisiting")
    public static void Basin(CarMesh m, Vector3 lo, Vector3 hi, float rim, float depth, float bevel, Finish body, Finish inner, Finish? liquid = null, Finish? rimTop = null)
    {
        float x0 = lo.X, x1 = hi.X, y0 = lo.Y, y1 = hi.Y, z0 = lo.Z, z1 = hi.Z, yb = y1 - bevel;
        Vector3[] Ring(float inset, float y) => new[] { new Vector3(x0 + inset, y, z0 + inset), new Vector3(x1 - inset, y, z0 + inset), new Vector3(x1 - inset, y, z1 - inset), new Vector3(x0 + inset, y, z1 - inset) };
        var outward = new[] { -Z, X, Z, -X };
        Vector3[] foot = Ring(0, y0), a = Ring(0, yb), b = Ring(bevel, y1), c = Ring(rim, y1), d = Ring(rim + depth * 0.18f, y1 - depth);
        for (var s = 0; s < 4; s++)
        {
            var t = (s + 1) % 4;
            Face(m, body, outward[s], foot[s], foot[t], a[t], a[s]);
            if (bevel > 0) Face(m, body, outward[s] + Y, a[s], a[t], b[t], b[s]);
            Face(m, rimTop ?? body, Y, b[s], b[t], c[t], c[s]);
            Face(m, inner, -outward[s] + Y * 0.18f, c[s], c[t], d[t], d[s]);
        }
        Face(m, liquid ?? inner, Y, d);
    }

    // a low rounded heap on the floor at `foot` (straw, feed, muck): smooth, its points shared, so it is lit round
    public static void Mound(CarMesh m, Vector3 foot, float rx, float rz, float h, Finish f, int n = 7, float phase = 0)
        => HotelKit.Lathe(m, foot, Y, X * rx, Z * rz, new[] { (1f, 0f), (0.9f, h * 0.45f), (0.58f, h * 0.86f), (0f, h) }, n, _ => f, phase);

    // A bar from a to b (a timber, a steel section), w across (along `side`, squared to it) and h deep, its four long edges chamfered c:
    // eight long faces and two ends, each its own corners
    public static void Bar(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, Finish? ends = null)
    {
        var d = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(side - d * Vector3.Dot(side, d));
        var v = Vector3.Cross(d, u);
        float hw = w / 2, hh = h / 2;
        c = MathF.Min(c, MathF.Min(hw, hh) * 0.8f);
        var sec = c > 0
            ? new[] { (hw, -hh + c), (hw, hh - c), (hw - c, hh), (-hw + c, hh), (-hw, hh - c), (-hw, -hh + c), (-hw + c, -hh), (hw - c, -hh) }
            : new[] { (hw, -hh), (hw, hh), (-hw, hh), (-hw, -hh) };
        Vector3 At(Vector3 o, (float U, float V) p) => o + u * p.U + v * p.V;
        for (var k = 0; k < sec.Length; k++)
        {
            var p = sec[k]; var q = sec[(k + 1) % sec.Length];
            var mid = new Vector2((p.Item1 + q.Item1) / 2, (p.Item2 + q.Item2) / 2);
            var edge = new Vector2(q.Item1 - p.Item1, q.Item2 - p.Item2);
            var n2 = Vector2.Normalize(new Vector2(edge.Y, -edge.X));
            if (Vector2.Dot(n2, mid) < 0) n2 = -n2;
            Face(m, f, u * n2.X + v * n2.Y, At(a, p), At(a, q), At(b, q), At(b, p));
        }
        foreach (var (o, n) in new[] { (a, -d), (b, d) })
        {
            var pts = sec.Select(p => At(o, p)).ToArray();
            var e = ends ?? f;
            if (pts.Length == 4) Face(m, e, n, pts);
            else { Face(m, e, n, pts[0], pts[1], pts[2], pts[3]); Face(m, e, n, pts[0], pts[3], pts[4], pts[7]); Face(m, e, n, pts[4], pts[5], pts[6], pts[7]); }
        }
    }
    // an upright square post on its foot, chamfered
    public static void Upright(CarMesh m, Vector3 foot, float height, float w, Finish f, float c = 0) =>
        Bar(m, foot, foot + Y * height, X, w, w, c > 0 ? c : w * 0.18f, f);

    // A round pipe along a path, its corners bent round (radius `bend`; 0 mitred), its ends open (-1), flat (0) or domed that far; n sides
    public static void Pipe(CarMesh m, float r, Finish f, float bend, float caps, params Vector3[] path) => Pipe(m, r, f, 6, bend, caps, path);
    public static void Pipe(CarMesh m, float r, Finish f, int n, float bend, float caps, params Vector3[] path)
    {
        var pts = Bend(path, bend);
        DairyAnt.Tube(m, 0, pts, Enumerable.Repeat(r, pts.Length).ToArray(), n, _ => f.Colour, f.Light, caps, caps);
    }
    public static Vector3[] Bend(Vector3[] path, float bend)
    {
        if (bend <= 0 || path.Length < 3) return path;
        var list = new List<Vector3> { path[0] };
        for (var i = 1; i + 1 < path.Length; i++)
        {
            Vector3 a = path[i - 1], b = path[i], c = path[i + 1];
            var r = MathF.Min(bend, MathF.Min(Vector3.Distance(a, b), Vector3.Distance(b, c)) * 0.45f);
            Vector3 p0 = b + Vector3.Normalize(a - b) * r, p1 = b + Vector3.Normalize(c - b) * r;
            for (var t = 0; t <= 2; t++) { var s = t / 2f; list.Add((1 - s) * (1 - s) * p0 + 2 * (1 - s) * s * b + s * s * p1); }
        }
        list.Add(path[^1]);
        return list.ToArray();
    }
    // a hanging line from a to b sagging at its middle (a chain, a cable)
    public static void Sag(CarMesh m, Vector3 a, Vector3 b, float sag, float r, Finish f, int segments = 6, int n = 5)
    {
        var path = Enumerable.Range(0, segments + 1).Select(i => { var t = (float)i / segments; return Vector3.Lerp(a, b, t) - Y * sag * 4 * t * (1 - t); }).ToArray();
        DairyAnt.Tube(m, 0, path, Enumerable.Repeat(r, path.Length).ToArray(), n, _ => f.Colour, f.Light, -1, -1);
    }

    // A galvanised post on a base plate: a foot flange, the round shaft, a domed cap
    public static void Post(CarMesh m, Vector3 foot, float height, float r, Finish f, int n = 6)
        => HotelKit.Turned(m, foot, new[] { (0f, 0f), (r * 1.8f, 0f), (r * 1.8f, r * 0.35f), (r, r * 1.1f), (r, height - r * 0.5f), (r * 0.55f, height), (0f, height + r * 0.15f) }, n, f);

    // a hexagonal bolt head standing off a face at `at` along `normal`
    public static void Bolt(CarMesh m, Vector3 at, Vector3 normal, float r, Finish f)
    {
        var u = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(normal, u);
        HotelKit.Lathe(m, at, normal, u, v, new[] { (r, 0f), (r, r * 0.6f), (r * 0.55f, r * 0.85f), (0f, r * 0.9f) }, 6, _ => f, 0.5f);
    }

    // a glowing ball (a bulb): smooth rings, drawn as it is, its lower half the hotter colour
    public static void GlowOrb(CarMesh m, Vector3 c, float r, int colour, int hot, int n = 6, float tall = 1.2f)
    {
        var top = m.P(0, c + Y * r * tall);
        var bottom = m.P(0, c - Y * r * tall);
        var rings = new[] { 0.33f, 0.66f }.Select(t =>
        {
            var a = MathF.PI * t;
            return Enumerable.Range(0, n).Select(j => { var b = MathF.Tau * j / n; return m.P(0, c + new Vector3(MathF.Sin(a) * r * MathF.Cos(b), MathF.Cos(a) * r * tall, MathF.Sin(a) * r * MathF.Sin(b))); }).ToArray();
        }).ToArray();
        for (var j = 0; j < n; j++)
        {
            var k = (j + 1) % n;
            m.Out(new[] { rings[0][j], rings[0][k], top }, colour, c, unlit: true);
            m.Out(new[] { rings[0][j], rings[0][k], rings[1][k], rings[1][j] }, hot, c, unlit: true);
            m.Out(new[] { rings[1][j], rings[1][k], bottom }, hot, c, unlit: true);
        }
    }

    // A lamp hung at `at` (its shade's rim) on a chain up `drop`: an enamel coolie shade (lit outside, its inside the glow), the bulb
    public static void HangingLamp(CarMesh m, Vector3 at, float drop, Finish shade, int glow = Glow, int hot = GlowWarm, float r = 170)
    {
        HotelKit.Lathe(m, at, Y, X, Z, new[] { (r, 0f), (r + 8, 14f), (r * 0.45f, r * 0.55f), (r * 0.2f, r * 0.62f), (r * 0.2f, r * 0.8f), (0f, r * 0.85f) }, 8, _ => shade);
        // the shade's inside seen under its rim: a fan of glow facing down
        var centre = m.P(0, at + Y * (r * 0.4f));
        var rim = Enumerable.Range(0, 8).Select(j => { var a = MathF.Tau * j / 8; return m.P(0, at + new Vector3(MathF.Cos(a) * (r - 4), -2, MathF.Sin(a) * (r - 4))); }).ToArray();
        for (var j = 0; j < 8; j++) m.In(new[] { rim[j], rim[(j + 1) % 8], centre }, glow, at - Y * 1000, unlit: true);
        GlowOrb(m, at + Y * (r * 0.1f), r * 0.3f, glow, hot);
        if (drop > 0) Pipe(m, 9, SteelDark, 4, 0, -1, at + Y * r * 0.85f, at + Y * (r * 0.85f + drop));
    }

    // ---- painted letters: a 3 by 5 font, each letter's pixels in as few rectangles as cover them
    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['0'] = new[] { "###", "#.#", "#.#", "#.#", "###" }, ['1'] = new[] { ".#.", "##.", ".#.", ".#.", "###" },
        ['2'] = new[] { "###", "..#", "###", "#..", "###" }, ['3'] = new[] { "###", "..#", ".##", "..#", "###" },
        ['4'] = new[] { "#.#", "#.#", "###", "..#", "..#" }, ['5'] = new[] { "###", "#..", "###", "..#", "###" },
        ['6'] = new[] { "###", "#..", "###", "#.#", "###" }, ['7'] = new[] { "###", "..#", "..#", ".#.", ".#." },
        ['8'] = new[] { "###", "#.#", "###", "#.#", "###" }, ['9'] = new[] { "###", "#.#", "###", "..#", "###" },
        ['A'] = new[] { ".#.", "#.#", "###", "#.#", "#.#" }, ['B'] = new[] { "##.", "#.#", "##.", "#.#", "##." },
        ['C'] = new[] { "###", "#..", "#..", "#..", "###" }, ['D'] = new[] { "##.", "#.#", "#.#", "#.#", "##." },
        ['E'] = new[] { "###", "#..", "###", "#..", "###" }, ['F'] = new[] { "###", "#..", "###", "#..", "#.." },
        ['G'] = new[] { "###", "#..", "#.#", "#.#", "###" }, ['H'] = new[] { "#.#", "#.#", "###", "#.#", "#.#" },
        ['I'] = new[] { "###", ".#.", ".#.", ".#.", "###" }, ['K'] = new[] { "#.#", "#.#", "##.", "#.#", "#.#" },
        ['L'] = new[] { "#..", "#..", "#..", "#..", "###" }, ['M'] = new[] { "#.#", "###", "###", "#.#", "#.#" },
        ['N'] = new[] { "###", "#.#", "#.#", "#.#", "#.#" }, ['O'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
        ['P'] = new[] { "###", "#.#", "###", "#..", "#.." }, ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" },
        ['S'] = new[] { "###", "#..", "###", "..#", "###" }, ['T'] = new[] { "###", ".#.", ".#.", ".#.", ".#." },
        ['U'] = new[] { "#.#", "#.#", "#.#", "#.#", "###" }, ['V'] = new[] { "#.#", "#.#", "#.#", "#.#", ".#." },
        ['W'] = new[] { "#.#", "#.#", "###", "###", "#.#" }, ['Y'] = new[] { "#.#", "#.#", "###", ".#.", ".#." }, ['Z'] = new[] { "###", "..#", ".#.", "#..", "###" },
        ['!'] = new[] { ".#.", ".#.", ".#.", "...", ".#." }, ['-'] = new[] { "...", "...", "###", "...", "..." },
    };
    private static IEnumerable<(int C0, int R0, int C1, int R1)> Rects(string[] g)
    {
        var used = new bool[5, 3];
        for (var r = 0; r < 5; r++)
            for (var c = 0; c < 3; c++)
            {
                if (g[r][c] != '#' || used[r, c]) continue;
                var c1 = c;
                while (c1 + 1 < 3 && g[r][c1 + 1] == '#' && !used[r, c1 + 1]) c1++;
                var r1 = r;
                while (r1 + 1 < 5 && Enumerable.Range(c, c1 - c + 1).All(k => g[r1 + 1][k] == '#' && !used[r1 + 1, k])) r1++;
                for (var rr = r; rr <= r1; rr++) for (var cc = c; cc <= c1; cc++) used[rr, cc] = true;
                yield return (c, r, c1 + 1, r1 + 1);
            }
    }
    // text from its top left corner along `right`, its rows along `down`, pixels `px` big, facing `normal`; drawn as it is (chalk) or lit
    public static void Text(CarMesh m, string text, Vector3 topLeft, Vector3 right, Vector3 down, float px, Vector3 normal, int colour, float light = -1)
    {
        var pen = topLeft;
        foreach (var ch in text)
        {
            if (Glyphs.TryGetValue(char.ToUpperInvariant(ch), out var g))
                foreach (var (c0, r0, c1, r1) in Rects(g))
                {
                    Vector3 P(float c, float r) => pen + right * (c * px) + down * (r * px);
                    var corners = new[] { P(c0, r0), P(c1, r0), P(c1, r1), P(c0, r1) };
                    if (light < 0) HotelKit.Unlit(m, colour, normal, corners);
                    else HotelKit.Face(m, new Finish(colour, light), normal, corners);
                }
            pen += right * (4 * px);
        }
    }
    public static float TextWidth(string text, float px) => (text.Length * 4 - 1) * px;
    // a sign: an enamel plate (a bevelled board) facing `normal` (+z or +x), the text centred on it
    public static void Sign(CarMesh m, Vector3 c, Vector3 normal, float w, float h, Finish plate, string text, float px, int ink, Finish? rim = null)
    {
        var right = Vector3.Normalize(Vector3.Cross(Y, normal));
        var size = right * w + Y * h + normal * 24;
        Hard(m, c, Vector3.Abs(size), 8, plate);
        if (rim is { } r) Hard(m, c - normal * 6, Vector3.Abs(right * (w + 40) + Y * (h + 40) + normal * 16), 6, r);
        Text(m, text, c + normal * 14 - right * (TextWidth(text, px) / 2) + Y * (px * 2.5f), right, -Y, px, normal, ink, 0.4f);
    }

    // A round dial (a gauge, a thermometer) facing `normal`, its needle at `turn`
    public static void Dial(CarMesh m, Vector3 c, Vector3 normal, Vector3 up, float r, float turn)
    {
        var side = Vector3.Cross(up, normal);
        HotelKit.Lathe(m, c, normal, side, up, new[] { (0f, -20f), (r, -20f), (r + 6, 0f), (r, 14f) }, 8, _ => SteelDark);
        var f = c + normal * 16;
        HotelKit.Unlit(m, DialFace, normal, f + (-side - up) * r * 0.74f, f + (side - up) * r * 0.74f, f + (side + up) * r * 0.74f, f + (-side + up) * r * 0.74f);
        var tip = f + normal * 4 + (side * MathF.Sin(turn) + up * MathF.Cos(turn)) * r * 0.65f;
        HotelKit.Unlit(m, Needle, normal, f + normal * 4 - side * 5, f + normal * 4 + side * 5, tip);
    }

    // A wheel on an axle along `axis` (a barrow's, a trolley's caster): the tyre (rubber, rounded), the hub
    public static void Wheel(CarMesh m, Vector3 c, Vector3 axis, float r, float w, Finish tyre, Finish hub)
    {
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        HotelKit.Lathe(m, c, axis, u, v, new[] { (r * 0.6f, -w / 2), (r, -w * 0.2f), (r, w * 0.2f), (r * 0.6f, w / 2) }, 8, _ => tyre);
        HotelKit.Lathe(m, c, axis, u, v, new[] { (0f, -w * 0.5f), (r * 0.6f, -w * 0.5f), (r * 0.6f, w * 0.5f), (0f, w * 0.5f) }, 6, _ => hub);
    }

    // A shovel / a fork leaning: its shaft from `foot` (the blade's end on the floor) up to `top`, the blade a dished plate
    public static void Shovel(CarMesh m, Vector3 foot, Vector3 top, Finish blade, Finish shaft, bool fork = false)
    {
        var d = Vector3.Normalize(top - foot);
        var side = Vector3.Normalize(Vector3.Cross(d, Y));
        if (side.LengthSquared() < 0.01f) side = X;
        var back = Vector3.Cross(side, d);
        var neck = foot + d * 300;
        Pipe(m, 16, shaft, 6, 0, 8, neck, top);
        // the D-grip
        Pipe(m, 10, shaft, 5, 30, -1, top - side * 60, top + d * 120 - side * 60, top + d * 120 + side * 60, top + side * 60);
        if (fork)
        {
            for (var k = -2; k <= 2; k++)
                Pipe(m, 8, blade, 4, 0, 4, neck - d * 20 + side * (k * 34f), foot + side * (k * 44f) + back * 10);
            Pipe(m, 12, blade, 5, 0, 0, neck - d * 20 - side * 80, neck - d * 20 + side * 80);
        }
        else
        {
            Vector3 P(float s, float t, float dish) => foot + d * t + side * s + back * dish;
            Face(m, blade, back, P(-120, 0, 0), P(120, 0, 0), P(110, 260, -10), P(-110, 260, -10));
            Face(m, blade, back + side, P(120, 0, 0), P(140, 0, 30), P(120, 250, 20), P(110, 260, -10));
            Face(m, blade, back - side, P(-120, 0, 0), P(-140, 0, 30), P(-120, 250, 20), P(-110, 260, -10));
            Face(m, blade, -back, P(-120, 0, 2), P(120, 0, 2), P(110, 260, -8), P(-110, 260, -8));
            Pipe(m, 18, blade, 6, 0, 0, P(0, 230, -10), neck);
        }
    }
}

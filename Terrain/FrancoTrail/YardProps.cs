using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoTrail;

// What stands at the refinery's south gate on the Island of the Francos and in its yard (the plan of 2026-12-28, the user, 2026-12-27:
// "There's a large gate that in retail doesn't open, it'd be nice if we could make that into a real gate that opens once Twinsen has the key"):
// the porter's hut by the gate, the lock on the gatepost with its red and green lamp, the refinery's name over the middle post, and in the
// yard a loading rack with a tanker at it. All modelled round and bevelled (HotelKit, ModelKit), seen from every side outdoors, in the
// island's own colours: the lamp posts' teal, the fence's cream, De La Fontaine's green and ochre (his race tanker's). Each stands on the
// ground at its origin at beta 0 as it is placed (RaceTrackStory.FrancoTrail.cs).
internal static partial class YardProps
{
    private const string What = "the Francos' refinery's yard";
    public const int Hut = 1, LockShut = 2, LockOpen = 3, NameBoard = 4, Rack = 5, Tanker = 6, Drums = 7, TankerCab = 8, Can = 9;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies => new (int, string, Func<byte[], Body>)[]
    {
        (Hut, "porter's hut", h => BuildHut().ToBody(h)), (LockShut, "gate's lock, red", h => BuildLock(false).ToBody(h)), (LockOpen, "gate's lock, green", h => BuildLock(true).ToBody(h)),
        (NameBoard, "refinery's name", h => BuildNameBoard().ToBody(h)), (Rack, "loading rack", h => BuildRack().ToBody(h)), (Tanker, "tanker", h => BuildTanker().ToBody(h)),
        (Drums, "drums", h => BuildDrums().ToBody(h)), (TankerCab, "tanker's cab", h => BuildTankerCab().ToBody(h)),
        (Can, "fuel can", h => BuildCan().ToBody(h)),
    };
    public static short[]? Box(int generic) => generic switch
    {
        // (walls, not eaves; the rack's platform's legs, its arms out over the tanker's own box; the lock and the name overhead have none)
        Hut => new short[] { -500, 500, 0, 2600, -480, 480 },
        LockShut or LockOpen or NameBoard or Can => new short[] { -1, 1, 0, 1, -1, 1 },
        Rack => new short[] { -1560, 1900, 0, 2900, -470, 470 },
        // (the tank and its frame, and the cab before it: two bodies, one tanker)
        Tanker => new short[] { -2150, 640, 0, 1900, -640, 640 },
        TankerCab => new short[] { 600, 2180, 0, 1700, -640, 640 },
        Drums => new short[] { -520, 520, 0, 900, -330, 330 },
        _ => null,
    };
    public static (int Entity, string Log) Install(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic))));

    // ---- the finishes (palettes 35 and 42 alike): colour % 16 + light x 9 at most 15
    private static readonly Finish Teal = new(9 * 16 + 2, 0.95f), TealDark = new(9 * 16 + 1, 0.8f), Cream = new(2 * 16 + 9, 0.6f), CreamPale = new(2 * 16 + 11, 0.4f),
        Green = new(8 * 16 + 3, 0.95f), GreenDark = new(8 * 16 + 1, 0.8f), Ochre = new(6 * 16 + 4, 0.95f), Brass = new(6 * 16 + 5, 1f), Iron = new(3 * 16 + 2, 0.8f), Steel = new(3 * 16 + 5, 0.95f),
        SteelPale = new(3 * 16 + 7, 0.8f), Stone = new(14 * 16 + 5, 0.9f), Tile = new(5 * 16 + 2, 0.75f), TileRidge = new(5 * 16 + 3, 0.7f), Red = new(4 * 16 + 3, 0.8f), Rubber = new(3 * 16 + 0, 0.45f),
        Glass = new(12 * 16 + 2, 0.7f), Plank = new(1 * 16 + 5, 0.9f);
    private const int RedLens = 6, RedHot = 249, GreenLens = 8 * 16 + 10, GreenHot = 247, Amber = 243, AmberHot = 244, Night = 3 * 16 + 0, Shine = 12 * 16 + 11, FlameRed = 4 * 16 + 8;

    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = Body.RacingLimit };

    // a bar from a to b, w across (along `side`) and h deep, its edges chamfered `c` (0: square): its long faces only, or its ends too -- where
    // its ends are out of sight in what it joins, they are left off
    private static void Bar(CarMesh m, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f, bool ends = false)
    {
        var d = Vector3.Normalize(b - a);
        var u = Vector3.Normalize(side - d * Vector3.Dot(side, d));
        var v = Vector3.Cross(d, u);
        float hw = w / 2, hh = h / 2;
        var sec = c > 0
            ? new Vector2[] { new(hw, -hh + c), new(hw, hh - c), new(hw - c, hh), new(-hw + c, hh), new(-hw, hh - c), new(-hw, -hh + c), new(-hw + c, -hh), new(hw - c, -hh) }
            : new Vector2[] { new(hw, -hh), new(hw, hh), new(-hw, hh), new(-hw, -hh) };
        Vector3 At(Vector3 o, Vector2 p) => o + u * p.X + v * p.Y;
        for (var k = 0; k < sec.Length; k++)
        {
            var (p, q) = (sec[k], sec[(k + 1) % sec.Length]);
            var n = new Vector2(q.Y - p.Y, p.X - q.X);
            if (Vector2.Dot(n, p + q) < 0) n = -n;
            HotelKit.Face(m, f, u * n.X + v * n.Y, At(a, p), At(a, q), At(b, q), At(b, p));
        }
        if (!ends) return;
        foreach (var (o, n) in new[] { (a, -d), (b, d) }) HotelKit.Face(m, f, n, V4(o));
        Vector3[] V4(Vector3 o) => new[] { o + u * hw + v * -hh, o + u * hw + v * hh, o + u * -hw + v * hh, o + u * -hw + v * -hh };
    }

    // a glowing glass: its rim's colour round, hot at the top, drawn as they are
    private static void GlowOrb(CarMesh m, Vector3 c, float r, int colour, int hot, int n = 8, float tall = 1.1f)
    {
        var rings = new[] { (0.62f, -0.78f), (1f, 0f), (0.62f, 0.78f) }.Select(p => Enumerable.Range(0, n).Select(k =>
        {
            var a = k * MathF.Tau / n;
            return m.P(0, c + V(MathF.Cos(a) * r * p.Item1, p.Item2 * r * tall, MathF.Sin(a) * r * p.Item1));
        }).ToArray()).ToArray();
        for (var i = 0; i < 2; i++)
            for (var k = 0; k < n; k++) m.Out(new[] { rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k] }, i == 0 ? colour : hot, c, unlit: true);
        m.Cap(rings[0], m.P(0, c - Y * r * tall), colour, c, unlit: true);
        m.Cap(rings[2], m.P(0, c + Y * r * tall), hot, c, unlit: true);
    }

    // a handwheel: its rim (`n` round, four round the bar), its boss and spokes, its face along `axis`
    private static void Handwheel(CarMesh m, Vector3 c, Vector3 axis, float r, Finish f, int n = 10, int spokes = 3)
    {
        axis = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        var t = r * 0.13f;
        m.Light = f.Light;
        var rings = Enumerable.Range(0, n).Select(k =>
        {
            var a = k * MathF.Tau / n;
            var d = u * MathF.Cos(a) + v * MathF.Sin(a);
            return Enumerable.Range(0, 4).Select(j => { var b = (j + 0.5f) * MathF.Tau / 4; return m.P(0, c + d * (r + MathF.Cos(b) * t) + axis * (MathF.Sin(b) * t)); }).ToArray();
        }).ToArray();
        for (var k = 0; k < n; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / n;
            var middle = c + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r;
            for (var j = 0; j < 4; j++) m.Out(new[] { rings[k][j], rings[k][(j + 1) % 4], rings[(k + 1) % n][(j + 1) % 4], rings[(k + 1) % n][j] }, f.Colour, middle);
        }
        for (var k = 0; k < spokes; k++)
        {
            var a = (k + 0.25f) * MathF.Tau / spokes;
            var d = u * MathF.Cos(a) + v * MathF.Sin(a);
            Bar(m, c, c + d * r, axis, t * 1.3f, t * 1.6f, 0, f);
        }
        HotelKit.Lathe(m, c - axis * t * 1.4f, axis, u, v, new[] { (r * 0.24f, 0f), (r * 0.24f, t * 2f), (r * 0.12f, t * 3f), (0f, t * 3.2f) }, 6, _ => f);
    }

    // a flange: a disc with a bevelled edge along `axis` at `c`
    private static void Flange(CarMesh m, Vector3 c, Vector3 axis, float r, float thick, Finish f, int n = 8)
    {
        axis = Vector3.Normalize(axis);
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        HotelKit.Lathe(m, c - axis * thick / 2, axis, u, Vector3.Cross(axis, u), new[] { (0f, 0f), (r * 0.9f, 0f), (r, thick * 0.25f), (r, thick * 0.75f), (r * 0.9f, thick), (0f, thick) }, n, _ => f);
    }

    // ---- the porter's hut: a stone foot, panelled teal walls between cream posts, a window all round over them, the west side open over a
    // counter where he serves the road, a bell-cast tiled roof with a drop of gazogem on its top, a stove's pipe, a lantern and his key's sign
    private static CarMesh BuildHut()
    {
        var m = Mesh("the porter's hut");
        const float H = 480, Low = 1000, Head = 1840, Eaves = 2000, Post = 110;
        HotelKit.BevelBox(m, V(0, 20, 0), V(1080, 240, 1080), 34, Stone);
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            Bar(m, V(sx * (H - Post / 2), 140, sz * (H - Post / 2)), V(sx * (H - Post / 2), Eaves, sz * (H - Post / 2)), X, Post, Post, 22, Cream);
        // each side: its panel, sill, head, and what is between them
        foreach (var (n, u) in new[] { (Z, X), (X, -Z), (-Z, -X), (-X, Z) })
        {
            var half = H - Post;
            var face = n * (H - 34);
            // (two raised panels side by side)
            foreach (var s in new[] { -1f, 1f })
                HotelKit.RaisedPanel(m, face + u * (s * half / 2) + Y * ((140 + Low) / 2), u, Y, n, half / 2, (Low - 140) / 2, 46, 30, 20, Teal, Teal);
            HotelKit.HardBox(m, face + Y * (Low + 24), Vector3.Abs(u) * (2 * half) + Y * 60 + Vector3.Abs(n) * (n == -X ? 40 : 120), Cream, CreamPale);
            HotelKit.HardBox(m, face + Y * (Head + 60), Vector3.Abs(u) * (2 * half) + Y * 140 + Vector3.Abs(n) * 70, Cream, CreamPale);
            if (n == -X)
            {
                // the serving side: open over a counter, dark within; a row of keys on their hooks on the far wall
                HotelKit.BevelBox(m, V(-H - 70, Low + 40, 0), V(330, 46, 2 * half + 60), 16, Plank, new Finish(1 * 16 + 7, 0.9f));
                foreach (var z in new[] { -260f, 260f }) Bar(m, V(-H + 10, Low - 200, z), V(-H - 170, Low + 12, z), Z, 50, 50, 0, Cream);
                HotelKit.Unlit(m, Night, n, V(-H + 150, Low + 50, -half), V(-H + 150, Low + 50, half), V(-H + 150, Head, half), V(-H + 150, Head, -half));
                foreach (var s in new[] { -1f, 1f }) HotelKit.Unlit(m, Night + 1, -Z * s, V(-H + 20, Low + 50, s * half), V(-H + 150, Low + 50, s * half), V(-H + 150, Head, s * half), V(-H + 20, Head, s * half));
                Bar(m, V(-H + 135, Head - 170, -half + 40), V(-H + 135, Head - 170, half - 40), Y, 60, 20, 0, Plank);
                for (var k = 0; k < 5; k++)
                {
                    var c = V(-H + 118, Head - 215, -half + 100 + k * (2 * half - 200) / 4);
                    HotelKit.Unlit(m, 6 * 16 + 11, n, c + V(0, 0, -26), c + V(0, 34, 0), c + V(0, 0, 26), c + V(0, -34, 0));
                    HotelKit.Unlit(m, 6 * 16 + 9, n, c + V(0, -30, -9), c + V(0, -30, 9), c + V(0, -120, 9), c + V(0, -120, -9));
                }
            }
            else
            {
                // a window: its glass, a bright streak across it, two bars
                var glass = n * (H - 60);
                HotelKit.Face(m, Glass, n, glass - u * half + Y * (Low + 40), glass + u * half + Y * (Low + 40), glass + u * half + Y * Head, glass - u * half + Y * Head);
                var streak = glass + n * 6;
                HotelKit.Unlit(m, 12 * 16 + 9, n, streak - u * 250 + Y * (Low + 120), streak - u * 170 + Y * (Low + 120), streak + u * 60 + Y * (Head - 90), streak - u * 20 + Y * (Head - 90));
                HotelKit.Unlit(m, 12 * 16 + 7, n, streak - u * 130 + Y * (Low + 120), streak - u * 100 + Y * (Low + 120), streak + u * 130 + Y * (Head - 90), streak + u * 100 + Y * (Head - 90));
                Bar(m, n * (H - 40) + Y * (Low + 40), n * (H - 40) + Y * Head, u, 40, 40, 0, Cream);
                Bar(m, n * (H - 40) - u * half + Y * 1480, n * (H - 40) + u * half + Y * 1480, Y, 36, 36, 0, Cream);
            }
        }
        // the roof: four curved sides, a ridge down each hip, the gutter board, its top's ball and drop
        var curve = new[] { (R: 700f, Y: Eaves), (R: 640f, Y: Eaves + 60), (R: 470f, Y: Eaves + 170), (R: 270f, Y: Eaves + 350), (R: 90f, Y: Eaves + 600) };
        HotelKit.HardBox(m, V(0, Eaves - 12, 0), V(1400, 44, 1400), Cream, bottom: true);
        foreach (var (n, u) in new[] { (Z, X), (X, -Z), (-Z, -X), (-X, Z) })
        {
            for (var k = 0; k + 1 < curve.Length; k++)
            {
                var (r0, y0) = curve[k]; var (r1, y1) = curve[k + 1];
                HotelKit.Face(m, k % 2 == 0 ? Tile : TileRidge, n * (y1 - y0) + Y * (r0 - r1), n * r0 - u * r0 + Y * y0, n * r0 + u * r0 + Y * y0, n * r1 + u * r1 + Y * y1, n * r1 - u * r1 + Y * y1);
            }
        }
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            ModelKit.Tube(m, curve.Select(c => V(sx * c.R, c.Y + 12, sz * c.R)).ToArray(), 34, 5, Cream);
        HotelKit.Turned(m, V(0, Eaves + 580, 0), new[] { (120f, 0f), (120f, 40f), (70f, 70f), (50f, 120f), (90f, 170f), (105f, 230f), (84f, 300f), (40f, 390f), (0f, 480f) }, 10, Teal);
        // the stove's pipe out of the back of the roof, its cowl
        ModelKit.Tube(m, new[] { V(300, Eaves + 120, -300), V(300, Eaves + 520, -300) }, 52, 8, Iron, capB: false);
        HotelKit.Turned(m, V(300, Eaves + 520, -300), new[] { (52f, 0f), (110f, 20f), (110f, 40f), (30f, 110f), (0f, 116f) }, 8, Iron);
        // the lantern at the south-west corner, over the road's side, and his sign beside it: a brass key on a cream plate
        ModelKit.Tube(m, new[] { V(-H - 20, Head + 20, H - 60), V(-H - 170, Head + 60, H - 20), V(-H - 230, Head - 20, H) }, 18, 5, Iron);
        HotelKit.Turned(m, V(-H - 230, Head - 100, H), new[] { (74f, 0f), (74f, 20f), (24f, 80f), (0f, 90f) }, 8, Iron);
        GlowOrb(m, V(-H - 230, Head - 170, H), 62, Amber, AmberHot, 7, 1.25f);
        var plate = Enumerable.Range(0, 14).Select(k => { var a = (k + 0.5f) * MathF.Tau / 14; return new Vector2(MathF.Cos(a) * 190, MathF.Sin(a) * 190); }).ToArray();
        ModelKit.Plate(m, plate, V(-H + 10, Head + 330, 0) - X * 170, Z, Y, 0, 40, 14, CreamPale, Teal);
        var sign = V(-H - 200, Head + 330, 0);
        KeyEmblem(m, sign, Z, Y, -X, 1f, 1 * 16 + 3);
        Bar(m, V(-H + 40, Head + 330, 0), V(-H - 165, Head + 330, 0), Y, 40, 40, 0, Iron);
        return m;
    }

    // a key drawn flat: a ring, a shank, two teeth, along `u` (right) and `v` (up), facing `n`
    private static void KeyEmblem(CarMesh m, Vector3 c, Vector3 u, Vector3 v, Vector3 n, float k, int colour)
    {
        Vector3 P(float a, float b) => c + (u * a + v * b) * k + n * 6;
        for (var i = 0; i < 8; i++)
        {
            float a0 = i * MathF.Tau / 8, a1 = (i + 1) * MathF.Tau / 8;
            Vector3 R(float a, float r) => P(-80 + MathF.Cos(a) * r, MathF.Sin(a) * r);
            HotelKit.Unlit(m, colour, n, R(a0, 62), R(a1, 62), R(a1, 34), R(a0, 34));
        }
        HotelKit.Unlit(m, colour, n, P(-20, -13), P(140, -13), P(140, 13), P(-20, 13));
        HotelKit.Unlit(m, colour, n, P(70, -13), P(92, -13), P(92, -56), P(70, -56));
        HotelKit.Unlit(m, colour, n, P(114, -13), P(140, -13), P(140, -66), P(114, -66));
    }

    // ---- the gate's lock on its post: an iron box with a brass plate and its keyhole, a conduit up to a hooded lamp, red shut and green open.
    // Its back at z 0, facing south, its middle 1,150 over the ground
    private static CarMesh BuildLock(bool open)
    {
        var m = Mesh(open ? "the gate's lock, open" : "the gate's lock, shut");
        HotelKit.BevelBox(m, V(0, 1150, 60), V(300, 420, 120), 24, TealDark, Teal);
        var plate = Enumerable.Range(0, 12).Select(k => { var a = (k + 0.5f) * MathF.Tau / 12; return new Vector2(MathF.Cos(a) * 92, MathF.Sin(a) * 120); }).ToArray();
        ModelKit.Plate(m, plate, V(0, 1130, 120), X, Y, 0, 26, 10, Brass, Ochre, back: false);
        // the keyhole: a round top, a slot flaring down
        var hole = V(0, 1150, 148);
        HotelKit.Unlit(m, 0, Z, Enumerable.Range(0, 4).Select(k => hole + V(MathF.Cos(k * MathF.PI / 3) * 22, MathF.Sin(k * MathF.PI / 3) * 22, 0)).ToArray());
        HotelKit.Unlit(m, 0, Z, Enumerable.Range(0, 4).Select(k => hole + V(MathF.Cos(MathF.PI + k * MathF.PI / 3) * 22, MathF.Sin(MathF.PI + k * MathF.PI / 3) * 22, 0)).ToArray());
        HotelKit.Unlit(m, 0, Z, hole + V(-10, 0, 0), hole + V(10, 0, 0), hole + V(20, -66, 0), hole + V(-20, -66, 0));
        foreach (var (x, y) in new[] { (-118f, 1310f), (118f, 1310f), (-118f, 990f), (118f, 990f) })
            HotelKit.Lathe(m, V(x, y, 118), Z, X, Y, new[] { (20f, 0f), (16f, 12f), (0f, 16f) }, 6, _ => Steel);
        ModelKit.Tube(m, new[] { V(0, 1350, 50), V(0, 1560, 50) }, 26, 6, Iron);
        HotelKit.Turned(m, V(0, 1550, 70), new[] { (96f, 0f), (104f, 26f), (90f, 44f), (0f, 48f) }, 10, Iron);
        GlowOrb(m, V(0, 1690, 70), 82, open ? GreenLens : RedLens, open ? GreenHot : RedHot, 9, 1.15f);
        // (its hood: a short eyebrow over the lamp, so its colour shows from the road, from above and from either side)
        m.Light = TealDark.Light;
        var arc = Enumerable.Range(0, 7).Select(k => { var a = MathF.PI / 6 + k * MathF.PI / 9; return (C: MathF.Cos(a), S: MathF.Sin(a)); }).ToArray();
        var back = arc.Select(a => m.P(0, V(a.C * 128, 1690 + a.S * 128, 0))).ToArray();
        var front = arc.Select(a => m.P(0, V(a.C * 128, 1690 + a.S * 128, 60 + a.S * 26))).ToArray();
        for (var k = 0; k < 6; k++) m.Both(new[] { back[k], back[k + 1], front[k + 1], front[k] }, TealDark.Colour);
        return m;
    }

    // ---- the refinery's name over the gate's middle post: a long teal board, its ends round, a cream rim and cream letters on both faces, a drop
    // of gazogem over its middle, on two irons from the post. Its origin the post's top
    private static readonly Dictionary<char, (float X0, float Y0, float X1, float Y1)[]> Strokes = new()
    {
        // (each letter on a grid 4 wide and 6 high, its strokes' middle lines)
        ['G'] = new[] { (4f, 5f, 3f, 6f), (3f, 6f, 1f, 6f), (1f, 6f, 0f, 5f), (0f, 5f, 0f, 1f), (0f, 1f, 1f, 0f), (1f, 0f, 3f, 0f), (3f, 0f, 4f, 1f), (4f, 1f, 4f, 2.7f), (4f, 2.7f, 2.4f, 2.7f) },
        ['A'] = new[] { (0f, 0f, 1.7f, 6f), (1.7f, 6f, 2.3f, 6f), (2.3f, 6f, 4f, 0f), (0.7f, 2f, 3.3f, 2f) },
        ['Z'] = new[] { (0f, 6f, 4f, 6f), (4f, 6f, 0f, 0f), (0f, 0f, 4f, 0f) },
        ['O'] = new[] { (1f, 0f, 3f, 0f), (3f, 0f, 4f, 1f), (4f, 1f, 4f, 5f), (4f, 5f, 3f, 6f), (3f, 6f, 1f, 6f), (1f, 6f, 0f, 5f), (0f, 5f, 0f, 1f), (0f, 1f, 1f, 0f) },
        ['E'] = new[] { (4f, 6f, 0f, 6f), (0f, 6f, 0f, 0f), (0f, 0f, 4f, 0f), (0f, 3.1f, 3f, 3.1f) },
        ['M'] = new[] { (0f, 0f, 0f, 6f), (0f, 6f, 2f, 2.6f), (2f, 2.6f, 4f, 6f), (4f, 6f, 4f, 0f) },
    };
    private static void Letters(CarMesh m, string words, Vector3 middle, Vector3 u, Vector3 v, Vector3 n, float cell, float thick, int colour)
    {
        var wide = words.Length * 4 * cell + (words.Length - 1) * 1.7f * cell;
        for (var k = 0; k < words.Length; k++)
        {
            var left = -wide / 2 + k * 5.7f * cell;
            foreach (var (x0, y0, x1, y1) in Strokes[words[k]])
            {
                Vector2 a = new(left + x0 * cell, (y0 - 3) * cell), b = new(left + x1 * cell, (y1 - 3) * cell);
                var d = Vector2.Normalize(b - a);
                var side = new Vector2(-d.Y, d.X) * thick / 2;
                // (each stroke past its ends by a little, so the corners close)
                a -= d * thick * 0.3f; b += d * thick * 0.3f;
                Vector3 At(Vector2 p) => middle + u * p.X + v * p.Y + n * 4;
                HotelKit.Unlit(m, colour, n, At(a - side), At(b - side), At(b + side), At(a + side));
            }
        }
    }
    private static CarMesh BuildNameBoard()
    {
        var m = Mesh("the refinery's name");
        const float Half = 1700, Tall = 330, Mid = 760, Thick = 56;
        var ends = Enumerable.Range(0, 9).Select(k => -MathF.PI / 2 + k * MathF.PI / 8).ToArray();
        var outline = ends.Select(a => new Vector2(Half + MathF.Cos(a) * 180, MathF.Sin(a) * Tall)).Concat(ends.Select(a => new Vector2(-Half - MathF.Cos(a) * 180, -MathF.Sin(a) * Tall))).ToArray();
        ModelKit.Plate(m, outline, V(0, Mid, 0), X, Y, -Thick, Thick, 22, Teal, Cream, smooth: true, back: true, backBevel: true, backFace: Teal);
        foreach (var n in new[] { Z, -Z })
        {
            var u = n == Z ? X : -X;
            var face = V(0, Mid, 0) + n * Thick;
            // (a thin cream line inside the rim)
            var line = ModelKit.Inset(outline, 62);
            var inner = ModelKit.Inset(outline, 82);
            for (var k = 0; k < line.Length; k++)
            {
                var k2 = (k + 1) % line.Length;
                Vector3 At(Vector2 p) => face + X * p.X + Y * p.Y + n * 4;
                HotelKit.Unlit(m, 2 * 16 + 11, n, At(line[k]), At(line[k2]), At(inner[k2]), At(inner[k]));
            }
            Letters(m, "GAZOGEM", face, u, Y, n, 72, 74, 2 * 16 + 13);
        }
        // the drop over it: a turned drop flattened, on a cream ring
        HotelKit.Lathe(m, V(0, Mid + Tall - 20, 0), Y, X, Z * 0.5f, new[] { (150f, 0f), (170f, 40f), (120f, 70f) }, 12, _ => Cream);
        HotelKit.Lathe(m, V(0, Mid + Tall + 40, 0), Y, X, Z * 0.5f, new[] { (0f, 0f), (110f, 20f), (180f, 90f), (205f, 180f), (180f, 280f), (110f, 400f), (45f, 520f), (0f, 620f) }, 12, k => k < 4 ? Green : new Finish(8 * 16 + 5, 0.95f));
        // the irons from the post's top, scrolled out to the board
        foreach (var s in new[] { -1f, 1f })
        {
            ModelKit.Tube(m, new[] { V(s * 90, -330, 0), V(s * 100, 60, 0), V(s * 230, 240, 0), V(s * 560, 330, 0), V(s * 900, Mid - Tall + 10, 0) }, 42, 6, Iron);
            ModelKit.Tube(m, new[] { V(s * 240, 250, 0), V(s * 330, 130, 0), V(s * 470, 130, 0), V(s * 520, 220, 0), V(s * 440, 260, 0) }, 24, 5, Iron);
        }
        return m;
    }

    // ---- the can Twinsen filled at the puddle, as it stands on De La Fontaine's desk (FrancoOffice): a pressed can with rounded shoulders, a cross
    // pressed in its side, three bars for a handle, its spout and cap
    private static CarMesh BuildCan()
    {
        var m = Mesh("the can of gazogem");
        const float W = 236, D = 104, H = 252;
        Bar(m, V(0, 0, 0), V(0, H, 0), X, W, D, 26, Red);
        Bar(m, V(0, H - 1, 0), V(0, H + 26, 0), X, W - 40, D - 34, 18, Red, true);
        HotelKit.Face(m, Red, Y, V(-W / 2 + 26, H, -D / 2), V(W / 2 - 26, H, -D / 2), V(W / 2 - 26, H, D / 2), V(-W / 2 + 26, H, D / 2));
        // (the pressed cross and a cream label with his drop, on both sides)
        foreach (var s in new[] { -1f, 1f })
        {
            foreach (var t in new[] { -1f, 1f }) Bar(m, V(-W / 2 + 44, H / 2 + t * (H / 2 - 38), s * (D / 2 + 2)), V(W / 2 - 44, H / 2 - t * (H / 2 - 38), s * (D / 2 + 2)), Y, 20, 12, 5, Red);
            HotelKit.Lathe(m, V(0, H / 2, s * (D / 2 + 1)), Z * s, X, Y, new[] { (58f, 0f), (54f, 11f), (0f, 13f) }, 12, _ => CreamPale);
            HotelKit.Lathe(m, V(0, H / 2 - 36, s * (D / 2 + 15)), Y, X, Z * (s * 0.12f), new[] { (0f, 0f), (20f, 5f), (30f, 22f), (24f, 42f), (10f, 62f), (0f, 78f) }, 8, _ => Green);
        }
        // (its handle, its spout)
        foreach (var z in new[] { -26f, 0f, 26f }) { Bar(m, V(-W / 2 + 40, H + 66, z), V(38, H + 66, z), Y, 15, 15, 4, Red, true); foreach (var x in new[] { -W / 2 + 48, 30f }) Bar(m, V(x, H + 14, z), V(x, H + 66, z), X, 15, 15, 0, Red); }
        var up = Vector3.Normalize(V(0.55f, 0.84f, 0));
        HotelKit.Lathe(m, V(W / 2 - 48, H + 6, 0), up, Z, Vector3.Cross(up, Z), new[] { (28f, 0f), (28f, 40f), (38f, 44f), (38f, 66f), (30f, 76f), (0f, 78f) }, 10, k => k < 1 ? Red : Brass);
        return m;
    }
}

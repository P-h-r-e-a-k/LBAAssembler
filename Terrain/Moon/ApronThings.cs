using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LBAAssembler.Terrain.Beacon;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Moon;

// The things on the Moon's apron and round its doors (the plan of 2026-12-28, "Things"; the user: "Let's make all of the moon changes"):
// what the crew work with, and what HAL runs again once he is mended -- lamps, scanners, the lifter, the baggage cart. An entity of their
// own, like the crew's (ApronCrew). A thing that moves in itself has bones and animations of its own (a dish turning, wheels, forks); one
// that only changes has a body for each look (a lamp lit or out, a stack a crate higher). Each stands on its origin, its front +z.
internal static partial class ApronThings
{
    public const int LighterDark = 1, LighterLit = 2, ChuteCrate = 3, StackBase = 4,
        StackLeft = 5, StackRight = 9,      // (the stack's two halves, each a crate higher: 5-8 and 9-12)
        LifterDead = 13, LifterEmpty = 14, LifterLoaded = 15,
        Bowser = 16, PumpDead = 17, PumpOn = 41, Hose = 18, DrumsFull = 19, DrumsShort = 20,
        CartDead = 21, CartOn = 22, CartFlags = 23, BarrowParked = 24,
        PadLightsOff = 25, PadLightsOn = 26,
        ScannerOff = 30, ScannerOn = 31, MastOff = 32, MastOn = 33, HornPost = 34,
        Tripod = 35, RoverOnJacks = 36, Slab = 37, ShuttleA = 38, ShuttleB = 39, LooseCrate = 40;

    // the animations
    public const int Still = 0, SlideDown = 1, AtFoot = 2,
        RollLow = 10, RollHigh = 11, BackLow = 12, BackHigh = 13, ForkLow = 14, ForkPick = 15, ForkTwo = 16, ForkThree = 17, ForkFromTwo = 18, ForkFromThree = 19, ForkCarry = 20,
        RollTwo = 21, RollThree = 22, BackTwo = 23, BackThree = 24,
        CartRoll = 30, CartLook = 31, CartShake = 32, DishTurn = 40, HoseRun = 50, Chase = 60;
    public const int AnimBones = 8;
    // (what drives itself glides from point to point in the game, its wheels turning on the spot at the pace that goes with it: units a second)
    public const int LifterPace = 700, CartPace = 900;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // the island's palette (RESS.HQR 30), each finish low on its ramp with the light to run up it
    private static readonly Finish Steel = ApronSuit.Steel, SteelDark = ApronSuit.SteelDark, Black = ApronSuit.Black, White = ApronSuit.White, Red = ApronSuit.Red, Orange = ApronSuit.Orange,
        Yellow = ApronSuit.Yellow, Teal = ApronSuit.Teal, TealDark = ApronSuit.TealDark, Violet = ApronSuit.Violet, Paper = ApronSuit.Paper,
        Rubber = new(3 * 16 + 1, 0.55f), Hull = new(3 * 16 + 6, 0.95f), HullDark = new(3 * 16 + 3, 0.85f), Glass = new(12 * 16 + 6, 0.95f), Hazard = new(6 * 16 + 5, 0.9f), HazardDark = new(3 * 16 + 1, 0.5f),
        VioletDark = new(13 * 16 + 1, 0.8f), Drum = new(5 * 16 + 3, 0.68f), DrumDark = new(5 * 16 + 1, 0.6f), Inside = new(3 * 16 + 0, 0.35f);
    // (drawn as they are: lamps lit and out, a dial's face)
    private const int LampRed = 249, LampGreen = 247, LampAmber = 243, LampWhite = 251, LampBlue = 248, LampOut = 3 * 16 + 4, DialFace = 3 * 16 + 14, Ink = 3 * 16 + 1, RedInk = 4 * 16 + 8;

    private static CarMesh Mesh(string name, params int[] parents) => new(name, parents.Length == 0 ? new[] { -1 } : parents) { Limit = Body.RacingLimit };

    // ---- small parts
    // a lamp's glass: a dome on a dark collar, lit (drawn as it is, its heart paler) or out
    private static void Lamp(CarMesh m, int bone, Vector3 at, Vector3 axis, float r, int lit)
    {
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y)); var v = Vector3.Cross(axis, u);
        TowerKit.Lathe(m, bone, at, axis, u, v, new[] { (r * 1.35f, 0f), (r * 1.35f, r * 0.3f), (r * 1.1f, r * 0.45f) }, 8, _ => SteelDark);
        var p = new[] { (r, r * 0.4f), (r * 0.92f, r * 1.0f), (r * 0.55f, r * 1.45f), (0f, r * 1.6f) };
        if (lit < 0) { TowerKit.Lathe(m, bone, at, axis, u, v, p, 8, _ => new Finish(LampOut, 0.7f)); return; }
        Glow(m, bone, at, axis, u, v, p, 8, k => k == p.Length - 2 && lit != LampWhite ? LampWhite : lit);
    }
    // a lamp's glass alight: a turned shape in its colours as they are, a colour a ring, its rings sharing their points
    private static void Glow(CarMesh m, int bone, Vector3 at, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] p, int n, Func<int, int> colour)
    {
        var rings = p.Select(q => q.R == 0 ? new[] { m.P(bone, at + axis * q.Y) } : Enumerable.Range(0, n).Select(j => { var a = j * MathF.Tau / n; return m.P(bone, at + axis * q.Y + (u * MathF.Cos(a) + v * MathF.Sin(a)) * q.R); }).ToArray()).ToArray();
        for (var k = 0; k + 1 < p.Length; k++)
        {
            var inside = at + axis * (MathF.Min(p[k].Y, p[k + 1].Y) - p[k].R * 0.2f);
            for (var j = 0; j < n; j++)
                m.Out(rings[k + 1].Length == 1 ? new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][0] } : new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][(j + 1) % n], rings[k + 1][j] }, colour(k), inside, unlit: true);
        }
    }
    // a wheel on its axle along x, its middle at `c`: a fat tyre, a hub with dark holes so its turning is seen
    private static void Wheel(CarMesh m, int bone, Vector3 c, float r, float w, Finish hub)
    {
        TowerKit.Lathe(m, bone, c - X * w / 2, X, Y, Z, new[] { (r * 0.55f, 0f), (r * 0.88f, w * 0.05f), (r, w * 0.27f), (r, w * 0.73f), (r * 0.88f, w * 0.95f), (r * 0.55f, w) }, 10, _ => Rubber);
        foreach (var s in new[] { -1f, 1f })
        {
            TowerKit.Lathe(m, bone, c + X * s * w * 0.40f, X * s, Y, Z, new[] { (r * 0.56f, 0f), (r * 0.42f, w * 0.08f), (r * 0.18f, w * 0.12f), (0f, w * 0.14f) }, 8, _ => hub);
            for (var k = 0; k < 3; k++)
            {
                var (sn, cs) = MathF.SinCos(k * MathF.Tau / 3 + 0.3f);
                Vector3 At(float a, float b) => c + V(s * w * 0.55f, cs * a - sn * b, sn * a + cs * b);
                TowerKit.Face(m, bone, Black, X * s, At(r * 0.24f, 0), At(r * 0.34f, r * 0.08f), At(r * 0.46f, 0), At(r * 0.34f, -r * 0.08f));
            }
        }
    }
    // a band of slanting yellow and black along `u` from `from`, `long` and `tall`, facing `n`
    private static void Stripes(CarMesh m, int bone, Vector3 from, Vector3 u, Vector3 v, Vector3 n, float length, float tall, int count)
    {
        var w = length / count;
        for (var k = 0; k < count; k++)
        {
            float a0 = k * w, a1 = (k + 1) * w, s = w * 0.5f;
            float Clamp(float a) => Math.Clamp(a, 0, length);
            TowerKit.Face(m, bone, k % 2 == 0 ? Hazard : HazardDark, n, from + u * Clamp(a0 - s * 0.5f), from + u * Clamp(a1 - s * 0.5f), from + u * Clamp(a1 + s * 0.5f) + v * tall, from + u * Clamp(a0 + s * 0.5f) + v * tall);
        }
        // (the two ends' slivers)
        TowerKit.Face(m, bone, HazardDark, n, from, from + u * w * 0.25f + v * tall, from + v * tall);
        TowerKit.Face(m, bone, count % 2 == 0 ? Hazard : HazardDark, n, from + u * (length - w * 0.25f), from + u * length, from + u * length + v * tall);
    }
    // ModelKit's chamfered beam on another bone than the body's first
    private static void BoneBeam(CarMesh m, int bone, Vector3 a, Vector3 b, Vector3 side, float w, float h, float c, Finish f)
    {
        var d = Vector3.Normalize(b - a); var u = Vector3.Normalize(side - d * Vector3.Dot(side, d)); var v = Vector3.Cross(d, u);
        float hw = w / 2, hh = h / 2;
        var sec = new[] { (hw, -hh + c), (hw, hh - c), (hw - c, hh), (-hw + c, hh), (-hw, hh - c), (-hw, -hh + c), (-hw + c, -hh), (hw - c, -hh) };
        Vector3 At(Vector3 o, (float U, float V) q) => o + u * q.U + v * q.V;
        for (var k = 0; k < 8; k++)
        {
            var (p, q) = (sec[k], sec[(k + 1) % 8]); var edge = Vector2.Normalize(new Vector2(q.Item2 - p.Item2, p.Item1 - q.Item1));
            if (Vector2.Dot(edge, new((p.Item1 + q.Item1) / 2, (p.Item2 + q.Item2) / 2)) < 0) edge = -edge;
            TowerKit.Face(m, bone, f, u * edge.X + v * edge.Y, At(a, p), At(a, q), At(b, q), At(b, p));
        }
        foreach (var (o, n) in new[] { (a, -d), (b, d) })
            foreach (var q in new[] { new[] { 0, 1, 2, 7 }, new[] { 2, 3, 6, 7 }, new[] { 3, 4, 5, 6 } }) TowerKit.Face(m, bone, f, n, q.Select(i => At(o, sec[i])).ToArray());
    }
    // a tube along a path, its corners rounded
    private static void Pipe(CarMesh m, int bone, float r, Finish f, params Vector3[] path) => ModelKit.Tube(m, FrancoFarm.AntKit.Bend(path, r * 3), r, 6, f, bone: bone);

    // ---- A: the cargo lighter on Pad A: the game's own saucer (BODY.HQR 71) in a freighter's grey, a hold's mouth built out of its side with
    // two roller lanes down to the ground, a lamp on its roof. Its windows look east, to Pad B and whoever lands there. It never flies: the
    // race's outer road crosses over the pad's west side.
    public const float LighterScale = 0.85f, LaneX = 380, LipZ = 1700, LipY = 860, FootZ = 2330;
    private const float MouthHalf = 760, MouthTop = 1560, MouthBack = 950;
    private static Body Lighter(byte[] header, byte[] saucer, bool lit)
    {
        var m = Mesh("the cargo lighter");
        var body = Body.Read(saucer, 2);
        // (its nested bones as they stand)
        var w = body.World();
        var hs = new int[w.Length];
        for (var i = 0; i < w.Length; i++) { m.Light = body.LightScale is { } ls ? MathF.Min(0.95f, ls[i]) : 0.95f; hs[i] = m.P(0, V(w[i].Z, w[i].Y, -w[i].X) * LighterScale); }
        m.Light = 1;
        foreach (var f in body.Faces)
        {
            var c = f.Colour & 0xFF;
            // (the amber hull a pale grey, its red rim and belly the crew's orange, its engine left red)
            if (c / 16 == 6) c = 3 * 16 + 6; else if (c == 64) c = w[f.Points[0]].Z < -1700 && MathF.Abs(w[f.Points[0]].X) < 500 ? 64 : 5 * 16 + 3;
            m.Raw(f.Points.Select(i => hs[i]).ToArray(), c, f.Material == 0 ? 0 : -1);
        }
        // the hold's mouth: a collar round a dark hold, its flap up over it on two struts, chevrons round the opening
        float x = MouthHalf, y0 = LipY - 120, y1 = MouthTop, z0 = MouthBack, z1 = LipZ, t = 110;
        Vector3 P(float a, float b, float c) => V(a, b, c);
        foreach (var s in new[] { -1f, 1f })
        {
            TowerKit.Face(m, 0, Hull, X * s, P(s * x, y0, z0), P(s * x, y0, z1 - 30), P(s * x, y1 - 90, z1 - 30), P(s * x, y1 - 90, z0));
            TowerKit.Face(m, 0, Hull, X * s + Y, P(s * x, y1 - 90, z0), P(s * x, y1 - 90, z1 - 30), P(s * (x - 90), y1, z1 - 30), P(s * (x - 90), y1, z0));
            TowerKit.Face(m, 0, Hull, X * s + Z, P(s * x, y0, z1 - 30), P(s * (x - 30), y0, z1), P(s * (x - 30), y1 - 90, z1), P(s * x, y1 - 90, z1 - 30));
            // (the frame's face, striped up its sides; the hold's inner wall)
            Stripes(m, 0, P(s * (x - 30), y0, z1), Y, X * -s, Z, y1 - 90 - y0, t - 30, 7);
            TowerKit.Face(m, 0, Inside, X * -s, P(s * (x - t), LipY, z1), P(s * (x - t), y1 - t, z1), P(s * (x - t), y1 - t, z0 - 300), P(s * (x - t), LipY, z0 - 300));
            // (the flap's strut)
            TowerKit.Rod(m, 0, P(s * (x - 60), y1 - 330, z1 + 10), P(s * (x - 80), y1 + 250, z1 + 560), 22, Steel, 6);
        }
        TowerKit.Face(m, 0, Hull, Y, P(-x + 90, y1, z0), P(x - 90, y1, z0), P(x - 90, y1, z1 - 30), P(-x + 90, y1, z1 - 30));
        TowerKit.Face(m, 0, Hull, Z, P(-x + 30, y1 - 90, z1), P(x - 30, y1 - 90, z1), P(x - 90, y1, z1 - 30), P(-x + 90, y1, z1 - 30));
        TowerKit.Face(m, 0, Hull, Z, P(-x + t, y1 - t, z1), P(x - t, y1 - t, z1), P(x - 30, y1 - 90, z1), P(-x + 30, y1 - 90, z1));
        TowerKit.Face(m, 0, HullDark, -Y, P(-x, y0, z0), P(x, y0, z0), P(x, y0, z1), P(-x, y0, z1));
        TowerKit.Face(m, 0, Inside, Z, P(-x + t, LipY, z0 - 300), P(x - t, LipY, z0 - 300), P(x - t, y1 - t, z0 - 300), P(-x + t, y1 - t, z0 - 300));
        TowerKit.Face(m, 0, Inside, -Y, P(-x + t, y1 - t, z0 - 300), P(x - t, y1 - t, z0 - 300), P(x - t, y1 - t, z1), P(-x + t, y1 - t, z1));
        TowerKit.Face(m, 0, Inside, Y, P(-x + t, LipY, z0 - 300), P(x - t, LipY, z0 - 300), P(x - t, LipY, z1), P(-x + t, LipY, z1));
        // the flap: a bevelled leaf, ribbed underneath
        Vector3 hinge = P(0, y1 + 14, z1 - 30), edge = P(0, y1 + 330, z1 + 720); var along = Vector3.Normalize(edge - hinge); var up = Vector3.Cross(along, X); if (up.Y < 0) up = -up;
        ModelKit.Beam(m, hinge, edge, X, 2 * x - 120, 60, 22, Hull, HullDark);
        foreach (var s in new[] { -430f, 0f, 430f }) ModelKit.Beam(m, hinge + X * s + along * 60 - up * 44, edge + X * s - along * 60 - up * 44, X, 60, 34, 8, HullDark);
        // the two lanes: side rails down to the ground, the rollers between them
        foreach (var lane in new[] { -LaneX, LaneX })
        {
            Vector3 top = P(lane, LipY - 24, z1 - 10), foot = P(lane, 34, FootZ), level = P(lane, 34, FootZ + 460);
            foreach (var s in new[] { -1f, 1f })
            {
                ModelKit.Beam(m, top + X * s * 290, foot + X * s * 290, X, 44, 90, 10, Hazard, HazardDark);
                ModelKit.Beam(m, foot + X * s * 290, level + X * s * 290, X, 44, 74, 10, Hazard, HazardDark);
                TowerKit.Rod(m, 0, Vector3.Lerp(top, foot, 0.55f) + X * s * 290, P(lane + s * 290, 0, z1 + 340), 24, SteelDark, 6);
            }
            for (var k = 0; k < 7; k++) { var at = Vector3.Lerp(top, foot, (k + 0.4f) / 7); TowerKit.Rod(m, 0, at - X * 268, at + X * 268, 30, Steel, 6); }
            for (var k = 0; k < 4; k++) { var at = Vector3.Lerp(foot, level, (k + 0.6f) / 4.3f) - Y * 6; TowerKit.Rod(m, 0, at - X * 268, at + X * 268, 26, Steel, 6); }
        }
        // the roof's lamp on a short mast by the dome, and one each side of the mouth
        TowerKit.Rod(m, 0, P(-520, 1560, 0), P(-520, 2150, 0), 26, Steel, 6); Lamp(m, 0, P(-520, 2150, 0), Y, 62, lit ? LampRed : -1);
        foreach (var s in new[] { -1f, 1f }) Lamp(m, 0, P(s * (x - 40), y1 - 10, z1 - 120), Y, 46, lit ? LampAmber : -1);
        return m.ToBody(header);
    }

    // a crate off the lighter, on its lane: out of the dark of the hold, over the lip, down the rollers, a knock at the foot (its bones:
    // a shift and a turn about its middle)
    private static Body Chute(byte[] header)
    {
        var m = Mesh("a crate on the lane", -1, 0, 1);
        m.Pivot(1, m.P(0, Vector3.Zero)); m.Pivot(2, m.P(1, Vector3.Zero));
        ApronSuit.Crate(m, 2, Vector3.Zero, ApronSuit.CrateSize);
        return m.ToBody(header);
    }
    private static Body Loose(byte[] header)
    {
        var m = Mesh("a crate"); ApronSuit.Crate(m, 0, V(0, ApronSuit.CrateSize.Y / 2, 0), ApronSuit.CrateSize); return m.ToBody(header);
    }
    // where the crate's middle comes to rest, from the lighter's origin
    public static readonly Vector3 AtRest = new(0, 34 + 40 + 190, FootZ + 260);
    private static List<CharacterAnim> ChuteMoves()
    {
        var slope = Vector3.Normalize(V(0, 34 - LipY + 24, FootZ - LipZ + 10)); var deg = MathF.Asin(-slope.Y) * 180 / MathF.PI;
        var off = Vector3.Normalize(Vector3.Cross(X, slope)); if (off.Y < 0) off = -off;
        Vector3 On(float t) => Vector3.Lerp(V(0, LipY - 24, LipZ - 10), V(0, 34, FootZ), t) + off * (190 + 40);
        var rest = AtRest;
        (int, (int, Vector3)[]) K(int ms, Vector3 at, float tilt) => (ms, new[] { (1, at), (0, V(tilt, 0, 0)) });
        return new()
        {
            Moves(SlideDown, "slides down the lane", 8, K(1, V(0, LipY + 200, LipZ - 900), 0), K(620, V(0, LipY + 200, LipZ - 330), 0), K(260, On(0.02f), deg * 0.45f), K(200, On(0.24f), deg), K(330, On(0.86f), deg),
                K(120, rest + V(0, 26, -120), deg * 0.3f), K(110, rest + V(0, 0, 8), 0), K(90, rest + V(0, 10, 0), -3), K(90, rest, 0)),
            Moves(AtFoot, "at the lane's foot", 0, K(1000, rest, 0)),
        };
    }
    // an animation of the things': each keyframe its time and its bones' values from bone 1 on
    private static CharacterAnim Moves(int generic, string name, int loop, params (int Ms, (int Type, Vector3 Value)[] Bones)[] keys) => Rolling(generic, name, loop, 0, keys);
    private static CharacterAnim Rolling(int generic, string name, int loop, float step, params (int Ms, (int Type, Vector3 Value)[] Bones)[] keys)
    {
        var a = new CharacterAnim { Generic = generic, Name = name, LoopFrame = loop };
        foreach (var (ms, bones) in keys)
        {
            var all = Enumerable.Repeat((0, Vector3.Zero), AnimBones).ToList();
            for (var b = 0; b < bones.Length; b++) all[b + 1] = bones[b];
            a.Keys.Add(new CharacterAnim.Key { Milliseconds = ms, Step = V(0, 0, step), Bones = all });
        }
        return a;
    }
    private static float Wrap(float d) { d %= 360; return d > 180 ? d - 360 : d; }

    // ---- C: the crate stack by Pad A: four crates wide and two deep, the back row three high; the front row's upper two courses are what the
    // loaders bring, a crate at a time (StackLeft and StackRight, one to four). Its front, where they come to it, is -z.
    public const float Pitch = 490, Course = 384;
    // the places a load goes, in the order it is brought: across from the stack's middle, and up
    public static (float X, float Y, float Z) Slot(bool right, int k) => ((right ? 1 : -1) * (k is 0 or 2 ? 1.5f : 0.5f) * Pitch, (k < 2 ? 1.5f : 2.5f) * Course, -205);
    private static void StackCrate(CarMesh m, Vector3 c, Vector3 turn, bool lid, bool[] sides, bool stencil)
    {
        // (only the sides that show: a stack's crates hide most of each other's)
        var size = ApronSuit.CrateSize; var h = size / 2;
        float top = size.Y * 0.14f, foot = size.Y * 0.1f, a = turn.Y * MathF.PI / 180; var (sn, cs) = MathF.SinCos(a);
        var from = m.Count;
        if (lid)
        {
            // (its lid: the top and the chamfer round it)
            float lx = h.X + 8, lz = h.Z + 4, e = top * 0.4f;
            TowerKit.Face(m, 0, Teal, Y, V(-lx + e, h.Y, -lz + e), V(lx - e, h.Y, -lz + e), V(lx - e, h.Y, lz - e), V(-lx + e, h.Y, lz - e));
            foreach (var (n, u, half, deep) in new[] { (Z, X, lx, lz), (-Z, -X, lx, lz), (X, -Z, lz, lx), (-X, Z, lz, lx) })
                TowerKit.Face(m, 0, Teal, n + Y, u * -half + n * deep + Y * (h.Y - e), u * half + n * deep + Y * (h.Y - e), u * (half - e) + n * (deep - e) + Y * h.Y, u * (-half + e) + n * (deep - e) + Y * h.Y);
        }
        float y0 = -h.Y + foot, y1 = h.Y - top;
        var all = new[] { (Z, X, h.X, h.Z), (-Z, -X, h.X, h.Z), (X, -Z, h.Z, h.X), (-X, Z, h.Z, h.X) };
        for (var i = 0; i < 4; i++)
        {
            if (!sides[i]) continue;
            var (n, u, half, deep) = all[i];
            var mid = V(0, (y0 + y1) / 2, 0) + n * deep; var hh = (y1 - y0) / 2; var rail = MathF.Min(half, hh) * 0.24f;
            Vector3 P(float p, float q, float d) => mid + u * p + Y * q - n * d;
            // (its foot's board and, another crate on it, its lid's: only the edge there)
            TowerKit.Face(m, 0, TealDark, n, P(-half, -hh - foot, -3), P(half, -hh - foot, -3), P(half, -hh, -3), P(-half, -hh, -3));
            var rise = lid ? hh + top * 0.6f : hh + top;
            TowerKit.Face(m, 0, Teal, n, P(-half - 6, hh, -6), P(half + 6, hh, -6), P(half + 6, rise, -6), P(-half - 6, rise, -6));
            var o = new[] { (-half, -hh), (half, -hh), (half, hh), (-half, hh) }; var r = new[] { (-half + rail, -hh + rail), (half - rail, -hh + rail), (half - rail, hh - rail), (-half + rail, hh - rail) };
            var into = new[] { Y, -u, -Y, u };
            for (var k = 0; k < 4; k++)
            {
                var (a0, b0) = o[k]; var (a1, b1) = o[(k + 1) % 4]; var (c0, d0) = r[k]; var (c1, d1) = r[(k + 1) % 4];
                TowerKit.Face(m, 0, Teal, n, P(a0, b0, 0), P(a1, b1, 0), P(c1, d1, 0), P(c0, d0, 0));
                TowerKit.Face(m, 0, Teal, n + into[k], P(c0, d0, 0), P(c1, d1, 0), P(c1 * 0.95f, d1 * 0.9f, 16), P(c0 * 0.95f, d0 * 0.9f, 16));
            }
            TowerKit.Face(m, 0, TealDark, n, r.Select(p => P(p.Item1 * 0.95f, p.Item2 * 0.9f, 16)).ToArray());
            if (!stencil || i > 1) continue;
            float r1 = (hh - rail) * 0.72f, r0 = r1 * 0.5f;
            for (var k = 0; k < 8; k++)
            {
                var (s0, c0) = MathF.SinCos(k * MathF.Tau / 8); var (s1, c1) = MathF.SinCos((k + 1) * MathF.Tau / 8);
                TowerKit.Face(m, 0, Paper, n, P(c0 * r0, s0 * r0, 8), P(c1 * r0, s1 * r0, 8), P(c1 * r1, s1 * r1, 8), P(c0 * r1, s0 * r1, 8));
            }
        }
        m.MoveFrom(from, p => c + V(p.X * cs + p.Z * sn, p.Y, p.Z * cs - p.X * sn));
    }
    private static Body Stack(byte[] header)
    {
        var m = Mesh("the crate stack");
        for (var row = 0; row < 2; row++)
            for (var col = 0; col < 4; col++)
                for (var up = 0; up < (row == 0 ? 1 : 3); up++)
                {
                    var c = V((col - 1.5f) * Pitch, (up + 0.5f) * Course, row == 0 ? -205 : 205);
                    // (one of the top ones put down askew, one course a crate short)
                    if (up == 2 && col == 3) continue;
                    var turn = up == 2 && col == 1 ? 7f : 0;
                    var open = up == 2 || (up == 1 && col == 3) || row == 0;
                    StackCrate(m, c, V(0, turn, 0), open, new[] { row == 1, row == 0 || up > 0, col == 3 || (up == 2 && col == 2), col == 0 || turn != 0 }, row == 0 || (col + up) % 2 == 0);
                }
        return m.ToBody(header);
    }
    private static Body StackPart(byte[] header, bool right, int crates)
    {
        var m = Mesh("the stack's new crates");
        for (var k = 0; k < crates; k++)
        {
            var (x, y, z) = Slot(right, k);
            var side = k is 0 or 2;
            StackCrate(m, V(x, y, z), Vector3.Zero, k >= 2 || crates <= k + 2, new[] { false, true, right == side || !side, right != side || !side }, true);
        }
        return m.ToBody(header);
    }

    // ---- the lifter: HAL's, dead beside the stack till he is mended, then the loaders' work done for them: a low tracked cab with a mast, two
    // forks that ride up it (their bone a shift), four wheels in pairs (their bones turning), an eye on its roof. The crate it carries is
    // where a man carries his: 560 before its middle
    public const float ForkReach = 560, CrateMid = 190;
    private static Body Lifter(byte[] header, bool on, bool loaded)
    {
        var m = Mesh("the lifter", -1, 0, 0, 0);
        m.Pivot(1, m.P(0, V(0, 0, 0))); m.Pivot(2, m.P(0, V(0, 105, 130))); m.Pivot(3, m.P(0, V(0, 105, -330)));
        // the chassis and its cowl, a counterweight behind, chevrons on it
        TowerKit.BevelBox(m, 0, V(0, 190, -110), V(400, 170, 640), 34, Hazard, bottom: true);
        TowerKit.BevelBox(m, 0, V(0, 400, -210), V(440, 270, 400), 60, Hazard);
        TowerKit.BevelBox(m, 0, V(0, 330, -440), V(470, 330, 110), 30, SteelDark);
        Stripes(m, 0, V(-200, 230, -497), X, Y, -Z, 400, 120, 6);
        TowerKit.BevelBox(m, 0, V(0, 310, 40), V(360, 90, 160), 22, SteelDark);
        // the mast: two channels, a cross-head, the chain
        foreach (var s in new[] { -1f, 1f }) { ModelKit.Beam(m, V(s * 170, 60, 200), V(s * 170, 1180, 200), X, 52, 76, 12, SteelDark); ModelKit.Beam(m, V(s * 150, 330, 60), V(s * 168, 700, 176), X, 34, 34, 6, SteelDark); }
        ModelKit.Beam(m, V(-200, 1180, 200), V(200, 1180, 200), Z, 84, 60, 12, Hazard, HazardDark);
        TowerKit.Rod(m, 0, V(0, 250, 206), V(0, 1160, 206), 16, Steel, 5);
        // the forks on their carriage
        BoneBeam(m, 1, V(-210, 150, 262), V(210, 150, 262), Z, 40, 64, 8, Steel); BoneBeam(m, 1, V(-210, 330, 262), V(210, 330, 262), Z, 40, 64, 8, Steel);
        foreach (var s in new[] { -1f, 1f }) { BoneBeam(m, 1, V(s * 130, 20, 262), V(s * 130, 350, 262), X, 70, 34, 6, Steel); BoneBeam(m, 1, V(s * 130, 14, 250), V(s * 130, 14, 780), X, 80, 28, 6, Steel); }
        // the wheels
        foreach (var s in new[] { -1f, 1f }) { Wheel(m, 2, V(s * 236, 105, 130), 105, 84, Yellow); Wheel(m, 3, V(s * 236, 105, -330), 105, 84, Yellow); }
        // its eye: a drum on the cowl with a lens to the front, a lamp on top
        TowerKit.Lathe(m, 0, V(0, 534, -170), Y, X, Z, new[] { (120f, 0f), (120f, 90f), (92f, 120f), (0f, 124f) }, 10, _ => Violet);
        TowerKit.Lathe(m, 0, V(0, 590, -58), Z, X, Y, new[] { (62f, 0f), (62f, 22f), (46f, 34f) }, 8, _ => SteelDark);
        TowerKit.Disc(m, 0, V(0, 590, -26), Z, X, 46, 8, Black, on ? LampGreen : LampOut);
        Lamp(m, 0, V(0, 656, -170), Y, 44, on ? LampAmber : -1);
        if (loaded) ApronSuit.Crate(m, 1, V(0, CrateMid + 28, ForkReach), ApronSuit.CrateSize);
        return m.ToBody(header);
    }
    // the forks' heights over the ground: empty, as it carries, and with the crate's middle at the stack's second and third courses
    // (down is where they go in under a crate on the lighter's lane: AtRest, its rollers off the ground)
    private const float Low = 34 + 40 + 190 - CrateMid - 28, Carry = 230, Two = 1.5f * Course - CrateMid - 28, Three = 2.5f * Course - CrateMid - 28;
    private static List<CharacterAnim> LifterMoves()
    {
        const float step = 165;             // (a quarter turn of a wheel 105 across its half)
        CharacterAnim Roll(int g, string n, float fork, float way, int pace = LifterPace) => Moves(g, n, 0, Enumerable.Range(1, 4).Select(k =>
            ((int)(step * 1000 / pace), new[] { (1, V(0, fork + (k % 2 == 0 ? 5 : 0), 0)), (0, V(Wrap(way * 90 * k), 0, 0)), (0, V(Wrap(way * 90 * k), 0, 0)) })).ToArray());
        CharacterAnim Fork(int g, string n, float a, float b, int ms) => Moves(g, n, 3, (1, new[] { (1, V(0, a, 0)) }), (160, new[] { (1, V(0, a + (b - a) * 0.08f, 0)) }), (ms, new[] { (1, V(0, a + (b - a) * 0.95f, 0)) }), (180, new[] { (1, V(0, b, 0)) }));
        return new()
        {
            Roll(RollLow, "rolls, its forks down", Low, 1), Roll(RollHigh, "rolls with a load", Carry, 1), Roll(BackLow, "backs away, its forks down", Low, -1), Roll(BackHigh, "backs away, its forks up", Carry, -1),
            Roll(RollTwo, "rolls in at the second course", Two + 14, 1, LifterPace / 2), Roll(RollThree, "rolls in at the third course", Three + 14, 1, LifterPace / 2),
            Roll(BackTwo, "backs out of the second course", Two - 16, -1, LifterPace / 2), Roll(BackThree, "backs out of the third course", Three - 16, -1, LifterPace / 2),
            Moves(ForkLow, "waits, its forks down", 0, (1000, new[] { (1, V(0, Low, 0)) })), Moves(ForkCarry, "waits with a load", 0, (1000, new[] { (1, V(0, Carry, 0)) })),
            Fork(ForkPick, "takes a crate", Low, Carry, 520), Fork(ForkTwo, "lifts to the second course", Carry, Two + 14, 420), Fork(ForkThree, "lifts to the third course", Carry, Three + 14, 900),
            Fork(ForkFromTwo, "forks down from the second", Two - 16, Low, 520), Fork(ForkFromThree, "forks down from the third", Three - 16, Low, 900),
        };
    }

    // ---- 4: the bowser: a tank on a four-wheeled trailer, banded, its name along it, a pump cabinet at its end with the gauge the fuel hand
    // taps, a hose reel (the cabinet a body of its own on the same spot, dead or pumping). The cabinet's face is its front (+z), the gauge at
    // (0, 980)
    private static Body Tank(byte[] header)
    {
        var m = Mesh("the bowser");
        // the frame, its drawbar, four wheels
        foreach (var s in new[] { -1f, 1f }) ModelKit.Beam(m, V(s * 300, 330, -1950), V(s * 300, 330, 60), X, 70, 110, 14, SteelDark);
        foreach (var z in new[] { -1700f, -1150f, -500f }) ModelKit.Beam(m, V(-300, 330, z), V(300, 330, z), Z, 60, 80, 10, SteelDark);
        foreach (var z in new[] { -1560f, -420f }) { TowerKit.Rod(m, 0, V(-470, 210, z), V(470, 210, z), 34, Steel, 6); foreach (var s in new[] { -1f, 1f }) Wheel(m, 0, V(s * 450, 210, z), 210, 150, Yellow); }
        ModelKit.Beam(m, V(-200, 320, -1950), V(-20, 250, -2420), Y, 60, 50, 8, SteelDark); ModelKit.Beam(m, V(200, 320, -1950), V(20, 250, -2420), Y, 60, 50, 8, SteelDark);
        TowerKit.Lathe(m, 0, V(0, 215, -2450), Y, X, Z, new[] { (70f, 0f), (70f, 60f), (34f, 64f), (34f, -4f) }, 8, _ => Steel);
        // the tank: drawn round, domed at both ends, two bands of steel round it, a filler and a walkway rail on top
        const float R = 430, TankY = 830;
        TowerKit.Lathe(m, 0, V(0, TankY, -1900), Z, X, Y, new[] { (0f, -40f), (R * 0.6f, 0f), (R * 0.92f, 80f), (R, 170f), (R, 520f), (R + 14, 522f), (R + 14, 582f), (R, 584f), (R, 1160f), (R + 14, 1162f), (R + 14, 1222f), (R, 1224f), (R, 1430f), (R * 0.92f, 1520f), (R * 0.6f, 1600f), (0f, 1636f) }, 14,
            k => k is 4 or 5 or 6 or 8 or 9 or 10 ? Steel : k is 0 or 1 or 2 or 12 or 13 or 14 ? Orange : Drum);
        foreach (var z in new[] { -1500f, -700f }) foreach (var s in new[] { -1f, 1f }) ModelKit.Beam(m, V(s * 300, 380, z), V(s * 380, 640, z), Z, 90, 70, 10, SteelDark);
        TowerKit.Lathe(m, 0, V(0, TankY + R - 20, -1100), Y, X, Z, new[] { (120f, 0f), (120f, 60f), (140f, 62f), (140f, 96f), (60f, 110f), (0f, 112f) }, 10, _ => Steel);
        foreach (var s in new[] { -1f, 1f }) { foreach (var z in new[] { -1640f, -560f }) TowerKit.Rod(m, 0, V(s * 190, TankY + R - 60, z), V(s * 190, TankY + R + 190, z), 14, Steel, 5); TowerKit.Rod(m, 0, V(s * 190, TankY + R + 190, -1660), V(s * 190, TankY + R + 190, -540), 16, Steel, 6); }
        // (what's in it, along both sides, on a board of its own standing off the round tank)
        foreach (var s in new[] { -1f, 1f })
        {
            TowerKit.BevelBox(m, 0, V(s * (R + 26), TankY + 30, -1010), V(30, 230, 700), 10, White, bottom: true);
            var n = X * s; var right = -Z * s; const string text = "GAZOGEM"; var px = 600f / FrancoFarm.AntKit.TextWidth(text, 1);
            FrancoFarm.AntKit.Text(m, text, V(s * (R + 45), TankY + 30 + px * 2.5f, -1010) - right * 300, right, -Y, px, n, RedInk);
        }
        return m.ToBody(header);
    }
    private static Body Pump(byte[] header, bool on)
    {
        var m = Mesh("the bowser's pump");
        // the pump cabinet: its door, the gauge, a row of buttons, a lamp each side of its head
        TowerKit.BevelBox(m, 0, V(0, 800, 60), V(760, 840, 300), 46, White, bottom: true);
        HotelKit.RaisedPanel(m, V(0, 560, 212), X, Y, Z, 300, 130, 34, 14, 12, Hazard, White);
        Stripes(m, 0, V(-330, 400, 214), X, Y, Z, 660, 60, 11);
        TowerKit.Lathe(m, 0, V(0, 980, 206), Z, X, Y, new[] { (170f, 0f), (170f, 40f), (150f, 56f), (140f, 40f) }, 14, _ => Steel);
        TowerKit.Disc(m, 0, V(0, 980, 236), Z, X, 142, 14, White, DialFace);
        // (the scale: nine marks round, the last three red; the needle dead on its stop, or up)
        for (var k = 0; k < 9; k++) { var a = (225 - k * 33.75f) * MathF.PI / 180; var d = V(MathF.Cos(a), MathF.Sin(a), 0); var q = V(-d.Y, d.X, 0) * 7; TowerKit.Unlit(m, 0, k > 5 ? RedInk : Ink, Z, V(0, 980, 240) + d * 98 - q, V(0, 980, 240) + d * 128 - q, V(0, 980, 240) + d * 128 + q, V(0, 980, 240) + d * 98 + q); }
        { var a = (on ? 60f : 228f) * MathF.PI / 180; var d = V(MathF.Cos(a), MathF.Sin(a), 0); var q = V(-d.Y, d.X, 0); TowerKit.Unlit(m, 0, 4 * 16 + 6, Z, V(0, 980, 244) - d * 30 - q * 12, V(0, 980, 244) + d * 112, V(0, 980, 244) - d * 30 + q * 12); TowerKit.Orb(m, 0, V(0, 980, 242), 18, Black, 6, 3); }
        for (var k = 0; k < 3; k++) TowerKit.Lathe(m, 0, V(230 + (k % 2) * 80, 900 + k * 70, 206), Z, X, Y, new[] { (26f, 0f), (26f, 16f), (0f, 24f) }, 6, _ => k == 0 ? Red : SteelDark);
        foreach (var s in new[] { -1f, 1f }) Lamp(m, 0, V(s * 280, 1220, 60), Y, 48, on ? LampGreen : -1);
        // the hose reel on its side: a drum, its cheeks, the hose wound on it (gone down to the ship when she fills)
        TowerKit.Lathe(m, 0, V(-400, 760, 60), -X, Y, Z, on ? new[] { (210f, 0f), (210f, 24f), (110f, 26f), (110f, 170f), (210f, 172f), (210f, 196f), (60f, 200f), (0f, 204f) } : new[] { (210f, 0f), (210f, 24f), (184f, 26f), (196f, 60f), (186f, 98f), (196f, 136f), (184f, 170f), (210f, 172f), (210f, 196f), (60f, 200f), (0f, 204f) }, 12,
            k => on ? (k is 2 ? SteelDark : Red) : k is >= 2 and <= 5 ? Rubber : Red);
        if (!on) Pipe(m, 0, 30, Rubber, V(-520, 580, 90), V(-540, 380, 180), V(-500, 330, 260), V(-430, 420, 250));
        return m.ToBody(header);
    }

    // the hose from the reel to the ship when she fills: along the ground in a lazy S and up to her belly, a coupling at each end; it jumps
    // a little as the pump beats (three of its lengths on bones of their own). Its origin is the reel, `HoseTo` the ship's end
    public static readonly Vector3 HoseTo = new(-1980, 1090, -700);
    private static Body HoseBody(byte[] header)
    {
        var m = Mesh("the hose", -1, 0, 0, 0);
        var pts = new[] { V(0, 640, 40), V(-90, 420, 90), V(-190, 90, 160), V(-430, 34, 250), V(-760, 34, 60), V(-1040, 34, -330), V(-1330, 34, -420), V(-1610, 40, -300), V(-1810, 130, -420), V(-1900, 420, -560), V(-1970, 780, -680), HoseTo };
        for (var b = 1; b <= 3; b++) m.Pivot(b, m.P(0, pts[3 + b]));
        // (the whole drawn as one tube, its rings on the bone they belong to)
        var path = FrancoFarm.AntKit.Bend(pts, 160);
        const int n = 7; const float r = 34;
        var rings = new List<int[]>(); var u = X;
        m.Light = 0.75f;
        for (var i = 0; i < path.Length; i++)
        {
            var t = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
            if (i == 0) u = Vector3.Normalize(Z - t * Vector3.Dot(Z, t)); else u = Vector3.Normalize(u - t * Vector3.Dot(u, t));
            var v = Vector3.Cross(t, u);
            var bone = path[i].Y > 60 ? 0 : path[i].X > -700 ? 1 : path[i].X > -1150 ? 2 : 3;
            rings.Add(Enumerable.Range(0, n).Select(k => { var a = k * MathF.Tau / n; return m.P(bone, path[i] + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r); }).ToArray());
        }
        for (var i = 0; i + 1 < path.Length; i++) { var mid = (path[i] + path[i + 1]) / 2; for (var k = 0; k < n; k++) m.Out(new[] { rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k] }, i % 6 == 3 ? 4 * 16 + 3 : 3 * 16 + 2, mid); }
        m.Light = 1;
        foreach (var (a, b) in new[] { (path[1], path[0]), (path[^2], path[^1]) })
        {
            var d = Vector3.Normalize(b - a); var q = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? X : Y));
            TowerKit.Lathe(m, 0, b - d * 90, d, q, Vector3.Cross(d, q), new[] { (38f, 0f), (58f, 12f), (58f, 60f), (72f, 64f), (72f, 104f), (46f, 112f), (0f, 116f) }, 8, _ => Yellow);
        }
        return m.ToBody(header);
    }

    // ---- the drums by the bowser: four in a row, De La Fontaine's name on each; three and a ring in the dust, after the win
    private static Body Drums(byte[] header, int count)
    {
        var m = Mesh("the drums");
        for (var k = 0; k < 4; k++)
        {
            var c = V((k - 1.5f) * 440, 0, (k % 2) * 90);
            if (k >= count)
            {
                for (var i = 0; i < 12; i++) { var (s0, c0) = MathF.SinCos(i * MathF.Tau / 12); var (s1, c1) = MathF.SinCos((i + 1) * MathF.Tau / 12); TowerKit.Unlit(m, 0, 9 * 16 + 2, Y, c + V(c0 * 168, 9, s0 * 168), c + V(c1 * 168, 9, s1 * 168), c + V(c1 * 226, 9, s1 * 226), c + V(c0 * 226, 9, s0 * 226)); }
                continue;
            }
            TowerKit.Lathe(m, 0, c, Y, X, Z, new[] { (184f, 0f), (200f, 14f), (190f, 30f), (190f, 176f), (206f, 190f), (190f, 204f), (190f, 380f), (206f, 394f), (190f, 408f), (190f, 556f), (202f, 570f), (186f, 586f), (178f, 566f), (0f, 566f) }, 12, i => i is 1 or 3 or 4 or 6 or 7 or 9 or 10 ? DrumDark : Drum);
            TowerKit.Lathe(m, 0, c + V(90, 564, 50), Y, X, Z, new[] { (34f, 0f), (34f, 20f), (0f, 24f) }, 6, _ => Steel);
            // (a white label round its front, the name on two lines)
            for (var s = -2; s < 2; s++) { float a0 = s * 0.27f, a1 = (s + 1) * 0.27f; Vector3 P(float a, float y) => c + V(MathF.Sin(a) * 196, y, MathF.Cos(a) * 196); TowerKit.Face(m, 0, Paper, V(MathF.Sin((a0 + a1) / 2), 0, MathF.Cos((a0 + a1) / 2)), P(a0, 226), P(a1, 226), P(a1, 358), P(a0, 358)); }
            foreach (var (t, y) in new[] { ("DE LA", 344f), ("FONTAINE", 282f) }) { var px = MathF.Min(7.2f, 190f / FrancoFarm.AntKit.TextWidth(t, 1)); FrancoFarm.AntKit.Text(m, t, c + V(-FrancoFarm.AntKit.TextWidth(t, px) / 2, y, 204), X, -Y, px, Z, 12 * 16 + 3); }
        }
        return m.ToBody(header);
    }
}

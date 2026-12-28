using System.Numerics;
using LBAAssembler.Terrain.Beacon;
using LBAAssembler.Terrain.Palace;
using LbaBodyStudio;
using Dancers = LBAAssembler.Terrain.Ballroom.BallroomDancers;

namespace LBAAssembler.Terrain.Moon;

// The Emerald Moon's crew outside (the user, 2026-12-27: "the place feels very flat currently, we need to look at making it feel more
// alive. It has barely any NPCs"; 2026-12-28, of the plan: "Go with all of your suggestions for it"): the game's own Esmer in a spacesuit
// (entity 180's body, BODY.HQR 255), blue as he is or -- the pad crew -- in an orange suit, each with the thing he works with made onto him:
// a marshal's two light wands, a loader's crate, a barrow pushed in front, a broom, the X door's crank with its keeper at it. What is held
// goes on the hand's own bone; what is pushed, turned or held in both hands has bones of its own (Slide, a shift, and Tool, a turn, on the
// still bone 0) and the hands are put to it, key by key (ApronMoves). Every body here has the suit's 21 bones first, so the game's own
// stand and walks drive them all.
internal static class ApronSuit
{
    public const int SuitBody = 255;
    // the suit's bones: at -x his right, at +x his left (he faces +z)
    public const int Root = 1, Hips = 2, Torso = 3, Shell = 4, Neck = 5, Head = 6, UpperR = 7, ForeR = 8, HandR = 9, UpperL = 10, ForeL = 11, HandL = 12,
        ThighR = 13, ShinR = 14, FootR = 15, ToeR = 16, ThighL = 17, ShinL = 18, FootL = 19, ToeL = 20, SuitBones = 21;
    // the bones of a thing of its own: where it is (shifted), how it stands (turned), a part of it that turns on it (a wheel)
    public const int Slide = 21, Tool = 22, Wheel = 23;

    // the crew's bodies
    public const int Marshal = 1, Loader = 2, LoaderCrate = 3, FuelHand = 4, Barrow = 5, Driver = 6, LampLit = 7, LampPole = 8, Surveyor = 9, Mechanic = 10,
        Runner = 11, Keeper = 12, Sweeper = 13, PitCrew = 14, Electrician = 15;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a colour runs up its ramp by light x 9 steps: colour % 16 + light x 9 within 15. The island's palette, RESS.HQR 30: 1 browns, 3 greys,
    // 4 reds, 5 oranges, 6 ambers, 9 the ground's teals, 10 the cargo's, 12 the suit's blues, 13 the base's violets, 14 warm greys)
    internal static readonly Finish Steel = new(3 * 16 + 5, 0.9f), SteelDark = new(3 * 16 + 2, 0.7f), Black = new(3 * 16 + 1, 0.45f), White = new(3 * 16 + 7, 0.85f),
        Red = new(4 * 16 + 4, 0.75f), Orange = new(5 * 16 + 3, 0.64f), Yellow = new(6 * 16 + 4, 0.95f), Leather = new(1 * 16 + 4, 0.85f), LeatherDark = new(1 * 16 + 2, 0.7f),
        Teal = new(10 * 16 + 4, 0.95f), TealDark = new(10 * 16 + 2, 0.7f), Straw = new(6 * 16 + 5, 0.85f), Wood = new(1 * 16 + 6, 0.9f), Paper = new(2 * 16 + 9, 0.6f), Violet = new(13 * 16 + 3, 0.8f);
    // (unlit: a wand's light, a match's flame and its heart, a lamp out)
    internal const int WandLight = 241, WandHeart = 243, FlameOuter = 243, FlameHeart = 245;

    // The suit into a mesh, its points on its own bones; `orange`: its blues made the orange ramp. `extra`: the parents of bones added after its own.
    private static CarMesh Suit(byte[] source, string name, bool orange, params int[] extra)
    {
        var body = Body.Read(source, 2);
        var m = new CarMesh(name, body.Bones.Select(b => b.Parent).Concat(extra).ToArray()) { Limit = Body.RacingLimit };
        var world = body.World();
        for (var i = 0; i < world.Length; i++) { var light = body.LightScale is { } ls ? ls[i] : 1; m.Light = orange ? Math.Min(0.66f, light * 0.56f) : Math.Min(1.45f, light); m.P(BoneOf(body, i), world[i]); }
        m.Light = 1;
        for (var b = 1; b < body.Bones.Count; b++) m.Pivot(b, body.Bones[b].Pivot);
        foreach (var f in body.Faces)
        {
            var c = f.Colour & 0xFF;
            // (between the ramp's fourth step and its tenth: a brick red under that, and past it no orange but salmon)
            if (orange && c / 16 == 12) c = 5 * 16 + Math.Clamp(c % 16 + 1, 4, 6);
            m.Raw(f.Points, c, f.Material == 0 ? 0 : -1);
        }
        foreach (var l in body.Lines) m.Line(l.A, l.B, l.Colour & 0xFF);
        foreach (var s in body.Spheres) m.Sphere(s.Point, s.Radius, s.Colour & 0xFF);
        return m;
    }
    private static int BoneOf(Body body, int i) => body.Bones.FindIndex(b => i >= b.Start && i < b.Start + b.Count);

    // The skeleton of any of these bodies, for posing
    internal static Dancers.Skeleton Bones(Body body) => new(PalaceTorturers.Parts.Read(body.Write()));

    // ---- onto the suit: what a role wears, drawn as the suit stands (its arms hanging, its hands' middles at (+-315, 412, -10))
    private static readonly Vector3 PalmR = new(-315, 405, -10), PalmL = new(315, 405, -10);

    // a belt round the hips' top with a pouch each side
    private static void Belt(CarMesh m, Finish f, Finish pouch)
    {
        HalfRing(m, Hips, V(0, 655, -45), 215, 165, 46, f);
        foreach (var s in new[] { -1f, 1f }) TowerKit.BevelBox(m, Hips, V(s * 196, 610, 40), V(74, 120, 90), 16, pouch);
        TowerKit.BevelBox(m, Hips, V(0, 655, 128), V(70, 62, 22), 8, Yellow);
    }
    // a band round, an ellipse of `rx` by `rz`, `tall` high
    private static void HalfRing(CarMesh m, int bone, Vector3 c, float rx, float rz, float tall, Finish f, int n = 12)
    {
        m.Light = f.Light;
        var rows = new[] { (0.96f, -tall / 2), (1f, -tall / 4), (1f, tall / 4), (0.96f, tall / 2) }
            .Select(p => Enumerable.Range(0, n).Select(k => { var a = k * MathF.Tau / n; return m.P(bone, c + V(rx * p.Item1 * MathF.Cos(a), p.Item2, rz * p.Item1 * MathF.Sin(a))); }).ToArray()).ToArray();
        for (var r = 0; r + 1 < rows.Length; r++) m.Skin(rows[r], rows[r + 1], _ => f.Colour, c);
        m.Light = 1;
    }
    // a canvas bag at the left hip on a strap over the right shoulder
    private static void Satchel(CarMesh m, Finish f, Finish flap)
    {
        TowerKit.BevelBox(m, Hips, V(236, 560, -20), V(84, 210, 250), 22, f);
        TowerKit.BevelBox(m, Hips, V(252, 625, -20), V(84, 96, 262), 22, flap);
        TowerKit.Orb(m, Hips, V(298, 592, -20), 14, Yellow, 6, 3);
    }

    // ---- the things held
    // a marshal's light wand in a fist: its grip, a collar, the rod of light with its rounded end, along the forearm
    private static void Wand(CarMesh m, int hand, Vector3 palm)
    {
        TowerKit.Lathe(m, hand, palm + V(0, 80, 0), -Y, X, Z, new[] { (0f, 0f), (26f, 0f), (30f, 10f), (28f, 120f), (44f, 128f), (44f, 150f), (30f, 160f) }, 8, k => k >= 3 ? Yellow : Black);
        var at = palm - V(0, 80, 0);
        var rings = new[] { (30f, 0f), (36f, 30f), (36f, 330f), (24f, 366f), (0f, 380f) };
        for (var k = 0; k + 1 < rings.Length; k++)
            for (var j = 0; j < 8; j++)
            {
                Vector3 P(int row, int col) { var a = col * MathF.Tau / 8; return at + V(rings[row].Item1 * MathF.Cos(a), -rings[row].Item2, rings[row].Item1 * MathF.Sin(a)); }
                var mid = (P(k, j) + P(k + 1, j + 1)) / 2;
                var out_ = V(mid.X - at.X, 0, mid.Z - at.Z);
                var colour = j % 2 == 0 ? WandHeart : WandLight;
                if (rings[k + 1].Item1 == 0) TowerKit.Unlit(m, hand, colour, out_ - Y * 30, P(k, j), P(k, j + 1), P(k + 1, j));
                else TowerKit.Unlit(m, hand, colour, out_, P(k, j), P(k, j + 1), P(k + 1, j + 1), P(k + 1, j));
            }
    }

    // a crate of the station's cargo, its middle at `c`: teal as the boxes by the triangle door, each side a panel sunk in a bevelled frame,
    // a lid proud of it, a tyre's ring stencilled on the front and the back
    internal static void Crate(CarMesh m, int bone, Vector3 c, Vector3 size, bool stencil = true)
    {
        var h = size / 2;
        float lid = size.Y * 0.14f, foot = size.Y * 0.1f;
        TowerKit.BevelBox(m, bone, c + V(0, h.Y - lid / 2, 0), V(size.X + 18, lid, size.Z + 18), lid * 0.36f, Teal, bottom: true);
        TowerKit.BevelBox(m, bone, c - V(0, h.Y - foot / 2, 0), V(size.X + 14, foot, size.Z + 14), foot * 0.3f, TealDark, bottom: true);
        float y0 = c.Y - h.Y + foot, y1 = c.Y + h.Y - lid;
        foreach (var (n, u, half, deep) in new[] { (Z, X, h.X, h.Z), (-Z, -X, h.X, h.Z), (X, -Z, h.Z, h.X), (-X, Z, h.Z, h.X) })
        {
            var mid = V(c.X, (y0 + y1) / 2, c.Z) + n * deep;
            float hh = (y1 - y0) / 2, rail = MathF.Min(half, hh) * 0.24f, sunk = 14, ease = 12;
            Vector3 P(float a, float b, float d) => mid + u * a + Y * b - n * d;
            var outer = new[] { (-half, -hh), (half, -hh), (half, hh), (-half, hh) };
            var inner = new[] { (-half + rail, -hh + rail), (half - rail, -hh + rail), (half - rail, hh - rail), (-half + rail, hh - rail) };
            var floor = new[] { (-half + rail + ease, -hh + rail + ease), (half - rail - ease, -hh + rail + ease), (half - rail - ease, hh - rail - ease), (-half + rail + ease, hh - rail - ease) };
            var into = new[] { Y, -u, -Y, u };
            for (var k = 0; k < 4; k++)
            {
                var (a0, b0) = outer[k]; var (a1, b1) = outer[(k + 1) % 4]; var (c0, d0) = inner[k]; var (c1, d1) = inner[(k + 1) % 4];
                TowerKit.Face(m, bone, Teal, n, P(a0, b0, 0), P(a1, b1, 0), P(c1, d1, 0), P(c0, d0, 0));
                var (e0, f0) = floor[k]; var (e1, f1) = floor[(k + 1) % 4];
                TowerKit.Face(m, bone, Teal, n + into[k], P(c0, d0, 0), P(c1, d1, 0), P(e1, f1, sunk), P(e0, f0, sunk));
            }
            TowerKit.Face(m, bone, TealDark, n, floor.Select(p => P(p.Item1, p.Item2, sunk)).ToArray());
            if (stencil && MathF.Abs(n.Z) > 0.5f)
            {
                // (the ring: eight flat pieces a hair proud of the sunk panel)
                float r1 = (hh - rail) * 0.72f, r0 = r1 * 0.5f;
                for (var k = 0; k < 8; k++)
                {
                    var (s0, c0) = MathF.SinCos(k * MathF.Tau / 8); var (s1, c1) = MathF.SinCos((k + 1) * MathF.Tau / 8);
                    TowerKit.Face(m, bone, Paper, n, P(c0 * r0, s0 * r0, sunk - 6), P(c1 * r0, s1 * r0, sunk - 6), P(c1 * r1, s1 * r1, sunk - 6), P(c0 * r1, s0 * r1, sunk - 6));
                }
            }
        }
    }
    // the size of a crate a man carries, and where he holds it in front of him (its middle)
    internal static readonly Vector3 CrateSize = new(470, 380, 400), Carried = new(0, 880, 420);

    // the bones of a thing of its own given their pivots: Slide on the floor at the body's middle, Tool where the thing turns
    private static void ToolBones(CarMesh m, Vector3 pivot, bool wheel = false, Vector3 axle = default)
    {
        m.Pivot(Slide, m.P(0, Vector3.Zero));
        m.Pivot(Tool, m.P(Slide, pivot));
        if (wheel) m.Pivot(Wheel, m.P(Tool, axle));
    }

    // ---- the barrow: a steel tray on two shafts, its legs, a fat wheel in front on an axle of its own, two cases and a roll in it. As it is
    // pushed: its handles at (+-300, 700, 150), its tray before him, the wheel's axle at (0, 170, 1290)
    internal static readonly Vector3 HandleR = new(-285, 690, 190), HandleL = new(285, 690, 190), BarrowAxle = new(0, 175, 1330);
    internal static void BarrowOf(CarMesh m, int frame, int wheel, bool loaded)
    {
        // (the shafts: from the handles out to the axle, bent down past the tray; rubber grips)
        foreach (var s in new[] { -1f, 1f })
        {
            Vector3 grip = V(s * 285, 690, 190), bend = V(s * 200, 470, 640), fork = V(s * 95, 175, 1330);
            TowerKit.Rod(m, frame, grip, bend, 24, Steel, 6); TowerKit.Rod(m, frame, bend, fork, 24, Steel, 6);
            TowerKit.Rod(m, frame, grip - Vector3.Normalize(bend - grip) * 70, grip + Vector3.Normalize(bend - grip) * 90, 34, Black, 8);
            // (its leg, a hoop to the ground, a foot)
            TowerKit.Rod(m, frame, V(s * 215, 500, 580), V(s * 215, 30, 520), 20, Steel, 6);
            TowerKit.Rod(m, frame, V(s * 215, 22, 450), V(s * 215, 22, 600), 24, SteelDark, 6);
        }
        TowerKit.Rod(m, frame, V(-215, 200, 540), V(215, 200, 540), 16, SteelDark, 6);
        // the tray: a pan, narrower at the foot, open at the top, its rim rolled
        Vector3[] Loop(float hx, float z0, float z1, float y0, float y1) => new[] { V(-hx, y0, z0), V(hx, y0, z0), V(hx * 0.8f, y1, z1), V(-hx * 0.8f, y1, z1) };
        var floor = Loop(210, 560, 1010, 470, 400); var rim = Loop(320, 440, 1190, 740, 690);
        for (var k = 0; k < 4; k++)
        {
            Vector3 a = floor[k], b = floor[(k + 1) % 4], c = rim[(k + 1) % 4], d = rim[k];
            var out_ = Vector3.Normalize((a + b + c + d) / 4 - V(0, 620, 800)); out_.Y = -0.3f;
            TowerKit.Face(m, frame, Orange, out_, a, b, c, d);
            TowerKit.Face(m, frame, new Finish(5 * 16 + 2, 0.6f), -out_ + Y, a, b, c, d);
            TowerKit.Rod(m, frame, d, c, 22, Orange, 6);
        }
        TowerKit.Face(m, frame, Orange, -Y, floor); TowerKit.Face(m, frame, new Finish(5 * 16 + 2, 0.6f), Y, floor);
        // the wheel: a tyre, its hub and its rim
        TowerKit.Lathe(m, wheel, BarrowAxle - X * 62, X, Y, Z, new[] { (96f, 0f), (150f, 6f), (175f, 34f), (175f, 90f), (150f, 118f), (96f, 124f) }, 12, _ => Black);
        TowerKit.Lathe(m, wheel, BarrowAxle - X * 52, X, Y, Z, new[] { (0f, 0f), (40f, 0f), (98f, 16f), (98f, 88f), (40f, 104f), (0f, 104f) }, 12, k => k is 1 or 3 ? Yellow : SteelDark);
        // (two spokes' worth of holes, so its turning is seen: dark lozenges on the hub's faces)
        foreach (var s in new[] { -1f, 1f })
            for (var k = 0; k < 4; k++)
            {
                var (sn, cs) = MathF.SinCos(k * MathF.PI / 2 + 0.4f);
                Vector3 At(float r, float side) => BarrowAxle + V(s * (40 + (1 - r / 98f) * 14 + 6), cs * r - sn * side, sn * r + cs * side);
                TowerKit.Face(m, wheel, Black, X * s, At(46, 0), At(68, 16), At(90, 0), At(68, -16));
            }
        if (!loaded) return;
        // its load: a trunk, a case on it, a roll of something in a strap
        TowerKit.BevelBox(m, frame, V(-40, 640, 830), V(390, 300, 420), 30, Violet);
        foreach (var x in new[] { -150f, 70f }) Strap(m, frame, V(x, 640, 830), 44, 300, 420, 30, LeatherDark);
        TowerKit.BevelBox(m, frame, V(-20, 875, 800), V(330, 170, 300), 26, Red);
        TowerKit.Rod(m, frame, V(-80, 972, 800), V(40, 972, 800), 15, Black, 6);
        TowerKit.Rod(m, frame, V(-190, 860, 1050), V(200, 860, 1050), 86, Straw, 8);
        foreach (var x in new[] { -90f, 100f }) TowerKit.Lathe(m, frame, V(x - 18, 860, 1050), X, Y, Z, new[] { (90f, 0f), (93f, 6f), (93f, 30f), (90f, 36f) }, 8, _ => LeatherDark);
    }

    // a strap round a bevelled box (`tall` by `deep`, its edges chamfered `b`): over its front, its chamfers, its top and its back, a hair proud
    private static void Strap(CarMesh m, int bone, Vector3 c, float wide, float tall, float deep, float b, Finish f)
    {
        float h = tall / 2 + 5, d = deep / 2 + 5, w = wide / 2;
        var line = new[] { (-h, d), (h - b, d), (h, d - b), (h, b - d), (h - b, -d), (-h, -d) };
        for (var k = 0; k + 1 < line.Length; k++)
        {
            var ((y0, z0), (y1, z1)) = (line[k], line[k + 1]);
            TowerKit.Face(m, bone, f, V(0, z0 - z1, y1 - y0), c + V(-w, y0, z0), c + V(w, y0, z0), c + V(w, y1, z1), c + V(-w, y1, z1));
        }
    }

    // ---- a broom: its long handle, its head and its bristles; its grip the Tool bone's pivot, its handle along -y to its head
    internal const float BroomLong = 900;
    private static void Broom(CarMesh m)
    {
        TowerKit.Rod(m, Tool, V(0, 330, 0), V(0, -BroomLong + 130, 0), 20, Wood, 6);
        TowerKit.BevelBox(m, Tool, V(0, -BroomLong + 110, 0), V(430, 70, 90), 20, Red);
        // (the bristles: a skirt spreading to the ground)
        Vector3 t = V(0, -BroomLong + 78, 0), b = V(0, -BroomLong - 30, 0);
        foreach (var s in new[] { -1f, 1f })
        {
            for (var k = 0; k < 6; k++)
            {
                float x0 = -200 + k * 66.6f, x1 = x0 + 66.6f;
                TowerKit.Face(m, Tool, k % 2 == 0 ? Straw : new Finish(6 * 16 + 3, 0.8f), Z * s, t + V(x0, 0, s * 38), t + V(x1, 0, s * 38), b + V(x1 * 1.12f, 0, s * 62), b + V(x0 * 1.12f, 0, s * 62));
            }
            TowerKit.Face(m, Tool, Straw, X * s, t + V(s * 200, 0, -38), t + V(s * 200, 0, 38), b + V(s * 224, 0, 62), b + V(s * 224, 0, -62));
        }
    }

    // ---- the lamp man's pole, on a bone of its own (on the hand's it went the wrong way round as he bent): a long rod held near its foot, a
    // collar, and -- while the lamps are lit by hand -- a match at its end
    internal const float PoleLong = 520, MatchLong = 110;
    private static void Pole(CarMesh m, bool lit)
    {
        var end = V(0, PoleLong, 0);
        TowerKit.Rod(m, Tool, V(0, -230, 0), end, 17, Wood, 6);
        TowerKit.Lathe(m, Tool, end - V(0, 40, 0), Y, X, Z, new[] { (20f, 0f), (30f, 14f), (30f, 60f), (18f, 76f), (0f, 78f) }, 8, _ => Yellow);
        if (!lit) return;
        for (var j = 0; j < 6; j++)
        {
            Vector3 R(float r, float y, float c) { var a = c * MathF.Tau / 6; return end + V(r * MathF.Cos(a), y, r * MathF.Sin(a)); }
            var o = R(1, 0, j + 0.5f) - end;
            TowerKit.Unlit(m, Tool, FlameOuter, o, R(16, 38, j), R(16, 38, j + 1), R(40, 80, j + 1), R(40, 80, j));
            TowerKit.Unlit(m, Tool, FlameHeart, o, R(40, 80, j), R(40, 80, j + 1), R(0, 170, j));
        }
    }

    // ---- the X door's crank: a stand bolted to the ground at his left, a great spoked wheel facing him, its handle -- the wheel on a bone
    // of its own (Wheel) turning about the axle
    internal static readonly Vector3 CrankAxle = new(0, 860, 640);
    internal const float CrankRadius = 270;
    private static void Crank(CarMesh m)
    {
        // the stand: a cast foot, a tapering column, a gearbox at its head, the shaft; two bolts each side
        TowerKit.BevelBox(m, 0, V(0, 40, 780), V(560, 80, 420), 26, SteelDark);
        foreach (var x in new[] { -220f, 220f }) foreach (var z in new[] { 630f, 930f }) TowerKit.Lathe(m, 0, V(x, 78, z), Y, X, Z, new[] { (30f, 0f), (30f, 22f), (18f, 30f), (0f, 30f) }, 6, _ => Steel);
        TowerKit.Lathe(m, 0, V(0, 78, 800), Y, X, Z, new[] { (170f, 0f), (150f, 40f), (112f, 130f), (96f, 420f), (110f, 560f) }, 10, _ => Violet);
        TowerKit.BevelBox(m, 0, V(0, 860, 830), V(330, 330, 250), 44, Violet);
        foreach (var x in new[] { -100f, 100f }) foreach (var y in new[] { 760f, 960f }) TowerKit.Orb(m, 0, V(x, y, 706), 20, Steel, 6, 3);
        TowerKit.Rod(m, 0, CrankAxle + Z * 90, CrankAxle - Z * 6, 44, Steel, 8);
        // (a cable from its back into the ground: to the door)
        TowerKit.Rod(m, 0, V(0, 840, 950), V(0, 700, 1090), 38, Black, 6); TowerKit.Rod(m, 0, V(0, 700, 1090), V(0, 20, 1130), 38, Black, 6);
        // the wheel: a round rim, four spokes, a boss, and its handle standing out of the rim towards him
        const int n = 16; const float R = CrankRadius, r = 24;
        m.Light = Red.Light;
        var rim = Enumerable.Range(0, n).Select(k =>
        {
            var a = k * MathF.Tau / n; var d = V(MathF.Cos(a), MathF.Sin(a), 0);
            return Enumerable.Range(0, 6).Select(j => { var b = j * MathF.Tau / 6; return m.P(Wheel, CrankAxle + d * (R + r * MathF.Cos(b)) + Z * (r * MathF.Sin(b))); }).ToArray();
        }).ToArray();
        for (var k = 0; k < n; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / n; var mid = CrankAxle + V(MathF.Cos(a), MathF.Sin(a), 0) * R;
            m.Skin(rim[k], rim[(k + 1) % n], _ => Red.Colour, mid);
        }
        m.Light = 1;
        for (var k = 0; k < 4; k++) { var (sn, cs) = MathF.SinCos(k * MathF.PI / 2 + MathF.PI / 4); TowerKit.Rod(m, Wheel, CrankAxle + V(cs, sn, 0) * 40, CrankAxle + V(cs, sn, 0) * (R - 6), 18, Steel, 6); }
        TowerKit.Lathe(m, Wheel, CrankAxle + Z * 20, -Z, X, Y, new[] { (66f, 0f), (66f, 40f), (44f, 60f), (0f, 64f) }, 10, _ => Yellow);
        TowerKit.Rod(m, Wheel, CrankAxle + V(0, R, 0), CrankAxle + V(0, R, -190), 20, Steel, 6);
        TowerKit.Rod(m, Wheel, CrankAxle + V(0, R, -50), CrankAxle + V(0, R, -186), 34, Black, 8);
    }
    // where the wheel's handle is, turned `deg` (the hand's place on it)
    internal static Vector3 CrankHandle(float deg) { var (s, c) = MathF.SinCos(deg * MathF.PI / 180); return CrankAxle + new Vector3(-s * CrankRadius, c * CrankRadius, -118); }

    // ---- the crew
    internal static Body Build(byte[] suit, byte[] header, int who)
    {
        CarMesh m;
        switch (who)
        {
            case Marshal:
                m = Suit(suit, "the apron marshal", true);
                Belt(m, Black, Yellow); Wand(m, HandR, PalmR); Wand(m, HandL, PalmL);
                break;
            case Loader: case LoaderCrate:
                m = Suit(suit, "a loader", false, 0, Slide);
                Belt(m, LeatherDark, Leather);
                ToolBones(m, Carried);
                if (who == LoaderCrate) Crate(m, Tool, Carried, CrateSize); else m.P(Tool, Carried);
                break;
            case FuelHand:
                m = Suit(suit, "the fuel hand", true);
                Belt(m, LeatherDark, Red); Spanner(m, HandR, PalmR, 210);
                break;
            case Barrow: case Driver:
                m = Suit(suit, "the baggage driver", false, 0, Slide, Tool);
                Belt(m, Yellow, LeatherDark);
                ToolBones(m, V(0, 175, 1330), true, BarrowAxle);
                if (who == Barrow) BarrowOf(m, Tool, Wheel, true); else { m.P(Tool, V(0, 175, 1330)); m.P(Wheel, BarrowAxle); }
                break;
            case LampLit: case LampPole:
                m = Suit(suit, "the lamp man", true, 0, Slide);
                ToolBones(m, Vector3.Zero);
                Belt(m, LeatherDark, Yellow); Pole(m, who == LampLit);
                break;
            case Surveyor:
                m = Suit(suit, "the surveyor", false);
                Satchel(m, Red, new Finish(4 * 16 + 2, 0.7f));
                // (his notebook in his left hand, open towards him; a pencil in his right)
                TowerKit.BevelBox(m, HandL, PalmL + V(-20, -60, 60), V(30, 190, 240), 8, LeatherDark, bottom: true);
                TowerKit.BevelBox(m, HandL, PalmL + V(-40, -60, 60), V(18, 170, 216), 5, Paper, bottom: true);
                TowerKit.Rod(m, HandR, PalmR + V(0, 40, 0), PalmR - V(0, 130, 0), 14, Yellow, 6);
                break;
            case Mechanic:
                m = Suit(suit, "the rover mechanic", true);
                Belt(m, LeatherDark, Leather); Spanner(m, HandR, PalmR, 260);
                break;
            case Runner:
                m = Suit(suit, "the runner", false);
                Satchel(m, Yellow, new Finish(6 * 16 + 2, 0.8f));
                // (a chit in his right hand: a slip of paper, bent a little)
                TowerKit.Face(m, HandR, Paper, X, PalmR + V(-6, 10, 30), PalmR + V(-6, -120, 40), PalmR + V(6, -120, 170), PalmR + V(6, 10, 170));
                TowerKit.Face(m, HandR, Paper, -X, PalmR + V(-6, 10, 30), PalmR + V(-6, -120, 40), PalmR + V(6, -120, 170), PalmR + V(6, 10, 170));
                break;
            case Keeper:
                m = Suit(suit, "the X door's keeper", false, 0, Slide, 0);
                Belt(m, LeatherDark, Leather);
                m.Pivot(Slide, m.P(0, Vector3.Zero)); m.Pivot(Tool, m.P(Slide, Vector3.Zero)); m.P(Tool, Vector3.Zero);
                m.Pivot(Wheel, m.P(0, CrankAxle));
                Crank(m);
                break;
            case Sweeper:
                m = Suit(suit, "the sweeper", false, 0, Slide);
                Belt(m, LeatherDark, Leather);
                ToolBones(m, Vector3.Zero); Broom(m);
                break;
            case PitCrew:
                m = Suit(suit, "HAL's pit mechanic", true);
                Belt(m, LeatherDark, Steel);
                // (a rag in his right hand: a fold of cloth hanging out of the fist)
                Rag(m, HandR, PalmR);
                break;
            case Electrician:
                m = Suit(suit, "the lights' electrician", false);
                Belt(m, LeatherDark, Yellow);
                Coil(m);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(who));
        }
        return m.ToBody(header);
    }

    // a spanner in a fist, along the forearm: its bar, its open jaw
    private static void Spanner(CarMesh m, int hand, Vector3 palm, float length)
    {
        TowerKit.BevelBox(m, hand, palm + V(0, 60 - length / 2, 0), V(26, length, 44), 8, Steel, bottom: true);
        var jaw = palm + V(0, 60 - length - 34, 0);
        TowerKit.BevelBox(m, hand, jaw + V(0, 14, 0), V(32, 40, 120), 8, Steel, bottom: true);
        foreach (var s in new[] { -1f, 1f }) TowerKit.BevelBox(m, hand, jaw + V(0, -28, s * 44), V(32, 56, 34), 8, Steel, bottom: true);
    }
    // a rag hanging out of a fist
    private static void Rag(CarMesh m, int hand, Vector3 palm)
    {
        var f = new Finish(2 * 16 + 6, 0.8f);
        m.Light = f.Light;
        var rows = new[] { (0f, 46f, 0f), (-70f, 92f, 22f), (-150f, 112f, -14f), (-215f, 96f, 26f) }
            .Select(r => Enumerable.Range(0, 4).Select(k => m.P(hand, palm + V(((k & 1) == 0 ? 14 : -14) + r.Item3 * 0.5f, r.Item1 - (k is 1 or 2 ? 18 : 0), (k - 1.5f) * r.Item2 * 0.72f))).ToArray()).ToArray();
        for (var r = 0; r + 1 < rows.Length; r++)
            for (var k = 0; k < 3; k++)
            {
                var q = new[] { rows[r][k], rows[r][k + 1], rows[r + 1][k + 1], rows[r + 1][k] };
                m.Both(q, f.Colour);
            }
        m.Light = 1;
    }
    // a coil of cable worn over the left shoulder and under the right arm
    private static void Coil(CarMesh m)
    {
        var f = new Finish(4 * 16 + 3, 0.8f);
        const int n = 16;
        for (var turn = 0; turn < 2; turn++)
        {
            m.Light = f.Light;
            var ring = Enumerable.Range(0, n).Select(k =>
            {
                var a = k * MathF.Tau / n; var (s, c) = MathF.SinCos(a);
                // (a slanting loop round the shell: high at the left shoulder, low at the right side)
                var at = V(300 * c + 20, 985 + 270 * c + turn * 46, -78 + 292 * s);
                var out_ = Vector3.Normalize(V(c * 0.75f, -c * 0.5f, s));
                var up = Vector3.Normalize(Vector3.Cross(out_, V(-s, -s * 0.9f, c)));
                return Enumerable.Range(0, 5).Select(j => { var b = j * MathF.Tau / 5; return m.P(Torso, at + (out_ * MathF.Cos(b) + up * MathF.Sin(b)) * 26); }).ToArray();
            }).ToArray();
            for (var k = 0; k < n; k++)
            {
                var mid = ring[k].Concat(ring[(k + 1) % n]).Select(m.At).Aggregate(Vector3.Zero, (a, b) => a + b) / 10;
                m.Skin(ring[k], ring[(k + 1) % n], _ => f.Colour, mid);
            }
            m.Light = 1;
        }
    }
}

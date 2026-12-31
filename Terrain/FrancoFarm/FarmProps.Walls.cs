using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's walls' bodies (1-39): the door to the tunnels in the north wall's gap, the lamp posts that light the cavern, the signpost at the
// aisle's head. Each stands on the floor at its origin, its front towards +z; the door's back on z 0 (the rock wall's face).
//   - FarmDoor: a timber barn doorway -- two bevelled posts, a lintel and knee braces, a board over the lintel painted with the farm's three
//     signs (the ant, the egg, the leaf), a lantern on a bracket each side, glowing; DoorLeaves, at the same spot: its two plank leaves
//     swung open flat against the rock either side (boards, a Z of ledges and brace, iron strap hinges, a ring);
//   - LampPost: a pole of dark timber on an iron shoe, a crossarm and its brace, an enamelled shade hung from the arm's end on a chain,
//     its bulb glowing, its cable down the pole;
//   - Signpost: a post at the aisle's head, three arrow boards on it -- west to the hens (the egg), east to the parlour (the ant) and the
//     grow room (the leaf) -- their signs painted on their fronts.
internal static partial class FarmProps
{
    public const int FarmDoor = 1, LampPost = 2, Signpost = 3, DoorLeaves = 4;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> WallBodies => new (int, string, Func<byte[], Body>)[]
    {
        (FarmDoor, "the farm's doorway to the tunnels", BuildDoor),
        (LampPost, "a lamp post of the farm's", BuildLampPost),
        (Signpost, "the farm's signpost", BuildSignpost),
        (DoorLeaves, "the farm's doorway's leaves", BuildDoorLeaves),
        (StairsDownToOwls, "the farm's stairwell's board, down to the owls", h => BuildWellBoard(h, StairSign.Owl)),
        (StairsUpToGrow, "the farm's stairway up to the grow floor", h => BuildStairway(h, StairSign.Leaf)),
        (StairsDownToAnts, "the farm's stairwell's board, down to the ants", h => BuildWellBoard(h, StairSign.Ant)),
        (StairsUpToOwls, "the farm's stairway up to the owls", h => BuildStairway(h, StairSign.Owl)),
        (WellSteps, "the farm's stairwell's steps", BuildWellSteps),
        (StairPassageUp, "the farm's stairway up's steps", BuildStairPassage),
        (WellRailSide, "the farm's stairwell's rail along a side", h => BuildWellRail(h, true)),
        (WellRailEnd, "the farm's stairwell's rail across its end", h => BuildWellRail(h, false)),
    };
    private static short[]? WallBox(int generic) => generic switch
    {
        // (the doorways: a box nobody touches, on the floor behind the wall's face, past the doorway's zone -- so it sorts behind anyone in
        // the room: drawn into the background as these are, a box over the frame's top sorted them in front of Twinsen arriving at the
        // doorway, and the full redraw's copy of the backdrop into the background took his legs with it, left standing at the jamb)
        FarmDoor or DoorLeaves or StairsDownToOwls or StairsUpToGrow or StairsDownToAnts or StairsUpToOwls or StairPassageUp => new short[] { -1, 0, -700, 1, 40, -600 },
        // (the stairwell's steps the same, from their own origin, the pit's head, two cells out from the wall: at the others' 700 behind it
        // the box stood on the landing before the steps, and stopped Twinsen coming to them from the west -- the user, 2026-12-31)
        WellSteps => new short[] { -1, 0, FarmRoom.NorthFace - FarmRoom.WellHeadZ - 700, 1, 40, FarmRoom.NorthFace - FarmRoom.WellHeadZ - 600 },
        // (a stairwell's rails: a thin box along the pit's edge, the rail's height -- it stops him at the edge, and sorts him behind it or
        // in front)
        WellRailSide => new short[] { -WellRailHalf, 0, 0, WellRailHalf, WellRailTop, FarmRoom.WellLength + WellRailHalf },
        WellRailEnd => new short[] { 0, 0, -WellRailHalf, FarmRoom.WellWidth, WellRailTop, WellRailHalf },
        LampPost => new short[] { -90, 0, -90, 90, 2900, 90 },
        Signpost => new short[] { -90, 0, -90, 90, 2300, 90 },
        _ => null,
    };

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // (the finishes: weathered timber (ramp 1, a mid brown, takes the light), dark timber, painted board, iron, brass; the glows unlit)
    private static readonly Finish Timber = new(1 * 16 + 5, 0.7f), TimberDark = new(1 * 16 + 3, 0.6f), Plank = new(1 * 16 + 6, 0.7f),
        Board = new(2 * 16 + 4, 0.6f), Iron = new(3 * 16 + 3, 0.7f), IronDark = new(3 * 16 + 1, 0.5f), BrassF = new(6 * 16 + 7, 0.9f),
        Enamel = new(9 * 16 + 4, 0.8f);
    private const int Glow = 15 * 16 + 3, GlowCore = 15 * 16 + 11, Groove = 1 * 16 + 1;

    // ---- the doorway: its gap is 1024 across (x -512..512) in the rock, the posts just outside it
    private const float DoorHalf = 512, PostW = 200, PostD = 240, PostTop = 2200, LintelTop = 2440, LeafW = 500, LeafTop = 1950;

    private static Body BuildDoor(byte[] header) => DoorMesh(false).ToBody(header);
    // (field: the barley field's, barley on its board for the farm's three signs -- FarmProps.Field.cs turns it to stand in a west wall)
    private static CarMesh DoorMesh(bool field)
    {
        var m = new CarMesh("the farm's doorway", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // the posts and the lintel, bevelled; knee braces from each post up to the lintel
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3(s * (DoorHalf + PostW / 2), PostTop / 2, PostD / 2), new Vector3(PostW, PostTop, PostD), 24, Timber);
            HotelKit.Rod(m, new Vector3(s * (DoorHalf - 10), PostTop - 520, PostD / 2), new Vector3(s * (DoorHalf - 330), PostTop + 10, PostD / 2), 55, TimberDark, 4);
            // (the post's iron shoe and a strap round its top)
            HotelKit.HardBox(m, new Vector3(s * (DoorHalf + PostW / 2), 60, PostD / 2), new Vector3(PostW + 24, 120, PostD + 24), IronDark);
            HotelKit.HardBox(m, new Vector3(s * (DoorHalf + PostW / 2), PostTop - 160, PostD / 2), new Vector3(PostW + 16, 60, PostD + 16), Iron);
        }
        HotelKit.BevelBox(m, new Vector3(0, (PostTop + LintelTop) / 2, PostD / 2), new Vector3(2 * (DoorHalf + PostW) + 200, LintelTop - PostTop, PostD + 20), 28, Timber);
        // (the lintel's bolts, two at each post)
        foreach (var s in new[] { -1f, 1f })
            foreach (var dy in new[] { 70f, 170f })
                Bolt(m, new Vector3(s * (DoorHalf + PostW / 2), PostTop + dy, PostD + 10), Z, 26, Iron);

        // the board over the lintel: the ant, the egg, the leaf painted on it
        const float boardY0 = LintelTop + 30, boardY1 = LintelTop + 420, boardZ = 60;
        HotelKit.BevelBox(m, new Vector3(0, (boardY0 + boardY1) / 2, boardZ), new Vector3(1320, boardY1 - boardY0, 70), 16, Board);
        HotelKit.HardBox(m, new Vector3(0, boardY0 + 10, boardZ), new Vector3(1360, 26, 90), TimberDark);
        HotelKit.HardBox(m, new Vector3(0, boardY1 - 10, boardZ), new Vector3(1360, 26, 90), TimberDark);
        var face = boardZ + 36;
        if (field)
            foreach (var sx in new[] { -400f, 0f, 400f }) BarleySign(m, new Vector2(sx, (boardY0 + boardY1) / 2 + 10), 0.52f, face);
        else
        {
            AntSign(m, new Vector2(-410, (boardY0 + boardY1) / 2), 1.0f, face);
            EggSign(m, new Vector2(0, (boardY0 + boardY1) / 2), 1.0f, face);
            LeafSign(m, new Vector2(410, (boardY0 + boardY1) / 2), 1.0f, face);
        }

        // a lantern each side on an iron bracket
        foreach (var s in new[] { -1f, 1f })
            Lantern(m, new Vector3(s * (DoorHalf + PostW + 120), 1750, PostD + 40), s);
        return m;
    }

    // the doorway's leaves (a body of their own: the doorway's points are many), at the same spot as it
    private static Body BuildDoorLeaves(byte[] header) => DoorLeavesMesh().ToBody(header);
    private static CarMesh DoorLeavesMesh()
    {
        var m = new CarMesh("the farm's doorway's leaves", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // the leaves, swung open flat against the rock either side: boards with grooves, two ledges and a brace, strap hinges, a ring
        foreach (var s in new[] { -1f, 1f })
        {
            float x0 = s * (DoorHalf + PostW + 20), x1 = s * (DoorHalf + PostW + 20 + LeafW), lo = Math.Min(x0, x1), hi = Math.Max(x0, x1);
            const float z0 = 20, z1 = 80;
            HotelKit.HardBox(m, new Vector3((lo + hi) / 2, LeafTop / 2 + 40, (z0 + z1) / 2), new Vector3(hi - lo, LeafTop, z1 - z0), Plank);
            for (var k = 1; k < 5; k++)
            {
                var gx = lo + (hi - lo) * k / 5;
                HotelKit.Unlit(m, Groove, Z, new Vector3(gx - 4, 60, z1 + 1), new Vector3(gx + 4, 60, z1 + 1), new Vector3(gx + 4, LeafTop + 20, z1 + 1), new Vector3(gx - 4, LeafTop + 20, z1 + 1));
            }
            foreach (var y in new[] { 380f, LeafTop - 300 })
                HotelKit.BevelBox(m, new Vector3((lo + hi) / 2, y, z1 + 25), new Vector3(hi - lo - 40, 130, 50), 12, Timber);
            // (the brace, down from the hinge side's top ledge to the far side's bottom one)
            HotelKit.Rod(m, new Vector3(x0 + s * 50, LeafTop - 340, z1 + 25), new Vector3(x1 - s * 50, 420, z1 + 25), 42, Timber, 4);
            // (the strap hinges, on the post side, and the ring on the far side)
            foreach (var y in new[] { 380f, LeafTop - 300 })
            {
                var near = x0 + s * 10;
                HotelKit.HardBox(m, new Vector3(near + s * 150, y, z1 + 56), new Vector3(300, 46, 12), IronDark);
                HotelKit.Turned(m, new Vector3(near + s * 300, y - 20, z1 + 56), new[] { (0f, 0f), (26f, 0f), (26f, 40f), (0f, 40f) }, 6, IronDark);
            }
            HotelKit.Lathe(m, new Vector3(x1 - s * 90, 1050, z1 + 54), Z, X, Y, new[] { (70f, 0f), (70f, 14f), (54f, 18f), (54f, 0f) }, 8, _ => Iron);
        }

        return m;
    }

    // A lantern hung from a bracket out from a post (side s: which way the bracket comes from): a brass cap and base, a glass of four
    // panes glowing round its flame
    private static void Lantern(CarMesh m, Vector3 at, float s)
    {
        HotelKit.Rod(m, at + new Vector3(-s * 120, 260, -120), at + new Vector3(0, 260, 0), 16, IronDark, 4);
        HotelKit.Rod(m, at + new Vector3(-s * 120, 120, -120), at + new Vector3(-s * 20, 255, -10), 12, IronDark, 4);
        HotelKit.Turned(m, at + new Vector3(0, 175, 0), new[] { (0f, 0f), (70f, 0f), (40f, 50f), (12f, 70f), (12f, 85f), (0f, 85f) }, 8, BrassF);
        HotelKit.Turned(m, at + new Vector3(0, -40, 0), new[] { (0f, 0f), (50f, 0f), (66f, 30f), (66f, 40f), (0f, 40f) }, 8, BrassF);
        // (the glass: four panes, each glowing, the flame's core brighter in the middle)
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.PI / 2 + MathF.PI / 4;
            var b = a + MathF.PI / 2;
            Vector3 P(float ang, float y) => at + new Vector3(MathF.Cos(ang) * 62, y, MathF.Sin(ang) * 62);
            var n = Vector3.Normalize(new Vector3(MathF.Cos(a + MathF.PI / 4), 0, MathF.Sin(a + MathF.PI / 4)));
            HotelKit.Unlit(m, Glow, n, P(a, 0), P(b, 0), P(b, 175), P(a, 175));
        }
        HotelKit.Turned(m, at + new Vector3(0, 30, 0), new[] { (0f, 0f), (22f, 20f), (16f, 80f), (0f, 110f) }, 6, new Finish(GlowCore, 0));
    }

    // ---- painted signs, flat on a plane z = `z` facing +z (unlit: paint)
    private const int SignInk = 1 * 16 + 1, SignAnt = 5 * 16 + 4, SignEgg = 6 * 16 + 11, SignEggShade = 6 * 16 + 7, SignKey = 4 * 16 + 9, SignLeaf = 8 * 16 + 9, SignVein = 8 * 16 + 4;

    // an ellipse as a fan of triangles
    private static void Ellipse(CarMesh m, int colour, Vector2 c, float rx, float ry, float z, int n = 12, float tilt = 0)
    {
        Vector3 P(int k)
        {
            var a = k * MathF.Tau / n;
            var (x, y) = (MathF.Cos(a) * rx, MathF.Sin(a) * ry);
            return new Vector3(c.X + x * MathF.Cos(tilt) - y * MathF.Sin(tilt), c.Y + x * MathF.Sin(tilt) + y * MathF.Cos(tilt), z);
        }
        // (its points shared round the fan: a sign's ellipses are many)
        var mid = m.P(0, new Vector3(c.X, c.Y, z));
        var ring = Enumerable.Range(0, n).Select(k => m.P(0, P(k))).ToArray();
        for (var k = 0; k < n; k++) m.In(new[] { mid, ring[k], ring[(k + 1) % n] }, colour, new Vector3(c.X, c.Y, z) + Z * 1000, unlit: true);
    }
    // a stroke from a to b, `w` wide
    private static void Stroke(CarMesh m, int colour, Vector2 a, Vector2 b, float w, float z)
    {
        var d = Vector2.Normalize(b - a);
        var n = new Vector2(-d.Y, d.X) * (w / 2);
        HotelKit.Unlit(m, colour, Z, new Vector3(a - n, z), new Vector3(b - n, z), new Vector3(b + n, z), new Vector3(a + n, z));
    }
    // the ant: head, thorax and abdomen in a row, six legs, two antennae
    private static void AntSign(CarMesh m, Vector2 c, float k, float z)
    {
        Ellipse(m, SignAnt, c + new Vector2(-95, 10) * k, 50 * k, 40 * k, z);
        Ellipse(m, SignAnt, c + new Vector2(-10, 0) * k, 45 * k, 32 * k, z);
        Ellipse(m, SignAnt, c + new Vector2(100, -10) * k, 75 * k, 58 * k, z);
        foreach (var lx in new[] { -40f, -10f, 20f })
        {
            Stroke(m, SignInk, c + new Vector2(lx, -10) * k, c + new Vector2(lx - 30, -95) * k, 12 * k, z + 1);
            Stroke(m, SignInk, c + new Vector2(lx, 10) * k, c + new Vector2(lx + 25, 95) * k, 12 * k, z + 1);
        }
        Stroke(m, SignInk, c + new Vector2(-120, 40) * k, c + new Vector2(-150, 120) * k, 10 * k, z + 1);
        Stroke(m, SignInk, c + new Vector2(-105, 45) * k, c + new Vector2(-90, 125) * k, 10 * k, z + 1);
        Ellipse(m, SignInk, c + new Vector2(-110, 18) * k, 10 * k, 10 * k, z + 1, 6);
    }
    // the egg -- a clockwork one, as the farm's hens lay: brass, narrower at its top, a riveted seam round its middle, the hens' red
    // wind-up key out of its side
    private static void EggSign(CarMesh m, Vector2 c, float k, float z)
    {
        EggShape(m, SignInk, c + new Vector2(-14, -8) * k, 86 * k, 120 * k, z);
        EggShape(m, SignEgg, c + new Vector2(-14, -8) * k, 74 * k, 108 * k, z + 1);
        EggShape(m, SignEggShade, c + new Vector2(10, -24) * k, 36 * k, 70 * k, z + 2);
        Stroke(m, SignInk, c + new Vector2(-86, -20) * k, c + new Vector2(58, -20) * k, 8 * k, z + 3);
        foreach (var rx in new[] { -60f, -30f, 0f, 30f })
            Ellipse(m, SignInk, c + new Vector2(rx, -36) * k, 7 * k, 7 * k, z + 3, 5);
        // (the key: its shaft out of the egg's right side, two wings)
        Stroke(m, SignInk, c + new Vector2(56, -2) * k, c + new Vector2(108, -2) * k, 10 * k, z + 3);
        Ellipse(m, SignKey, c + new Vector2(118, 26) * k, 18 * k, 30 * k, z + 4, 8);
        Ellipse(m, SignKey, c + new Vector2(118, -30) * k, 18 * k, 30 * k, z + 4, 8);
    }
    // an egg's outline as a fan: its top narrower than its bottom
    private static void EggShape(CarMesh m, int colour, Vector2 c, float rx, float ry, float z, int n = 16)
    {
        var mid = m.P(0, new Vector3(c.X, c.Y, z));
        var ring = Enumerable.Range(0, n).Select(j =>
        {
            var a = j * MathF.Tau / n;
            return m.P(0, new Vector3(c.X + MathF.Cos(a) * rx * (1 - 0.2f * MathF.Sin(a)), c.Y + MathF.Sin(a) * ry, z));
        }).ToArray();
        for (var j = 0; j < n; j++) m.In(new[] { mid, ring[j], ring[(j + 1) % n] }, colour, new Vector3(c.X, c.Y, z) + Z * 1000, unlit: true);
    }
    // the leaf: a pointed oval on a slant, its stem and veins
    private static void LeafSign(CarMesh m, Vector2 c, float k, float z)
    {
        Ellipse(m, SignLeaf, c, 120 * k, 60 * k, z, 14, 0.7f);
        Stroke(m, SignVein, c + new Vector2(-95, -85) * k, c + new Vector2(70, 60) * k, 10 * k, z + 1);
        foreach (var t in new[] { -0.3f, 0f, 0.3f })
        {
            var p = c + new Vector2(t * 120, t * 105) * k;
            Stroke(m, SignVein, p, p + new Vector2(-55, 25) * k, 7 * k, z + 1);
            Stroke(m, SignVein, p, p + new Vector2(30, -50) * k, 7 * k, z + 1);
        }
    }

    // ---- a lamp post: the pole, its arm out towards +z, the shade hung from the arm's end
    private const float PoleTop = 2800, ArmOut = 650;
    private static Body BuildLampPost(byte[] header)
    {
        var m = new CarMesh("a lamp post of the farm's", new[] { -1 });
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 0f), (110f, 0f), (110f, 160f), (70f, 220f), (0f, 220f) }, 8, IronDark);
        HotelKit.Rod(m, new Vector3(0, 150, 0), new Vector3(0, PoleTop, 0), 62, TimberDark, 8);
        HotelKit.Turned(m, new Vector3(0, PoleTop - 10, 0), new[] { (0f, 0f), (80f, 0f), (80f, 40f), (40f, 80f), (0f, 80f) }, 8, Iron);
        // the arm and its brace
        HotelKit.Rod(m, new Vector3(0, PoleTop - 120, 0), new Vector3(0, PoleTop - 120, ArmOut), 38, TimberDark, 4);
        HotelKit.Rod(m, new Vector3(0, PoleTop - 520, 40), new Vector3(0, PoleTop - 150, ArmOut * 0.55f), 24, IronDark, 4);
        // the chain (links as little rods, alternate ways) and the shade
        var top = new Vector3(0, PoleTop - 140, ArmOut - 40);
        for (var k = 0; k < 4; k++)
        {
            var a = top - Y * (k * 70);
            HotelKit.Rod(m, a, a - Y * 70, 9, IronDark, 4);
        }
        var shadeTop = top - Y * 280;
        HotelKit.Turned(m, shadeTop - Y * 170, new[] { (0f, 0f), (250f, 0f), (250f, 12f), (150f, 90f), (60f, 150f), (40f, 170f), (0f, 170f) }, 10, Enamel);
        // (the bulb hangs a little below the shade's rim, glowing: seen from the camera's height under the rim)
        HotelKit.Turned(m, shadeTop - Y * 250, new[] { (0f, 0f), (60f, 25f), (80f, 70f), (55f, 110f), (0f, 130f) }, 8, new Finish(GlowCore, 0));
        // (the shade's rim lit from inside: a glowing band round its lip)
        for (var k = 0; k < 10; k++)
        {
            float a0 = k * MathF.Tau / 10, a1 = (k + 1) * MathF.Tau / 10;
            Vector3 R(float a, float r, float y) => shadeTop - Y * 170 + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
            var n = new Vector3(MathF.Cos((a0 + a1) / 2), -0.3f, MathF.Sin((a0 + a1) / 2));
            HotelKit.Unlit(m, Glow, n, R(a0, 252, -2), R(a1, 252, -2), R(a1, 252, 14), R(a0, 252, 14));
        }
        // the cable down the pole
        HotelKit.Rod(m, new Vector3(70, 300, 0), new Vector3(70, PoleTop - 130, 0), 10, IronDark, 4);
        return m.ToBody(header);
    }

    // ---- the signpost: a post, three arrow boards along x (their fronts facing +z, the camera's way)
    private static Body BuildSignpost(byte[] header)
    {
        var m = new CarMesh("the farm's signpost", new[] { -1 }) { Limit = FarmProps.BodyMax };
        HotelKit.BevelBox(m, new Vector3(0, 1150, 0), new Vector3(140, 2300, 140), 18, Timber);
        HotelKit.Turned(m, new Vector3(0, 2300, 0), new[] { (0f, 0f), (100f, 0f), (0f, 90f) }, 4, TimberDark, 0.5f);
        HotelKit.HardBox(m, new Vector3(0, 70, 0), new Vector3(190, 140, 190), IronDark);
        // (west: the egg-laying house; east: the parlour, and over it the grow room further on)
        Arrow(m, -1, 1950, 0, (mm, c, z) => EggSign(mm, c, 0.55f, z));
        Arrow(m, 1, 1950, 0, (mm, c, z) => AntSign(mm, c, 0.55f, z));
        Arrow(m, 1, 1500, 0, (mm, c, z) => LeafSign(mm, c, 0.55f, z));
        return m.ToBody(header);
    }

    // an arrow board out from the post towards `s` (-1 west, +1 east), its middle at height y, its sign painted on its front
    private static void Arrow(CarMesh m, float s, float y, float z, Action<CarMesh, Vector2, float> sign)
    {
        const float len = 820, h = 300, depth = 50, tip = 170;
        float x0 = s * 60, x1 = s * (60 + len - tip);
        var lo = Math.Min(x0, x1); var hi = Math.Max(x0, x1);
        HotelKit.BevelBox(m, new Vector3((lo + hi) / 2, y, z + 80), new Vector3(hi - lo, h, depth), 10, Board);
        // (its point: the front, the back, the two slanted edges)
        var end = s * (60 + len);
        Vector3 V(float x, float yy, float zz) => new(x, yy, zz);
        float zf = z + 80 + depth / 2, zb = z + 80 - depth / 2;
        HotelKit.Face(m, Board, Z, V(x1, y - h / 2, zf), V(end, y, zf), V(x1, y + h / 2, zf));
        HotelKit.Face(m, Board, -Z, V(x1, y - h / 2, zb), V(end, y, zb), V(x1, y + h / 2, zb));
        HotelKit.Face(m, Board, Vector3.Normalize(new Vector3(s * h / 2, tip, 0)), V(x1, y + h / 2, zf), V(end, y, zf), V(end, y, zb), V(x1, y + h / 2, zb));
        HotelKit.Face(m, Board, Vector3.Normalize(new Vector3(s * h / 2, -tip, 0)), V(x1, y - h / 2, zf), V(end, y, zf), V(end, y, zb), V(x1, y - h / 2, zb));
        // (its rim painted dark, its sign in the middle)
        HotelKit.Unlit(m, SignInk, Z, V(lo + 20, y - h / 2 + 14, zf + 1), V(hi - 20, y - h / 2 + 14, zf + 1), V(hi - 20, y - h / 2 + 26, zf + 1), V(lo + 20, y - h / 2 + 26, zf + 1));
        HotelKit.Unlit(m, SignInk, Z, V(lo + 20, y + h / 2 - 26, zf + 1), V(hi - 20, y + h / 2 - 26, zf + 1), V(hi - 20, y + h / 2 - 14, zf + 1), V(lo + 20, y + h / 2 - 14, zf + 1));
        sign(m, new Vector2((lo + hi) / 2, y), zf + 2);
        // (two bolts into the post)
        foreach (var dy in new[] { -70f, 70f })
            Bolt(m, new Vector3(s * 0, y + dy, z + 80 + depth / 2 + 2), Z, 20, Iron);
    }

    // a bolt's domed head on a face, standing out along `n`
    private static void Bolt(CarMesh m, Vector3 at, Vector3 n, float r, Finish f)
    {
        var u = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(n, u);
        HotelKit.Lathe(m, at, n, u, v, new[] { (0f, 0f), (r, 0f), (r, r * 0.35f), (r * 0.6f, r * 0.8f), (0f, r * 1.0f) }, 6, _ => f);
    }
}

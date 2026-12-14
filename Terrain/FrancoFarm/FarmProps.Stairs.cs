using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The stairs between the farm's floors (FarmRoom.Doorways), lit strong (light 1.0 on colours low on their ramps): the stones, boards and
// steps each catch the light their own way.
// The way up, a stairway in its opening's gap in the north wall (x -512..512 the gap, z 0 the rock's face, -z into the rock), drawn as
// the wall is:
//   - the portal: jambs of dressed stone blocks either side, quoins long and short, each block bevelled; a timber lintel on them, its knee
//     braces, a head beam over the passage; a board over the lintel painted with where it leads (the leaf, the owl) and an arrow up; a
//     caged bulkhead lamp in the passage, glowing;
//   - the passage lined on its west side with boards on a waling, a lamp on them further in; seven timber steps with steel nosings rising
//     north into the rock to a landing, a handrail on posts along the lining.
// The way down, a stairwell in the floor out from the north wall (FarmRoom.Well*: a pit two cells across, three long, its steps going
// down south -- toward the camera, where steps are seen; x from the pit's west side, z from its head, y from the floor):
//   - the steps (WellSteps): eight pale treads, a yellow nosing on each one's edge, their risers in shade, a stringer on the pit's west
//     wall -- cut where the floor's edge east and south of the pit is in front of them;
//   - the rails along the pit's sides and across its south end (WellRailSide, WellRailEnd): yellow tube on posts;
//   - the board on the wall behind its head: where it leads (the owl, the ant), an arrow down, a caged lamp over it.
internal static partial class FarmProps
{
    public const int StairsDownToOwls = 5, StairsUpToGrow = 6, StairsDownToAnts = 7, StairsUpToOwls = 8, WellSteps = 9, StairPassageUp = 10,
        WellRailSide = 27, WellRailEnd = 28;
    public enum StairSign { Leaf, Owl, Ant }

    private static readonly Finish StairTimber = new(1 * 16 + 3, 1.0f), StairTimberDark = new(1 * 16 + 2, 0.9f), StairTread = new(1 * 16 + 5, 1.0f),
        StairSteel = new(3 * 16 + 4, 1.0f), StairBoard = new(2 * 16 + 3, 1.0f), StairLining = new(1 * 16 + 4, 1.0f), StairBack = new(14 * 16 + 1, 0.6f);
    private static Finish StairStone(int k) => new(14 * 16 + 2 + k % 3, 1.0f);

    // (a face the camera, high in the south-east, never sees is left out: the doorways stand where they're made, at beta 0)
    private static bool SeenFromCamera(Vector3 normal) => Vector3.Dot(Vector3.Normalize(normal), Vector3.Normalize(new Vector3(0.612f, 0.5f, 0.612f))) > -0.04f;

    private const float GapHalf = 450, LintelY0 = 2250, LintelY1 = 2490, Rise = 150, Going = 170;

    private static Body BuildStairway(byte[] header, StairSign sign)
    {
        var m = new CarMesh("the farm's stairway up's portal", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // ---- the jambs: six blocks a side, long and short by turns, each bevelled, a shade of their own
        var heights = new[] { 380f, 300f, 420f, 340f, 380f, 430f };
        foreach (var s in new[] { -1f, 1f })
        {
            var y = 0f;
            for (var k = 0; k < heights.Length; k++)
            {
                var w = (k + (s > 0 ? 1 : 0)) % 2 == 0 ? 330f : 230f;
                var near = s * GapHalf; var outer = s * (GapHalf + w);
                HotelKit.BevelBox(m, new Vector3((near + outer) / 2, y + heights[k] / 2, 105), new Vector3(w - 8, heights[k] - 8, 210), 30, StairStone(k + (s > 0 ? 1 : 0)));
                y += heights[k];
            }
        }
        // ---- the lintel, its braces, the head beam into the passage
        HotelKit.BevelBox(m, new Vector3(0, (LintelY0 + LintelY1) / 2, 115), new Vector3(1640, LintelY1 - LintelY0, 250), 30, StairTimber);
        HotelKit.BevelBox(m, new Vector3(0, LintelY0 - 60, -260), new Vector3(2 * GapHalf + 60, 120, 520), 20, StairTimberDark);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Rod(m, new Vector3(s * (GapHalf - 20), LintelY0 - 420, 190), new Vector3(s * (GapHalf - 300), LintelY0 - 10, 190), 42, StairTimberDark, 6);
            Bolt(m, new Vector3(s * 620, (LintelY0 + LintelY1) / 2, 242), Z, 24, StairSteel);
        }
        // ---- the board: where it leads, which way
        const float boardY0 = LintelY1 + 30, boardY1 = LintelY1 + 400, boardZ = 80;
        HotelKit.BevelBox(m, new Vector3(0, (boardY0 + boardY1) / 2, boardZ), new Vector3(1100, boardY1 - boardY0, 60), 18, StairBoard);
        var face = boardZ + 31;
        var mid = new Vector2(-230, (boardY0 + boardY1) / 2);
        switch (sign)
        {
            case StairSign.Leaf: LeafSign(m, mid, 0.95f, face); break;
            case StairSign.Owl: OwlSign(m, mid, 0.95f, face); break;
            default: AntSign(m, mid, 0.95f, face); break;
        }
        StairArrow(m, new Vector2(270, (boardY0 + boardY1) / 2), false, face);
        // ---- the caged bulkhead lamp under the head beam
        var lamp = new Vector3(0, LintelY0 - 200, -120);
        HotelKit.Turned(m, lamp + Y * 40, new[] { (0f, 0f), (90f, 0f), (90f, 30f), (60f, 50f), (0f, 50f) }, 8, StairSteel);
        HotelKit.Turned(m, lamp - Y * 110, new[] { (0f, 0f), (40f, 20f), (66f, 75f), (54f, 130f), (0f, 150f) }, 8, new Finish(GlowCore, 0));
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.PI / 2 + MathF.PI / 4;
            var o = new Vector3(MathF.Cos(a) * 80, 0, MathF.Sin(a) * 80);
            HotelKit.Rod(m, lamp + o + Y * 40, lamp + o * 0.5f - Y * 130, 9, StairSteel, 4);
        }

        m.CullUnseen(SeenFromCamera);
        return m.ToBody(header);
    }

    // the stairway up's passage (a body of its own at the same spot: the portal's points are many): its lining, its lamp, its steps
    private static Body BuildStairPassage(byte[] header)
    {
        var m = new CarMesh("the farm's stairway up's steps", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // ---- the passage's west lining: boards on end, a waling across them, a lamp on them further in
        const float depth = 1500f;
        for (var k = 0; k < 4; k++)
        {
            float z0 = -k * depth / 4 - 10, z1 = -(k + 1) * depth / 4 + 10;
            HotelKit.HardBox(m, new Vector3(-GapHalf - 25, LintelY0 / 2, (z0 + z1) / 2), new Vector3(50, LintelY0, z0 - z1), k % 2 == 0 ? StairLining : StairTimber);
        }
        HotelKit.BevelBox(m, new Vector3(-GapHalf + 20, LintelY0 - 600, -depth / 2), new Vector3(40, 140, depth), 10, StairTimberDark);
        var inner = new Vector3(-GapHalf + 60, 1700, -depth + 300);
        HotelKit.Lathe(m, inner, X, Z, Y, new[] { (70f, 0f), (70f, 30f), (55f, 50f), (0f, 50f) }, 8, _ => StairSteel);
        HotelKit.Lathe(m, inner + X * 50, X, Z, Y, new[] { (50f, 0f), (50f, 50f), (0f, 80f) }, 8, _ => new Finish(Glow, 0));

        // ---- the steps
        const int steps = 7;
        for (var k = 0; k < steps; k++)
        {
            float z0 = -k * Going, z1 = -(k + 1) * Going;
            var top = (k + 1) * Rise;
            // (a tread a rise thick, its steel nosing along its front edge)
            HotelKit.HardBox(m, new Vector3(0, top - Rise / 2, (z0 + z1) / 2), new Vector3(2 * GapHalf - 40, Rise, Going), StairTimber, top: StairTread);
            HotelKit.HardBox(m, new Vector3(0, top - 12, z0 - 14), new Vector3(2 * GapHalf - 60, 24, 28), StairSteel);
        }
        // (the landing, a dark wall beyond it)
        const float landingY = steps * Rise, landingZ = -steps * Going;
        HotelKit.HardBox(m, new Vector3(0, landingY - Rise / 2, landingZ - 220), new Vector3(2 * GapHalf - 40, Rise, 440), StairTimberDark, top: StairTread);
        HotelKit.HardBox(m, new Vector3(0, (landingY + LintelY0) / 2, landingZ - 460), new Vector3(2 * GapHalf, LintelY0 - landingY, 40), StairBack);
        // ---- the handrail along the lining: posts, the rail rising in with the steps
        const float railX = -GapHalf + 90, railHeight = 850f;
        Vector3 RailAt(float z) => new(railX, Math.Min(steps * Rise, Math.Max(0, -z / Going * Rise)) + railHeight, z);
        const float railStart = 140f, railEnd = -(steps * Going) - 100;
        foreach (var z in new[] { railStart, -(steps / 2) * Going, railEnd })
        {
            var at = RailAt(z);
            HotelKit.Rod(m, at - Y * railHeight, at, 26, StairSteel, 6);
        }
        HotelKit.Rod(m, RailAt(railStart) + Y * 10, RailAt(0) + Y * 10, 30, StairTimber, 6);
        HotelKit.Rod(m, RailAt(0) + Y * 10, RailAt(railEnd) + Y * 10, 30, StairTimber, 6);
        m.CullUnseen(SeenFromCamera);
        return m.ToBody(header);
    }

    // ---- The way down: a stairwell's steps, made to be seen (the user, 2026-12-11: "I found the stairway down from the first scene, it's
    // just not very obvious, we need to improve it"; "The down stiarcase works but isn't visible"; 2026-12-14, of the steps then made
    // gentler and striped: "stairs going downwards still aren't visible"). They went down north into the wall: the camera, high in the
    // south-east, sees along a line that rises 0.8 for each unit it comes back along x and z, so the floor's edge in front of a gap in the
    // north wall hides whatever is under the floor behind it, and a flight going down north or west in the open still shows only 3/8 of
    // itself. Going down south the treads lie open to the camera and the risers face it -- bands of pale tread, yellow nosing and shaded
    // riser stepping down toward it.
    // The body is drawn into the background after the floor's bricks, which would have it over the floor in front of the pit: so every
    // polygon is cut to what the camera sees past the pit's east and south edges -- a point `d` under the floor shows if it is 1.25 d
    // or more in from each.
    private const float WellGoing = 128, WellRise = 64, WellNose = 14, WellCut = 8;
    public const int WellRailTop = 800, WellRailHalf = 30;
    private static readonly Finish WellTread = new(1 * 16 + 8, 1.0f), WellTreadB = new(1 * 16 + 7, 1.0f), WellNosing = new(6 * 16 + 6, 1.0f), WellShadow = new(1 * 16 + 3, 0.6f),
        WellRiser = new(1 * 16 + 4, 0.9f), WellStringer = new(1 * 16 + 4, 0.9f), WellRail = new(6 * 16 + 5, 1.0f), WellPost = new(6 * 16 + 4, 0.9f);

    private static Body BuildWellSteps(byte[] header)
    {
        var m = new CarMesh("the farm's stairwell's steps", new[] { -1 }) { Limit = FarmProps.BodyMax };
        float width = FarmRoom.WellWidth, length = FarmRoom.WellStepsLength, depth = FarmRoom.WellDepth;
        float east = width - WellCut, south = FarmRoom.WellLength - WellCut;
        // (a polygon cut to the half space n . p <= limit)
        static List<Vector3> Cut(List<Vector3> poly, Vector3 n, float limit)
        {
            var result = new List<Vector3>();
            for (var i = 0; i < poly.Count; i++)
            {
                Vector3 a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = Vector3.Dot(n, a) - limit, db = Vector3.Dot(n, b) - limit;
                if (da <= 0) result.Add(a);
                if ((da < 0 && db > 0) || (da > 0 && db < 0)) result.Add(Vector3.Lerp(a, b, da / (da - db)));
            }
            return result;
        }
        // (a face, what of it the camera sees past the pit's edges; more than four corners left: a fan of three and four)
        void Seen(Finish f, Vector3 normal, params Vector3[] corners)
        {
            var poly = Cut(Cut(corners.ToList(), new Vector3(1, -1.25f, 0), east), new Vector3(0, -1.25f, 1), south);
            if (poly.Count < 3) return;
            for (var i = 1; i + 1 < poly.Count; i += 2)
            {
                var part = i + 2 < poly.Count ? new[] { poly[0], poly[i], poly[i + 1], poly[i + 2] } : new[] { poly[0], poly[i], poly[i + 1] };
                if (part.Length == 3 && Vector3.Cross(part[1] - part[0], part[2] - part[0]).Length() < 40) continue;
                HotelKit.Face(m, f, normal, part);
            }
        }
        // ---- the steps: the first riser under the floor's edge; then each tread -- the drop's shadow along its north side, its boards (two
        // across it, a tone each), its nosing a yellow chamfer on its south edge -- and its riser down to the next (the last to the landing)
        var steps = (int)(length / WellGoing);
        var half = width / 2;
        Seen(WellRiser, Z, new(0, -WellRise / 2, 0), new(width, -WellRise / 2, 0), new(width, 0, 0), new(0, 0, 0));
        for (var k = 0; k < steps; k++)
        {
            float z0 = k * WellGoing, z1 = z0 + WellGoing, y = -k * WellRise - WellRise / 2, foot = Math.Max(y - WellRise, -depth);
            for (var board = 0; board < 2; board++)
            {
                float x0 = board * half, x1 = x0 + half;
                Seen(WellShadow, Y, new(x0, y, z0), new(x1, y, z0), new(x1, y, z0 + 16), new(x0, y, z0 + 16));
                Seen((k + board) % 2 == 0 ? WellTread : WellTreadB, Y, new(x0, y, z0 + 16), new(x1, y, z0 + 16), new(x1, y, z1 - WellNose), new(x0, y, z1 - WellNose));
            }
            Seen(WellNosing, Y + Z, new(0, y, z1 - WellNose), new(width, y, z1 - WellNose), new(width, y - WellNose, z1), new(0, y - WellNose, z1));
            Seen(WellRiser, Z, new(0, foot, z1), new(width, foot, z1), new(width, y - WellNose, z1), new(0, y - WellNose, z1));
        }
        // ---- the stringer on the pit's west wall, a board sloping with the steps over their nosings' line, from the floor's level down
        const float stringerX = 14;
        float Line(float z) => -z * depth / length;
        Seen(WellStringer, X, new(stringerX, 0, 80), new(stringerX, Line(length) + 40, length), new(stringerX, Line(length) + 150, length), new(stringerX, 0, 300));
        Seen(WellTreadB, Y, new(0, 0, 300), new(stringerX, 0, 300), new(stringerX, Line(length) + 150, length), new(0, Line(length) + 150, length));
        return m.ToBody(header);
    }

    // A stairwell's rail along its pit's edge, from its origin: a side's along +z from the pit's head, the pit's length, its last post the
    // corner's; the end's along +x between the two corners, a post at its middle. Posts on base plates with a ball on each, a top rail and
    // a knee rail of yellow tube -- slight, the steps are seen through them
    private static Body BuildWellRail(byte[] header, bool side)
    {
        var m = new CarMesh(side ? "the farm's stairwell's rail along a side" : "the farm's stairwell's rail across its end", new[] { -1 }) { Limit = FarmProps.BodyMax };
        float run = side ? FarmRoom.WellLength : FarmRoom.WellWidth;
        Vector3 At(float along, float y) => side ? new Vector3(0, y, along) : new Vector3(along, y, 0);
        foreach (var p in side ? new[] { 30f, run / 2, run } : new[] { run / 2 })
        {
            HotelKit.BevelBox(m, At(p, 8), new Vector3(84, 16, 84), 6, StairSteel);
            HotelKit.Rod(m, At(p, 10), At(p, WellRailTop), 19, WellPost, 6);
            HotelKit.Orb(m, At(p, WellRailTop + 10), 30, WellRail, 6, 4);
        }
        float from = side ? 30 : 20, to = side ? run : run - 20;
        HotelKit.Rod(m, At(from, WellRailTop - 36), At(to, WellRailTop - 36), 19, WellRail, 6);
        HotelKit.Rod(m, At(from, WellRailTop * 0.5f), At(to, WellRailTop * 0.5f), 13, WellRail, 6);
        return m.ToBody(header);
    }

    // The board on the wall behind a stairwell's head (its middle the pit's, its back on the rock's face): where the steps lead, an arrow down;
    // battens top and bottom, bolted; a caged bulkhead lamp on an arm over it, glowing
    private static Body BuildWellBoard(byte[] header, StairSign sign)
    {
        var m = new CarMesh("the farm's stairwell's board", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float y0 = 1500, y1 = 1900, boardZ = 70;
        HotelKit.BevelBox(m, new Vector3(0, (y0 + y1) / 2, boardZ), new Vector3(1100, y1 - y0, 60), 18, StairBoard);
        HotelKit.HardBox(m, new Vector3(0, y0 + 8, boardZ), new Vector3(1150, 30, 84), StairTimberDark);
        HotelKit.HardBox(m, new Vector3(0, y1 - 8, boardZ), new Vector3(1150, 30, 84), StairTimberDark);
        foreach (var s in new[] { -1f, 1f })
        {
            Bolt(m, new Vector3(s * 500, y0 + 60, boardZ + 31), Z, 20, StairSteel);
            Bolt(m, new Vector3(s * 500, y1 - 60, boardZ + 31), Z, 20, StairSteel);
        }
        var face = boardZ + 31;
        var mid = new Vector2(-230, (y0 + y1) / 2);
        if (sign == StairSign.Owl) OwlSign(m, mid, 0.95f, face); else AntSign(m, mid, 0.95f, face);
        StairArrow(m, new Vector2(270, (y0 + y1) / 2), true, face);
        // (the lamp: an arm out from the rock over the board, the bulkhead hung under its end)
        var lamp = new Vector3(0, y1 + 330, 260);
        HotelKit.Rod(m, new Vector3(0, lamp.Y + 70, 0), new Vector3(0, lamp.Y + 70, lamp.Z + 20), 22, StairSteel, 6);
        HotelKit.Rod(m, new Vector3(0, lamp.Y - 120, 0), new Vector3(0, lamp.Y + 60, lamp.Z - 60), 14, StairSteel, 4);
        HotelKit.Turned(m, lamp + Y * 10, new[] { (0f, 0f), (90f, 0f), (90f, 30f), (60f, 50f), (0f, 50f) }, 8, StairSteel);
        HotelKit.Turned(m, lamp - Y * 140, new[] { (0f, 0f), (40f, 20f), (66f, 75f), (54f, 130f), (0f, 150f) }, 8, new Finish(GlowCore, 0));
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.PI / 2 + MathF.PI / 4;
            var o = new Vector3(MathF.Cos(a) * 80, 0, MathF.Sin(a) * 80);
            HotelKit.Rod(m, lamp + o + Y * 10, lamp + o * 0.5f - Y * 160, 9, StairSteel, 4);
        }
        m.CullUnseen(SeenFromCamera);
        return m.ToBody(header);
    }

    // an arrow painted on a board: up or down, a dark shaft and head on a pale disc
    private static void StairArrow(CarMesh m, Vector2 c, bool down, float z)
    {
        Ellipse(m, SignInk, c, 150, 150, z, 16);
        Ellipse(m, SignEgg, c, 132, 132, z + 1, 16);
        var d = down ? -1f : 1f;
        HotelKit.Unlit(m, SignInk, Z, new Vector3(c.X - 36, c.Y - d * 95, z + 2), new Vector3(c.X + 36, c.Y - d * 95, z + 2), new Vector3(c.X + 36, c.Y + d * 10, z + 2), new Vector3(c.X - 36, c.Y + d * 10, z + 2));
        HotelKit.Unlit(m, SignInk, Z, new Vector3(c.X - 95, c.Y + d * 5, z + 2), new Vector3(c.X + 95, c.Y + d * 5, z + 2), new Vector3(c.X, c.Y + d * 105, z + 2));
    }

    // the owl: the game's mechanic owl -- a round steel body, brass goggles with blue lenses, an orange beak, ear tufts, its red key
    private const int SignOwl = 11 * 16 + 6, SignOwlDark = 11 * 16 + 3, SignBrass = 6 * 16 + 9, SignLens = 12 * 16 + 9, SignBeak = 5 * 16 + 10;
    private static void OwlSign(CarMesh m, Vector2 c, float k, float z)
    {
        Ellipse(m, SignInk, c + new Vector2(0, -10) * k, 112 * k, 128 * k, z, 16);
        Ellipse(m, SignOwl, c + new Vector2(0, -10) * k, 100 * k, 116 * k, z + 1, 16);
        Ellipse(m, SignOwlDark, c + new Vector2(0, -60) * k, 62 * k, 52 * k, z + 2, 12);
        // (the ear tufts)
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Unlit(m, SignOwlDark, Z, new Vector3(c.X + s * 40 * k, c.Y + 80 * k, z + 2), new Vector3(c.X + s * 95 * k, c.Y + 60 * k, z + 2), new Vector3(c.X + s * 92 * k, c.Y + 140 * k, z + 2));
        // (the goggles: brass rings, blue lenses, a glint)
        foreach (var s in new[] { -1f, 1f })
        {
            Ellipse(m, SignBrass, c + new Vector2(s * 46, 24) * k, 40 * k, 40 * k, z + 3, 12);
            Ellipse(m, SignLens, c + new Vector2(s * 46, 24) * k, 28 * k, 28 * k, z + 4, 12);
            Ellipse(m, SignInk, c + new Vector2(s * 46, 22) * k, 11 * k, 11 * k, z + 5, 8);
        }
        HotelKit.Unlit(m, SignBeak, Z, new Vector3(c.X - 16 * k, c.Y - 8 * k, z + 4), new Vector3(c.X + 16 * k, c.Y - 8 * k, z + 4), new Vector3(c.X, c.Y - 44 * k, z + 4));
        // (the key, out of its side)
        Stroke(m, SignInk, c + new Vector2(96, -40) * k, c + new Vector2(140, -40) * k, 10 * k, z + 2);
        Ellipse(m, SignKey, c + new Vector2(150, -14) * k, 15 * k, 26 * k, z + 3, 8);
        Ellipse(m, SignKey, c + new Vector2(150, -66) * k, 15 * k, 26 * k, z + 3, 8);
    }
}

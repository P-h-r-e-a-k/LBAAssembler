using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The stairways between the farm's floors (FarmRoom.Doorways): each in its opening's gap in the north wall (x -512..512 the gap, z 0 the
// rock's face, -z into the rock), drawn as the wall is.
//   - the portal: jambs of dressed stone blocks either side, quoins long and short, each block bevelled; a timber lintel on them, its knee
//     braces, a head beam over the passage; a board over the lintel painted with where it leads (the leaf, the owl, the ant) and which way
//     (an arrow up or down); a caged bulkhead lamp in the passage, glowing;
//   - the passage lined on its west side with boards on a waling, a lamp on them further in;
//   - up: seven timber steps with steel nosings rising north into the rock to a landing, a handrail on posts along the lining;
//   - down: the opening's floor left out (FarmRoom: a stairway down has no floor in its gap), five steps going down into the dark to a
//     landing, the handrail dipping after them.
// Lit faces strong (light 1.0 on colours low on their ramps): the stones, boards and steps each catch the light their own way.
internal static partial class FarmProps
{
    public const int StairsDownToOwls = 5, StairsUpToGrow = 6, StairsDownToAnts = 7, StairsUpToOwls = 8, StairPassageDown = 9, StairPassageUp = 10;
    public enum StairSign { Leaf, Owl, Ant }

    private static readonly Finish StairTimber = new(1 * 16 + 3, 1.0f), StairTimberDark = new(1 * 16 + 2, 0.9f), StairTread = new(1 * 16 + 5, 1.0f),
        StairSteel = new(3 * 16 + 4, 1.0f), StairBoard = new(2 * 16 + 3, 1.0f), StairLining = new(1 * 16 + 4, 1.0f), StairBack = new(14 * 16 + 1, 0.6f);
    private static Finish StairStone(int k) => new(14 * 16 + 2 + k % 3, 1.0f);

    // (a face the camera, high in the south-east, never sees is left out: the doorways stand where they're made, at beta 0)
    private static bool SeenFromCamera(Vector3 normal) => Vector3.Dot(Vector3.Normalize(normal), Vector3.Normalize(new Vector3(0.612f, 0.5f, 0.612f))) > -0.04f;

    private const float GapHalf = 450, LintelY0 = 2250, LintelY1 = 2490, Rise = 150, Going = 170;

    private static Body BuildStairway(byte[] header, bool down, StairSign sign)
    {
        var m = new CarMesh(down ? "the farm's stairway down's portal" : "the farm's stairway up's portal", new[] { -1 }) { Limit = FarmProps.BodyMax };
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
        StairArrow(m, new Vector2(270, (boardY0 + boardY1) / 2), down, face);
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

    // the stairway's passage (a body of its own at the same spot: the portal's points are many): its lining, its lamp, its steps
    private static Body BuildStairPassage(byte[] header, bool down)
    {
        if (down) return BuildStairPassageDown(header);
        var m = new CarMesh(down ? "the farm's stairway down's steps" : "the farm's stairway up's steps", new[] { -1 }) { Limit = FarmProps.BodyMax };
        // ---- the passage's west lining: boards on end, a waling across them, a lamp on them further in
        var depth = down ? 1250f : 1500f;
        var bottom = down ? -900f : 0f;
        for (var k = 0; k < 4; k++)
        {
            float z0 = -k * depth / 4 - 10, z1 = -(k + 1) * depth / 4 + 10;
            HotelKit.HardBox(m, new Vector3(-GapHalf - 25, (bottom + LintelY0) / 2, (z0 + z1) / 2), new Vector3(50, LintelY0 - bottom, z0 - z1), k % 2 == 0 ? StairLining : StairTimber);
        }
        HotelKit.BevelBox(m, new Vector3(-GapHalf + 20, LintelY0 - 600, -depth / 2), new Vector3(40, 140, depth), 10, StairTimberDark);
        var inner = new Vector3(-GapHalf + 60, down ? 600 : 1700, -depth + 300);
        HotelKit.Lathe(m, inner, X, Z, Y, new[] { (70f, 0f), (70f, 30f), (55f, 50f), (0f, 50f) }, 8, _ => StairSteel);
        HotelKit.Lathe(m, inner + X * 50, X, Z, Y, new[] { (50f, 0f), (50f, 50f), (0f, 80f) }, 8, _ => new Finish(Glow, 0));

        // ---- the steps
        var steps = down ? 5 : 7;
        for (var k = 0; k < steps; k++)
        {
            float z0 = -k * Going, z1 = -(k + 1) * Going;
            var top = down ? -(k + 1) * Rise : (k + 1) * Rise;
            // (a tread a rise thick, its steel nosing along its front edge)
            HotelKit.HardBox(m, new Vector3(0, top - Rise / 2, (z0 + z1) / 2), new Vector3(2 * GapHalf - 40, Rise, Going), StairTimber, top: StairTread);
            HotelKit.HardBox(m, new Vector3(0, top - 12, z0 - 14), new Vector3(2 * GapHalf - 60, 24, 28), StairSteel);
        }
        // (the landing, a dark wall beyond it)
        var landingY = down ? -(steps + 1) * Rise : steps * Rise;
        var landingZ = -steps * Going;
        HotelKit.HardBox(m, new Vector3(0, landingY - Rise / 2, landingZ - 220), new Vector3(2 * GapHalf - 40, Rise, 440), StairTimberDark, top: StairTread);
        HotelKit.HardBox(m, new Vector3(0, (landingY + LintelY0) / 2, landingZ - 460), new Vector3(2 * GapHalf, LintelY0 - landingY, 40), StairBack);
        // ---- the handrail along the lining: posts, the rail sloping with the steps (up: rising in; down: from over the floor dipping in)
        var railX = -GapHalf + 90;
        var railHeight = 850f;
        Vector3 RailAt(float z) => new(railX, (down ? Math.Max(-(steps * Rise), Math.Min(0, z / Going * Rise)) : Math.Min(steps * Rise, Math.Max(0, -z / Going * Rise))) + railHeight, z);
        var railStart = 140f; var railEnd = -(steps * Going) - 100;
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

    // The stairway down's passage, made to be seen (the user, 2026-12-11: "I found the stairway down from the first scene, it's just not very
    // obvious, we need to improve it"; "The down stiarcase works but isn't visible" -- the steps went down 150 in 170, steeper than the
    // camera looks down (it rises 0.8 for each unit it comes back along x and z), so the floor's edge in front of the gap hid every one,
    // and what showed was the tall west lining and the dark wall at the landing: a shut door). From the camera a point down in the gap
    // shows where its sightline gets out over the floor's edge (z 0) before it meets the wall east of the gap (x GapHalf + 62): depth no
    // more than 0.8 of its way north from the edge, and that way less than its way west of the gap's east side -- a wedge of the top steps,
    // deepest along the west side. So:
    //   - the steps a gentle 120 in 300 (under the sightline), pale treads, each tread's leading edge (north, where he steps down) a yellow
    //     nosing, a dark strip on the tread below it where the drop's shadow falls -- bands going down into the dark;
    //   - the west lining dark and only as deep as can be seen, no wall at the end: past the treads the rock's black;
    //   - a caged lamp low on the lining a few steps down, glowing;
    //   - yellow handrails both sides dipping with the steps (the west one from its post on the floor in front, StopStairRail).
    private const float DownRise = 120, DownGoing = 300;
    private const int DownSteps = 6;
    private static readonly Finish DownTread = new(1 * 16 + 6, 1.0f), DownNosing = new(6 * 16 + 6, 1.0f), DownShadow = new(1 * 16 + 1, 0.4f),
        DownLining = new(1 * 16 + 1, 0.5f), DownLiningDark = new(14 * 16 + 1, 0.5f), DownRail = new(6 * 16 + 5, 1.0f);

    private static Body BuildStairPassageDown(byte[] header)
    {
        var m = new CarMesh("the farm's stairway down's steps", new[] { -1 }) { Limit = FarmProps.BodyMax };
        const float width = 2 * GapHalf - 40;
        // ---- the steps: each tread a rise thick, its yellow nosing along its north edge, the shadow of the drop on the next one's south edge
        for (var k = 0; k < DownSteps; k++)
        {
            float z0 = -k * DownGoing, z1 = -(k + 1) * DownGoing, top = -(k + 1) * DownRise;
            HotelKit.HardBox(m, new Vector3(0, top - DownRise / 2, (z0 + z1) / 2), new Vector3(width, DownRise, DownGoing), StairTimber, top: DownTread);
            HotelKit.HardBox(m, new Vector3(0, top - 10, z1 + 20), new Vector3(width - 20, 22, 40), DownNosing);
            if (k > 0) HotelKit.HardBox(m, new Vector3(0, top + 2, z0 - 45), new Vector3(width - 20, 4, 90), DownShadow);
        }
        // ---- the west lining: boards on end, dark, from under the last step seen to the lintel; a waling across them
        const float depth = 1200f, bottom = -DownSteps * DownRise - 120;
        for (var k = 0; k < 4; k++)
        {
            float z0 = -k * depth / 4 - 10, z1 = -(k + 1) * depth / 4 + 10;
            HotelKit.HardBox(m, new Vector3(-GapHalf - 25, (bottom + LintelY0) / 2, (z0 + z1) / 2), new Vector3(50, LintelY0 - bottom, z0 - z1), k % 2 == 0 ? DownLining : DownLiningDark);
        }
        HotelKit.BevelBox(m, new Vector3(-GapHalf + 20, LintelY0 - 600, -depth / 2), new Vector3(40, 140, depth), 10, StairTimberDark);
        // ---- the lamp, low on the lining two steps down, its cage, glowing
        var lamp = new Vector3(-GapHalf + 60, -170, -650);
        HotelKit.Lathe(m, lamp, X, Z, Y, new[] { (70f, 0f), (70f, 30f), (55f, 50f), (0f, 50f) }, 8, _ => StairSteel);
        HotelKit.Lathe(m, lamp + X * 50, X, Z, Y, new[] { (50f, 0f), (50f, 50f), (0f, 80f) }, 8, _ => new Finish(Glow, 0));
        foreach (var dz in new[] { -40f, 40f })
            HotelKit.Rod(m, lamp + new Vector3(50, -45, dz), lamp + new Vector3(50, 45, dz), 6, StairSteel, 4);
        // ---- the handrails, both sides, dipping with the steps: the west one from its post on the floor in front of the gap, the east one
        // from the wall's line (its post in the gap, where he is already on his way down)
        const float railHeight = 850;
        static float StepsAt(float z) => z >= 0 ? 0 : Math.Max(-DownSteps * DownRise, z / DownGoing * DownRise);
        foreach (var (railX, start) in new[] { (-GapHalf + 90, 140f), (GapHalf - 90, -30f) })
        {
            Vector3 At(float z) => new(railX, StepsAt(z) + railHeight, z);
            var end = -depth + 100;
            foreach (var z in new[] { start, -depth / 2, end })
                HotelKit.Rod(m, At(z) - Y * railHeight, At(z), 26, StairSteel, 6);
            if (start > 0) HotelKit.Rod(m, At(start) + Y * 10, At(0) + Y * 10, 30, DownRail, 6);
            HotelKit.Rod(m, At(Math.Min(0, start)) + Y * 10, At(end) + Y * 10, 30, DownRail, 6);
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

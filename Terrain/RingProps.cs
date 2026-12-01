using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The Casino's boxing ring (the user, 2026-12-01: "The boxing ring is to be a repurpose of the large square area in the casino -- Twinsen
// enters the remodelled back room with the casino looking normal, then comes out and it's been turned into a boxing ring"; "make a second
// copy of the casino scene with the central square redressed as a boxing ring please. Let's add some NPCs around the ring to watch the
// fight"). The build's side of the props on Golum's table -- the Casino's raised square, half a storey over its floor (CasinoRing: its
// grid's railing and slot cabinets out, its holes filled); where each goes is RaceTrackStory.CasinoRing.cs.
//   - The canvas over the whole table top: a light canvas inside the ropes, a red disc with a gold rim at its middle, the apron outside
//     the ropes, a red trim along its edge. Its polygons side by side, none over another (a body's polygons are drawn in their own depth
//     order: one painted over another flickers through it).
//   - Four corner posts: a steel post, a padded cover over the ropes' height (Bruno's corner red, Twinsen's blue, the other two white),
//     a collar where each rope is tied.
//   - The ropes, a side's three -- red over white over blue -- with two straps tying them; along x (the north and south sides) and along
//     z (the west and east), each side its own prop, so the game draws the far ropes behind the fighters and the near ones before them.
//   - The skirts round the table's two faces the camera sees (south, east): pleated red velvet under a gilt rod.
//   - The steps up to the ring at the south face's middle (where the game's slot cabinet stood): three carpeted wooden treads, brass rails.
//   - Two stools, in the red and the blue corners.
// Every body stands at its origin and is placed at beta 0, its box in the room's axes (the engine never turns a box).
internal static class RingProps
{
    public const int Mat = 1, PostRed = 2, PostBlue = 3, PostWhite = 4, RopesAlongX = 5, RopesAlongZ = 6, SkirtSouth = 7, SkirtEast = 8,
                     Steps = 9, Stool = 10;

    // ---- the ring's measures (the canvas's origin the table top's middle) ----------------------------------------------------------
    // the table's half side, the ropes' square's (the posts at its corners), the table's height over the Casino's floor
    public const float Half = 2304, RopeHalf = 1892, Platform = 512;
    // the three ropes' heights, the posts' top
    public static readonly float[] RopeY = { 330, 600, 870 };
    public const float PostTop = 1080;
    // the steps: their half width, how far they come out from the table's face, each tread's depth
    public const float StepsHalf = 380, StepsOut = 540;

    // ---- the palette (RESS.HQR 0, the rooms' own) ----------------------------------------------------------------------------------
    private static readonly Finish Steel = new(48 + 4, 0.8f), PadRed = new(64 + 3, 0.7f), PadBlue = new(192 + 4, 0.7f), PadWhite = new(48 + 9, 0.45f),
        RopeRed = new(64 + 4, 0.6f), RopeWhite = new(48 + 10, 0.4f), RopeBlue = new(192 + 5, 0.6f), Strap = new(48 + 9, 0.4f),
        Canvas = new(48 + 7, 0.5f), Apron = new(48 + 6, 0.5f), Trim = new(64 + 3, 0.6f), Velvet = new(64 + 2, 0.7f), Gold = new(96 + 4, 0.9f),
        Brass = new(96 + 5, 0.8f), Wood = new(16 + 3, 0.8f), Carpet = new(64 + 2, 0.7f), Chrome = new(48 + 8, 0.6f);
    // (the disc's paint: as it is, unlit)
    private const int DiscRed = 64 + 7, DiscGold = 96 + 10;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = 1100 };

    internal static readonly (int Generic, string Name, Func<byte[], Body> Build)[] Bodies =
    {
        (Mat, "the ring's canvas", BuildMat),
        (PostRed, "the ring's red corner post", h => BuildPost(h, PadRed, "the ring's red corner post")),
        (PostBlue, "the ring's blue corner post", h => BuildPost(h, PadBlue, "the ring's blue corner post")),
        (PostWhite, "the ring's white corner post", h => BuildPost(h, PadWhite, "the ring's white corner post")),
        (RopesAlongX, "the ring's ropes, north or south", h => BuildRopes(h, false)),
        (RopesAlongZ, "the ring's ropes, west or east", h => BuildRopes(h, true)),
        (SkirtSouth, "the ring's skirt, south", h => BuildSkirt(h, false)),
        (SkirtEast, "the ring's skirt, east", h => BuildSkirt(h, true)),
        (Steps, "the ring's steps", BuildSteps),
        (Stool, "a corner stool", BuildStool),
    };

    // their boxes (x0, y0, z0, x1, y1, z1 from the origin): the canvas walked over (a point: drawn first, as the hotel's rugs are); each
    // side's ropes a long thin box of their own, so the far ones sort behind the fighters and the near ones before
    public static short[]? Box(int generic) => generic switch
    {
        Mat => new short[] { -10, 0, -10, 10, 4, 10 },
        PostRed or PostBlue or PostWhite => B(-90, 0, -90, 90, PostTop + 20, 90),
        RopesAlongX => B(-RopeHalf + 80, 0, -30, RopeHalf - 80, RopeY[2] + 40, 30),
        RopesAlongZ => B(-30, 0, -RopeHalf + 80, 30, RopeY[2] + 40, RopeHalf - 80),
        SkirtSouth => B(-Half, 0, 0, Half, Platform, 40),
        SkirtEast => B(0, 0, -Half, 40, Platform, Half),
        Steps => B(-StepsHalf - 60, 0, 0, StepsHalf + 60, Platform, StepsOut),
        Stool => B(-170, 0, -170, 170, 440, 170),
        _ => null,
    };
    private static short[] B(float x0, float y0, float z0, float x1, float y1, float z1) =>
        new[] { (short)x0, (short)y0, (short)z0, (short)x1, (short)y1, (short)z1 };

    private const string What = "the Casino's boxing ring";
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => Bodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static (int Entity, string Log) Install(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own);

    // The canvas: rays from the middle, every one of them through the same rings -- the disc's, the gold rim's, the ropes' square's, the
    // trim's and the table's edge -- so every polygon is a piece between two rays and two rings, side by side (the square's corners on
    // rays of their own, so each piece is on one side of it)
    private static Body BuildMat(byte[] header)
    {
        var m = Mesh("the ring's canvas");
        const int N = 32;
        const float Yt = 5, Disc = 760, Rim = 860, TrimIn = Half - 110;
        Vector3 Round(int i, float r) { var a = i * MathF.Tau / N; return new(MathF.Cos(a) * r, Yt, MathF.Sin(a) * r); }
        Vector3 Square(int i, float h)
        {
            var a = i * MathF.Tau / N;
            float dx = MathF.Cos(a), dz = MathF.Sin(a), k = h / MathF.Max(MathF.Abs(dx), MathF.Abs(dz));
            return new(dx * k, Yt, dz * k);
        }
        // (a point's light is the mesh's as it's made: each ring made under the finish of the lit band outside it)
        int[] Ring(Func<int, Vector3> at) => Enumerable.Range(0, N).Select(i => m.P(0, at(i))).ToArray();
        m.Light = Canvas.Light;
        var middle = m.P(0, new(0, Yt, 0));
        var disc = Ring(i => Round(i, Disc));
        var rim = Ring(i => Round(i, Rim));
        var ropes = Ring(i => Square(i, RopeHalf));
        m.Light = Apron.Light;
        var trim = Ring(i => Square(i, TrimIn));
        m.Light = Trim.Light;
        var edge = Ring(i => Square(i, Half));
        for (var i = 0; i < N; i++)
        {
            var j = (i + 1) % N;
            m.Up(new[] { middle, disc[i], disc[j] }, DiscRed, unlit: true);
            m.Up(new[] { disc[i], rim[i], rim[j], disc[j] }, DiscGold, unlit: true);
            m.Up(new[] { rim[i], ropes[i], ropes[j], rim[j] }, Canvas.Colour);
            m.Up(new[] { ropes[i], trim[i], trim[j], ropes[j] }, Apron.Colour);
            m.Up(new[] { trim[i], edge[i], edge[j], trim[j] }, Trim.Colour);
        }
        return m.ToBody(header);
    }

    // A corner post: the steel post, its padded cover over the ropes' height, a collar where each rope's tied, a cap
    private static Body BuildPost(byte[] header, Finish pad, string name)
    {
        var m = Mesh(name);
        HotelKit.Turned(m, Vector3.Zero, new (float, float)[]
        {
            (0, 0), (74, 0), (74, 26), (46, 48), (38, 64), (38, PostTop - 60), (48, PostTop - 34), (44, PostTop - 8), (24, PostTop + 6), (0, PostTop + 12),
        }, 8, Steel);
        HotelKit.Cushion(m, new(0, (RopeY[0] + RopeY[2]) / 2, 0), new(78, (RopeY[2] - RopeY[0]) / 2 + 120, 78), 4f, pad, 10, 6);
        foreach (var y in RopeY)
            HotelKit.Turned(m, new(0, y - 22, 0), new (float, float)[] { (0, 0), (84, 0), (92, 10), (92, 34), (84, 44), (0, 44) }, 8, Chrome);
        return m.ToBody(header);
    }

    // A side's ropes: red over white over blue, two straps tying them a third of the way from each end
    private static Body BuildRopes(byte[] header, bool alongZ)
    {
        var m = Mesh(alongZ ? "the ring's ropes, west or east" : "the ring's ropes, north or south");
        Vector3 A(float t, float y) => alongZ ? new(0, y, t) : new(t, y, 0);
        var finishes = new[] { RopeBlue, RopeWhite, RopeRed };
        for (var k = 0; k < RopeY.Length; k++)
            HotelKit.Rod(m, A(-RopeHalf + 70, RopeY[k]), A(RopeHalf - 70, RopeY[k]), 21, finishes[k], 6);
        foreach (var t in new[] { -RopeHalf / 3, RopeHalf / 3 })
        {
            var size = alongZ ? new Vector3(56, RopeY[2] - RopeY[0] + 70, 70) : new Vector3(70, RopeY[2] - RopeY[0] + 70, 56);
            HotelKit.HardBox(m, A(t, (RopeY[0] + RopeY[2]) / 2), size, Strap);
        }
        return m.ToBody(header);
    }

    // A skirt: pleated red velvet down the table's face (its origin the face's middle on the Casino's floor; the cloth just before it,
    // +z or +x), under a gilt rod
    private static Body BuildSkirt(byte[] header, bool east)
    {
        var m = Mesh(east ? "the ring's skirt, east" : "the ring's skirt, south");
        var front = east ? X : Z;
        Vector3 A(float t, float y, float out_) => east ? new(out_, y, t) : new(t, y, out_);
        HotelKit.Drape(m, A(-Half + 10, Platform - 20, 8), A(Half - 10, Platform - 20, 8), Platform - 34, 22, 26, front, Velvet, scallop: 0);
        HotelKit.Rod(m, A(-Half + 20, Platform - 22, 30), A(Half - 20, Platform - 22, 30), 18, Gold, 6);
        return m.ToBody(header);
    }

    // The steps: three carpeted wooden treads up to the table's top, out from its face (+z), brass rails either side
    private static Body BuildSteps(byte[] header)
    {
        var m = Mesh("the ring's steps");
        const int Treads = 3;
        var deep = StepsOut / Treads;
        for (var k = 0; k < Treads; k++)
        {
            var top = Platform * (Treads - k) / Treads - 4;
            var z0 = k * deep;
            HotelKit.BevelBox(m, new(0, top / 2, z0 + deep / 2), new(2 * StepsHalf, top, deep), 12, Wood, Carpet);
        }
        foreach (var s in new[] { -1f, 1f })
        {
            var x = s * (StepsHalf + 26);
            HotelKit.Rod(m, new(x, 0, StepsOut - 30), new(x, 640, StepsOut - 30), 16, Brass, 6);
            HotelKit.Rod(m, new(x, 0, 30), new(x, Platform + 380, 30), 16, Brass, 6);
            HotelKit.Rod(m, new(x, 640, StepsOut - 30), new(x, Platform + 380, 30), 14, Brass, 6);
            HotelKit.Orb(m, new(x, 650, StepsOut - 30), 26, Brass, 6, 3);
            HotelKit.Orb(m, new(x, Platform + 390, 30), 26, Brass, 6, 3);
        }
        return m.ToBody(header);
    }

    // A corner stool: a round padded seat on three splayed legs
    private static Body BuildStool(byte[] header)
    {
        var m = Mesh("a corner stool");
        const float Seat = 400;
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.5f;
            HotelKit.Rod(m, new(MathF.Cos(a) * 140, 0, MathF.Sin(a) * 140), new(MathF.Cos(a) * 80, Seat - 30, MathF.Sin(a) * 80), 14, Wood, 6);
        }
        HotelKit.Turned(m, new(0, Seat - 40, 0), new (float, float)[] { (0, 0), (120, 0), (126, 14), (126, 30), (120, 40), (0, 40) }, 10, Wood);
        HotelKit.Cushion(m, new(0, Seat + 12, 0), new(118, 22, 118), 3f, PadRed, 10, 4);
        return m.ToBody(header);
    }
}

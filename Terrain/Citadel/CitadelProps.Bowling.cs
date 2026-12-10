using System.IO;
using System.Linq;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The hidden bowling alley's props (BowlingAlley; the user, 2026-11-12: "a dark dingy place ... live spheros for balls, live Francos for pins ...
// helmets on their heads attached to chains so they can be reset into place by the bowlers pulling a giant lever"):
//   - the lanes (BowlingLanes): three boards between gutters, drawn in the scene's own units round LaneMiddle;
//   - a pin's helmet and chain (PinChain): over a pin's foot -- a steel helmet at the Franco's head, its chain up to the ceiling's dark;
//   - the giant lever, up and down (LeverUp, LeverDown): a stand and an arm with a red knob, standing at the bowler's side.
internal static partial class CitadelProps
{
    public const int BowlingLanes = 122, PinChain = 123, LeverUp = 124, LeverDown = 125;
    // (since 2026-11-15: the lanes are floor and the chains drawn by the engine -- RACEMOD.CPP BowlChainsDraw, link by link from a body of
    // one link -- so their numbers carry a chain's link and a pin's helmet alone; and the ball a curled-up Sphero of its own)
    public const int ChainLink = BowlingLanes, PinHelmet = PinChain, SpheroBall = 34;
    // (2026-11-15, second round: a ball each bowler, his own colour -- the user, "Let's add different coloured spheros as bowling balls": the
    // Sphero's grey-teal shell, ramp 11, in red, blue, green and gold; generics past 127, an actor's body byte signed: (sbyte) in the scene)
    public const int SpheroRed = 130, SpheroBlue = 131, SpheroGreen = 132, SpheroGold = 133;
    public static readonly (int Generic, string Name, int Ramp)[] SpheroColours = { (SpheroRed, "red", 4), (SpheroBlue, "blue", 12), (SpheroGreen, "green", 8), (SpheroGold, "gold", 6) };
    // the poker table (BowlingAlley: a round table, its players sat round it)
    public const int PokerTable = 134;
    // the alley's scene units: three lanes along z, the outer two played (their middles), the foul line and the pins' rows
    // (the lanes are the room's floor since 2026-11-15 -- BowlingRoom: lanes 0 and 2 of its three played, the foul line at its row 36's
    // near edge, the pins' back row over its deck's row 10; the lanes' prop below no longer used)
    public const int LaneX0 = 7680, LaneX1 = 14848, LaneMiddleX = 11264, LaneMiddleZ = 12288, LaneHalf = 1024, LaneGutter = 260;
    public const int FoulZ = 18944, PinsZ = 5376, LaneTop = 0;
    private const int Board = 21, BoardLine = 63, Gutter = 48, PinSteel = 52, ChainColour = 50, LeverSteel = 56, Knob = 70;

    public static Body BuildBowlingLanes(byte[] header)
    {
        var m = new CarMesh("the bowling lanes", new[] { -1 });
        m.Light = 0.55f;
        foreach (var cx in new[] { LaneX0, LaneMiddleX, LaneX1 })
        {
            // (the lane, its two gutters, a foul line across it)
            m.Box(0, new Vector3(cx - LaneMiddleX, LaneTop / 2, (FoulZ + PinsZ) / 2 - LaneMiddleZ), new Vector3(2 * LaneHalf, LaneTop, FoulZ - PinsZ + 600), Board, top: Board + 1);
            foreach (var s in new[] { -1, 1 })
                m.Box(0, new Vector3(cx - LaneMiddleX + s * (LaneHalf + LaneGutter / 2), 10, (FoulZ + PinsZ) / 2 - LaneMiddleZ), new Vector3(LaneGutter, 20, FoulZ - PinsZ + 600), Gutter);
            m.Plate(0, BoardLine, new Vector3(cx - LaneMiddleX - LaneHalf, LaneTop + 3, FoulZ - LaneMiddleZ), new Vector3(cx - LaneMiddleX + LaneHalf, LaneTop + 3, FoulZ - LaneMiddleZ),
                new Vector3(cx - LaneMiddleX + LaneHalf, LaneTop + 3, FoulZ + 60 - LaneMiddleZ), new Vector3(cx - LaneMiddleX - LaneHalf, LaneTop + 3, FoulZ + 60 - LaneMiddleZ));
        }
        return m.ToBody(header);
    }

    // The helmet and chain, round the pin's foot: the helmet on its head (a Franco's head about 1,050 up), the chain up to the dark
    public static Body BuildPinChain(byte[] header)
    {
        var m = new CarMesh("a pin's helmet and chain", new[] { -1 });
        m.Light = 0.7f;
        m.Ball(0, new Vector3(0, 1150, 0), 190, PinSteel);
        m.Box(0, new Vector3(0, 1010, 0), new Vector3(330, 50, 330), PinSteel);
        for (var y = 1340; y < 3900; y += 120) m.Rod(0, new Vector3(0, y, 0), new Vector3(0, y + 90, 0), ChainColour);
        return m.ToBody(header);
    }

    // A pin's helmet alone, round the pin's feet (the Franco's head about 1,050 up): a steel helmet turned round -- its brim, a band
    // round its base, the dome over it -- and the eye on top its chain hooks on (RACEMOD.CPP BOWL_HELMET_TOP, 1,360), a ring of steel
    // bar; open underneath, the pin's head in it -- turned with the pin as it falls
    public static Body BuildPinHelmet(byte[] header)
    {
        var m = new CarMesh("a pin's helmet", new[] { -1 }) { Limit = 1100 };
        AlleyLathe(m, Vector3.Zero, AY, AX, AZ,
            new[] { (214f, 1000f), (214f, 1016f), (214f, 1016f), (178f, 1042f), (178f, 1042f), (186f, 1072f), (186f, 1072f), (184f, 1120f), (172f, 1190f), (142f, 1256f), (96f, 1304f), (44f, 1330f), (0f, 1336f) },
            10, (band, _) => band < 3 ? AlleyIronF : band < 6 ? AlleyBrassDarkF : AlleySteelF);
        // the eye: a ring of bar standing on the crown, across the helmet
        var eye = Enumerable.Range(0, 6).Select(k => { var a = MathF.Tau * k / 6; return new Vector3(22.5f * MathF.Cos(a), 1331 + 22.5f * MathF.Sin(a), 0); }).ToArray();
        AlleyTube(m, eye, 9, AlleyIronF, 4, loop: true);
        return m.ToBody(header);
    }

    // A chain's link, a body of its own the engine draws again and again down a chain (RACEMOD.CPP BowlChainsDraw): an upright oval of
    // thick steel bar, 110 long -- the chain's way its y; thicker than the first chains' rods, the user, 2026-11-15: "let's make the chains
    // holding them up slightly thicker so they're more visible". The bar bent round in eight lengths, four-sided with an edge outward and
    // an edge to the front, its points shared, so it is lit round as bar is (as wide, as long and as thick as the first link of boxes)
    public static Body BuildChainLink(byte[] header)
    {
        var m = new CarMesh("a chain's link", new[] { -1 });
        const float W = 46, H = 62, T = 14;
        var path = new[] { new Vector2(W, -30), new Vector2(W, 30), new Vector2(26, H), new Vector2(-26, H), new Vector2(-W, 30), new Vector2(-W, -30), new Vector2(-26, -H), new Vector2(26, -H) };
        m.Light = AlleySteelF.Light;
        var rings = path.Select(q =>
        {
            // (outward: from the oval's middle, by its own axes' measure)
            var o = Vector2.Normalize(new Vector2(q.X / W, q.Y / H));
            var c = new Vector3(q.X, q.Y, 0);
            var side = new Vector3(o.X, o.Y, 0) * T;
            return new[] { m.P(0, c + side), m.P(0, c + AZ * T), m.P(0, c - side), m.P(0, c - AZ * T) };
        }).ToArray();
        for (var i = 0; i < path.Length; i++)
            for (var j = 0; j < 4; j++)
            {
                int n = (i + 1) % path.Length, k = (j + 1) % 4;
                var mid = new Vector3((path[i].X + path[n].X) / 2, (path[i].Y + path[n].Y) / 2, 0);
                m.Out(new[] { rings[i][j], rings[i][k], rings[n][k], rings[n][j] }, j is 0 or 3 ? AlleySteelF.Colour : AlleyIronF.Colour, mid);
            }
        return m.ToBody(header);
    }

    // The ball: a Sphero curled up (the game's own -- entity 28's body, BODY.HQR 41 -- posed as its hurt animation, ANIM.HQR 301, leaves it at
    // its last frame: legs tucked, a ball), its middle at the body's origin and BOWL_BALL_R (340) round, so the engine rolls it by turning it
    public static Body BuildSpheroBall(byte[] header, string gameDirectory) => BuildSpheroBall(header, gameDirectory, -1);
    public static Body BuildSpheroBall(byte[] header, string gameDirectory, int ramp)
    {
        // (its shell's ramp, 11, to `ramp`, each shade kept)
        int Paint(int c) => ramp >= 0 && c >> 4 == 11 ? ramp * 16 + (c & 15) : c;
        var body = Body.Read(HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR")).Read(41), 2);
        var frames = Terrain.Palace.PalaceTorturers.ReadFrames(HqrArchive.Open(Path.Combine(gameDirectory, "ANIM.HQR")).Read(301), body.Bones.Count);
        var (points, _) = Terrain.Palace.PalaceTorturers.Posed(body, frames[^1].Bones);
        var middle = points.Aggregate(Vector3.Zero, (a, b) => a + b) / points.Length;
        var reach = points.Max(q => (q - middle).Length());
        var scale = 340f / Math.Max(1f, reach);
        var m = new CarMesh("a Sphero, curled up", new[] { -1 });
        m.Light = 0.85f;
        var at = points.Select(q => m.P(0, (q - middle) * scale)).ToArray();
        foreach (var f in body.Faces.Where(f => f.Points.Length >= 3)) m.Raw(f.Points.Select(i => at[i]).ToArray(), Paint(f.Colour), false);
        foreach (var sp in body.Spheres) m.Sphere(at[sp.Point], Math.Max(8, (int)(sp.Radius * scale)), Paint(sp.Colour));
        return m.ToBody(header);
    }

    // The poker table: round, its top TableTop up and TableRadius round as it was -- green baize inside a padded leather rail, turned
    // round (its inner side, its rounded top, its outer side), a wooden apron under the rail, on a turned pedestal with a bell foot;
    // the pot's stacks of chips in the middle, a hand of cards before each of four places with one turned up and a stack of chips by
    // it, a bottle and two glasses of whisky
    // (bigger since 2026-11-16 -- the user: "The poker table looks too small against the other tables and with the three large NPCs sat at it")
    public const int TableTop = 600, TableRadius = 780;
    public static Body BuildPokerTable(byte[] header)
    {
        var m = new CarMesh("the poker table", new[] { -1 }) { Limit = 1100 };
        const int N = 20;
        Finish felt = new(8 * 16 + 4, 0.7f), leather = new(5 * 16 + 0, 0.75f), cardBack = AlleyRedF, cardFace = AlleyCreamF;
        // (the felt: a fan of triangles about the middle -- no face of more than a few points, and each far triangle drawn before
        // what stands on it)
        m.Light = felt.Light;
        var rim = m.Loop(0, new Vector3(0, TableTop, 0), new Vector3(TableRadius - 80, 0, 0), new Vector3(0, 0, TableRadius - 80), N);
        var mid = m.P(0, new Vector3(0, TableTop, 0));
        for (var i = 0; i < N; i++) m.Up(new[] { mid, rim[i], rim[(i + 1) % N] }, felt.Colour);
        // the rail and the apron under it
        AlleyLathe(m, Vector3.Zero, AY, AX, AZ, new[] { (TableRadius + 0f, TableTop - 14f), (TableRadius + 0f, TableTop + 24f), (TableRadius - 24f, TableTop + 42f), (TableRadius - 56f, TableTop + 42f), (TableRadius - 76f, TableTop + 28f), (TableRadius - 80f, TableTop + 0f) },
            N, (_, _) => leather);
        AlleyLathe(m, Vector3.Zero, AY, AX, AZ, new[] { (TableRadius - 30f, TableTop - 84f), (TableRadius - 12f, TableTop - 72f), (TableRadius - 12f, TableTop - 14f) }, N, (band, _) => band == 1 ? AlleyOakF : AlleyOakDarkF);
        // (the pedestal -- only as high as the camera can see of it under the table: from the room's camera everything of it over
        // about 150 up lies behind the felt, and as a box up to the table's underside its front, sorted by its middle as nearer than
        // the felt's far side, was drawn over the felt -- a brown slab standing on the green, found 2026-11-18)
        AlleyLathe(m, Vector3.Zero, AY, AX, AZ, new[] { (300f, 0f), (312f, 18f), (292f, 36f), (176f, 72f), (124f, 112f), (112f, 200f) }, 10, (band, _) => band < 2 ? AlleyOakDarkF : AlleyOakF);
        // (the pot: stacks of chips, red, white and gold, each a turned stack with a lighter top)
        Finish red = new(4 * 16 + 4, 1f), white = AlleyChalkF, gold = new(6 * 16 + 6, 1f);
        void Chips(Vector3 foot, float high, Finish f) => AlleyLathe(m, foot, AY, AX, AZ, new[] { (28f, 0f), (28f, high), (28f, high), (0f, high) }, 6, (band, _) => band < 2 ? f : new Finish(f.Colour + 2, f.Light * 0.8f));
        foreach (var (x, z, h, f) in new[] { (-40, 20, 70, red), (30, -30, 50, white), (60, 50, 90, gold), (-20, -70, 40, red), (-80, -20, 60, gold) })
            Chips(new Vector3(x, TableTop, z), h, f);
        // (a hand of cards face down before each place, and one turned up; a few chips by each)
        foreach (var (dx, dz) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0) })
        {
            var (cx, cz) = (dx * (TableRadius - 260f), dz * (TableRadius - 260f));
            var (ux, uz) = (dz * 1f, -dx * 1f);   // across the place
            for (var k = -1; k <= 1; k++)
            {
                var o = new Vector3(cx + ux * k * 64, TableTop + 4, cz + uz * k * 64);
                var a = new Vector3(ux * 30 + dx * 44, 0, uz * 30 + dz * 44);
                var b = new Vector3(ux * 30 - dx * 44, 0, uz * 30 - dz * 44);
                HotelKit.Face(m, k == 1 ? cardFace : cardBack, AY, o + a, o + b, o - a, o - b);
            }
            Chips(new Vector3(cx + ux * 170 - dx * 30, TableTop, cz + uz * 170 - dz * 30), 40, dx + dz > 0 ? red : white);
        }
        // (a bottle by the pot, and a glass of whisky at two places)
        AlleyLathe(m, new Vector3(150, TableTop, -140), AY, AX, AZ, new[] { (30f, 0f), (30f, 150f), (12f, 210f), (12f, 280f), (16f, 284f), (0f, 296f) }, 6, (band, _) => band >= 3 ? AlleyGoldF : AlleyGlassGreenF, 0.5f);
        foreach (var (x, z) in new[] { (-190f, 330f), (360f, -150f) })
            AlleyLathe(m, new Vector3(x, TableTop, z), AY, AX, AZ, new[] { (19f, 0f), (24f, 62f), (24f, 62f), (0f, 58f) }, 5, (band, _) => band < 2 ? AlleyGlassClearF : new Finish(6 * 16 + 5, 1f), 0.5f);
        return m.ToBody(header);
    }

    // The giant lever, up or thrown down toward the bowler (+z): a cast iron housing on a bevelled plinth, bolted at its corners, a
    // brass maker's plate on its front; on it the winding drum the pins' chains run to, flanged, on brass hubs; and out of the drum's
    // middle the arm -- a rubber boot at its foot, a tapered steel bar, a brass collar, a black grip under the knob -- with a red knob
    // on the end. The stand's measures, the arm's foot (0, 500, 0) and its end, up and down, and the knob's size as they were
    private static Body BuildLever(byte[] header, bool down)
    {
        var m = new CarMesh(down ? "the giant lever, pulled" : "the giant lever", new[] { -1 }) { Limit = 1100 };
        // the plinth and the housing on it
        HotelKit.BevelBox(m, new Vector3(0, 45, 0), new Vector3(700, 90, 500), 20, AlleyIronDarkF, AlleyIronF);
        HotelKit.BevelBox(m, new Vector3(0, 240, 0), new Vector3(560, 300, 400), 28, AlleyIronF, AlleySteelF);
        // (its bolts: the plinth's corners, and the corners of the housing's front and side)
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            AlleyStud(m, new Vector3(sx * 314, 90, sz * 214), AY, 20, AlleySteelF, 5);
        foreach (var (su, y) in new[] { (-1f, 130f), (1f, 130f), (-1f, 322f), (1f, 322f) })
        {
            AlleyStud(m, new Vector3(su * 214, y, 200), AZ, 17, AlleySteelF, 5);
            AlleyStud(m, new Vector3(280, y, su * 134), AX, 17, AlleySteelF, 5);
            AlleyStud(m, new Vector3(-280, y, su * 134), -AX, 17, AlleySteelF, 5);
        }
        // (the maker's plate: brass, a brighter field in a darker edge)
        HotelKit.HardBox(m, new Vector3(0, 226, 203), new Vector3(250, 112, 6), AlleyBrassDarkF);
        HotelKit.Face(m, AlleyBrassF, AZ, new(-108, 187, 207), new(108, 187, 207), new(108, 265, 207), new(-108, 265, 207));
        // the winding drum across the housing's top, round the arm's foot: its barrel between two flanges, a brass hub at each end
        var foot = new Vector3(0, 500, 0);
        AlleyLathe(m, foot, AX, AY, AZ,
            new[] { (0f, -142f), (110f, -142f), (110f, -142f), (110f, -118f), (110f, -118f), (92f, -118f), (92f, -118f), (92f, 118f), (92f, 118f), (110f, 118f), (110f, 118f), (110f, 142f), (110f, 142f), (0f, 142f) },
            10, (band, _) => band is 6 ? AlleySteelF : band is 4 or 8 ? AlleyIronDarkF : AlleyIronF);
        AlleyLathe(m, foot, AX, AY, AZ, new[] { (0f, -166f), (30f, -166f), (46f, -156f), (46f, -156f), (46f, -142f) }, 8, (_, _) => AlleyBrassF);
        AlleyLathe(m, foot, AX, AY, AZ, new[] { (46f, 142f), (46f, 156f), (46f, 156f), (30f, 166f), (0f, 166f) }, 8, (_, _) => AlleyBrassF);
        // the arm, from the drum's barrel to the knob
        var tip = down ? new Vector3(0, 650, 1250) : new Vector3(0, 1900, -250);
        var way = Vector3.Normalize(tip - foot);
        var length = (tip - foot).Length();
        float collar = length * 0.36f, grip = length - 340;
        AlleyLathe(m, foot, way, AX, Vector3.Cross(way, AX),
            new[] { (54f, 88f), (54f, 132f), (38f, 172f), (34f, collar - 30), (46f, collar - 30), (46f, collar + 30), (33f, collar + 30), (30f, grip), (38f, grip), (38f, length - 100) },
            8, (band, _) => band < 2 ? AlleyBlackF : band is 3 or 4 or 5 ? AlleyBrassF : band >= 7 ? AlleyBlackF : AlleyChromeF);
        HotelKit.Orb(m, tip, 110, AlleyRedBrightF, 10, 6);
        return m.ToBody(header);
    }
    public static Body BuildLeverUp(byte[] header) => BuildLever(header, false);
    public static Body BuildLeverDown(byte[] header) => BuildLever(header, true);
}

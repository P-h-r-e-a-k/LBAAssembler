using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Stella Entities' corridors' own things (the quality sweep, 2026-12-09: the back corridor of the booths, scene 395, and the way in from
// the lift, scene 390, stood bare -- nothing on the walls, nothing standing in them). On an entity of their own (CitadelProps.InstallOwn),
// in the club's own finishes (the hall's brass, crimson velvet and dark wood: CitadelProps.ClubKit). A wall piece's back is on z 0, its
// face +z; a standing thing stands on the floor at its origin, its front +z. Each has a box of its own, in the room's axes for the one way
// it is placed (the engine never turns a box with its actor) -- a wall piece's thin and wholly in front of its wall, so the wall's bricks
// aren't drawn over it:
//   - LampEast, LampSouth: the hall's wall lamp (a brass rosette and swan-neck arm, a white glass globe with a green band, a finial), for a
//     wall facing east and one facing south;
//   - Star1-3: over a booth's way in, a gilt five-pointed star, faceted, on a crimson medallion in a gilt rim, the booth's number on a brass
//     plate under it;
//   - Bench: a banquette against the wall -- a dark wood plinth and back, a crimson seat, two buttoned back pads, rolled arms, a brass rail;
//   - IceTable: a small round pedestal table, on it a silver ice bucket with a bottle in it and two glasses;
//   - Palm: a potted palm in a brass urn, nine arching fronds (each a rib and two blades, its upper and under sides of their own points);
//   - Rope: a velvet rope hung between two brass posts; RopeRun: the way in's balustrade -- a brass lamp standard with a globe, a post
//     either side of it, a velvet rope hung from each post to it;
//   - PosterFranco, PosterBunny, PosterPair, PosterSup: the office's posters of the performers (StellaPosters.Poster) for these walls --
//     the Franco and the rabbibunny and the Sup in pink each alone, the Grobo and the Quetch together;
//   - Sign: the club's name over the lift -- STELLA in pink neon on a crimson board in a gilt frame, a gilt star at each end, a row of
//     bulbs round it;
//   - Podium: the doorman's stand -- a dark wood lectern, a gilt-framed velvet panel with a star on its front, an open book on its slope, a
//     little brass lamp with a green shade.
internal static class StellaWingProps
{
    public const int LampEast = 1, LampSouth = 2, Star1 = 3, Star2 = 4, Star3 = 5, Bench = 6, IceTable = 7, Palm = 8, Rope = 9,
        PosterFranco = 10, PosterBunny = 11, PosterPair = 12, PosterSup = 13, RopeRun = 14, Sign = 15, Podium = 16;

    // a wall lamp's rosette over the floor; a star's middle over the floor; a poster's foot over the floor
    public const int LampHigh = 1620, StarHigh = 2330, PosterFoot = 1400;
    // the rope's posts' tops; the rope's length between its posts; the balustrade's posts either side of its lamp standard
    public const float PostTop = 880, RopeLong = 900, RunHalf = 1060, StandardTop = 1210;
    public const float BenchLong = 1150, BenchDeep = 400, SignWide = 2100, SignLow = 1560, SignHigh = 2260;

    // (the palette's ramps, lit: a face's light takes it up to nine steps along its ramp -- each base low enough to stay in it)
    private static readonly Finish Brass = new(99, 1f), Gilt = new(100, 1f), GiltShade = new(98, 0.9f), Velvet = new(67, 1f), VelvetDeep = new(66, 0.95f),
        Wood = new(18, 1f), WoodWarm = new(20, 1f), Glass = new(59, 0.44f), GlassBand = new(138, 0.5f), Steel = new(51, 1f), Cream = new(35, 0.9f),
        Leaf = new(131, 0.9f), LeafDark = new(129, 0.7f), Bark = new(21, 0.8f), Soil = new(17, 0.4f), BottleGreen = new(129, 0.6f), Wine = new(105, 0.5f);
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    private const string What = "Stella Entities' corridors";
    // (the posters' cast: StellaPerformers.All's, each with a key of the stage routine -- 0 hands on hips, 22 arms up)
    private static readonly (int Who, int Key)[] Franco = { (5, 22) }, Bunny = { (1, 0) }, Pair = { (0, 0), (2, 22) }, Sup = { (4, 22) };

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own(string gameDirectory)
    {
        // (the performers' bodies and the sign's neon: made when a body is first built -- once a run, CitadelProps.InstallOwn)
        var made = new Lazy<byte[][]>(() =>
        {
            StellaPosters.Install(gameDirectory);
            var bodies = HqrArchive.Open(Path.Combine(gameDirectory, "BODY.HQR"));
            return StellaPerformers.All.Select(s => StellaPerformers.Make(s, bodies.Read(s.Source))).ToArray();
        });
        var neon = new Lazy<int>(() => Citadel.CitadelMuseum.Nearest(HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(0), 255, 90, 200));
        short S(float v) => (short)MathF.Round(v);
        float wideOne = StellaPosters.SideWide / 2, widePair = StellaPosters.BackWide / 2, tall = StellaPosters.High;
        return new (int, string, Func<byte[], Body>, short[]?)[]
        {
            (LampEast, "a wall lamp, on a wall facing east", BuildLamp, new short[] { 0, LampHigh - 100, -150, 300, LampHigh + 560, 150 }),
            (LampSouth, "a wall lamp, on a wall facing south", BuildLamp, new short[] { -150, LampHigh - 100, 0, 150, LampHigh + 560, 300 }),
            (Star1, "the first booth's star", h => BuildStar(h, 1), new short[] { 0, -420, -240, 70, 240, 240 }),
            (Star2, "the second booth's star", h => BuildStar(h, 2), new short[] { 0, -420, -240, 70, 240, 240 }),
            (Star3, "the third booth's star", h => BuildStar(h, 3), new short[] { 0, -420, -240, 70, 240, 240 }),
            (Bench, "the back corridor's banquette", BuildBench, new short[] { 0, 0, S(-BenchLong / 2 - 10), S(BenchDeep + 10), 950, S(BenchLong / 2 + 10) }),
            (IceTable, "a table with an ice bucket", BuildIceTable, new short[] { -270, 0, -270, 270, 1000, 270 }),
            (Palm, "a potted palm", BuildPalm, new short[] { -190, 0, -190, 190, 700, 190 }),
            (Rope, "a velvet rope on two brass posts", BuildRope, new short[] { S(-RopeLong / 2 - 126), 0, -126, S(RopeLong / 2 + 126), S(PostTop + 10), 126 }),
            (PosterFranco, "the corridor's poster of the Franco", h => StellaPosters.Poster(h, made.Value, Franco, StellaPosters.SideWide), new short[] { 0, 0, S(-wideOne), 60, S(tall), S(wideOne) }),
            (PosterBunny, "the corridor's poster of the rabbibunny", h => StellaPosters.Poster(h, made.Value, Bunny, StellaPosters.SideWide), new short[] { 0, 0, S(-wideOne), 60, S(tall), S(wideOne) }),
            (PosterPair, "the corridor's poster of the Grobo and the Quetch", h => StellaPosters.Poster(h, made.Value, Pair, StellaPosters.BackWide), new short[] { S(-widePair), 0, 0, S(widePair), S(tall), 60 }),
            (PosterSup, "the way in's poster of the Sup in pink", h => StellaPosters.Poster(h, made.Value, Sup, StellaPosters.SideWide), new short[] { 0, 0, S(-wideOne), 60, S(tall), S(wideOne) }),
            (RopeRun, "the way in's balustrade: a lamp standard, two posts, two velvet ropes", BuildRopeRun, new short[] { S(-RunHalf - 126), 0, -130, S(RunHalf + 126), S(StandardTop + 430), 130 }),
            (Sign, "the club's name over the lift", h => BuildSign(h, neon.Value), new short[] { S(-SignWide / 2), S(SignLow - 40), 0, S(SignWide / 2), S(SignHigh + 40), 80 }),
            (Podium, "the doorman's stand", BuildPodium, new short[] { -190, 0, -240, 190, 1010, 240 }),
        };
    }
    // (each body with its name, for the preview tool: clubpreview)
    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies(string gameDirectory) => Own(gameDirectory).Select(b => (b.Item1, b.Item2, b.Item3));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own(gameDirectory)).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own(gameDirectory)).Entity;

    // ---- where they go (x, height over the floor, z, the way they face: 0 south, 1024 east)
    // Scene 395, the back corridor: its west wall's face (x), its north end wall's (z), the booths' middles along it
    public static IEnumerable<(int Generic, int X, int Up, int Z, int Beta)> Wing()
    {
        const int Face = StellaEntities.WingCorrX0 * 512 + 4, End = StellaEntities.WingCorrZ0 * 512 + 4;
        int mid = (StellaEntities.WingCorrX0 + StellaEntities.WingCorrX1 + 1) * 256;
        var rooms = StellaEntities.WingRooms;
        // (the walls between the booths' ways in: each one's middle)
        int Pier(int k) => (rooms[k].Z0 + 1 + rooms[k + 1].Z1) * 256;
        // the stars over the booths' ways in, the first booth the first met from the door
        for (var k = 0; k < rooms.Length; k++) yield return (Star1 + k, Face, StarHigh, StellaRooms.BoothMid(rooms[k].Z0, rooms[k].Z1), 1024);
        // a poster on each wall between two booths, a lamp either side of it; a banquette under the one, the table under the other
        yield return (PosterBunny, Face, PosterFoot, Pier(0), 1024);
        yield return (PosterFranco, Face, PosterFoot, Pier(1), 1024);
        foreach (var k in new[] { 0, 1 })
            foreach (var s in new[] { -590, 590 })
                yield return (LampEast, Face, 0, Pier(k) + s, 1024);
        yield return (Bench, Face, 0, Pier(0), 1024);
        yield return (IceTable, Face + 300, 0, Pier(1), 1024);
        // a lamp between the first booth and the doorway
        yield return (LampEast, Face, 0, (rooms[0].Z1 * 512 + StellaRooms.WingDoorZ - 520) / 2, 1024);
        // the end wall: the two performers' poster between two lamps, a velvet rope before it, a palm in each corner
        yield return (PosterPair, mid, PosterFoot, End, 0);
        foreach (var s in new[] { -840, 840 }) yield return (LampSouth, mid + s, 0, End, 0);
        yield return (Rope, mid, 0, End + 400, 0);
        foreach (var s in new[] { -1, 1 }) yield return (Palm, mid + s * 780, 0, End + 250, 0);
    }

    // Scene 390, the way in: the corridor's rims (its north one's and its south one's middle lines, the cells of each), the lift's foot's
    // north wall's face (z) and its west wall's (x)
    public static IEnumerable<(int Generic, int X, int Up, int Z, int Beta)> WayIn(int railX0, int railX1, int northZ, int southZ, int footX0, int footX1, int footZ0, int corridorZ0)
    {
        // the balustrade: two runs along each rim (on the rim's top, a layer over the floor)
        float span = railX1 - railX0, room = span - 2 * (2 * RunHalf + 252);
        if (room >= 0)
        {
            int first = (int)(railX0 + room / 3 + RunHalf + 126), second = (int)(railX1 - room / 3 - RunHalf - 126);
            foreach (var z in new[] { northZ, southZ })
                foreach (var x in new[] { first, second })
                    yield return (RopeRun, x, 256, z, 0);
        }
        int faceZ = footZ0 * 512 + 4, faceX = footX0 * 512 + 4, across = (footX0 + footX1 + 1) * 256, along = (footZ0 + corridorZ0) * 256;
        // the lift's foot: the club's name over the lift, a palm in each corner by it
        yield return (Sign, across, 0, faceZ, 0);
        foreach (var s in new[] { -1, 1 }) yield return (Palm, across + s * ((footX1 + 1 - footX0) * 256 - 260), 0, faceZ + 250, 0);
        // its west wall: a poster between two lamps
        yield return (PosterSup, faceX, PosterFoot, along, 1024);
        foreach (var s in new[] { -640, 640 }) yield return (LampEast, faceX, 0, along + s, 1024);
        // the doorman's stand by the hall's door, on the corridor's north side off the carpet, its front to whoever comes from the lift
        yield return (Podium, railX0 + 620, 0, northZ + 512, 1024);
    }

    // ---- the pieces
    // a five-pointed star facing +z, faceted: ten facets up to a raised middle, each its own points, lit and shaded turn about
    private static void Star(CarMesh m, Vector3 c, float r, float inner, float rise)
    {
        var apex = c + Z * rise;
        Vector3 At(int k) { var a = MathF.PI / 2 + k * MathF.PI / 5; var rr = k % 2 == 0 ? r : inner; return c + new Vector3(MathF.Cos(a) * rr, MathF.Sin(a) * rr, 0); }
        for (var k = 0; k < 10; k++)
        {
            Vector3 p = At(k), q = At(k + 1);
            var n = Vector3.Normalize(Vector3.Cross(q - p, apex - p));
            if (n.Z < 0) n = -n;
            HotelKit.Face(m, k % 2 == 0 ? Gilt : GiltShade, n, p, q, apex);
        }
    }

    // a round rope along `path` (0-1), its points shared: lit smoothly round and along
    private static void Tube(CarMesh m, Func<float, Vector3> path, float r, int segs, int sides, Finish f)
    {
        m.Light = f.Light;
        var rings = new int[segs + 1][];
        for (var i = 0; i <= segs; i++)
        {
            var t = (float)i / segs;
            var p = path(t);
            var tangent = Vector3.Normalize(path(MathF.Min(1, t + 0.02f)) - path(MathF.Max(0, t - 0.02f)));
            var u = Vector3.Normalize(Vector3.Cross(tangent, Z));
            rings[i] = Enumerable.Range(0, sides).Select(j => { var a = j * MathF.Tau / sides; return m.P(0, p + (u * MathF.Cos(a) + Z * MathF.Sin(a)) * r); }).ToArray();
        }
        for (var i = 0; i < segs; i++)
            for (var j = 0; j < sides; j++)
                m.Out(new[] { rings[i][j], rings[i][(j + 1) % sides], rings[i + 1][(j + 1) % sides], rings[i + 1][j] }, f.Colour, (path((float)i / segs) + path((float)(i + 1) / segs)) / 2);
    }

    // a velvet rope hung from a to b, sagging `sag` in its middle, a brass sleeve and hook at each end
    private static void HungRope(CarMesh m, Vector3 a, Vector3 b, float sag)
    {
        Tube(m, t => Vector3.Lerp(a, b, t) - Y * (sag * 4 * t * (1 - t)), 30, 8, 6, Velvet);
        foreach (var (end, t) in new[] { (a, 0.06f), (b, 0.94f) })
        {
            var at = Vector3.Lerp(a, b, t) - Y * (sag * 4 * t * (1 - t));
            HotelKit.Rod(m, end, at, 38, Brass, 6);
        }
    }

    // a brass post: a domed foot, a slim shaft, a collar and a ball under its top
    private static void Post(CarMesh m, Vector3 foot, float top) =>
        HotelKit.Turned(m, foot, new[]
        {
            (0f, 0f), (120f, 0f), (126f, 10f), (112f, 34f), (62f, 58f), (28f, 88f), (22f, top - 150), (40f, top - 132), (46f, top - 112), (40f, top - 92), (24f, top - 76),
            (44f, top - 52), (56f, top - 26), (46f, top - 6), (0f, top + 8),
        }, 8, Brass);

    // a lamp's globe on its brass cup at `cup`: white glass, a green band at its waist, a brass finial
    private static void Globe(CarMesh m, Vector3 cup)
    {
        HotelKit.Turned(m, cup, new[] { (0f, 0f), (30f, 0f), (75f, 35f), (85f, 65f) }, 8, Brass);
        var glass = new (float R, float Y)[] { (85, 65), (125, 110), (140, 170), (140, 220), (122, 285), (75, 335), (40, 345) };
        HotelKit.Lathe(m, cup, Y, X, Z, glass, 10, k => k == 2 ? GlassBand : Glass);
        HotelKit.Turned(m, cup + new Vector3(0, 345, 0), new[] { (0f, 0f), (38f, 0f), (16f, 45f), (0f, 80f) }, 6, Brass);
    }

    // ---- the bodies
    // The hall's wall lamp (CitadelProps.ClubGlobeLamp's own shape): a round brass rosette on the wall, a swan-neck arm, the globe
    private static Body BuildLamp(byte[] header)
    {
        var m = new CarMesh("Stella Entities' wall lamp", new[] { -1 });
        float high = LampHigh;
        HotelKit.Lathe(m, new Vector3(0, high, 0), Z, X, Y, new[] { (95f, 0f), (95f, 18f), (70f, 34f), (30f, 48f), (0f, 52f) }, 8, _ => Brass);
        HotelKit.Rod(m, new Vector3(0, high, 40), new Vector3(0, high + 120, 225), 22, Brass);
        Globe(m, new Vector3(0, high + 125, 240));
        return m.ToBody(header);
    }

    // A booth's star: its middle at the origin, on the wall
    private static Body BuildStar(byte[] header, int number)
    {
        var m = new CarMesh("a booth's star", new[] { -1 });
        // the medallion: a gilt rim -- a rounded moulding -- round a crimson field
        HotelKit.Lathe(m, Vector3.Zero, Z, X, Y, new[] { (236f, 0f), (236f, 22f), (214f, 46f), (186f, 34f), (186f, 30f), (0f, 30f) }, 12, k => k >= 4 ? VelvetDeep : Gilt);
        Star(m, new Vector3(0, 0, 32), 160, 64, 46);
        // the number's plate under it: brass, bevelled, its digit dark
        HotelKit.BevelBox(m, new Vector3(0, -330, 16), new Vector3(190, 150, 32), 12, Brass);
        var cols = HotelProps.TextColumns(number.ToString());
        const float px = 20;
        HotelProps.TextOn(m, number.ToString(), px, (c, r) => new Vector3(-cols * px / 2 + c * px, -330 + 2.5f * px - r * px, 34), 1 * 16 + 2, new Vector3(0, -330, 100000));
        return m.ToBody(header);
    }

    // The banquette: its back against the wall (z 0), its length along x
    private static Body BuildBench(byte[] header)
    {
        // (our own engine's 1,100 points, as the posters': the club is only LBA Racing Adventure's)
        var m = new CarMesh("Stella Entities' banquette", new[] { -1 }) { Limit = 1100 };
        float half = BenchLong / 2;
        // the plinth and the back board: dark wood, bevelled
        HotelKit.BevelBox(m, new Vector3(0, 90, BenchDeep / 2 + 10), new Vector3(BenchLong, 180, BenchDeep - 20), 16, Wood);
        HotelKit.BevelBox(m, new Vector3(0, 560, 40), new Vector3(BenchLong, 760, 80), 18, Wood);
        // the seat: one long crimson cushion; the back: two pads, each with four brass buttons
        HotelKit.Cushion(m, new Vector3(0, 285, BenchDeep / 2 + 30), new Vector3(half - 70, 105, BenchDeep / 2 - 30), 4, Velvet, 12, 5);
        foreach (var s in new[] { -1f, 1f })
        {
            var pad = new Vector3(s * (half - 70) / 2, 650, 112);
            HotelKit.Cushion(m, pad, new Vector3((half - 70) / 2 - 12, 240, 52), 3.5f, VelvetDeep, 10, 5);
            foreach (var (bx, by) in new[] { (-110f, 90f), (110f, 90f), (-110f, -90f), (110f, -90f) })
                HotelKit.Orb(m, pad + new Vector3(bx, by, 50), 16, Brass, 5, 3);
        }
        // the arms: a wood end, a velvet roll along its top, a brass boss on the roll's front
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3(s * (half - 35), 330, BenchDeep / 2 + 10), new Vector3(70, 300, BenchDeep - 20), 12, Wood);
            HotelKit.Rod(m, new Vector3(s * (half - 35), 500, 70), new Vector3(s * (half - 35), 500, BenchDeep + 6), 46, Velvet, 8);
            HotelKit.Orb(m, new Vector3(s * (half - 35), 500, BenchDeep + 10), 22, Brass, 6, 3);
        }
        // a brass rail along the back's top, a brass strip along the plinth's foot
        HotelKit.Rod(m, new Vector3(-half + 10, 952, 44), new Vector3(half - 10, 952, 44), 24, Brass, 6);
        HotelKit.Rod(m, new Vector3(-half + 20, 22, BenchDeep + 2), new Vector3(half - 20, 22, BenchDeep + 2), 14, Brass, 5);
        return m.ToBody(header);
    }

    // The table: a brass pedestal, a round dark wood top with a brass rim; the ice bucket, the bottle leaning in it, two glasses
    private static Body BuildIceTable(byte[] header)
    {
        var m = new CarMesh("a table with an ice bucket", new[] { -1 });
        (float, float)[] table = { (0, 0), (190, 0), (196, 14), (160, 40), (46, 74), (34, 110), (34, 520), (62, 566), (236, 596), (262, 604), (266, 622), (256, 640), (0, 646) };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, table, 12, k => k is 8 or 11 ? Wood : Brass);
        // the bucket: silver, a rolled rim, a ring handle each side; ice heaped in it
        var bucket = new Vector3(-50, 646, -20);
        (float, float)[] pail = { (0, 0), (74, 0), (80, 8), (104, 176), (116, 186), (118, 200), (108, 206), (96, 196), (0, 190) };
        HotelKit.Lathe(m, bucket, Y, X, Z, pail, 10, k => k == 7 ? Glass : Steel);
        foreach (var s in new[] { -1f, 1f }) HotelKit.Orb(m, bucket + new Vector3(s * 116, 150, 0), 20, Brass, 5, 3);
        foreach (var (ix, iz, ir) in new[] { (40f, 30f, 30f), (-46f, 20f, 28f), (10f, -50f, 30f), (-20f, 56f, 26f) })
            HotelKit.Orb(m, bucket + new Vector3(ix, 204, iz), ir, Glass, 5, 3, 0.8f);
        // the bottle, leaning out of the ice: dark green glass, gold foil on its neck
        var lean = Vector3.Normalize(new Vector3(0.42f, 0.9f, 0.1f));
        var u = Vector3.Normalize(Vector3.Cross(lean, Z));
        var v = Vector3.Cross(lean, u);
        (float, float)[] bottle = { (0, 0), (36, 0), (38, 12), (38, 170), (30, 215), (15, 262), (14, 330), (19, 334), (19, 350), (0, 352) };
        HotelKit.Lathe(m, bucket + new Vector3(-20, 70, 0), lean, u, v, bottle, 8, k => k >= 5 ? Gilt : BottleGreen);
        // the glasses: a foot, a stem, a bowl, the wine in it
        foreach (var at in new[] { new Vector3(150, 646, 60), new Vector3(60, 646, 170) })
            HotelKit.Lathe(m, at, Y, X, Z, new[] { (0f, 0f), (30f, 0f), (30f, 5f), (6f, 12f), (6f, 86f), (26f, 112f), (33f, 182f), (27f, 176f), (0f, 172f) }, 6, k => k == 7 ? Wine : Glass);
        return m.ToBody(header);
    }

    // The palm: a brass urn, a ringed trunk, nine fronds arching out of its crown
    private static Body BuildPalm(byte[] header)
    {
        var m = new CarMesh("a potted palm", new[] { -1 });
        (float, float)[] urn = { (0, 0), (118, 0), (128, 14), (106, 42), (96, 70), (150, 210), (176, 300), (188, 314), (188, 338), (172, 344), (160, 332), (0, 328) };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, urn, 10, k => k == 10 ? Soil : Brass);
        (float, float)[] trunk = { (42, 320), (36, 470), (44, 482), (34, 640), (42, 652), (30, 800), (36, 812), (24, 950), (0, 962) };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, trunk, 6, _ => Bark);
        var crown = new Vector3(0, 940, 0);
        for (var k = 0; k < 7; k++)
            Frond(m, crown, k * MathF.Tau / 7 + 0.3f, 560 + 70 * (k % 3), 820 + 60 * (k % 2), 1050 + 40 * (k % 3), 105, 5);
        // (two young ones, nearly upright, in the crown's middle)
        Frond(m, crown, 1.2f, 260, 760, 320, 70, 4);
        Frond(m, crown, 4.1f, 300, 700, 300, 74, 4);
        return m.ToBody(header);
    }

    // a frond from the crown out along `angle`: its rib reaching `reach` out, rising `lift` and drooping `droop` (over its length, squared);
    // a blade either side of the rib, hanging a little; its upper side and its under side each of their own points (a sheet of shared
    // points seen from both sides has no light: its faces' normals cancel), its segments in two greens turn about, as leaflets
    private static void Frond(CarMesh m, Vector3 crown, float angle, float reach, float lift, float droop, float wide, int segs)
    {
        var dir = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        var side = new Vector3(-dir.Z, 0, dir.X);
        Vector3 Rib(float t) => crown + dir * (reach * t) + Y * (lift * t - droop * t * t);
        float Wide(float t) => wide * MathF.Sin(MathF.PI * (0.1f + 0.9f * t));
        foreach (var under in new[] { false, true })
        {
            m.Light = under ? LeafDark.Light : Leaf.Light;
            var rib = new int[segs + 1]; var l = new int[segs + 1]; var r = new int[segs + 1];
            for (var i = 0; i <= segs; i++)
            {
                var t = (float)i / segs;
                var p = Rib(t);
                var w = Wide(t);
                rib[i] = m.P(0, p);
                if (i == segs) continue;
                l[i] = m.P(0, p - side * w - Y * (w * 0.5f));
                r[i] = m.P(0, p + side * w - Y * (w * 0.5f));
            }
            for (var i = 0; i < segs; i++)
            {
                var colour = under ? LeafDark.Colour : i % 2 == 0 ? Leaf.Colour : Leaf.Colour - 1;
                var mid = (Rib((float)i / segs) + Rib((float)(i + 1) / segs)) / 2;
                // (each blade faces up and out to its own side; the under sides the other way)
                foreach (var (edge, s) in new[] { (l, -1f), (r, 1f) })
                {
                    var towards = mid + (Y * 2 + side * s) * (under ? -1000 : 1000);
                    if (i == segs - 1) m.In(new[] { rib[i], edge[i], rib[i + 1] }, colour, towards);
                    else m.In(new[] { rib[i], rib[i + 1], edge[i + 1], edge[i] }, colour, towards);
                }
            }
        }
    }

    // The rope: two posts RopeLong apart along x, the velvet rope hung between their collars
    private static Body BuildRope(byte[] header)
    {
        var m = new CarMesh("a velvet rope on two brass posts", new[] { -1 });
        foreach (var s in new[] { -1f, 1f }) Post(m, new Vector3(s * RopeLong / 2, 0, 0), PostTop);
        HungRope(m, new Vector3(-RopeLong / 2 + 30, PostTop - 110, 0), new Vector3(RopeLong / 2 - 30, PostTop - 110, 0), 190);
        return m.ToBody(header);
    }

    // The balustrade's run: a lamp standard at the origin -- a brass column on a domed foot, a collar where the ropes hang, the globe on
    // its cup -- a post RunHalf either side of it, a rope from each post's collar to the standard's
    private static Body BuildRopeRun(byte[] header)
    {
        var m = new CarMesh("the way in's balustrade", new[] { -1 }) { Limit = 1100 };
        float top = StandardTop;
        HotelKit.Turned(m, Vector3.Zero, new[]
        {
            (0f, 0f), (136f, 0f), (142f, 12f), (124f, 40f), (66f, 70f), (34f, 104f), (28f, PostTop - 150), (48f, PostTop - 128), (54f, PostTop - 110), (48f, PostTop - 92),
            (28f, PostTop - 70), (24f, top - 60), (40f, top - 40), (46f, top - 20), (30f, top),
        }, 8, Brass);
        Globe(m, new Vector3(0, top - 30, 0));
        foreach (var s in new[] { -1f, 1f })
        {
            Post(m, new Vector3(s * RunHalf, 0, 0), PostTop);
            HungRope(m, new Vector3(s * (RunHalf - 30), PostTop - 110, 0), new Vector3(s * 40, PostTop - 110, 0), 210);
        }
        return m.ToBody(header);
    }

    // The sign: on the wall (z 0), its middle over the origin, SignLow to SignHigh over the floor
    private static Body BuildSign(byte[] header, int neon)
    {
        var m = new CarMesh("Stella Entities' sign", new[] { -1 }) { Limit = 1100 };
        float midY = (SignLow + SignHigh) / 2, hw = SignWide / 2, hh = (SignHigh - SignLow) / 2;
        // the board: crimson, bevelled; a gilt moulding round it
        HotelKit.BevelBox(m, new Vector3(0, midY, 26), new Vector3(SignWide - 40, SignHigh - SignLow - 40, 52), 14, VelvetDeep);
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, midY, 40), hw - 56, hh - 56, new[] { (0f, 14f), (0f, 30f), (14f, 46f), (34f, 50f), (50f, 36f), (56f, 10f) }, Gilt);
        // the name, in neon: each run of a letter's pixels a tube's face, glowing
        const string name = "STELLA";
        const float px = 58;
        var cols = HotelProps.TextColumns(name);
        HotelProps.TextOn(m, name, px, (c, r) => new Vector3(-cols * px / 2 + c * px, midY + 2.5f * px - r * px, 56), neon, new Vector3(0, midY, 100000));
        // a gilt star at each end
        foreach (var s in new[] { -1f, 1f }) Star(m, new Vector3(s * (hw - 170), midY, 54), 120, 48, 40);
        // the bulbs round it: along its top and its foot, up its ends
        var bulbs = new List<Vector3>();
        // (on the moulding's crown, proud of it)
        for (var k = 0; k < 9; k++) { var x = -hw + 30 + k * (SignWide - 60) / 8; bulbs.Add(new Vector3(x, SignHigh - 26, 96)); bulbs.Add(new Vector3(x, SignLow + 26, 96)); }
        for (var k = 1; k <= 2; k++) { var y = SignLow + 26 + k * (SignHigh - SignLow - 52) / 3; bulbs.Add(new Vector3(-hw + 30, y, 96)); bulbs.Add(new Vector3(hw - 30, y, 96)); }
        foreach (var b in bulbs) HotelKit.Orb(m, b, 30, Glass, 5, 3);
        return m.ToBody(header);
    }

    // The doorman's stand: its front (+z) towards whoever comes in, the doorman behind it
    private static Body BuildPodium(byte[] header)
    {
        var m = new CarMesh("the doorman's stand", new[] { -1 });
        const float w = 420, d = 320, top = 880, rise = 120;
        // its foot and its body: dark wood, bevelled
        HotelKit.BevelBox(m, new Vector3(0, 30, 0), new Vector3(w + 50, 60, d + 50), 14, Wood);
        HotelKit.BevelBox(m, new Vector3(0, 60 + (top - 60) / 2, 0), new Vector3(w, top - 60, d), 16, WoodWarm);
        // the front: a velvet panel in a gilt moulding, a star on it
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, 470, d / 2 + 1), w / 2 - 70, 290, new[] { (0f, 10f), (10f, 24f), (26f, 20f), (36f, 0f) }, Gilt, VelvetDeep);
        Star(m, new Vector3(0, 500, d / 2 + 13), 96, 38, 30);
        // the slope: a desk rising towards the front, its faces each their own (the book lies on it, read from behind)
        float x0 = -w / 2 - 14, x1 = w / 2 + 14, z0 = -d / 2 - 14, z1 = d / 2 + 14, y0 = top, y1 = top + rise;
        var slope = Vector3.Normalize(new Vector3(0, z1 - z0, -(y1 - y0)));
        HotelKit.Face(m, Wood, slope, new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1));
        HotelKit.Face(m, Wood, Z, new Vector3(x0, top - 30, z1), new Vector3(x1, top - 30, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1));
        HotelKit.Face(m, Wood, -Z, new Vector3(x0, top - 30, z0), new Vector3(x1, top - 30, z0), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0));
        foreach (var x in new[] { x0, x1 })
            HotelKit.Face(m, Wood, x < 0 ? -X : X, new Vector3(x, top - 30, z0), new Vector3(x, top - 30, z1), new Vector3(x, y1, z1), new Vector3(x, y0, z0));
        // a brass lip along the slope's low edge, a brass rail along its high one
        HotelKit.Rod(m, new Vector3(x0 + 10, y0 + 14, z0 + 8), new Vector3(x1 - 10, y0 + 14, z0 + 8), 12, Brass, 5);
        HotelKit.Rod(m, new Vector3(x0 + 6, y1 + 10, z1 - 6), new Vector3(x1 - 6, y1 + 10, z1 - 6), 16, Brass, 6);
        // the book, open on the slope: two blocks of pages, a red ribbon down its middle
        Vector3 On(float x, float along, float off) => new Vector3(x, y0 + (y1 - y0) * along, z0 + (z1 - z0) * along) + slope * off;
        foreach (var s in new[] { -1f, 1f })
        {
            float a = s < 0 ? -150 : 6, b = s < 0 ? -6 : 150;
            HotelKit.Face(m, Cream, slope, On(a, 0.2f, 14), On(b, 0.2f, 14), On(b, 0.8f, 14), On(a, 0.8f, 14));
            HotelKit.Face(m, Cream, -Z, On(a, 0.2f, 0), On(b, 0.2f, 0), On(b, 0.2f, 14), On(a, 0.2f, 14));
            HotelKit.Face(m, Cream, s < 0 ? -X : X, On(s < 0 ? a : b, 0.2f, 0), On(s < 0 ? a : b, 0.8f, 0), On(s < 0 ? a : b, 0.8f, 14), On(s < 0 ? a : b, 0.2f, 14));
        }
        HotelKit.Face(m, Velvet, slope, On(-6, 0.16f, 15), On(6, 0.16f, 15), On(6, 0.8f, 15), On(-6, 0.8f, 15));
        // the lamp at the slope's high corner: a brass stem, a green glass shade
        var stem = new Vector3(x1 - 60, y1, z1 - 50);
        HotelKit.Turned(m, stem, new[] { (0f, 0f), (40f, 0f), (40f, 8f), (10f, 20f), (9f, 150f), (16f, 160f) }, 6, Brass);
        HotelKit.Lathe(m, stem + new Vector3(0, 160, 0), Y, X, Z, new[] { (16f, 0f), (70f, 10f), (74f, 26f), (50f, 62f), (20f, 76f), (0f, 78f) }, 8, _ => GlassBand);
        return m.ToBody(header);
    }
}

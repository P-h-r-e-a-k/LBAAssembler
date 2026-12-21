using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Library;

// Dottie's Reading Room's own bodies (DottieLibrary places them), on an entity of their own (CitadelProps.InstallOwn). Each stands on the
// floor at its origin, its front towards +z; a wall piece's back on z 0 (placed facing out of its wall: beta 0 on the north wall, 1024 on
// the west). Hard things have faces of their own corners, round ones share them (HotelKit, ModelKit), so the game's light shows their
// edges and their curves; what stands against a wall leaves out the faces the camera never sees there (Seen: the faces turned from it).
//   - Bookcases: walnut cases, their cornices stepped, full of books -- every book its own height, depth and cloth, gilt bands on some
//     spines, a stack lying flat here and there, an ornament on a shelf; two along the north wall, three along the west (the second with
//     the library ladder on its brass rail);
//   - Fireplace: the chimney breast in the north wall's middle, a carved walnut surround, the fire burning in its grate behind a brass
//     fender, the fire irons; on the mantel a carriage clock, two candlesticks and Dottie's rally cup; over it her rally map, framed;
//   - Window: a tall leaded window in the west wall, the School's star in its middle, red velvet curtains tied back, a cushioned seat;
//   - WingChair (oxblood leather), ClubChair (green velvet), Footstool, SideTable (a coffee pot and two cups on it),
//     FloorLamp (a fringed silk shade, lit);
//   - ReadingTable, its leather top, and TableTop: the banker's lamp, books stacked and one open, the inkwell, a magnifier, a rolled map;
//     TableChair, TableChairWest: library chairs (the second at the table's west end);
//   - Globe on its stand, Plant (a fern on a jardiniere stand), DoorPost (either side of the doorway in the east rim);
//   - CoffeeBook: THE book -- "Rally Pace Notes for Beginners", pale cloth, a coffee ring on its cover, the corner of Dottie's note
//     showing from its pages (CoffeeBookRead: the note taken);
//   - Plaque: the brass plate by the hall's door to the room (scene 27): "Dottie's Reading Room".
internal static partial class LibraryProps
{
    private const string What = "Dottie's Reading Room";
    public const int BookcaseN1 = 1, BookcaseN2 = 2, BookcaseW1 = 5, BookcaseW2 = 6, BookcaseW3 = 7,
        Fireplace = 9, Window = 10, WingChair = 11, ClubChair = 12, Footstool = 13, SideTable = 14, FloorLamp = 15, ReadingTable = 16,
        TableTop = 17, TableChair = 18, Globe = 19, Plant = 20, DoorPost = 21, CoffeeBook = 22, CoffeeBookRead = 23, Plaque = 24, TableChairWest = 25;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // the finishes (a colour near its ramp's start, the light carrying it up the ramp: RESS.HQR 42's ramps -- 1 dark browns, 2 tans to cream,
    // 3 greys, 4 reds, 5 red-browns, 6 olive-golds, 7 olive greens, 8 greens, 9 teal greens, 10 teals, 11 slates, 12 blues, 13 violet greys,
    // 14 warm greys)
    internal static readonly Finish Walnut = new(1 * 16 + 3, 0.85f), WalnutDark = new(1 * 16 + 1, 0.8f), WalnutTop = new(1 * 16 + 4, 0.8f),
        Oak = new(1 * 16 + 5, 0.85f), OakPale = new(1 * 16 + 6, 0.8f), Shadow = new(1 * 16 + 0, 0.35f), Brass = new(6 * 16 + 5, 0.95f),
        BrassDark = new(6 * 16 + 3, 0.95f), Gold = new(6 * 16 + 6, 0.9f), Iron = new(3 * 16 + 1, 0.6f), Steel = new(3 * 16 + 4, 0.8f),
        Oxblood = new(4 * 16 + 2, 0.85f), OxbloodDark = new(4 * 16 + 1, 0.7f), Velvet = new(8 * 16 + 2, 0.85f), VelvetDark = new(8 * 16 + 1, 0.7f),
        Curtain = new(4 * 16 + 1, 0.9f), Marble = new(14 * 16 + 6, 0.8f), MarbleDark = new(14 * 16 + 4, 0.75f), Slate = new(11 * 16 + 1, 0.6f),
        Paper = new(2 * 16 + 7, 0.6f), Cream = new(2 * 16 + 8, 0.6f), Plaster = new(2 * 16 + 5, 0.75f), Terracotta = new(5 * 16 + 4, 0.85f),
        Fern = new(8 * 16 + 4, 0.85f), FernDark = new(8 * 16 + 2, 0.8f), Enamel = new(12 * 16 + 4, 0.9f), China = new(2 * 16 + 9, 0.5f),
        GreenGlass = new(8 * 16 + 5, 0.9f), Cloth = new(2 * 16 + 6, 0.7f), Ocean = new(12 * 16 + 4, 0.8f), Land = new(2 * 16 + 5, 0.8f);
    // unlit: the fire, the lamps' glow, the window's glass, the map's paint, the gilt bands, the coffee's ring
    private const int FlameYellow = 15 * 16 + 5, FlameOrange = 15 * 16 + 2, FlameRed = 4 * 16 + 11, Ember = 15 * 16 + 1, Soot = 3 * 16 + 0,
        Glow = 2 * 16 + 14, GlowWarm = 6 * 16 + 13, GiltBand = 6 * 16 + 10;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (BookcaseN1, "a bookcase on the north wall", h => BuildBookcase(h, 11, 0, false)),
            (BookcaseN2, "the second bookcase on the north wall", h => BuildBookcase(h, 23, 0, false)),
            (BookcaseW1, "a bookcase on the west wall", h => BuildBookcase(h, 53, 1024, false)),
            (BookcaseW2, "the bookcase with the ladder", h => BuildBookcase(h, 67, 1024, true)),
            (BookcaseW3, "the third bookcase on the west wall", h => BuildBookcase(h, 71, 1024, false)),
            (Fireplace, "the fireplace", BuildFireplace),
            (Window, "the leaded window and its seat", BuildWindow),
            (WingChair, "the wing chair", BuildWingChair),
            (ClubChair, "the club chair", BuildClubChair),
            (Footstool, "the footstool", BuildFootstool),
            (SideTable, "the coffee table", BuildSideTable),
            (FloorLamp, "the standard lamp", BuildFloorLamp),
            (ReadingTable, "the reading table", BuildReadingTable),
            (TableTop, "what is on the reading table", BuildTableTop),
            (TableChair, "a library chair", BuildTableChair),
            (TableChairWest, "a library chair at the table's end", BuildTableChairWest),
            (Globe, "the globe", BuildGlobe),
            (Plant, "the fern", BuildPlant),
            (DoorPost, "a post of the doorway", BuildDoorPost),
            (CoffeeBook, "the book with the coffee ring", h => BuildCoffeeBook(h, true)),
            (CoffeeBookRead, "the book with the coffee ring, its note taken", h => BuildCoffeeBook(h, false)),
            (Plaque, "the reading room's plaque", BuildPlaque),
        }.Select(b => (b.Item1, b.Item2, (Func<byte[], Body>)(h => { try { return b.Item3(h); } catch (Exception e) { throw new System.IO.InvalidDataException($"{b.Item2}: {e.Message}"); } })));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // ---- sizes the room places them by
    public const int CaseWide = 1000, CaseDeep = 400, CaseHigh = 2050, LadderOut = 470;
    public const int FireHalf = 760, FireDeep = 690, MantelY = 1130;
    public const int WindowHalf = 560, SeatDeep = 440;
    public const int TableHalfX = 800, TableHalfZ = 400, TableHigh = 600;

    // The boxes they stand in (the engine never turns a box with its actor: the west wall's in the world's axes, square ones for what stands
    // turned). A box also sorts its actor among the others (SORT.CPP TreeInsert): what is on the table shares the table's box -- drawn
    // after it in the actors' order -- and so does the book (its box the table's, about the book's own origin: BookDX, BookDZ)
    private static short[] North(int halfX, int high, int deep) => new short[] { (short)-halfX, 0, 0, (short)halfX, (short)high, (short)deep };
    private static short[] West(int halfZ, int high, int deep) => new short[] { 0, 0, (short)-halfZ, (short)deep, (short)high, (short)halfZ };
    private static short[] Square(int half, int high) => new short[] { (short)-half, 0, (short)-half, (short)half, (short)high, (short)half };
    public static short[]? Box(int generic) => generic switch
    {
        BookcaseN1 or BookcaseN2 => North(CaseWide / 2 + 20, CaseHigh + 40, CaseDeep + 20),
        BookcaseW1 or BookcaseW3 => West(CaseWide / 2 + 20, CaseHigh + 40, CaseDeep + 20),
        BookcaseW2 => West(CaseWide / 2 + 20, CaseHigh + 40, CaseDeep + LadderOut),
        Fireplace => North(FireHalf + 40, 2560, FireDeep),
        Window => West(WindowHalf + 160, 2400, SeatDeep),
        WingChair or ClubChair => Square(330, 900),
        Footstool => Square(220, 340),
        SideTable => Square(260, 560),
        FloorLamp => Square(170, 1650),
        ReadingTable or TableTop => new short[] { -TableHalfX, 0, -TableHalfZ, TableHalfX, TableHigh + 80, TableHalfZ },
        TableChair or TableChairWest => Square(240, 920),
        CoffeeBook or CoffeeBookRead => new short[] { -TableHalfX - BookDX, 0, -TableHalfZ - BookDZ, TableHalfX - BookDX, TableHigh + 80, TableHalfZ - BookDZ },
        Globe => Square(260, 1050),
        Plant => Square(230, 1150),
        DoorPost => Square(110, 1380),
        Plaque => West(220, 1600, 30),
        _ => null,
    };

    // ---- shared pieces
    private static void F(CarMesh m, Finish f, Vector3 n, params Vector3[] c) => HotelKit.Face(m, f, n, c);
    private static void U(CarMesh m, int colour, Vector3 n, params Vector3[] c) => HotelKit.Unlit(m, colour, n, c);
    private static void Box(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null) => HotelKit.BevelBox(m, c, size, b, f, top);
    private static void Hard(CarMesh m, Vector3 c, Vector3 size, Finish f, Finish? top = null) => HotelKit.HardBox(m, c, size, f, top);

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
    private static float Rand(int a, int b) => (Hash(a, b) & 0xFFFF) / 65535f;

    // The faces the camera never sees, left out: the game's camera looks down at the room from the south-east, along (-1, -0.8, -1) -- a face
    // whose normal, turned by the actor's beta (+z towards +x at 1024), points away from it is never drawn (CarMesh.CullUnseen: hard faces
    // only, a round thing's shared points stay)
    private static void Seen(CarMesh m, int beta)
    {
        var a = beta * MathF.Tau / 4096;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        m.CullUnseen(n =>
        {
            var len = n.Length();
            if (len < 1e-6f) return false;
            float wx = n.X * c + n.Z * s, wz = n.Z * c - n.X * s;
            return wx + wz + 0.8f * n.Y > 0.03f * len;
        });
    }

    // A ring of n points round `c` in the plane of u and v (unit), radius r
    private static Vector3[] RingAt(Vector3 c, Vector3 u, Vector3 v, float r, int n, float phase = 0) =>
        Enumerable.Range(0, n).Select(k => { var a = (k + phase) * MathF.Tau / n; return c + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r; }).ToArray();

    // A flat disc facing `n` (unlit: a glowing thing's face)
    private static void Disc(CarMesh m, Vector3 c, Vector3 n, Vector3 u, float r, int sides, int colour, bool unlit, float light = 0.8f)
    {
        var v = Vector3.Cross(Vector3.Normalize(n), u);
        var ring = RingAt(c, u, v, r, sides);
        m.Light = light;
        var mid = m.P(0, c);
        var hs = ring.Select(p => m.P(0, p)).ToArray();
        for (var k = 0; k < sides; k++) m.In(new[] { mid, hs[k], hs[(k + 1) % sides] }, colour, c + n * 1000, unlit);
    }
}

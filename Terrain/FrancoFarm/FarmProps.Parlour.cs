using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.FrancoFarm;

// The milking parlour's bodies (40-79). The dairy ants themselves: FarmAnimals.Ant; their places: FarmRoom.Parlour.cs.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> ParlourBodies => ParlourModels.Bodies;
    private static short[]? ParlourBox(int generic) => ParlourModels.Box(generic);
}

// The parlour (kept out of FarmProps, whose other parts are other files'): a herringbone milking parlour for the Francos' dairy ants, after
// a real one -- two raised stall platforms either side of the milker's walkway (the "pit": the platforms built up on the farm's floor, not
// the walkway dug down), four ants a side standing at 45 degrees, their honeypot abdomens over the pit's edge and their heads out to the
// feeders; the milk line, a glass recorder jar and a pulsator a stall; the dairy at the north against the rock (its tiled wall: the wash
// trough, the vacuum pump, the receiving jar and milk pump, the plate cooler, the tank's cooling unit; the bulk tank; the churns and the
// bench); the yield board by the west platform; the holding pen at the south, where the ants wait their turn.
// The camera looks from the south-east: the tall things stand north and west, the south and east fences are low, and both rows' ants
// stand along the north-west to south-east line (the west row facing north-west, its back to the camera; the east row the west row turned
// half round the pit's middle, facing south-east, towards the camera) -- so every divider between two ants is seen end on, and no ant is
// drawn over a rail that stands in front of it (the engine sorts a scene's actors by their boxes alone).
// Kept clear: the way from the aisle along the dairy to the pit's north end, the walkway past the tank's south side to the grow room's
// north opening (z 6030-7200 at x 20992), the strip east of the east platform to its cross aisle (z 11890-13300).
internal static class ParlourModels
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // ---- the bodies
    public const int PlatformWest = 40, PlatformEast = 41, HeadsWest = 42, HeadsEast = 43, LineWest = 44, LineEast = 45, DairyWall = 46,
        BulkTank = 47, DairyBench = 48, YieldBoard = 49, PenNorth = 50, PenWest = 51, PenSouth = 52, PenEast = 53, DairyWallEast = 54, PitFloor = 55;

    // ---- the plan (the room's units; heights from the floor)
    public const int Deck = 256;                                    // the stall platforms' top over the floor
    public const int PitWest = 16640, PitEast = 18176, PitMid = (PitWest + PitEast) / 2, RowMid = 11776;
    public const int RowHalf = 3584, RampLength = 512, RowDepth = 2048;
    // the stalls along a row (v: its own axis along the pit, see RowAt), the ants' distance out from the pit's edge, their heading
    public static readonly int[] StallV = { 2410, 618, -1174, -2966 };
    public const int AntOut = 610, WestBeta = 2560, EastBeta = 512;
    // a divider between two stalls: from the pit's edge, this far ahead of the ant behind it, this long, at 45 degrees
    private const float DividerAhead = 342, DividerLength = 1100;
    // the milk line's height, the pulse line's, the jars' (bottom, top)
    private const float MilkLineH = 1906, PulseLineH = 2106, JarBottom = 1000, JarTop = 1450;
    // the dairy: its wall's face, the receiving jar; where the dairy's things stand
    public const int DairyZ = FarmRoom.NorthFace, ReceiverX = 17400, ReceiverZ = 5500;
    public static readonly (int X, int Z) DairyWallAt = (17600, DairyZ), TankAt = (19250, 5800), BenchAt = (15350, 6400), BoardAt = (14150, 9400);
    public const int BoardBeta = 512;
    // the holding pen: its fences' lines
    public const int PenX0 = 14080, PenX1 = 20736, PenZ0 = 15872, PenZ1 = 20224;
    public const int PenMidX = (PenX0 + PenX1) / 2, PenMidZ = (PenZ0 + PenZ1) / 2;
    // the sugar lick on the pen's east rails (its z)
    public const int LickZ = 17600;

    // An ant's place: row east or west, stall 0-3 (0 the row's v end: the north stall west, the south stall east), facing
    public static (int X, int Z, int Beta) AntAt(bool east, int stall) =>
        east ? (PitEast + AntOut, RowMid + StallV[stall], EastBeta) : (PitWest - AntOut, RowMid - StallV[stall], WestBeta);
    // whose cluster is parked (the ant eating, not being milked): west stall 2, east stall 3 (the north one)
    public static bool Parked(bool east, int stall) => east ? stall == 3 : stall == 2;
    // the stall's number on its plate: west 1-4 north to south, east 5-8 north to south
    private static int StallNumber(bool east, int stall) => east ? 8 - stall : stall + 1;

    // ---- the finishes (a finish's light runs its colour up to light x 9 steps of its ramp: kept within the ramp's 16)
    private static readonly Finish Steel = new(3 * 16 + 6, 0.9f), SteelDark = new(3 * 16 + 4, 0.9f), Galv = new(3 * 16 + 5, 0.85f),
        DeckTop = new(3 * 16 + 6, 0.75f), DeckSide = new(3 * 16 + 4, 0.7f), Tile = new(3 * 16 + 12, 0.3f), Rubber = new(3 * 16 + 1, 0.5f),
        RubberRib = new(3 * 16 + 3, 0.5f), Hose = new(8 * 16 + 5, 0.7f), HoseBlack = new(3 * 16 + 2, 0.5f), MilkTube = new(2 * 16 + 11, 0.4f),
        Milk = new(2 * 16 + 12, 0.3f), Honey = new(6 * 16 + 8, 0.6f), Sugar = new(3 * 16 + 12, 0.3f), BluePaint = new(12 * 16 + 6, 0.8f),
        RedPaint = new(4 * 16 + 7, 0.7f), MotorBlue = new(11 * 16 + 5, 0.8f), Timber = new(1 * 16 + 5, 0.7f), TimberDark = new(1 * 16 + 3, 0.6f),
        Slate = new(9 * 16 + 1, 0.3f), Yellow = new(6 * 16 + 11, 0.4f), Enamel = new(3 * 16 + 12, 0.3f), Copper = new(5 * 16 + 7, 0.8f),
        Water = new(10 * 16 + 8, 0.5f), Cardboard = new(6 * 16 + 6, 0.6f), DipBlue = new(12 * 16 + 7, 0.8f), Housing = new(3 * 16 + 9, 0.6f);
    private const int Glass = 10 * 16 + 11, Glow = 15 * 16 + 12, Chalk = 3 * 16 + 13, Ink = 12 * 16 + 3, WaterGlint = 10 * 16 + 13, DialFace = 3 * 16 + 14,
        Needle = 4 * 16 + 8;

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies => new (int, string, Func<byte[], Body>)[]
    {
        (PlatformWest, "the parlour's west stall platform", h => BuildPlatform(h, false)),
        (PlatformEast, "the parlour's east stall platform", h => BuildPlatform(h, true)),
        (HeadsWest, "the parlour's west feeders", h => BuildHeads(h, false)),
        (HeadsEast, "the parlour's east feeders", h => BuildHeads(h, true)),
        (LineWest, "the parlour's west milk line", h => BuildLine(h, false)),
        (LineEast, "the parlour's east milk line", h => BuildLine(h, true)),
        (DairyWall, "the dairy's wall, west", h => BuildDairyWall(h, false)),
        (DairyWallEast, "the dairy's wall, east", h => BuildDairyWall(h, true)),
        (BulkTank, "the dairy's bulk milk tank", BuildTank),
        (DairyBench, "the dairy's bench and churns", BuildBench),
        (YieldBoard, "the parlour's yield board", BuildBoard),
        (PenNorth, "the holding pen's gates", BuildPenNorth),
        (PitFloor, "the pit's floor", BuildPitFloor),
        (PenWest, "the holding pen's west rails and water trough", BuildPenWest),
        (PenSouth, "the holding pen's south rails", BuildPenSouth),
        (PenEast, "the holding pen's east rails and sugar lick", BuildPenEast),
    };

    // The boxes (the room's axes, at the bodies' origins): each row's pieces apart along x -- the platform low (the ants stand on it, so
    // they come after it), the feeders out past the ants' heads, the milk line between the ants and the pit; the fences thin
    public static short[]? Box(int generic) => generic switch
    {
        PlatformWest => new short[] { -2816, 0, -3584, -768, Deck, 4096 },
        PlatformEast => new short[] { 768, 0, -3584, 2816, Deck, 4096 },
        HeadsWest => new short[] { -2816, Deck, -4400, -1868, 2900, 3584 },
        HeadsEast => new short[] { 1868, Deck, -4400, 2816, 1600, 3584 },
        LineWest => new short[] { -848, Deck, -3584, -768, 2400, 3584 },
        LineEast => new short[] { 768, Deck, -3584, 848, 2400, 3584 },
        DairyWall => new short[] { -2800, 0, 0, -350, 2700, 650 },
        DairyWallEast => new short[] { -450, 0, 0, 700, 2700, 700 },
        PitFloor => new short[] { PitWest - PitMid, -16, -RowHalf, PitEast - PitMid, 0, RowHalf },
        BulkTank => new short[] { -1300, 0, -650, 1350, 2300, 700 },
        DairyBench => new short[] { -850, 0, -400, 850, 1300, 400 },
        YieldBoard => new short[] { -400, 0, -400, 400, 2000, 400 },
        PenNorth or PenSouth => new short[] { (short)(PenX0 - PenMidX), 0, -40, (short)(PenX1 - PenMidX), 1200, 40 },
        PenWest or PenEast => new short[] { -40, 0, (short)(PenZ0 - PenMidZ), 40, 1200, (short)(PenZ1 - PenMidZ) },
        _ => null,
    };

    // ================================================================================================================================
    // The kit
    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = 1100 };

    // A row's own axes: u out from the pit's edge, h up from the floor, v along the pit (the ants head +u +v); in a row body's (the pit's
    // middle its origin). The west row: u west, v north. The east row: the west turned half round the pit's middle (u east, v south).
    private static Func<float, float, float, Vector3> RowAt(bool east) => east
        ? (u, h, v) => new Vector3(PitEast - PitMid + u, h, v)
        : (u, h, v) => new Vector3(PitWest - PitMid - u, h, -v);
    private static Func<float, float, float, Vector3> RowDir(bool east) => east
        ? (u, h, v) => Vector3.Normalize(new Vector3(u, h, v))
        : (u, h, v) => Vector3.Normalize(new Vector3(-u, h, -v));

    // a pipe along a path, its corners bent round (radius `bend`; 0 mitred), ends open (-1), flat (0) or domed that far
    private static void Pipe(CarMesh m, float r, Finish f, int n, float bend, float caps, params Vector3[] path)
    {
        var pts = Bend(path, bend);
        DairyAnt.Tube(m, 0, pts, Enumerable.Repeat(r, pts.Length).ToArray(), n, _ => f.Colour, f.Light, caps, caps);
    }
    private static Vector3[] Bend(Vector3[] path, float bend)
    {
        if (bend <= 0 || path.Length < 3) return path;
        var list = new List<Vector3> { path[0] };
        for (var i = 1; i + 1 < path.Length; i++)
        {
            Vector3 a = path[i - 1], b = path[i], c = path[i + 1];
            var r = MathF.Min(bend, MathF.Min(Vector3.Distance(a, b), Vector3.Distance(b, c)) * 0.45f);
            Vector3 p0 = b + Vector3.Normalize(a - b) * r, p1 = b + Vector3.Normalize(c - b) * r;
            for (var t = 0; t <= 2; t++) { var s = t / 2f; list.Add((1 - s) * (1 - s) * p0 + 2 * (1 - s) * s * b + s * s * p1); }
        }
        list.Add(path[^1]);
        return list.ToArray();
    }

    // a turned glass (see-through, outward faces only: the far side is not drawn, so what is inside shows), as HotelKit.Lathe
    private static void GlassLathe(CarMesh m, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R, float Y)[] profile, int n, int colour)
    {
        var rings = profile.Select(p => p.R == 0 ? new[] { m.P(0, origin + axis * p.Y) }
            : Enumerable.Range(0, n).Select(j => { var a = j * MathF.Tau / n; return m.P(0, origin + axis * p.Y + (u * MathF.Cos(a) + v * MathF.Sin(a)) * p.R); }).ToArray()).ToArray();
        for (var k = 0; k + 1 < profile.Length; k++)
        {
            var (r0, y0) = profile[k];
            var (r1, y1) = profile[k + 1];
            if (r0 == 0 && r1 == 0) continue;
            float nr = y1 - y0, ny = -(r1 - r0);
            for (var j = 0; j < n; j++)
            {
                var a = (j + 0.5f) * MathF.Tau / n;
                var outward = Vector3.Normalize(u * MathF.Cos(a) + v * MathF.Sin(a)) * nr + axis * ny;
                int[] hs = r0 == 0 ? new[] { rings[k][0], rings[k + 1][j], rings[k + 1][(j + 1) % n] }
                    : r1 == 0 ? new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][0] }
                    : new[] { rings[k][j], rings[k][(j + 1) % n], rings[k + 1][(j + 1) % n], rings[k + 1][j] };
                if (Vector3.Dot(PalaceTorturers.Newell(hs.Select(m.At).ToArray()), outward) < 0) hs = hs.Reverse().ToArray();
                m.Raw(hs, colour, CarMesh.SeeThrough);
            }
        }
    }

    // a box (axis-aligned, each face its own corners) without its bottom
    private static void Block(CarMesh m, Vector3 c, Vector3 size, Finish f, Finish? top = null) => HotelKit.HardBox(m, c, Vector3.Abs(size), f, top);

    // ---- chalk and paint letters: a 3 by 5 font, each letter's pixels in as few rectangles as cover them
    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['0'] = new[] { "###", "#.#", "#.#", "#.#", "###" }, ['1'] = new[] { ".#.", "##.", ".#.", ".#.", "###" },
        ['2'] = new[] { "###", "..#", "###", "#..", "###" }, ['3'] = new[] { "###", "..#", ".##", "..#", "###" },
        ['4'] = new[] { "#.#", "#.#", "###", "..#", "..#" }, ['5'] = new[] { "###", "#..", "###", "..#", "###" },
        ['6'] = new[] { "###", "#..", "###", "#.#", "###" }, ['7'] = new[] { "###", "..#", "..#", ".#.", ".#." },
        ['8'] = new[] { "###", "#.#", "###", "#.#", "###" }, ['9'] = new[] { "###", "#.#", "###", "..#", "###" },
        ['A'] = new[] { ".#.", "#.#", "###", "#.#", "#.#" }, ['C'] = new[] { "###", "#..", "#..", "#..", "###" },
        ['D'] = new[] { "##.", "#.#", "#.#", "#.#", "##." }, ['E'] = new[] { "###", "#..", "###", "#..", "###" },
        ['F'] = new[] { "###", "#..", "###", "#..", "#.." }, ['H'] = new[] { "#.#", "#.#", "###", "#.#", "#.#" },
        ['I'] = new[] { "###", ".#.", ".#.", ".#.", "###" }, ['K'] = new[] { "#.#", "#.#", "##.", "#.#", "#.#" },
        ['L'] = new[] { "#..", "#..", "#..", "#..", "###" }, ['M'] = new[] { "#.#", "###", "###", "#.#", "#.#" },
        ['N'] = new[] { "###", "#.#", "#.#", "#.#", "#.#" }, ['O'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
        ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" }, ['S'] = new[] { "###", "#..", "###", "..#", "###" },
        ['T'] = new[] { "###", ".#.", ".#.", ".#.", ".#." }, ['U'] = new[] { "#.#", "#.#", "#.#", "#.#", "###" },
        ['W'] = new[] { "#.#", "#.#", "###", "###", "#.#" }, ['Y'] = new[] { "#.#", "#.#", "###", ".#.", ".#." },
    };
    private static IEnumerable<(int C0, int R0, int C1, int R1)> Rects(string[] g)
    {
        var used = new bool[5, 3];
        for (var r = 0; r < 5; r++)
            for (var c = 0; c < 3; c++)
            {
                if (g[r][c] != '#' || used[r, c]) continue;
                var c1 = c;
                while (c1 + 1 < 3 && g[r][c1 + 1] == '#' && !used[r, c1 + 1]) c1++;
                var r1 = r;
                while (r1 + 1 < 5 && Enumerable.Range(c, c1 - c + 1).All(k => g[r1 + 1][k] == '#' && !used[r1 + 1, k])) r1++;
                for (var rr = r; rr <= r1; rr++) for (var cc = c; cc <= c1; cc++) used[rr, cc] = true;
                yield return (c, r, c1 + 1, r1 + 1);
            }
    }
    // text from its top left corner along `right`, its rows along `down`, pixels `px` big, facing `normal`; unlit (chalk) or lit paint
    private static void Text(CarMesh m, string text, Vector3 topLeft, Vector3 right, Vector3 down, float px, Vector3 normal, int colour, float light = -1)
    {
        var pen = topLeft;
        foreach (var ch in text)
        {
            if (Glyphs.TryGetValue(char.ToUpperInvariant(ch), out var g))
                foreach (var (c0, r0, c1, r1) in Rects(g))
                {
                    Vector3 P(float c, float r) => pen + right * (c * px) + down * (r * px);
                    var corners = new[] { P(c0, r0), P(c1, r0), P(c1, r1), P(c0, r1) };
                    if (light < 0) HotelKit.Unlit(m, colour, normal, corners);
                    else HotelKit.Face(m, new Finish(colour, light), normal, corners);
                }
            pen += right * (4 * px);
        }
    }
    private static float TextWidth(string text, float px) => (text.Length * 4 - 1) * px;

    // a milking cluster's teat cup hanging from its short tube (its mouth up at `top`)
    private static void Cup(CarMesh m, Vector3 top, float len = 150)
        => HotelKit.Turned(m, top - Y * len, new[] { (0f, 0f), (16f, 0f), (26f, 30f), (28f, len - 20), (22f, len) }, 5, Steel);

    // a galvanised post on a foot plate
    private static void Post(CarMesh m, Vector3 foot, float height, float r, Finish f, int n = 6)
        => HotelKit.Turned(m, foot, new[] { (0f, 0f), (r * 1.7f, 0f), (r * 1.7f, r * 0.4f), (r, r * 0.8f), (r, height - r * 0.4f), (0f, height) }, n, f);

    // a round dial (a gauge, a thermometer) facing `normal`, its needle at `turn`
    private static void Dial(CarMesh m, Vector3 c, Vector3 normal, Vector3 up, float r, float turn)
    {
        var side = Vector3.Cross(up, normal);
        HotelKit.Lathe(m, c, normal, side, up, new[] { (0f, -20f), (r, -20f), (r + 6, 0f), (r, 14f) }, 8, _ => SteelDark);
        var f = c + normal * 16;
        HotelKit.Unlit(m, DialFace, normal, f + (-side - up) * r * 0.74f, f + (side - up) * r * 0.74f, f + (side + up) * r * 0.74f, f + (-side + up) * r * 0.74f);
        var tip = f + normal * 4 + (side * MathF.Sin(turn) + up * MathF.Cos(turn)) * r * 0.65f;
        HotelKit.Unlit(m, Needle, normal, f + normal * 4 - side * 5, f + normal * 4 + side * 5, tip);
    }

    // ================================================================================================================================
    // The stall platform: a slab of concrete as high as Deck, its pit wall tiled and its edge capped with a steel kerb; ribbed rubber mats
    // under the ants; the dividers between the stalls (two galvanised rails from the stanchion at the pit's edge out at 45 degrees to a
    // post); the stanchions at the pit's edge (they carry the milk line), each with its stall's number on an enamel plate; a ramp down
    // into the holding pen at the row's south end, a gate across its north end
    private static Body BuildPlatform(byte[] header, bool east)
    {
        var m = Mesh(east ? "the parlour's east stall platform" : "the parlour's west stall platform");
        var P = RowAt(east);
        var N = RowDir(east);
        const float D = RowDepth, H = Deck;
        float rampV = east ? RowHalf : -RowHalf, rampSign = MathF.Sign(rampV), frontV = -rampV;
        // the deck
        HotelKit.Face(m, DeckTop, Y, P(0, H, -RowHalf), P(D, H, -RowHalf), P(D, H, RowHalf), P(0, H, RowHalf));
        // the pit wall: white tiles over a grey skirting
        HotelKit.Tiles(m, Tile, N(-1, 0, 0), P(0, 0, -RowHalf), P(0, 0, RowHalf), P(0, H - 30, RowHalf), P(0, H - 30, -RowHalf), 28, 2,
            (i, j) => j == 0 ? 3 * 16 + 8 : (i % 2 == 0 ? 3 * 16 + 12 : 3 * 16 + 11));
        // the kerb: a steel capping over the wall's top, its nose rounded
        Block(m, P(34, H - 6, 0), new Vector3(68, 40, 2 * RowHalf), Steel);
        Pipe(m, 16, Steel, 5, 0, 0, P(-2, H + 2, -RowHalf), P(-2, H + 2, RowHalf));
        // the front end and the outer side
        HotelKit.Face(m, DeckSide, N(0, 0, MathF.Sign(frontV)), P(0, 0, frontV), P(D, 0, frontV), P(D, H, frontV), P(0, H, frontV));
        HotelKit.Face(m, DeckSide, N(1, 0, 0), P(D, 0, -RowHalf), P(D, 0, RowHalf), P(D, H, RowHalf), P(D, H, -RowHalf));
        // the ramp down to the pen, cleats across it
        var rampEnd = rampV + rampSign * RampLength;
        var rampN = N(0, 2, rampSign);
        HotelKit.Face(m, DeckTop, rampN, P(0, H, rampV), P(D, H, rampV), P(D, 0, rampEnd), P(0, 0, rampEnd));
        HotelKit.Face(m, DeckSide, N(-1, 0, 0), P(0, 0, rampV), P(0, H, rampV), P(0, 0, rampEnd));
        HotelKit.Face(m, DeckSide, N(1, 0, 0), P(D, 0, rampV), P(D, H, rampV), P(D, 0, rampEnd));
        for (var k = 1; k <= 5; k++)
        {
            float t = k / 6f, v = rampV + rampSign * RampLength * t, h = H * (1 - t) + 10;
            HotelKit.Face(m, RubberRib, rampN, P(80, h + 10, v - rampSign * 22), P(D - 80, h + 10, v - rampSign * 22), P(D - 80, h - 10, v + rampSign * 22), P(80, h - 10, v + rampSign * 22));
        }
        // the mats: one under each ant, along its heading, ribbed across
        foreach (var sv in StallV)
        {
            Vector3 M(float along, float across, float lift) => P(760 + (along + across) * 0.7071f, H + lift, sv + (along - across) * 0.7071f);
            HotelKit.Face(m, Rubber, Y, M(-600, -420, 5), M(600, -420, 5), M(600, 420, 5), M(-600, 420, 5));
            for (var r = -2; r <= 2; r++)
            {
                var a = r * 230f;
                HotelKit.Face(m, RubberRib, Y, M(a - 24, -390, 9), M(a + 24, -390, 9), M(a + 24, 390, 9), M(a - 24, 390, 9));
            }
        }
        // the dividers, and the stanchions at the pit's edge (one a divider and one at each end) with the stalls' numbers
        var dividers = StallV.Select(sv => sv + DividerAhead).ToArray();
        var reach = DividerLength * 0.7071f;
        foreach (var dv in dividers)
        {
            Pipe(m, 24, Galv, 6, 0, -1, P(60, H + 420, dv), P(60 + reach, H + 420, dv + reach));
            Pipe(m, 24, Galv, 6, 0, -1, P(60, H + 800, dv), P(60 + reach, H + 800, dv + reach));
            Pipe(m, 15, Galv, 4, 0, -1, P(60 + reach * 0.3f, H + 420, dv + reach * 0.3f), P(60 + reach * 0.6f, H + 800, dv + reach * 0.6f));
            Post(m, P(60 + reach, H, dv + reach), 880, 28, Galv);
        }
        foreach (var sv in dividers.Append(RowHalf - 90).Append(-RowHalf + 90))
            Post(m, P(60, H + 8, sv), PulseLineH + 160 - H, 30, Steel);
        for (var k = 0; k < StallV.Length; k++)
        {
            // (the plate on the stanchion's south side, facing the camera's way whichever row: its letters read from the south)
            var at = P(60, 1350, dividers[k]) + Z * 34;
            var label = StallNumber(east, k).ToString();
            HotelKit.Face(m, Enamel, Z, at + new Vector3(-80, 110, 0), at + new Vector3(80, 110, 0), at + new Vector3(80, -110, 0), at + new Vector3(-80, -110, 0));
            HotelKit.Face(m, new Finish(Ink, 0.5f), Z, at + new Vector3(-88, 118, -3), at + new Vector3(88, 118, -3), at + new Vector3(88, -118, -3), at + new Vector3(-88, -118, -3));
            Text(m, label, at + new Vector3(-TextWidth(label, 30) / 2, 75, 5), X, -Y, 30, Z, Ink, 0.5f);
        }
        // the gate across the front end (closed: the ants leave by it when they are done)
        var gv = frontV - MathF.Sign(frontV) * 60;
        Post(m, P(D - 60, H, gv), 1000, 32, Galv);
        foreach (var gh in new[] { 180f, 480f, 780f, 1000f })
            Pipe(m, 22, Galv, 6, 0, -1, P(90, H + gh, gv), P(D - 90, H + gh, gv));
        foreach (var gu in new[] { 700f, 1350f })
            Pipe(m, 16, Galv, 4, 0, -1, P(gu, H + 180, gv), P(gu, H + 1000, gv));
        return m.ToBody(header);
    }

    // ================================================================================================================================
    // The feeders at the stalls' heads: a steel bowl on a stand before each ant's head, a mound of aphid honeydew in it and a sugar lump;
    // the breast rail in front of the heads. The west row (its back to the camera): the overhead feed auger on posts, a drop pipe and a
    // dispenser over each bowl, the feed hopper at its north end. The east row (facing the camera: nothing tall in front of the faces): a
    // feed trolley at its north end
    private static Body BuildHeads(byte[] header, bool east)
    {
        var m = Mesh(east ? "the parlour's east feeders" : "the parlour's west feeders");
        var P = RowAt(east);
        var N = RowDir(east);
        const float H = Deck;
        // the breast rail and its posts
        Pipe(m, 26, Galv, 6, 0, 0, P(1130, H + 660, -RowHalf + 80), P(1130, H + 660, RowHalf - 80));
        foreach (var sv in new[] { -RowHalf + 120f, -2070, -280, 1510, RowHalf - 120f })
            Post(m, P(1130, H, sv), 680, 24, Galv);
        // the bowls
        var bowl = new[] { (0f, 0f), (80f, 0f), (40f, 30f), (40f, 230f), (190f, 300f), (230f, 380f), (200f, 352f), (0f, 336f) };
        for (var k = 0; k < StallV.Length; k++)
        {
            var c = P(1320, H, StallV[k] + 700);
            HotelKit.Lathe(m, c, Y, X, Z, bowl, 8, i => i >= 5 ? SteelDark : Steel);
            HotelKit.Cushion(m, c + Y * 350, new Vector3(150, 46, 150), 2.4f, Honey, 8, 3);
            Block(m, c + new Vector3(60, 404, -40), new Vector3(70, 60, 70), Sugar);
        }
        if (!east)
        {
            // the auger overhead, on posts; its motor at the south end; a drop pipe and a dispenser over each bowl
            const float AugerU = 1720, AugerH = H + 2260;
            Pipe(m, 66, Galv, 8, 0, 0, P(AugerU, AugerH, -RowHalf + 150), P(AugerU, AugerH, RowHalf + 330));
            HotelKit.Lathe(m, P(AugerU, AugerH, -RowHalf + 150), N(0, 0, -1), Y, X, new[] { (0f, 0f), (80f, 0f), (100f, 30f), (100f, 260f), (80f, 290f), (0f, 300f) }, 8, _ => MotorBlue);
            foreach (var sv in new[] { -RowHalf + 400f, 0, RowHalf - 300f })
                Pipe(m, 30, Galv, 6, 0, -1, P(AugerU, H, sv), P(AugerU, AugerH - 60, sv));
            for (var k = 0; k < StallV.Length; k++)
            {
                var sv = StallV[k] + 700;
                Pipe(m, 30, Galv, 6, 0, -1, P(AugerU, AugerH - 50, sv), P(AugerU, H + 1700, sv), P(1330, H + 1260, sv), P(1330, H + 1040, sv));
                Block(m, P(1330, H + 940, sv), new Vector3(150, 200, 150), BluePaint, Steel);
                Pipe(m, 22, Steel, 5, 0, 0, P(1330, H + 840, sv), P(1320, H + 560, sv));
            }
            // the hopper: a tall bin on four legs past the platform's north end, its foot a funnel down into the auger's end
            var hv = RowHalf + 420;
            var hc = P(AugerU - 120, 0, hv);
            const float Top = 1350;
            HotelKit.BevelBox(m, hc + Y * 1900, new Vector3(760, 1100, 760), 40, Galv);
            var funnel = new[] { new Vector3(-380, Top, -380), new Vector3(380, Top, -380), new Vector3(380, Top, 380), new Vector3(-380, Top, 380) };
            for (var s = 0; s < 4; s++)
            {
                Vector3 a = funnel[s], b = funnel[(s + 1) % 4];
                var mid = (a + b) / 2;
                HotelKit.Face(m, Galv, Vector3.Normalize(new Vector3(mid.X, -400, mid.Z)), hc + a, hc + b, hc + b * new Vector3(0.15f, 1, 0.15f) - Y * 600, hc + a * new Vector3(0.15f, 1, 0.15f) - Y * 600);
            }
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                Pipe(m, 30, Galv, 6, 0, 0, hc + new Vector3(sx * 370, 0, sz * 370), hc + new Vector3(sx * 370, Top + 40, sz * 370));
            Pipe(m, 50, Galv, 6, 80, -1, hc + Y * (Top - 620), P(AugerU, Top - 700, hv), P(AugerU, AugerH, hv - 120));
            // its label: FEED on an enamel plate on its south face
            var face = hc + new Vector3(0, 1950, 382);
            HotelKit.Face(m, Enamel, Z, face + new Vector3(-250, 160, 0), face + new Vector3(250, 160, 0), face + new Vector3(250, -160, 0), face + new Vector3(-250, -160, 0));
            Text(m, "FEED", face + new Vector3(-TextWidth("FEED", 26) / 2, 65, 4), X, -Y, 26, Z, 4 * 16 + 6, 0.6f);
        }
        else
        {
            // the feed trolley at the north end: a bin of sugar lumps and honeydew on four wheels, a scoop in it, its handle
            var tc = P(1500, 0, -RowHalf - 330);
            Block(m, tc + Y * 230, new Vector3(900, 60, 520), BluePaint);
            HotelKit.BevelBox(m, tc + Y * 520, new Vector3(860, 520, 480), 30, Galv);
            HotelKit.Face(m, Sugar, Y, tc + new Vector3(-400, 772, -210), tc + new Vector3(400, 772, -210), tc + new Vector3(400, 772, 210), tc + new Vector3(-400, 772, 210));
            for (var k = 0; k < 6; k++) Block(m, tc + new Vector3(-300 + k * 120, 800, (k * 73 % 200) - 100), new Vector3(70, 56, 70), k % 3 == 0 ? Honey : Sugar);
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                HotelKit.Lathe(m, tc + new Vector3(sx * 340, 110, sz * 230), Z, X, Y, new[] { (0f, -40f), (90f, -40f), (110f, -20f), (110f, 20f), (90f, 40f), (0f, 40f) }, 8, _ => HoseBlack);
            Pipe(m, 20, Steel, 5, 60, 0, tc + new Vector3(430, 700, -200), tc + new Vector3(650, 900, -200), tc + new Vector3(650, 900, 200), tc + new Vector3(430, 700, 200));
            Pipe(m, 16, Timber, 4, 0, 0, tc + new Vector3(-150, 780, 0), tc + new Vector3(-320, 1050, 60));
            HotelKit.Lathe(m, tc + new Vector3(-120, 760, -10), Vector3.Normalize(new Vector3(-0.4f, 0.6f, 0.1f)), Vector3.Normalize(new Vector3(0, 0.2f, -1)), Vector3.Normalize(new Vector3(0.8f, 0.5f, 0)), new[] { (0f, 0f), (70f, 0f), (80f, 90f) }, 6, _ => Steel);
        }
        return m.ToBody(header);
    }

    // ================================================================================================================================
    // The milk line along a row's pit edge: the rump rail and the kick rail; the stainless milk line on the stanchions, over the pit's
    // edge, and on north to the dairy's receiving jar; the pulsation line over it; at each stall a glass recorder jar (the ant's milk in
    // it), its pulsator, and the cluster's long milk tube and pulse tube down to the claw under the ant -- or, where the ant is only eating,
    // the cluster parked on its hook; two lamps hung over the pit
    private static Body BuildLine(byte[] header, bool east)
    {
        var m = Mesh(east ? "the parlour's east milk line" : "the parlour's west milk line");
        var P = RowAt(east);
        const float H = Deck;
        float north = east ? -1 : 1;           // v's sign towards the dairy
        // the rump rail and the kick rail
        foreach (var rh in new[] { H + 620f, H + 400f })
            Pipe(m, 26, Galv, 6, 0, 0, P(40, rh, -RowHalf + 90), P(40, rh, RowHalf - 90));
        // the milk line: along the row, on to the dairy, across to the receiving jar and down into its top
        var dairyV = (float)(RowMid - ReceiverZ);
        var jarU = east ? -(PitEast - (ReceiverX + 110)) : -((ReceiverX - 110) - PitWest);
        Pipe(m, 36, Steel, 6, 220, 0, P(-70, MilkLineH, -north * (RowHalf - 90)), P(-70, MilkLineH, north * dairyV), P(jarU, MilkLineH, north * dairyV), P(jarU, 1720, north * dairyV));
        // the pulsation line over it (galvanised), along the row only
        Pipe(m, 22, Galv, 6, 0, 0, P(-20, PulseLineH, -RowHalf + 90), P(-20, PulseLineH, RowHalf - 90));
        for (var k = 0; k < StallV.Length; k++)
        {
            var sv = StallV[k];
            var parked = Parked(east, k);
            // the recorder jar: glass, graduated, the ant's milk in it; its lid, its outlet up into the milk line, its tap
            var jar = P(-200, 0, sv - 200);
            GlassLathe(m, jar, Y, X, Z, new[] { (0f, JarBottom), (70f, JarBottom), (104f, JarBottom + 34), (104f, JarTop - 30), (96f, JarTop) }, 8, Glass);
            var fill = parked ? JarBottom + 70 : JarBottom + 160 + (k * 97 + (east ? 40 : 0)) % 220;
            HotelKit.Lathe(m, jar, Y, X, Z, new[] { (0f, JarBottom + 4), (66f, JarBottom + 6), (96f, JarBottom + 36), (96f, fill), (0f, fill) }, 8, _ => Milk);
            HotelKit.Lathe(m, jar, Y, X, Z, new[] { (98f, JarTop - 4), (106f, JarTop + 8), (106f, JarTop + 40), (50f, JarTop + 62), (0f, JarTop + 66) }, 8, _ => Steel);
            HotelKit.Lathe(m, jar, Y, X, Z, new[] { (0f, JarBottom - 130), (18f, JarBottom - 130), (18f, JarBottom - 60), (54f, JarBottom - 4), (0f, JarBottom) }, 6, _ => Steel);
            var toward = Vector3.Normalize(new Vector3(1, 0, 1));
            var across = Vector3.Normalize(new Vector3(-1, 0, 1)) * 30;
            foreach (var gh in new[] { 0.35f, 0.65f })
            {
                var g = jar + Y * (JarBottom + (JarTop - JarBottom) * gh) + toward * 106;
                HotelKit.Unlit(m, DialFace, toward, g - across, g + across, g + across + Y * 10, g - across + Y * 10);
            }
            Pipe(m, 20, Steel, 5, 0, -1, jar + Y * (JarTop + 60), jar + Y * (MilkLineH - 120), P(-90, MilkLineH - 30, sv - 200));
            // the pulsator on the pulse line
            Block(m, P(-20, PulseLineH - 70, sv - 330), new Vector3(64, 80, 64), HoseBlack, Steel);
            if (!parked)
            {
                // the long milk tube from the claw under the ant (DairyAnt.ClawLocal, turned with the ant: straight back along its heading)
                // up into the jar's lid; the long pulse tube beside it up to the pulsator
                var back = -DairyAnt.ClawLocal.Z * 0.7071f;
                float cu = AntOut - back, cv = sv - back, ch = H + DairyAnt.ClawLocal.Y;
                Pipe(m, 17, MilkTube, 5, 0, -1, P(cu - 40, ch, cv - 40), P(70, ch - 30, cv - 50), P(-50, 560, sv - 380), P(-150, 1100, sv - 280), P(-150, JarTop + 30, sv - 235));
                Pipe(m, 12, HoseBlack, 4, 0, -1, P(cu - 30, ch + 20, cv - 10), P(60, ch + 10, cv - 20), P(-40, 820, sv - 360), P(-30, 1600, sv - 340), P(-20, PulseLineH - 110, sv - 330));
            }
            else
            {
                // the cluster parked on its hook at the pit's edge, its tubes looped up to the jar and the pulsator
                var hook = P(-110, 980, sv - 380);
                Pipe(m, 10, Steel, 4, 0, -1, P(40, H + 400, sv - 380), P(-40, H + 420, sv - 380), hook + Y * 40);
                DairyAnt.Ellipsoid(m, 0, hook - Y * 60, X * 62, Y * 48, Z * 62, 6, 3, i => i == 2 ? Steel.Colour + 2 : Steel.Colour, Steel.Light);
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                    Cup(m, hook + new Vector3(sx * 46, -96, sz * 46), 140);
                Pipe(m, 17, MilkTube, 5, 0, -1, hook - Y * 40, P(-160, 700, sv - 330), P(-150, JarTop + 30, sv - 235));
                Pipe(m, 12, HoseBlack, 4, 0, -1, hook - Y * 30 + X * 20, P(-60, 900, sv - 340), P(-20, PulseLineH - 110, sv - 330));
            }
        }
        // two lamps hung over the pit (long fittings: an enamel reflector, the glowing tube under it, two chains up)
        foreach (var lv in new[] { 1500f, -1700f })
        {
            var lc = P(-480, 2620, lv * north);
            const float Len = 1100;
            Vector3 L(float dx, float dy, float dz) => lc + new Vector3(dx, dy, dz);
            HotelKit.Face(m, Enamel, Vector3.Normalize(new Vector3(-1, 1.2f, 0)), L(-120, -50, -Len / 2), L(-120, -50, Len / 2), L(0, 40, Len / 2), L(0, 40, -Len / 2));
            HotelKit.Face(m, Enamel, Vector3.Normalize(new Vector3(1, 1.2f, 0)), L(120, -50, -Len / 2), L(120, -50, Len / 2), L(0, 40, Len / 2), L(0, 40, -Len / 2));
            HotelKit.Face(m, Housing, Z, L(-120, -50, Len / 2), L(120, -50, Len / 2), L(0, 40, Len / 2));
            HotelKit.Face(m, Housing, -Z, L(-120, -50, -Len / 2), L(120, -50, -Len / 2), L(0, 40, -Len / 2));
            HotelKit.Unlit(m, Glow, -Y, L(-40, -40, -Len / 2 + 40), L(40, -40, -Len / 2 + 40), L(40, -40, Len / 2 - 40), L(-40, -40, Len / 2 - 40));
            HotelKit.Unlit(m, Glow, X, L(40, -40, -Len / 2 + 40), L(40, -40, Len / 2 - 40), L(40, -10, Len / 2 - 40), L(40, -10, -Len / 2 + 40));
            HotelKit.Unlit(m, Glow, -X, L(-40, -40, -Len / 2 + 40), L(-40, -40, Len / 2 - 40), L(-40, -10, Len / 2 - 40), L(-40, -10, -Len / 2 + 40));
            foreach (var cz in new[] { -Len / 2 + 120, Len / 2 - 120 })
                Pipe(m, 7, SteelDark, 3, 0, -1, L(0, 40, cz), L(0, 900, cz));
        }
        return m.ToBody(header);
    }

    // ================================================================================================================================
    // The dairy's wall (drawn into the background: nobody walks behind it): white tiles with a blue band along the rock, a steel trim;
    // the hose reel; the wash trough (deep steel, two taps, water in it, a cluster on the jetter rack over it); the vacuum pump on its
    // plinth (its motor, the pump, the belt guard, the interceptor vessel, its gauge, the regulator, the vacuum pipe up the wall); the
    // receiving jar (a glass globe, the milk in it, the two milk lines into its top) over the milk pump; the plate cooler and the pipe on
    // to the bulk tank; the tank's cooling unit on the wall over it
    // (in two: its west half (to x Split) and its east, each a body of its own -- one would be past the engine's 1100 points)
    private const float Split = 17240, TileWidth = 406.67f;
    private static Body BuildDairyWall(byte[] header, bool east)
    {
        var m = Mesh(east ? "the dairy's wall, east" : "the dairy's wall, west");
        var (ox, oz) = DairyWallAt;
        Vector3 W(float x, float h, float z) => new(x - ox, h, z - oz);
        // the tiles
        const float WallZ = DairyZ + 8, Top = 2700;
        float X0 = east ? Split : 14800, X1 = east ? 20900 : Split;
        var columns = (int)MathF.Round((X1 - X0) / TileWidth);
        var first = (int)MathF.Round((X0 - 14800) / TileWidth);
        HotelKit.Tiles(m, Tile, Z, W(X0, 0, WallZ), W(X1, 0, WallZ), W(X1, Top, WallZ), W(X0, Top, WallZ), columns, 6,
            (i, j) => j == 0 ? 3 * 16 + 8 : j == 2 ? 12 * 16 + 9 : ((i + first + j) % 2 == 0 ? 3 * 16 + 12 : 3 * 16 + 11));
        Block(m, W((X0 + X1) / 2, Top + 20, WallZ + 30), new Vector3(X1 - X0, 40, 60), Steel);
        Block(m, W((X0 + X1) / 2, 40, WallZ + 20), new Vector3(X1 - X0, 80, 40), SteelDark);
        if (east) { DairyEast(m, W, WallZ); return m.ToBody(header); }

        // the hose reel: a bracket, the drum's flanges, the green hose wound on it and hanging down to its nozzle on the floor
        var reel = W(15060, 1500, WallZ);
        Block(m, reel + Z * 12, new Vector3(260, 340, 24), RedPaint);
        HotelKit.Lathe(m, reel, Z, X, Y, new[] { (0f, 24f), (240f, 24f), (240f, 50f), (150f, 56f), (150f, 290f), (240f, 296f), (240f, 322f), (0f, 322f) }, 10, i => i is 0 or 1 or 5 or 6 ? RedPaint : Galv);
        HotelKit.Lathe(m, reel, Z, X, Y, new[] { (186f, 62f), (204f, 90f), (206f, 250f), (186f, 284f) }, 10, _ => Hose);
        Pipe(m, 20, Hose, 5, 120, -1, reel + new Vector3(0, -200, 170), reel + new Vector3(-60, -700, 260), reel + new Vector3(-260, -1480, 420), reel + new Vector3(-560, -1480, 470));
        HotelKit.Lathe(m, reel + new Vector3(-560, -1480, 470), -X, Y, Z, new[] { (22f, 0f), (34f, 40f), (34f, 180f), (16f, 240f), (0f, 244f) }, 6, _ => Yellow);

        // the wash trough: deep steel on two legs, its back on the wall; water in it; two taps; the jetter rack with a cluster over it
        const float T0 = 15350, T1 = 16150, TTop = 900, TBottom = 420, TFront = DairyZ + 640;
        HotelKit.Face(m, Steel, Z, W(T0, TBottom, TFront), W(T1, TBottom, TFront), W(T1, TTop, TFront), W(T0, TTop, TFront));
        HotelKit.Face(m, Steel, -X, W(T0, TBottom, WallZ), W(T0, TBottom, TFront), W(T0, TTop, TFront), W(T0, TTop, WallZ));
        HotelKit.Face(m, Steel, X, W(T1, TBottom, WallZ), W(T1, TBottom, TFront), W(T1, TTop, TFront), W(T1, TTop, WallZ));
        HotelKit.Face(m, Steel, Y, W(T0, TTop, TFront - 40), W(T1, TTop, TFront - 40), W(T1, TTop, TFront), W(T0, TTop, TFront));
        HotelKit.Face(m, SteelDark, -Z, W(T0 + 40, TBottom + 40, TFront - 40), W(T1 - 40, TBottom + 40, TFront - 40), W(T1 - 40, TTop, TFront - 40), W(T0 + 40, TTop, TFront - 40));
        HotelKit.Face(m, Steel, Z, W(T0 + 40, TBottom + 40, WallZ + 30), W(T1 - 40, TBottom + 40, WallZ + 30), W(T1 - 40, TTop + 120, WallZ + 30), W(T0 + 40, TTop + 120, WallZ + 30));
        HotelKit.Face(m, SteelDark, X, W(T0 + 40, TBottom + 40, WallZ + 30), W(T0 + 40, TBottom + 40, TFront - 40), W(T0 + 40, TTop, TFront - 40), W(T0 + 40, TTop, WallZ + 30));
        HotelKit.Face(m, Steel, -X, W(T1 - 40, TBottom + 40, WallZ + 30), W(T1 - 40, TBottom + 40, TFront - 40), W(T1 - 40, TTop, TFront - 40), W(T1 - 40, TTop, WallZ + 30));
        HotelKit.Face(m, Water, Y, W(T0 + 40, 640, WallZ + 30), W(T1 - 40, 640, WallZ + 30), W(T1 - 40, 640, TFront - 40), W(T0 + 40, 640, TFront - 40));
        HotelKit.Unlit(m, WaterGlint, Y, W(T0 + 200, 644, WallZ + 250), W(T0 + 520, 644, WallZ + 200), W(T0 + 540, 644, WallZ + 240), W(T0 + 220, 644, WallZ + 290));
        foreach (var lx in new[] { T0 + 60, T1 - 60 })
            Pipe(m, 26, Steel, 6, 0, 0, W(lx, 0, TFront - 60), W(lx, TBottom, TFront - 60));
        foreach (var tx in new[] { T0 + 220, T1 - 220 })
        {
            Pipe(m, 20, Steel, 6, 60, 0, W(tx, TTop + 420, WallZ), W(tx, TTop + 420, WallZ + 200), W(tx, TTop + 300, WallZ + 240));
            Block(m, W(tx, TTop + 470, WallZ + 60), new Vector3(110, 40, 40), tx < (T0 + T1) / 2 ? BluePaint : RedPaint);
        }
        // the jetter rack and a cluster on it, its four cups down over the water
        Pipe(m, 18, Steel, 5, 0, 0, W(T0 + 400, TTop + 600, WallZ), W(T0 + 400, TTop + 600, WallZ + 300), W(T1 - 150, TTop + 600, WallZ + 300));
        var cl = W(15850, TTop + 520, WallZ + 300);
        DairyAnt.Ellipsoid(m, 0, cl, X * 60, Y * 46, Z * 60, 6, 3, i => i == 2 ? Steel.Colour + 2 : Steel.Colour, Steel.Light);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            Cup(m, cl + new Vector3(sx * 60, -40, sz * 50), 150);

        // the vacuum pump on its plinth: the motor (blue, its axis along x), the pump, the belt guard; the interceptor vessel beside it with
        // its gauge; the vacuum pipe up the wall, the regulator on it
        const float VacX = 16560, IntX = 17010, IntZ = DairyZ + 300;
        Block(m, W(VacX, 60, DairyZ + 360), new Vector3(760, 120, 540), new Finish(14 * 16 + 6, 0.6f), new Finish(14 * 16 + 7, 0.6f));
        HotelKit.Lathe(m, W(VacX - 330, 330, DairyZ + 380), X, Y, Z, new[] { (0f, 0f), (110f, 0f), (150f, 30f), (160f, 70f), (160f, 300f), (150f, 340f), (60f, 360f), (0f, 370f) }, 10, i => i is 0 or 6 ? SteelDark : MotorBlue);
        Block(m, W(VacX - 145, 200, DairyZ + 380), new Vector3(60, 160, 200), MotorBlue);
        HotelKit.BevelBox(m, W(VacX + 170, 340, DairyZ + 380), new Vector3(240, 300, 280), 30, new Finish(3 * 16 + 4, 0.8f));
        Block(m, W(VacX + 60, 330, DairyZ + 560), new Vector3(560, 260, 40), Yellow);
        HotelKit.Turned(m, W(IntX, 120, IntZ), new[] { (0f, 0f), (110f, 10f), (150f, 60f), (160f, 120f), (160f, 640f), (150f, 700f), (110f, 750f), (0f, 770f) }, 10, Steel);
        Pipe(m, 26, Steel, 6, 0, -1, W(VacX + 170, 490, DairyZ + 380), W(VacX + 170, 600, DairyZ + 380), W(IntX - 120, 700, IntZ + 20));
        Pipe(m, 34, Galv, 6, 160, -1, W(IntX, 880, IntZ), W(IntX, 1500, IntZ), W(IntX, 1700, WallZ + 120), W(IntX, 2450, WallZ + 120), W(15600, 2450, WallZ + 120));
        Dial(m, W(IntX, 1260, IntZ + 40), Z, Y, 80, -0.9f);
        HotelKit.Turned(m, W(16300, 2450 + 30, WallZ + 120), new[] { (0f, 0f), (22f, 0f), (22f, 140f), (60f, 150f), (60f, 220f), (0f, 230f) }, 6, Copper);
        return m.ToBody(header);
    }

    private static void DairyEast(CarMesh m, Func<float, float, float, Vector3> W, float WallZ)
    {

        // the receiving jar: a glass globe on a steel frame, the milk in it; the two milk lines come down into its top; the milk pump under
        // it, its pipe on along the wall to the plate cooler and up over to the tank
        var rc = W(ReceiverX, 1180, ReceiverZ);
        GlassLathe(m, rc, Y, X, Z, new[] { (0f, 0f), (140f, 30f), (226f, 140f), (250f, 290f), (226f, 440f), (140f, 550f), (0f, 580f) }, 10, Glass);
        HotelKit.Lathe(m, rc, Y, X, Z, new[] { (0f, 6f), (134f, 36f), (220f, 146f), (240f, 260f), (0f, 260f) }, 10, _ => Milk);
        HotelKit.Turned(m, rc + Y * 540, new[] { (160f, 0f), (160f, 30f), (110f, 60f), (0f, 70f) }, 10, Steel);
        HotelKit.Turned(m, rc - Y * 90, new[] { (0f, 0f), (40f, 0f), (40f, 60f), (90f, 96f) }, 8, Steel);
        foreach (var a in new[] { 0.5f, 2.6f, 4.7f })
        {
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            Pipe(m, 20, Steel, 5, 0, 0, rc + d * 250 + Y * 290, rc + d * 300, rc + d * 320 - Y * 1180);
        }
        HotelKit.Lathe(m, W(ReceiverX - 180, 300, ReceiverZ), X, Y, Z, new[] { (0f, 0f), (120f, 0f), (130f, 20f), (130f, 260f), (110f, 290f), (0f, 300f) }, 8, i => i == 0 ? SteelDark : MotorBlue);
        HotelKit.Lathe(m, W(ReceiverX + 120, 300, ReceiverZ), X, Y, Z, new[] { (0f, 0f), (110f, 0f), (110f, 80f), (60f, 120f), (0f, 130f) }, 8, _ => Steel);
        Pipe(m, 26, Steel, 6, 0, -1, rc - Y * 90, W(ReceiverX + 120, 420, ReceiverZ));
        Pipe(m, 24, Steel, 6, 140, 0, W(ReceiverX + 250, 300, ReceiverZ), W(18000, 300, ReceiverZ), W(18000, 300, WallZ + 140), W(18060, 300, WallZ + 140), W(18060, 1000, WallZ + 140));
        // the plate cooler: a stack of plates in a steel frame on the wall
        var pc = W(18060, 1350, WallZ + 140);
        Block(m, pc, new Vector3(260, 700, 200), Steel);
        for (var k = 0; k < 7; k++)
            HotelKit.Face(m, SteelDark, Z, pc + new Vector3(-110, -300 + k * 90, 104), pc + new Vector3(110, -300 + k * 90, 104), pc + new Vector3(110, -270 + k * 90, 104), pc + new Vector3(-110, -270 + k * 90, 104));
        Pipe(m, 24, Steel, 6, 120, -1, pc + Y * 350, W(18060, 2050, WallZ + 140), W(18250, 2050, WallZ + 140), W(18250, 2050, DairyZ + 260));

        // the tank's cooling unit on brackets high on the wall over it: a housing, its fan behind a round grille, copper pipes down
        var cu = W(19900, 2350, WallZ + 180);
        HotelKit.BevelBox(m, cu, new Vector3(900, 520, 360), 30, Housing);
        foreach (var bx in new[] { -340f, 340f }) Block(m, cu + new Vector3(bx, -290, -60), new Vector3(60, 60, 240), SteelDark);
        HotelKit.Lathe(m, cu + new Vector3(-150, 0, 180), Z, X, Y, new[] { (0f, -4f), (200f, -4f), (214f, 10f), (200f, 18f) }, 12, _ => SteelDark);
        foreach (var a in new[] { 0.4f, 1.97f })
        {
            var d = new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * 196;
            Pipe(m, 8, Steel, 3, 0, -1, cu + new Vector3(-150, 0, 200) - d, cu + new Vector3(-150, 0, 200) + d);
        }
        for (var k = 0; k < 4; k++)
            HotelKit.Face(m, SteelDark, Vector3.Normalize(new Vector3(0, -0.5f, 1)), cu + new Vector3(140, -160 + k * 90, 182), cu + new Vector3(400, -160 + k * 90, 182), cu + new Vector3(400, -120 + k * 90, 170), cu + new Vector3(140, -120 + k * 90, 170));
        foreach (var px in new[] { 19700f, 19780f })
            Pipe(m, 14, Copper, 5, 80, -1, W(px, 2090, WallZ + 200), W(px, 1900, WallZ + 200), W(px, 1700, DairyZ + 420));
    }

    // ================================================================================================================================
    // The bulk milk tank: a stainless cylinder lying along x with domed ends on four legs; its manway (lid, handle, hinge) and agitator
    // (gearbox and blue motor) on top; a ladder up its east end; the outlet valve at its west end; the control panel on a stand; a
    // thermometer dial; the enamel plate "MILK"; the milk's inlet pipe from the plate cooler over and down into its top
    private static Body BuildTank(byte[] header)
    {
        var m = Mesh("the dairy's bulk milk tank");
        const float Cy = 1080, R = 600, Half = 1000;
        // the shell
        HotelKit.Lathe(m, new Vector3(0, Cy, 0), X, Y, Z, new[]
        {
            (0f, -Half), (280f, -Half + 25), (460f, -Half + 80), (565f, -Half + 150), (R, -Half + 240), (R, Half - 240), (565f, Half - 150), (460f, Half - 80), (280f, Half - 25), (0f, Half),
        }, 16, _ => Steel, 0.5f);
        // the legs and their braces
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
        {
            var foot = new Vector3(sx * 680, 0, sz * 340);
            Pipe(m, 40, Steel, 6, 0, -1, foot + Y * 60, new Vector3(sx * 680, Cy - 470, sz * 340));
            HotelKit.Turned(m, foot, new[] { (0f, 0f), (76f, 0f), (76f, 20f), (42f, 60f), (0f, 64f) }, 6, SteelDark);
        }
        foreach (var sz in new[] { -1, 1 })
            Pipe(m, 20, Steel, 5, 0, -1, new Vector3(-680, 260, sz * 340), new Vector3(680, 260, sz * 340));
        // the manway
        var top = new Vector3(-420, Cy + R - 46, 0);
        HotelKit.Turned(m, top, new[] { (210f, 0f), (210f, 140f), (230f, 150f), (230f, 176f), (176f, 190f), (0f, 196f) }, 12, Steel);
        Pipe(m, 13, SteelDark, 4, 30, 0, top + new Vector3(-80, 196, 110), top + new Vector3(-80, 270, 110), top + new Vector3(80, 270, 110), top + new Vector3(80, 196, 110));
        Block(m, top + new Vector3(0, 160, -232), new Vector3(130, 46, 56), SteelDark);
        // the agitator: its gearbox on a plate, the motor upright on it
        var ag = new Vector3(240, Cy + R - 18, 0);
        Block(m, ag + Y * 20, new Vector3(340, 40, 340), Steel);
        HotelKit.BevelBox(m, ag + Y * 150, new Vector3(240, 220, 240), 22, new Finish(3 * 16 + 4, 0.8f));
        HotelKit.Turned(m, ag + Y * 260, new[] { (0f, 0f), (110f, 0f), (120f, 20f), (120f, 280f), (100f, 310f), (0f, 320f) }, 10, MotorBlue);
        // the ladder up the east end: two rails from the floor over the dome onto the top, rungs
        foreach (var lz in new[] { -150f, 150f })
            Pipe(m, 20, Steel, 5, 120, 0, new Vector3(Half + 300, 0, lz), new Vector3(Half + 60, Cy + 200, lz), new Vector3(Half - 180, Cy + R + 70, lz), new Vector3(Half - 360, Cy + R + 20, lz));
        for (var k = 1; k <= 5; k++)
        {
            var p = Vector3.Lerp(new Vector3(Half + 300, 0, 0), new Vector3(Half + 60, Cy + 200, 0), k / 6f);
            Pipe(m, 13, Steel, 4, 0, -1, new Vector3(p.X, p.Y, -150), new Vector3(p.X, p.Y, 150));
        }
        // the outlet at the west end: a short pipe, the valve and its lever, the dust cap
        var outlet = new Vector3(-Half + 40, 640, 0);
        Pipe(m, 44, Steel, 8, 0, -1, outlet, outlet - X * 140);
        HotelKit.Lathe(m, outlet - X * 140, -X, Y, Z, new[] { (58f, 0f), (68f, 16f), (68f, 70f), (58f, 86f), (40f, 94f), (40f, 150f), (54f, 158f), (54f, 196f), (0f, 200f) }, 8, i => i >= 5 ? Steel : SteelDark);
        Pipe(m, 12, RedPaint, 4, 0, 0, outlet - X * 180 + Y * 64, outlet - X * 180 + Y * 100 + Z * 210);
        // the control panel on its stand at the tank's south-west: a grey box, a green display, buttons
        var cp = new Vector3(-900, 0, 600);
        Pipe(m, 28, Steel, 6, 0, -1, cp, cp + Y * 1000);
        HotelKit.BevelBox(m, cp + Y * 1230, new Vector3(360, 440, 140), 22, Housing);
        HotelKit.Unlit(m, 15 * 16 + 7, Z, cp + new Vector3(-120, 1300, 71), cp + new Vector3(120, 1300, 71), cp + new Vector3(120, 1390, 71), cp + new Vector3(-120, 1390, 71));
        Text(m, "4", cp + new Vector3(-20, 1378, 74), X, -Y, 13, Z, 9 * 16 + 1);
        foreach (var (bx, colour) in new[] { (-100f, 8 * 16 + 9), (0f, 4 * 16 + 10), (100f, 6 * 16 + 12) })
            HotelKit.Unlit(m, colour, Z, cp + new Vector3(bx - 28, 1120, 71), cp + new Vector3(bx + 28, 1120, 71), cp + new Vector3(bx + 28, 1168, 71), cp + new Vector3(bx - 28, 1168, 71));
        // the plate on the tank's south side
        var pz = MathF.Sqrt(R * R - 150 * 150) + 14;
        HotelKit.Face(m, Enamel, Vector3.Normalize(new Vector3(0, 0.15f, 1)), new Vector3(-520, Cy - 150, pz), new Vector3(-60, Cy - 150, pz), new Vector3(-60, Cy + 40, pz - 28), new Vector3(-520, Cy + 40, pz - 28));
        Text(m, "MILK", new Vector3(-290 - TextWidth("MILK", 26) / 2, Cy + 10, pz - 18), X, Vector3.Normalize(new Vector3(0, -1, 0.15f)), 26, Vector3.Normalize(new Vector3(0, 0.15f, 1)), 12 * 16 + 4, 0.5f);
        // the thermometer dial
        Dial(m, new Vector3(140, Cy - 40, MathF.Sqrt(R * R - 40 * 40) + 4), Z, Y, 70, 0.7f);
        // the inlet from the plate cooler on the wall, over and down into the top
        var (tx, tz) = TankAt;
        Pipe(m, 24, Steel, 6, 140, -1, new Vector3(18250 - tx, 2050, DairyZ + 260 - tz), new Vector3(-700, 2050, DairyZ + 260 - tz), new Vector3(-700, 2050, -150), new Vector3(-700, Cy + R - 80, -150));
        return m.ToBody(header);
    }

    // ================================================================================================================================
    // The dairy's bench and churns: a steel bench, a rack of milk sample bottles and a box of filter socks on it, a stack of buckets under
    // it; three churns beside it (two with their lids on, one open, the milk in it)
    private static Body BuildBench(byte[] header)
    {
        var m = Mesh("the dairy's bench and churns");
        var b = new Vector3(300, 0, 0);
        HotelKit.BevelBox(m, b + Y * 860, new Vector3(900, 50, 600), 16, Steel);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            Pipe(m, 24, Steel, 6, 0, 0, b + new Vector3(sx * 410, 0, sz * 250), b + new Vector3(sx * 410, 835, sz * 250));
        Block(m, b + Y * 250, new Vector3(860, 24, 540), SteelDark, Steel);
        // the sample rack: a wire crate of bottles (milk, blue caps)
        var rack = b + new Vector3(-200, 885, -60);
        Block(m, rack + Y * 40, new Vector3(380, 80, 200), Galv);
        for (var k = 0; k < 4; k++)
            HotelKit.Lathe(m, rack + new Vector3(-135 + k * 90, 20, 0), Y, X, Z, new[] { (0f, 0f), (36f, 0f), (36f, 150f), (16f, 186f), (16f, 206f), (0f, 210f) }, 6, i => i >= 3 ? DipBlue : Milk);
        // a box of filter socks and one lying out
        HotelKit.BevelBox(m, b + new Vector3(220, 885 + 110, 40), new Vector3(300, 220, 220), 12, Cardboard);
        Pipe(m, 30, Enamel, 5, 0, 0, b + new Vector3(40, 910, 210), b + new Vector3(330, 910, 240));
        // the buckets stacked on the shelf
        HotelKit.Lathe(m, b + new Vector3(180, 262, 0), Y, X, Z, new[] { (0f, 0f), (150f, 0f), (158f, 40f), (196f, 420f), (206f, 440f), (186f, 440f), (140f, 70f), (0f, 70f) }, 8, i => i >= 5 ? SteelDark : Galv);
        Pipe(m, 8, Steel, 4, 80, -1, b + new Vector3(-20, 640, 0), b + new Vector3(20, 760, 0), b + new Vector3(340, 760, 0), b + new Vector3(380, 640, 0));
        // the churns
        void Churn(Vector3 at, bool lid)
        {
            HotelKit.Lathe(m, at, Y, X, Z, lid
                ? new[] { (0f, 0f), (140f, 0f), (150f, 20f), (150f, 380f), (110f, 450f), (70f, 500f), (72f, 560f), (0f, 560f) }
                : new[] { (0f, 0f), (140f, 0f), (150f, 20f), (150f, 380f), (110f, 450f), (70f, 500f), (72f, 560f), (64f, 560f), (64f, 520f), (0f, 520f) }, 8,
                i => !lid && i >= 8 ? Milk : i == 7 ? SteelDark : Steel);
            foreach (var s in new[] { -1f, 1f })
                Pipe(m, 13, Steel, 4, 40, 0, at + new Vector3(s * 118, 430, 0), at + new Vector3(s * 176, 420, 0), at + new Vector3(s * 170, 370, 0));
            if (lid) HotelKit.Turned(m, at + Y * 556, new[] { (90f, 0f), (90f, 30f), (60f, 55f), (25f, 60f), (25f, 90f), (0f, 95f) }, 8, new Finish(6 * 16 + 4, 0.9f));
        }
        Churn(new Vector3(-420, 0, 200), true);
        Churn(new Vector3(-660, 0, -100), true);
        Churn(new Vector3(-340, 0, -220), false);
        return m.ToBody(header);
    }

    // ================================================================================================================================
    // The yield board: a chalkboard in a timber frame on an easel, today's yields chalked on it (the ants' names and their measures), the
    // chalk and a rag on its ledge
    private static Body BuildBoard(byte[] header)
    {
        var m = Mesh("the parlour's yield board");
        const float W = 1100, B0 = 860, B1 = 1900, Fz = 40;
        // the easel: two front legs, the back leg, the ledge
        foreach (var s in new[] { -1f, 1f })
            Block(m, new Vector3(s * 420, 1000, Fz - 60), new Vector3(70, 2000, 50), Timber);
        Pipe(m, 24, TimberDark, 4, 0, 0, new Vector3(0, 1800, Fz - 90), new Vector3(0, 0, -500));
        Block(m, new Vector3(0, B0 - 40, Fz + 40), new Vector3(W + 80, 40, 120), Timber, new Finish(1 * 16 + 6, 0.7f));
        // the frame and the slate
        HotelKit.Face(m, Slate, Z, new Vector3(-W / 2, B0, Fz), new Vector3(W / 2, B0, Fz), new Vector3(W / 2, B1, Fz), new Vector3(-W / 2, B1, Fz));
        Block(m, new Vector3(0, B1 + 30, Fz), new Vector3(W + 120, 60, 60), TimberDark);
        Block(m, new Vector3(0, B0 - 10, Fz), new Vector3(W + 120, 40, 60), TimberDark);
        foreach (var s in new[] { -1f, 1f }) Block(m, new Vector3(s * (W / 2 + 30), (B0 + B1) / 2, Fz), new Vector3(60, B1 - B0 + 80, 60), TimberDark);
        // the chalk and the rag on the ledge
        Pipe(m, 12, new Finish(3 * 16 + 12, 0.3f), 4, 0, 0, new Vector3(-300, B0 - 8, Fz + 60), new Vector3(-180, B0 - 8, Fz + 80));
        Pipe(m, 12, new Finish(6 * 16 + 11, 0.4f), 4, 0, 0, new Vector3(-120, B0 - 8, Fz + 50), new Vector3(-30, B0 - 8, Fz + 64));
        HotelKit.Cushion(m, new Vector3(280, B0 + 10, Fz + 60), new Vector3(110, 30, 50), 3, new Finish(4 * 16 + 9, 0.5f), 6, 3);
        // the chalk: "YIELD" underlined, then each ant's name and her measure
        const float Cz = Fz + 6;
        Text(m, "YIELD", new Vector3(-TextWidth("YIELD", 40) / 2, B1 - 70, Cz), X, -Y, 40, Z, Chalk);
        HotelKit.Unlit(m, Chalk, Z, new Vector3(-420, B1 - 302, Cz), new Vector3(420, B1 - 308, Cz), new Vector3(420, B1 - 292, Cz), new Vector3(-420, B1 - 286, Cz));
        var rows = new[] { "MIMI 42", "LULU 38", "FIFI 45", "COCO 40" };
        for (var r = 0; r < rows.Length; r++)
            Text(m, rows[r], new Vector3(-TextWidth(rows[0], 26) / 2 + (r % 2) * 6, B1 - 345 - r * 165, Cz), X, -Y, 26, Z, Chalk);
        return m.ToBody(header);
    }

    // ================================================================================================================================
    // The holding pen's north side (drawn into the background: the waiting ants are always in front of it): the gates at the ramps'
    // feet and the pit's, galvanised posts and rails between; the pen's grooved floor
    private static Body BuildPenNorth(byte[] header)
    {
        var m = Mesh("the holding pen's gates");
        Vector3 W(float x, float h, float z) => new(x - PenMidX, h, z - PenZ0);
        // the posts and rails
        var posts = new[] { PenX0, PitWest - RowDepth, PitWest, PitEast, PitEast + RowDepth, PenX1 };
        foreach (var px in posts) Post(m, W(px, 0, PenZ0), 1180, 36, Galv);
        foreach (var (a, b) in new[] { (PenX0, PitWest - RowDepth), (PitEast + RowDepth, PenX1) })
            foreach (var rh in new[] { 330f, 660f, 1000f })
                Pipe(m, 24, Galv, 6, 0, -1, W(a + 30, rh, PenZ0), W(b - 30, rh, PenZ0));
        // the gates: two leaves at each ramp's foot, one at the pit's end -- frames of tube, two bars, a stay
        void Leaf(float x0, float x1)
        {
            float a = x0 + 50, b = x1 - 20;
            Pipe(m, 24, Galv, 6, 80, -1, W(a, 140, PenZ0), W(a, 1040, PenZ0), W(b, 1040, PenZ0), W(b, 140, PenZ0), W(a + 10, 140, PenZ0));
            foreach (var rh in new[] { 440f, 740f }) Pipe(m, 17, Galv, 5, 0, -1, W(a, rh, PenZ0), W(b, rh, PenZ0));
            Pipe(m, 14, Galv, 4, 0, -1, W(a + 20, 160, PenZ0), W((a + b) / 2, 1020, PenZ0));
        }
        var wm = (PitWest - RowDepth + PitWest) / 2f;
        var em = (PitEast + PitEast + RowDepth) / 2f;
        Leaf(PitWest - RowDepth, wm); Leaf(wm, PitWest);
        Leaf(PitWest, PitEast);
        Leaf(PitEast, em); Leaf(em, PitEast + RowDepth);
        // the pen's floor: grooves across it
        var groove = new Finish(3 * 16 + 4, 0.4f);
        for (var gz = PenZ0 + 512; gz < PenZ1; gz += 512)
            HotelKit.Face(m, groove, Y, W(PenX0 + 60, 3, gz - 12), W(PenX1 - 60, 3, gz - 12), W(PenX1 - 60, 3, gz + 12), W(PenX0 + 60, 3, gz + 12));
        for (var gx = PenX0 + 512; gx < PenX1; gx += 512)
            HotelKit.Face(m, groove, Y, W(gx - 12, 2, PenZ0 + 60), W(gx + 12, 2, PenZ0 + 60), W(gx + 12, 2, PenZ1 - 60), W(gx - 12, 2, PenZ1 - 60));
        return m.ToBody(header);
    }

    // The pit's floor (drawn into the background, its box flat: walked over): the rubber mats, the drain's grating down its middle, the
    // yellow lines along its edges, a puddle, a coiled hose by its south end, a bucket and the teat dip's drum by its west wall
    private static Body BuildPitFloor(byte[] header)
    {
        var m = Mesh("the pit's floor");
        Vector3 W(float x, float h, float z) => new(x - PitMid, h, z - RowMid);
        const float Pz0 = RowMid - RowHalf + 60, Pz1 = RowMid + RowHalf - 60;
        for (var k = 0; k < 4; k++)
        {
            float z0 = Pz0 + k * (Pz1 - Pz0) / 4 + 30, z1 = Pz0 + (k + 1) * (Pz1 - Pz0) / 4 - 30;
            HotelKit.Face(m, Rubber, Y, W(PitWest + 120, 4, z0), W(PitMid - 120, 4, z0), W(PitMid - 120, 4, z1), W(PitWest + 120, 4, z1));
            HotelKit.Face(m, Rubber, Y, W(PitMid + 120, 4, z0), W(PitEast - 120, 4, z0), W(PitEast - 120, 4, z1), W(PitMid + 120, 4, z1));
        }
        HotelKit.Tiles(m, new Finish(3 * 16 + 3, 0.5f), Y, W(PitMid - 80, 5, Pz0 + 40), W(PitMid + 80, 5, Pz0 + 40), W(PitMid + 80, 5, Pz1 - 40), W(PitMid - 80, 5, Pz1 - 40), 1, 40,
            (i, j) => j % 2 == 0 ? 3 * 16 + 2 : 3 * 16 + 7);
        foreach (var lx in new[] { PitWest + 40f, PitEast - 70f })
            HotelKit.Face(m, Yellow, Y, W(lx, 5, Pz0), W(lx + 30, 5, Pz0), W(lx + 30, 5, Pz1), W(lx, 5, Pz1));
        HotelKit.Unlit(m, WaterGlint, Y, W(PitMid - 150, 6, 13900), W(PitMid + 210, 6, 13820), W(PitMid + 260, 6, 14100), W(PitMid - 60, 6, 14240));
        // the hose coiled by the pit's south end
        var hc = W(PitEast - 380, 0, PenZ0 - 700);
        HotelKit.Lathe(m, hc, Y, X, Z, new[] { (200f, 0f), (240f, 20f), (240f, 48f), (200f, 64f), (170f, 48f), (170f, 20f), (200f, 0f) }, 12, _ => Hose);
        // the bucket and the dip drum by the pit's west wall
        var bk = W(PitWest + 260, 0, PenZ0 - 1200);
        HotelKit.Lathe(m, bk, Y, X, Z, new[] { (0f, 0f), (120f, 0f), (126f, 30f), (160f, 330f), (168f, 344f), (152f, 344f), (0f, 250f) }, 8, i => i == 6 ? Milk : i >= 4 ? SteelDark : Galv);
        Pipe(m, 7, Steel, 3, 80, -1, bk + new Vector3(-158, 320, 0), bk + new Vector3(-120, 470, 0), bk + new Vector3(120, 470, 0), bk + new Vector3(158, 320, 0));
        var drum = W(PitWest + 230, 0, PenZ0 - 760);
        HotelKit.Lathe(m, drum, Y, X, Z, new[] { (0f, 0f), (170f, 0f), (180f, 20f), (180f, 200f), (186f, 220f), (180f, 240f), (180f, 640f), (166f, 660f), (0f, 660f) }, 10, _ => DipBlue);
        Pipe(m, 16, SteelDark, 5, 0, 0, drum + new Vector3(60, 660, 0), drum + new Vector3(60, 900, 0));
        Pipe(m, 12, SteelDark, 4, 30, 0, drum + new Vector3(60, 880, 0), drum + new Vector3(140, 880, 0), drum + new Vector3(170, 830, 0));
        return m.ToBody(header);
    }

    // The pen's west side: rails between its north and south corner posts, two posts between; the galvanised water trough inside it (its
    // rolled rim, the water, the float valve's cover and its pipe from the post); an enamel sign facing into the pen
    private static Body BuildPenWest(byte[] header)
    {
        var m = Mesh("the holding pen's west rails and water trough");
        float z0 = PenZ0 - PenMidZ, z1 = PenZ1 - PenMidZ;
        foreach (var pz in new[] { -1088f, 0, 1088f }) Post(m, new Vector3(0, 0, pz), 1180, 36, Galv);
        foreach (var rh in new[] { 330f, 660f, 1000f }) Pipe(m, 24, Galv, 6, 0, -1, new Vector3(0, rh, z0 + 30), new Vector3(0, rh, z1 - 30));
        // the trough
        const float Tx0 = 70, Tx1 = 470, Tz = 640, Th = 540;
        var inside = new Finish(3 * 16 + 3, 0.8f);
        HotelKit.Face(m, Galv, X, new Vector3(Tx1, 60, -Tz), new Vector3(Tx1, 60, Tz), new Vector3(Tx1, Th, Tz), new Vector3(Tx1, Th, -Tz));
        HotelKit.Face(m, Galv, Z, new Vector3(Tx0, 60, Tz), new Vector3(Tx1, 60, Tz), new Vector3(Tx1, Th, Tz), new Vector3(Tx0, Th, Tz));
        HotelKit.Face(m, Galv, -Z, new Vector3(Tx0, 60, -Tz), new Vector3(Tx1, 60, -Tz), new Vector3(Tx1, Th, -Tz), new Vector3(Tx0, Th, -Tz));
        HotelKit.Face(m, inside, X, new Vector3(Tx0 + 30, 200, -Tz + 30), new Vector3(Tx0 + 30, 200, Tz - 30), new Vector3(Tx0 + 30, Th, Tz - 30), new Vector3(Tx0 + 30, Th, -Tz + 30));
        HotelKit.Face(m, inside, -Z, new Vector3(Tx0 + 30, 200, Tz - 30), new Vector3(Tx1 - 30, 200, Tz - 30), new Vector3(Tx1 - 30, Th, Tz - 30), new Vector3(Tx0 + 30, Th, Tz - 30));
        HotelKit.Face(m, Water, Y, new Vector3(Tx0 + 30, Th - 90, -Tz + 30), new Vector3(Tx1 - 30, Th - 90, -Tz + 30), new Vector3(Tx1 - 30, Th - 90, Tz - 30), new Vector3(Tx0 + 30, Th - 90, Tz - 30));
        HotelKit.Unlit(m, WaterGlint, Y, new Vector3(Tx0 + 120, Th - 86, -300), new Vector3(Tx0 + 260, Th - 86, -380), new Vector3(Tx0 + 280, Th - 86, -330), new Vector3(Tx0 + 140, Th - 86, -250));
        Pipe(m, 18, Galv, 5, 30, -1, new Vector3(Tx0 + 15, Th + 10, -Tz + 15), new Vector3(Tx1 - 15, Th + 10, -Tz + 15), new Vector3(Tx1 - 15, Th + 10, Tz - 15), new Vector3(Tx0 + 15, Th + 10, Tz - 15), new Vector3(Tx0 + 15, Th + 10, -Tz + 30));
        foreach (var fz in new[] { -Tz + 80, Tz - 80 })
            Block(m, new Vector3((Tx0 + Tx1) / 2, 30, fz), new Vector3(Tx1 - Tx0 - 40, 60, 80), SteelDark);
        // the float valve's cover at the north end and its pipe from the post
        Block(m, new Vector3((Tx0 + Tx1) / 2, Th + 70, -Tz + 140), new Vector3(Tx1 - Tx0 - 60, 120, 220), Galv, Steel);
        Pipe(m, 16, Copper, 5, 60, -1, new Vector3(30, 0, -1088 + 60), new Vector3(30, 800, -1088 + 60), new Vector3(150, 800, -Tz + 140), new Vector3(150, Th + 130, -Tz + 140));
        // the sign: "WAIT HERE"
        var s = new Vector3(40, 900, 640);
        HotelKit.Face(m, Enamel, X, s + new Vector3(0, 120, -330), s + new Vector3(0, 120, 330), s + new Vector3(0, -120, 330), s + new Vector3(0, -120, -330));
        HotelKit.Face(m, new Finish(12 * 16 + 4, 0.5f), X, s + new Vector3(-4, 130, -340), s + new Vector3(-4, 130, 340), s + new Vector3(-4, -130, 340), s + new Vector3(-4, -130, -340));
        Text(m, "WAIT", s + new Vector3(5, 96, -TextWidth("WAIT", 22) / 2), Z, -Y, 22, X, 12 * 16 + 4, 0.5f);
        Text(m, "HERE", s + new Vector3(5, -10, -TextWidth("HERE", 22) / 2), Z, -Y, 22, X, 12 * 16 + 4, 0.5f);
        return m.ToBody(header);
    }

    // The pen's south side (towards the camera: kept low): its posts, three rails, a walk-through gate in its middle, a bucket on a post
    private static Body BuildPenSouth(byte[] header)
    {
        var m = Mesh("the holding pen's south rails");
        float x0 = PenX0 - PenMidX, x1 = PenX1 - PenMidX;
        const float GateHalf = 420;
        foreach (var p in new[] { x0, -2220f, -1110f, -GateHalf - 40, GateHalf + 40, 1110f, 2220f, x1 }) Post(m, new Vector3(p, 0, 0), 1100, 36, Galv);
        foreach (var rh in new[] { 330f, 660f, 960f })
        {
            Pipe(m, 24, Galv, 6, 0, -1, new Vector3(x0 + 30, rh, 0), new Vector3(-GateHalf - 70, rh, 0));
            Pipe(m, 24, Galv, 6, 0, -1, new Vector3(GateHalf + 70, rh, 0), new Vector3(x1 - 30, rh, 0));
        }
        Pipe(m, 20, Galv, 6, 60, -1, new Vector3(-GateHalf + 10, 120, 0), new Vector3(-GateHalf + 10, 980, 0), new Vector3(GateHalf - 10, 980, 0), new Vector3(GateHalf - 10, 120, 0), new Vector3(-GateHalf + 20, 120, 0));
        foreach (var rh in new[] { 400f, 690f }) Pipe(m, 15, Galv, 5, 0, -1, new Vector3(-GateHalf + 10, rh, 0), new Vector3(GateHalf - 10, rh, 0));
        Block(m, new Vector3(GateHalf - 20, 820, 0), new Vector3(60, 90, 70), SteelDark);
        // a bucket hung on a post inside the pen, honeydew in it
        var bk = new Vector3(1110, 560, -120);
        HotelKit.Lathe(m, bk, Y, X, Z, new[] { (0f, 0f), (100f, 0f), (104f, 20f), (132f, 260f), (140f, 272f), (126f, 272f), (0f, 200f) }, 8, i => i == 6 ? Honey : i >= 4 ? SteelDark : RedPaint);
        Pipe(m, 7, Steel, 3, 60, -1, bk + new Vector3(-130, 260, 0), bk + new Vector3(-80, 440, 60), bk + new Vector3(0, 460, 110), bk + new Vector3(60, 420, 120));
        return m.ToBody(header);
    }

    // The pen's east side: posts and rails; the sugar lick inside it, an amber block of honeydew in a steel holder on the rails, and a rack
    // of sugar cane
    private static Body BuildPenEast(byte[] header)
    {
        var m = Mesh("the holding pen's east rails and sugar lick");
        float z0 = PenZ0 - PenMidZ, z1 = PenZ1 - PenMidZ;
        foreach (var pz in new[] { -1088f, 0, 1088f }) Post(m, new Vector3(0, 0, pz), 1100, 36, Galv);
        foreach (var rh in new[] { 330f, 660f, 960f }) Pipe(m, 24, Galv, 6, 0, -1, new Vector3(0, rh, z0 + 30), new Vector3(0, rh, z1 - 30));
        // the lick: a holder (a back plate, a wire basket) and the block in it
        var lk = new Vector3(-150, 520, LickZ - PenMidZ);
        Block(m, lk + new Vector3(110, 0, 0), new Vector3(20, 380, 420), Galv);
        HotelKit.BevelBox(m, lk + new Vector3(-10, -20, 0), new Vector3(220, 300, 340), 40, Honey);
        foreach (var dz in new[] { -170f, 0, 170f })
            Pipe(m, 9, Galv, 4, 40, -1, lk + new Vector3(110, -190, dz), lk + new Vector3(-130, -190, dz), lk + new Vector3(-130, 150, dz));
        Pipe(m, 9, Galv, 4, 0, -1, lk + new Vector3(-130, -60, -180), lk + new Vector3(-130, -60, 180));
        // the rack of sugar cane: a V of bars, the canes leaning in it
        var rk = new Vector3(-180, 760, 620);
        foreach (var dz in new[] { -300f, 300f })
            Pipe(m, 14, Galv, 4, 0, -1, rk + new Vector3(170, 240, dz), rk + new Vector3(-40, -260, dz), rk + new Vector3(-230, 240, dz));
        Pipe(m, 14, Galv, 4, 0, -1, rk + new Vector3(-230, 240, -300), rk + new Vector3(-230, 240, 300));
        for (var k = 0; k < 6; k++)
        {
            float dz = -260 + k * 104, lean = (k % 2 == 0 ? 1 : -1) * 60;
            Pipe(m, 22, new Finish(8 * 16 + 7, 0.6f), 5, 0, 0, rk + new Vector3(-30 + lean, -200, dz), rk + new Vector3(-160 + lean, 420, dz + 30));
        }
        return m.ToBody(header);
    }
}

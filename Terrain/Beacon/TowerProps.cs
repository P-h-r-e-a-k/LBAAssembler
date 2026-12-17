using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// Old Tock's clock tower's own bodies (ClockTowerRoom places them), on an entity of their own (CitadelProps.InstallOwn). Each stands on the
// floor at its origin, its front towards +z; a wall piece's back on z 0 (placed facing out of its wall). Hard things have faces of their
// own corners, round ones share them (HotelKit, TowerKit), so the game's light shows their edges and their curves:
//   - ClockWindow: the back of the clock's face, high in the north wall over the door -- the day through its frosted glass, the numerals
//     painted on it seen backwards, the hands' backs, the iron tracery holding the glass, a moulded stone ring round it; the motion work
//     at its middle and the lead-off rod down to the movement (TowerWorks);
//   - DoorFrame: the door's oak frame inside the north wall, the plank door swung back against the wall beside it;
//   - Workbench: Tock's bench -- oak, its drawers, a shelf under it, his vice; BenchTop, what is on it: his lamp (lit), his magnifier,
//     parts trays, a mainspring and a coil spring, a little movement he is mending, his screwdriver and tweezers, an oil can;
//   - WingStand: a tailor's dummy of Twinsen's size on a turned pole and three feet, the wings (TowerWorks) on its back;
//   - ClockShelf, ClockShelfMid, ClockShelfTop: three oak shelves of clocks on the north wall, a body each -- mantel clocks, carriage
//     clocks, alarm clocks with their bells, pocket watches on a rack, a skeleton clock under its glass dome;
//   - CuckooA, CuckooB: cuckoo clocks for the walls -- a carved house, its dial, its door with the bird looking out, pine-cone weights;
//   - Longcase: a longcase clock, its hood's arched dial, its trunk's window on the bob;
//   - Gallery: a landing high on the west wall under the flat wheels, its rail, its brackets, and the ladder up to it;
//   - Cabinet: a cabinet of little drawers for parts, each with its brass label holder and knob;
//   - Pegboard: his tools on a board on the west wall -- hammers, a saw, pliers, files, screwdrivers, a hand drill, a coil of wire;
//   - Crates: two crates, spare wheels standing in the open one, an oil barrel and its funnel.
internal static class TowerProps
{
    private const string What = "Old Tock's clock tower";
    public const int ClockWindow = 1, DoorFrame = 3, Workbench = 4, WingStand = 5, ClockShelf = 6, CuckooA = 7, CuckooB = 8, Longcase = 9,
        Gallery = 10, Cabinet = 11, Pegboard = 12, Crates = 13, ClockShelfMid = 14, ClockShelfTop = 15, BenchTop = 16;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a finish's light runs its colour up to light x 9 steps of its ramp: its colour's place + that stays within the ramp's 16)
    private static readonly Finish Oak = new(1 * 16 + 6, 0.9f), OakPale = new(1 * 16 + 7, 0.85f), OakDark = new(1 * 16 + 4, 0.8f), Walnut = new(1 * 16 + 3, 0.85f),
        Pine = new(2 * 16 + 6, 0.9f), PineDark = new(2 * 16 + 4, 0.9f), Brass = new(6 * 16 + 5, 0.95f), BrassDark = new(6 * 16 + 3, 0.95f),
        Iron = new(3 * 16 + 2, 0.7f), Steel = new(3 * 16 + 4, 0.8f), Stone = new(14 * 16 + 6, 0.85f), StoneDark = new(14 * 16 + 4, 0.8f),
        Linen = new(2 * 16 + 9, 0.6f), Red = new(4 * 16 + 5, 0.9f), Green = new(9 * 16 + 3, 0.8f), Cream = new(2 * 16 + 11, 0.4f), Leather = new(5 * 16 + 4, 0.9f),
        Blue = new(12 * 16 + 5, 0.9f), Black = new(3 * 16 + 1, 0.5f), CrateWood = new(1 * 16 + 7, 0.85f), CrateDark = new(1 * 16 + 5, 0.85f);
    // unlit: the day through the glass, the painting on it, the lamp's bulb and the inside of its shade
    private const int Day = 2 * 16 + 14, DayEdge = 2 * 16 + 12, Paint = 1 * 16 + 2, Hand = 1 * 16 + 1, Bulb = 15 * 16 + 4, ShadeInside = 6 * 16 + 13;
    private const int Glass = 10 * 16 + 10;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (ClockWindow, "the back of the clock's face", BuildClockWindow),
            (DoorFrame, "the tower door's frame and door", BuildDoorFrame),
            (Workbench, "Tock's workbench", BuildWorkbench),
            (BenchTop, "the things on Tock's bench", BuildBenchTop),
            (WingStand, "the wings' stand", BuildWingStand),
            (ClockShelf, "the shelves of clocks, the bottom one", h => BuildClockShelf(h, 0)),
            (ClockShelfMid, "the shelves of clocks, the middle one", h => BuildClockShelf(h, 1)),
            (ClockShelfTop, "the shelves of clocks, the top one", h => BuildClockShelf(h, 2)),
            (CuckooA, "a cuckoo clock", h => BuildCuckoo(h, false)),
            (CuckooB, "a small cuckoo clock", h => BuildCuckoo(h, true)),
            (Longcase, "the longcase clock", BuildLongcase),
            (Gallery, "the gallery and its ladder", BuildGallery),
            (Cabinet, "the cabinet of parts", BuildCabinet),
            (Pegboard, "Tock's tool board", BuildPegboard),
            (Crates, "crates and the oil barrel", BuildCrates),
        }.Select(b => (b.Item1, b.Item2, (Func<byte[], Body>)(h => { try { return b.Item3(h); } catch (Exception e) { throw new System.IO.InvalidDataException($"{b.Item2}: {e.Message}"); } })));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in (the engine never turns a box with its actor: square ones for what is placed turned, and the west wall's in
    // the world's axes). A box also sorts its actor among the others (SORT.CPP TreeInsert: by the widest gap between two boxes), and a
    // thing drawn into the background (ClockTowerRoom's backdrops, OBJ_BACKGROUND) takes into the background whatever was drawn before it
    // in its square of the screen (OBJECT.CPP: CopyBlock Log -> Screen on a full redraw, as the camera pans): a box up out of the way
    // sorted the door's frame after Twinsen, and he was left painted in the doorway (seen in the engine, 2026-12-17). So what hangs on a
    // wall has its box deep behind it, before anything in the room; the bench's top and the shelves' clocks share the box of what they
    // stand on (no gap either way: drawn in the actors' order, the bench and the shelves first)
    private static readonly short[] BehindNorthWall = { -60, 1300, -2000, 60, 1360, -1500 }, BehindWestWall = { -2000, 1300, -60, -1500, 1360, 60 };
    private static readonly short[] BenchBox = { -720, 0, -340, 720, 820, 340 }, ShelfBox = { -1240, 0, 0, 1240, 2300, 330 };
    public static short[]? Box(int generic) => generic switch
    {
        ClockWindow or DoorFrame => BehindNorthWall,
        Workbench or BenchTop => BenchBox,
        WingStand => new short[] { -230, 0, -230, 230, 1000, 230 },
        ClockShelf or ClockShelfMid or ClockShelfTop => ShelfBox,
        CuckooA or CuckooB or Pegboard => BehindWestWall,
        Longcase => new short[] { -290, 0, -290, 290, 2300, 290 },
        Gallery => new short[] { 0, 0, -320, 1560, 3200, 320 },
        Cabinet => new short[] { -460, 0, -460, 460, 1560, 460 },
        Crates => new short[] { -620, 0, -620, 620, 1000, 620 },
        _ => null,
    };

    // ---- the pieces they share
    // a polygon of corners of its own (HotelKit's, so faces can be given straight)
    private static void F(CarMesh m, Finish f, Vector3 n, params Vector3[] c) => HotelKit.Face(m, f, n, c);
    private static void U(CarMesh m, int colour, Vector3 n, params Vector3[] c) => HotelKit.Unlit(m, colour, n, c);
    private static void Box(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null) => HotelKit.BevelBox(m, c, size, b, f, top);

    // A clock's dial facing `normal` at `c` (`up` its twelve): a cream face, a brass bezel round it, four hour marks, the hands at `hour`
    // and `minute` (in hours, 0-12, on the dial's own face)
    private static void Dial(CarMesh m, Vector3 c, float r, Vector3 normal, Vector3 up, float hour = 10.15f, float minute = 2f, int n = 12, bool bezel = true)
    {
        var w = Vector3.Normalize(normal);
        var right = Vector3.Normalize(Vector3.Cross(up, w));
        up = Vector3.Cross(w, right);
        m.Light = Cream.Light;
        var mid = m.P(0, c);
        var ring = Enumerable.Range(0, n).Select(k => m.P(0, c + (right * MathF.Cos(k * MathF.Tau / n) + up * MathF.Sin(k * MathF.Tau / n)) * r)).ToArray();
        for (var k = 0; k < n; k++) m.In(new[] { mid, ring[k], ring[(k + 1) % n] }, Cream.Colour, c + w * 1000);
        if (bezel)
            TowerKit.Lathe(m, 0, c - w * r * 0.08f, w, right, up, new[] { (r * 1.16f, 0f), (r * 1.18f, r * 0.08f), (r * 1.08f, r * 0.2f), (r * 0.98f, r * 0.14f) }, n, _ => Brass);
        Vector3 At(float hours, float rr) { var a = MathF.PI / 2 - hours * MathF.Tau / 12; return c + (right * MathF.Cos(a) + up * MathF.Sin(a)) * rr + w * r * 0.03f; }
        foreach (var h in new[] { 0f, 3f, 6f, 9f })
        {
            var a = MathF.PI / 2 - h * MathF.Tau / 12;
            var d = right * MathF.Cos(a) + up * MathF.Sin(a);
            var s = Vector3.Cross(w, d);
            var p = c + d * r * 0.86f + w * r * 0.02f;
            U(m, Paint, w, p - s * r * 0.04f, p + d * r * 0.1f - s * r * 0.04f, p + d * r * 0.1f + s * r * 0.04f, p + s * r * 0.04f);
        }
        void HandOf(float hours, float length, float width)
        {
            var tip = At(hours, r * length);
            var a = MathF.PI / 2 - hours * MathF.Tau / 12;
            var s = Vector3.Cross(w, right * MathF.Cos(a) + up * MathF.Sin(a)) * r * width;
            var root = c + w * r * 0.04f;
            U(m, Hand, w, root - s, tip, root + s);
        }
        HandOf(hour, 0.5f, 0.07f);
        HandOf(minute, 0.82f, 0.045f);
    }

    // ---- the back of the clock's face (its middle DialHeight over the floor, in the wall's plane)
    private static float DialHeight => ClockTowerRoom.DialY - ClockTowerRoom.FloorY;
    public static Body BuildClockWindow(byte[] header)
    {
        var m = new CarMesh("the back of the clock's face", new[] { -1 }) { Limit = 2000 };
        var c = V(0, DialHeight, 0);
        float R = ClockTowerRoom.DialRadius;
        // the moulded stone ring round it
        HotelKit.Lathe(m, c, Z, X, Y, new[] { (R + 140, 0f), (R + 132, 34f), (R + 96, 50f), (R + 40, 50f), (R + 10, 30f), (R, 12f) }, 32, k => k == 2 ? Stone : StoneDark);
        // the glass: the day through it, paler towards its middle
        m.Light = 0;
        var mid = m.P(0, c + Z * 6);
        var inner = Enumerable.Range(0, 24).Select(k => m.P(0, c + Z * 6 + (X * MathF.Cos(k * MathF.Tau / 24) + Y * MathF.Sin(k * MathF.Tau / 24)) * R * 0.55f)).ToArray();
        var outer = Enumerable.Range(0, 24).Select(k => m.P(0, c + Z * 6 + (X * MathF.Cos(k * MathF.Tau / 24) + Y * MathF.Sin(k * MathF.Tau / 24)) * (R + 4))).ToArray();
        for (var k = 0; k < 24; k++)
        {
            m.In(new[] { mid, inner[k], inner[(k + 1) % 24] }, Day, c + Z * 1000, unlit: true);
            m.In(new[] { inner[k], outer[k], outer[(k + 1) % 24], inner[(k + 1) % 24] }, DayEdge, c + Z * 1000, unlit: true);
        }
        // the numerals painted on its front, seen from behind: backwards, their feet towards the middle (I, V and X of strokes)
        for (var h = 1; h <= 12; h++)
        {
            // (seen from behind the twelve is still at the top, the three on the left)
            var a = MathF.PI / 2 + h * MathF.Tau / 12;
            var outward = X * MathF.Cos(a) + Y * MathF.Sin(a);
            var across = Vector3.Cross(Z, outward);   // (to the right of the numeral's foot, seen from the front -- so to its left from here)
            var foot = c + outward * R * 0.62f + Z * 9;
            var glyphs = Roman(h);
            float width = 46, height = 118, gap = 14, total = glyphs.Sum(g => g == 'I' ? 14f : width) + gap * (glyphs.Length - 1);
            var x = total / 2;   // (from the numeral's right end seen from behind: its first letter is on the right from here)
            foreach (var g in glyphs)
            {
                var gw = g == 'I' ? 14f : width;
                Vector3 P(float gx, float gy) => foot + across * (x - gx) + outward * gy;
                void Stroke(float x0, float y0, float x1, float y1, float t)
                {
                    var d = Vector2.Normalize(new Vector2(x1 - x0, y1 - y0));
                    var s = new Vector2(-d.Y, d.X) * t / 2;
                    U(m, Paint, Z, P(x0 - s.X, y0 - s.Y), P(x1 - s.X, y1 - s.Y), P(x1 + s.X, y1 + s.Y), P(x0 + s.X, y0 + s.Y));
                }
                if (g == 'I') Stroke(7, 0, 7, height, 14);
                else if (g == 'V') { Stroke(0, height, gw / 2, 0, 12); Stroke(gw / 2, 0, gw, height, 12); }
                else { Stroke(0, 0, gw, height, 12); Stroke(gw, 0, 0, height, 12); }
                x -= gw + gap;
            }
        }
        // the minute ring painted inside the numerals
        for (var k = 0; k < 24; k++)
        {
            float a0 = k * MathF.Tau / 24, a1 = (k + 1) * MathF.Tau / 24;
            Vector3 D(float a) => X * MathF.Cos(a) + Y * MathF.Sin(a);
            U(m, Paint, Z, c + D(a0) * R * 0.5f + Z * 9, c + D(a1) * R * 0.5f + Z * 9, c + D(a1) * R * 0.52f + Z * 9, c + D(a0) * R * 0.52f + Z * 9);
        }
        // the hands' backs, dark against the day: the hour hand's spade, the minute hand's long pointer, their counterweights
        void HandBack(float angle, float length, float width, float tail)
        {
            var d = X * MathF.Cos(angle) + Y * MathF.Sin(angle);
            var s = Vector3.Cross(Z, d);
            var o = c + Z * 14;
            U(m, Hand, Z, o - d * tail - s * width * 0.6f, o + d * length * 0.7f - s * width, o + d * length * 0.7f + s * width, o - d * tail + s * width * 0.6f);
            U(m, Hand, Z, o + d * length * 0.7f - s * width * 1.6f, o + d * length, o + d * length * 0.7f + s * width * 1.6f);
        }
        HandBack(MathF.PI * 0.18f, R * 0.5f, 26, 90);
        HandBack(MathF.PI * 0.78f, R * 0.8f, 16, 140);
        // the iron tracery: a ring at the numerals' feet, six bars from it out to the stone
        var ringPath = Enumerable.Range(0, 25).Select(k => c + Z * 22 + (X * MathF.Cos(k * MathF.Tau / 24) + Y * MathF.Sin(k * MathF.Tau / 24)) * R * 0.46f).ToList();
        ModelKit.Tube(m, ringPath, 14, 4, Iron, false, false);
        for (var k = 0; k < 6; k++)
        {
            var a = MathF.PI / 12 + k * MathF.Tau / 6;
            var d = X * MathF.Cos(a) + Y * MathF.Sin(a);
            ModelKit.Beam(m, c + d * R * 0.47f + Z * 22, c + d * (R + 8) + Z * 22, Z, 28, 22, 0, Iron);
        }
        // the motion work at its middle, the hands' arbors through the glass, and the lead-off rod down to the movement's centre arbor
        HotelKit.Lathe(m, c + Z * 10, Z, X, Y, new[] { (0f, 0f), (40f, 0f), (40f, 36f), (110f, 40f), (110f, 120f), (90f, 140f), (0f, 140f) }, 10, k => k >= 3 ? BrassDark : Steel);
        Box(m, c + V(-130, -40, 80), V(120, 120, 110), 14, Iron);
        var lead = V(ClockTowerRoom.MovementX + TowerWorks.CentreAt.X - ClockTowerRoom.DoorX, TowerWorks.CentreAt.Y, 250);
        var from = c + V(-190, -40, 80);
        HotelKit.Rod(m, from, lead, 13, Steel, 6);
        HotelKit.Orb(m, from, 28, BrassDark, 6, 3);
        HotelKit.Orb(m, Vector3.Lerp(from, lead, 0.5f), 24, BrassDark, 6, 3);
        Box(m, lead + V(0, 0, -20), V(90, 90, 70), 12, Iron);
        return m.ToBody(header);
    }
    private static string Roman(int h) => h switch
    {
        1 => "I", 2 => "II", 3 => "III", 4 => "IIII", 5 => "V", 6 => "VI", 7 => "VII", 8 => "VIII", 9 => "IX", 10 => "X", 11 => "XI", _ => "XII",
    };

    // ---- the door's frame (round the gap in the wall, its middle x 0) and the door swung back against the wall to its east
    public static Body BuildDoorFrame(byte[] header)
    {
        var m = new CarMesh("the tower door's frame and door", new[] { -1 }) { Limit = 2000 };
        float half = 512, high = ClockTowerRoom.DoorLintel * 256;
        foreach (var s in new[] { -1f, 1f })
        {
            Box(m, V(s * (half + 55), high / 2 + 40, 45), V(110, high + 80, 90), 14, Oak, OakPale);
            Box(m, V(s * (half + 55), 60, 50), V(150, 120, 100), 12, StoneDark);
        }
        Box(m, V(0, high + 90, 50), V(2 * half + 300, 140, 100), 16, Oak, OakPale);
        // (its keystone: a brass plate with the clockmaker's wheel on it)
        TowerKit.Gear(m, 0, V(0, high + 90, 104), Z, X, 38, 52, 12, 8, Brass, BrassDark, hub: 14);
        // the door, swung back against the wall west of the frame: planks, two iron straps with their hinges' knuckles by the frame, a
        // ring handle at its far edge
        float w = 1000, x0 = -half - 130 - w, h = high - 30;
        for (var k = 0; k < 6; k++)
        {
            var px = x0 + k * w / 6;
            Box(m, V(px + w / 12, h / 2 + 10, 42), V(w / 6 - 6, h, 50), 8, k % 2 == 0 ? Oak : OakDark, OakPale);
        }
        foreach (var y in new[] { 260f, h - 260 })
        {
            Box(m, V(x0 + w * 0.58f, y, 74), V(w * 0.86f, 70, 14), 5, Iron);
            HotelKit.Rod(m, V(x0 + w + 30, y - 50, 60), V(x0 + w + 30, y + 50, 60), 22, Iron, 6);
        }
        HotelKit.Lathe(m, V(x0 + 140, h / 2, 80), Z, X, Y, new[] { (60f, 0f), (70f, 12f), (60f, 24f), (50f, 12f) }, 10, _ => Iron);
        return m.ToBody(header);
    }

    // ---- Tock's bench: its top 800 high, x +-700, z +-320; its drawers on the room's side (+z); his vice
    private const float BenchTopY = 800;
    public static Body BuildWorkbench(byte[] header)
    {
        var m = new CarMesh("Tock's workbench", new[] { -1 }) { Limit = 2000 };
        const float top = BenchTopY;
        Box(m, V(0, top - 40, 0), V(1400, 80, 640), 14, Oak, OakPale);
        foreach (var (sx, sz) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
            Box(m, V(sx * 630, (top - 80) / 2, sz * 260), V(96, top - 80, 96), 12, OakDark);
        // (the stretchers and the shelf low between the legs, a toolbox on it)
        Box(m, V(0, 150, 0), V(1280, 44, 540), 10, Oak);
        HotelKit.HardBox(m, V(-630, 320, 0), V(70, 70, 440), OakDark);
        HotelKit.HardBox(m, V(630, 320, 0), V(70, 70, 440), OakDark);
        Box(m, V(-330, 250, -60), V(380, 160, 220), 12, Red, Red);
        HotelKit.Rod(m, V(-460, 345, -60), V(-200, 345, -60), 12, Iron, 6);
        // the drawer bank on the room's side, three drawers (their fronts, their lit top edges), brass pulls
        Box(m, V(370, 560, 250), V(520, 320, 140), 10, OakDark);
        for (var k = 0; k < 3; k++)
        {
            var y = 650 - k * 96;
            F(m, Oak, Z, V(134, y - 42, 330), V(606, y - 42, 330), V(606, y + 38, 330), V(134, y + 38, 330));
            F(m, OakPale, V(0, 1, 1), V(130, y + 44, 322), V(610, y + 44, 322), V(606, y + 38, 330), V(134, y + 38, 330));
            HotelKit.Orb(m, V(370, y, 344), 16, Brass, 6, 2);
        }
        // the vice at its west end
        Box(m, V(-600, top + 70, 230), V(150, 140, 130), 18, Green);
        HotelKit.HardBox(m, V(-600, top + 70, 330), V(150, 120, 50), Green);
        HotelKit.Rod(m, V(-600, top + 60, 350), V(-600, top + 60, 470), 14, Steel, 6);
        HotelKit.Rod(m, V(-680, top + 60, 470), V(-520, top + 60, 470), 10, Steel, 6);
        return m.ToBody(header);
    }

    // ---- what is on the bench (placed where the bench is)
    public static Body BuildBenchTop(byte[] header)
    {
        var m = new CarMesh("the things on Tock's bench", new[] { -1 }) { Limit = 2000 };
        const float top = BenchTopY;
        // the lamp at its back corner: a weighted foot, a jointed arm, a brass shade, its bulb lit and the inside of its shade
        HotelKit.Turned(m, V(520, top, -220), new[] { (0f, 0f), (110f, 0f), (110f, 24f), (70f, 44f), (26f, 54f), (0f, 60f) }, 10, Brass);
        var elbow = V(470, top + 470, -160);
        var head = V(300, top + 560, -30);
        HotelKit.Rod(m, V(520, top + 50, -220), elbow, 12, BrassDark, 6);
        HotelKit.Rod(m, elbow, head, 12, BrassDark, 6);
        HotelKit.Orb(m, elbow, 22, Brass, 6, 3);
        var down = Vector3.Normalize(V(-0.3f, -1, 0.15f));
        var sx2 = Vector3.Normalize(Vector3.Cross(down, Z));
        var sz2 = Vector3.Cross(sx2, down);
        HotelKit.Lathe(m, head - down * 30, down, sx2, sz2, new[] { (0f, 0f), (50f, 10f), (90f, 60f), (150f, 160f), (158f, 176f) }, 12, k => k >= 2 ? Green : Brass);
        // (the shade's inside, lit by its bulb: drawn unlit, facing down)
        m.Light = 0;
        var rim = Enumerable.Range(0, 12).Select(k => m.P(0, head + down * 146 + (sx2 * MathF.Cos(k * MathF.Tau / 12) + sz2 * MathF.Sin(k * MathF.Tau / 12)) * 146)).ToArray();
        var inside = m.P(0, head + down * 60);
        for (var k = 0; k < 12; k++) m.In(new[] { inside, rim[k], rim[(k + 1) % 12] }, ShadeInside, head + down * 1000, unlit: true);
        var bulb = Enumerable.Range(0, 6).Select(k => m.P(0, head + down * 110 + (sx2 * MathF.Cos(k * MathF.Tau / 6) + sz2 * MathF.Sin(k * MathF.Tau / 6)) * 44)).ToArray();
        var bulbTip = m.P(0, head + down * 150);
        for (var k = 0; k < 6; k++) m.In(new[] { bulbTip, bulb[k], bulb[(k + 1) % 6] }, Bulb, head + down * 1000, unlit: true);
        // the magnifier on its stand, its lens seen through
        var lens = V(-150, top + 330, 40);
        HotelKit.Turned(m, V(-150, top, -80), new[] { (0f, 0f), (70f, 0f), (70f, 18f), (20f, 30f), (0f, 34f) }, 8, Iron);
        HotelKit.Rod(m, V(-150, top + 30, -80), lens + V(0, -100, -60), 9, Steel, 5);
        var tilt = Vector3.Normalize(V(0, 0.55f, 1));
        var lu = X;
        var lv = Vector3.Cross(tilt, lu);
        HotelKit.Lathe(m, lens - tilt * 8, tilt, lu, lv, new[] { (100f, 0f), (110f, 6f), (110f, 14f), (100f, 18f) }, 12, _ => Brass);
        var lensRing = Enumerable.Range(0, 10).Select(k => lens + (lu * MathF.Cos(k * MathF.Tau / 10) + lv * MathF.Sin(k * MathF.Tau / 10)) * 100).ToArray();
        for (var k = 1; k + 1 < 10; k++) m.Pane(0, Glass, lensRing[0], lensRing[k], lensRing[k + 1]);
        // two parts trays, a few wheels in them
        foreach (var (tx, tz, n) in new[] { (-330f, 180f, 2), (60f, 200f, 1) })
        {
            HotelKit.HardBox(m, V(tx, top + 8, tz), V(260, 16, 170), Walnut);
            foreach (var (ex, ez, ew) in new[] { (0f, -80f, 260f), (0f, 80f, 260f), (-125f, 0f, 20f), (125f, 0f, 20f) })
                HotelKit.HardBox(m, V(tx + ex, top + 30, tz + ez), ew > 100 ? V(ew, 44, 14) : V(14, 44, 170), Walnut);
            for (var k = 0; k < n; k++)
                TowerKit.Gear(m, 0, V(tx - 50 + k * 90, top + 26, tz - 10 + k * 14), Y, X, 26 + k * 8, 36 + k * 8, 8 + k * 2, 6, Brass, BrassDark);
        }
        // a mainspring coiled flat, and a coil spring
        var spiral = Enumerable.Range(0, 31).Select(k => { var a = k * MathF.Tau / 10; var r = 20 + k * 3f; return V(-430 + r * MathF.Cos(a), top + 6, -70 + r * MathF.Sin(a)); }).ToList();
        ModelKit.Tube(m, spiral, 6, 3, Steel, false, false);
        var helix = Enumerable.Range(0, 25).Select(k => { var a = k * MathF.Tau / 8; return V(230 + k * 7, top + 34 + 26 * MathF.Sin(a), 60 + 26 * MathF.Cos(a)); }).ToList();
        ModelKit.Tube(m, helix, 6, 3, Steel, false, false);
        // the little movement he is mending: two plates on pillars, a wheel and its dial
        HotelKit.HardBox(m, V(-260, top + 120, -110), V(220, 240, 14), Brass);
        HotelKit.HardBox(m, V(-260, top + 120, -40), V(220, 240, 14), Brass);
        foreach (var px in new[] { -350f, -170f })
            HotelKit.Rod(m, V(px, top + 30, -110), V(px, top + 30, -40), 8, Steel, 4);
        TowerKit.Gear(m, 0, V(-230, top + 150, -28), Z, X, 64, 80, 16, 8, Brass, BrassDark, hub: 12);
        Dial(m, V(-140, top + 70, -22), 46, Z, Y, 3.5f, 11.2f, 10, false);
        // his screwdriver and tweezers, an oil can
        HotelKit.Rod(m, V(80, top + 12, 40), V(260, top + 12, 0), 6, Steel, 4);
        HotelKit.Rod(m, V(260, top + 12, 0), V(380, top + 14, -26), 16, Red, 6);
        HotelKit.Rod(m, V(-20, top + 6, 70), V(150, top + 10, 120), 4, Steel, 4);
        HotelKit.Rod(m, V(-20, top + 6, 76), V(150, top + 6, 140), 4, Steel, 4);
        HotelKit.Turned(m, V(620, top, 140), new[] { (0f, 0f), (74f, 0f), (78f, 10f), (78f, 30f), (60f, 44f), (24f, 60f), (20f, 90f), (0f, 92f) }, 8, Brass);
        HotelKit.Rod(m, V(620, top + 70, 140), V(470, top + 210, 230), 6, Brass, 4);
        return m.ToBody(header);
    }

    // ---- the wings' stand: a tailor's dummy of Twinsen's size, facing +z, its back's middle 120 behind its pole at y 700
    public static Body BuildWingStand(byte[] header)
    {
        var m = new CarMesh("the wings' stand", new[] { -1 }) { Limit = 2000 };
        // three feet splayed from the pole's foot, brass caps
        for (var k = 0; k < 3; k++)
        {
            var a = MathF.PI / 2 + k * MathF.Tau / 3;
            var toe = V(260 * MathF.Cos(a), 20, 260 * MathF.Sin(a));
            HotelKit.Rod(m, V(0, 160, 0), toe, 20, Walnut, 6);
            HotelKit.Orb(m, toe, 24, Brass, 6, 2, 0.7f);
        }
        HotelKit.Post(m, V(0, 120, 0), 330, 22, 2, Walnut, 8);
        // the torso: padded linen turned round the pole, oval across (deeper side to side than front to back), its hips, its waist drawn
        // in, its chest, its shoulders rounded off to the neck; a stitched seam down its front; a turned knob for a neck
        HotelKit.Lathe(m, V(0, 440, 0), Y, X, Z * 0.64f,
            new[] { (0f, 0f), (110f, 2f), (148f, 30f), (146f, 90f), (126f, 150f), (138f, 210f), (176f, 280f), (196f, 350f), (192f, 400f), (160f, 440f), (96f, 466f), (58f, 474f), (0f, 476f) },
            16, _ => Linen);
        HotelKit.Turned(m, V(0, 908, 0), new[] { (0f, 0f), (50f, 0f), (44f, 30f), (56f, 56f), (36f, 80f), (0f, 88f) }, 8, Walnut);
        U(m, Paint, Z, V(-4, 600, 96), V(4, 600, 96), V(4, 820, 124), V(-4, 820, 124));
        // a brass label on the pole: Tock's mark
        Box(m, V(0, 300, 32), V(90, 50, 10), 4, Brass);
        return m.ToBody(header);
    }

    // ---- the shelves of clocks on the north wall: three oak shelves x +-1200, 300 deep, at y 1000, 1460, 1920 -- one a body, `which` 0 the
    // bottom one
    public static Body BuildClockShelf(byte[] header, int which)
    {
        var m = new CarMesh("the shelves of clocks", new[] { -1 }) { Limit = 2000 };
        var y = new[] { 1000f, 1460f, 1920f }[which];
        Box(m, V(0, y - 20, 160), V(2400, 40, 300), 8, Oak, OakPale);
        // (its brackets under it at each end and the middle: an upright on the wall, a brace out under the board)
        foreach (var x in new[] { -1100f, 0f, 1100f })
        {
            ModelKit.Beam(m, V(x, y - 200, 16), V(x, y - 40, 16), Z, 40, 30, 0, OakDark);
            ModelKit.Beam(m, V(x, y - 170, 40), V(x, y - 50, 250), X, 30, 30, 0, OakDark);
        }
        switch (which)
        {
            case 0:
                // two mantel clocks, an alarm clock, a carriage clock, a skeleton clock under its dome
                Mantel(m, V(-860, y, 150), 1f, Walnut, 10.1f);
                Alarm(m, V(-420, y, 150), Red);
                Carriage(m, V(-60, y, 150));
                Skeleton(m, V(400, y, 150));
                Mantel(m, V(860, y, 150), 0.8f, Oak, 4.6f);
                break;
            case 1:
                // a carriage clock, a mantel clock, an alarm clock, a row of pocket watches on a little rack
                Carriage(m, V(-900, y, 150));
                Mantel(m, V(-420, y, 150), 0.9f, OakDark, 7.3f);
                Alarm(m, V(80, y, 150), Blue);
                HotelKit.HardBox(m, V(620, y + 120, 60), V(600, 240, 20), Walnut);
                for (var k = 0; k < 4; k++)
                {
                    var at = V(380 + k * 160, y + 120, 90);
                    HotelKit.Rod(m, at + V(0, 100, -20), at + V(0, 70, 0), 5, Brass, 4);
                    Dial(m, at, 52, Z, Y, 1.5f + k * 2.7f, 9 - k * 2.1f, 10);
                }
                break;
            default:
                // an alarm clock, two mantel clocks
                Alarm(m, V(-760, y, 150), Steel);
                Mantel(m, V(-200, y, 150), 1.1f, Walnut, 2.7f);
                Mantel(m, V(560, y, 150), 0.85f, Red, 8.8f);
                break;
        }
        return m.ToBody(header);
    }
    // a mantel clock standing at `foot`: a case with a "Napoleon's hat" top, its dial, a plinth
    private static void Mantel(CarMesh m, Vector3 foot, float s, Finish wood, float hour)
    {
        var outline = new List<Vector2> { new(-150, 0), new(150, 0), new(150, 160) };
        for (var k = 1; k < 8; k++)
        {
            var t = k / 8f;
            var x = 150 - 300 * t;
            outline.Add(new Vector2(x, 160 + 90 * MathF.Pow(MathF.Sin(MathF.PI * t), 1.6f) + 25 * MathF.Sin(MathF.PI * t * 3) * MathF.Sin(MathF.PI * t)));
        }
        outline.Add(new Vector2(-150, 160));
        ModelKit.Plate(m, outline.Select(p => p * s).ToList(), foot + V(0, 20 * s, -60 * s), X, Y, 0, 120 * s, 10 * s, wood, wood, smooth: false);
        Box(m, foot + V(0, 10 * s, 0), V(360 * s, 20 * s, 150 * s), 5 * s, wood);
        Dial(m, foot + V(0, 150 * s, 62 * s), 78 * s, Z, Y, hour, (hour * 5.3f) % 12, 12);
    }
    // an alarm clock: a drum on two feet, two bells on top and the hammer between them
    private static void Alarm(CarMesh m, Vector3 foot, Finish colour)
    {
        var c = foot + V(0, 130, 0);
        HotelKit.Lathe(m, c - Z * 40, Z, X, Y, new[] { (0f, 0f), (100f, 0f), (108f, 10f), (108f, 70f), (100f, 80f) }, 12, _ => colour);
        Dial(m, c + Z * 46, 86, Z, Y, 7.1f, 4.4f, 12, false);
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.Rod(m, c + V(sx * 60, -80, 0), foot + V(sx * 80, 6, 0), 10, Steel, 4);
            var bell = c + V(sx * 62, 108, 0);
            HotelKit.Lathe(m, bell, Vector3.Normalize(V(sx * 0.5f, 1, 0)), Z, Vector3.Cross(Vector3.Normalize(V(sx * 0.5f, 1, 0)), Z),
                new[] { (52f, 0f), (54f, 8f), (44f, 34f), (20f, 52f), (0f, 56f) }, 10, _ => Brass);
        }
        HotelKit.Rod(m, c + V(0, 100, 0), c + V(0, 150, 0), 6, Steel, 4);
        HotelKit.Orb(m, c + V(0, 160, 0), 12, Brass, 5, 2);
    }
    // a carriage clock: a brass frame, glass sides, its handle, its dial
    private static void Carriage(CarMesh m, Vector3 foot)
    {
        Box(m, foot + V(0, 12, 0), V(180, 24, 140), 5, Brass);
        Box(m, foot + V(0, 230, 0), V(170, 20, 130), 5, Brass);
        foreach (var (sx, sz) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
            HotelKit.Rod(m, foot + V(sx * 75, 24, sz * 55), foot + V(sx * 75, 220, sz * 55), 10, BrassDark, 4);
        m.Pane(0, Glass, foot + V(-75, 24, 55), foot + V(75, 24, 55), foot + V(75, 220, 55), foot + V(-75, 220, 55));
        m.Pane(0, Glass, foot + V(75, 24, -55), foot + V(75, 24, 55), foot + V(75, 220, 55), foot + V(75, 220, -55));
        Dial(m, foot + V(0, 150, 20), 52, Z, Y, 11.3f, 6.2f, 10, false);
        TowerKit.Gear(m, 0, foot + V(0, 70, 10), Z, X, 30, 40, 10, 6, Brass, BrassDark);
        var handle = Enumerable.Range(0, 7).Select(k => { var a = MathF.PI * k / 6; return foot + V(70 * MathF.Cos(a), 240 + 50 * MathF.Sin(a), 0); }).ToList();
        ModelKit.Tube(m, handle, 7, 4, Brass, false, false);
    }
    // a skeleton clock under a glass dome: its wheels in the open on a fretted brass frame, a turned wooden base
    private static void Skeleton(CarMesh m, Vector3 foot)
    {
        HotelKit.Turned(m, foot, new[] { (0f, 0f), (190f, 0f), (196f, 16f), (180f, 40f), (170f, 44f), (0f, 44f) }, 14, Walnut);
        var f = foot + V(0, 44, 0);
        ModelKit.Plate(m, new List<Vector2> { new(-110, 0), new(110, 0), new(70, 220), new(30, 300), new(-30, 300), new(-70, 220) }, f + V(0, 0, -50), X, Y, 0, 10, 3, Brass, BrassDark, smooth: false);
        TowerKit.Gear(m, 0, f + V(-30, 120, -26), Z, X, 70, 86, 18, 8, Brass, BrassDark, inner: 56, spokes: 3, hub: 12);
        TowerKit.Gear(m, 0, f + V(50, 210, -22), Z, X, 40, 52, 12, 8, Brass, BrassDark, hub: 10);
        Dial(m, f + V(0, 120, -12), 44, Z, Y, 9.6f, 3.1f, 10, false);
        // the dome (seen through): its sides as a lathe of panes
        var prof = new (float R, float Y)[] { (180, 0), (180, 200), (160, 300), (100, 360), (0, 380) };
        for (var k = 0; k + 1 < prof.Length; k++)
            for (var j = 0; j < 10; j++)
            {
                if (j >= 5 && j < 9) continue;   // (the far side left out: seen through twice it would darken)
                float a0 = j * MathF.Tau / 10, a1 = (j + 1) * MathF.Tau / 10;
                Vector3 At(int i, float a) => f + V(prof[i].R * MathF.Cos(a), prof[i].Y, prof[i].R * MathF.Sin(a));
                if (prof[k + 1].R == 0) m.Pane(0, Glass, At(k, a0), At(k, a1), At(k + 1, 0));
                else m.Pane(0, Glass, At(k, a0), At(k, a1), At(k + 1, a1), At(k + 1, a0));
            }
    }

    // ---- a cuckoo clock (its back on the wall, its house's floor at y 1650; small: four fifths the size, another colour)
    public static Body BuildCuckoo(byte[] header, bool small)
    {
        var m = new CarMesh(small ? "a small cuckoo clock" : "a cuckoo clock", new[] { -1 }) { Limit = 2000 };
        var s = small ? 0.8f : 1f;
        var wood = small ? OakDark : Walnut;
        var roofWood = small ? Red : Oak;
        Vector3 P(float x, float y, float z) => V(x * s, 1650 + y * s, z * s);
        Box(m, P(0, 170, 70), V(320, 340, 140) * s, 10 * s, wood);
        // the roof: two boards pitched over it, their lower edges carved in scallops; a carved bird on its ridge
        foreach (var side in new[] { -1f, 1f })
        {
            // (each board in its own plane: u up the slope from the eave, v along z -- turned for the west board so the board's thickness
            // stands out of the roof, not into the house -- its eave's edge cut in scallops)
            var eave = P(side * 200, 330, 0);
            var ridge = P(side * 4, 438, 0);
            var along = Vector3.Normalize(ridge - eave);
            var vAxis = side > 0 ? Z : -Z;
            var length = Vector3.Distance(eave, ridge) / s;
            var outline = new List<Vector2>();
            for (var k = 0; k <= 8; k++) outline.Add(new Vector2(-24 - (k % 2) * 18, -40 + k * 27.5f));
            outline.Add(new Vector2(length + 6, 180));
            outline.Add(new Vector2(length + 6, -40));
            var flip = side > 0 ? 1f : -1f;
            var pts = outline.Select(p => new Vector2(p.X * s, p.Y * s * flip)).ToList();
            var area = 0f;
            for (var k = 0; k < pts.Count; k++) area += pts[k].X * pts[(k + 1) % pts.Count].Y - pts[(k + 1) % pts.Count].X * pts[k].Y;
            if (area < 0) pts.Reverse();
            ModelKit.Plate(m, pts, eave, along, vAxis, 0, 24 * s, 4 * s, roofWood, roofWood, smooth: false);
        }
        // (the gables under it, front and back)
        F(m, wood, Z, P(-160, 340, 141), P(160, 340, 141), P(0, 425, 141));
        F(m, wood, -Z, P(-160, 340, 1), P(160, 340, 1), P(0, 425, 1));
        HotelKit.Orb(m, P(0, 470, 80), 30 * s, wood, 6, 3, 1.2f);
        ModelKit.Beam(m, P(0, 478, 112), P(0, 470, 140), Y, 30 * s, 12 * s, 0, PineDark);
        // carved leaves round the dial
        for (var k = 0; k < 6; k++)
        {
            var a = MathF.PI * (0.15f + 0.7f * k / 5);
            var at = P(110 * MathF.Cos(a), 150 + 110 * MathF.Sin(a) * 0.9f, 146);
            HotelKit.Cushion(m, at, V(30, 18, 8) * s, 2f, wood, 6, 3);
        }
        Dial(m, P(0, 150, 146), 82 * s, Z, Y, small ? 2.3f : 8.2f, small ? 9.1f : 5.4f, 12);
        // the bird's door over the dial, open, the bird looking out
        Box(m, P(0, 290, 144), V(80, 60, 10) * s, 3 * s, PineDark);
        U(m, Hand, Z, P(-32, 264, 150), P(32, 264, 150), P(32, 316, 150), P(-32, 316, 150));
        if (!small)
        {
            HotelKit.Orb(m, P(0, 290, 166), 22, Pine, 6, 3);
            HotelKit.Lathe(m, P(0, 294, 184), Z, X, Y, new[] { (8f, 0f), (0f, 24f) }, 4, _ => Red);
        }
        // the pendulum, its leaf-shaped bob; the two pine-cone weights on their chains
        HotelKit.Rod(m, P(0, 0, 120), P(0, -300, 120), 5 * s, BrassDark, 4);
        ModelKit.Plate(m, new List<Vector2> { new(0, -60 * s), new(36 * s, 0), new(0, 70 * s), new(-36 * s, 0) }, P(0, -340, 116), X, Y, 0, 10 * s, 3 * s, wood, wood, smooth: false);
        foreach (var (x, low) in new[] { (-80f, -520f), (80f, -400f) })
        {
            HotelKit.Rod(m, P(x, 0, 90), P(x, low + 150, 90), 4 * s, Brass, 4);
            HotelKit.Lathe(m, P(x, low, 90), Y, X, Z, new[] { (0f, 0f), (18f * s, 10f * s), (32f * s, 50f * s), (34f * s, 100f * s), (24f * s, 140f * s), (0f, 150f * s) }, 8, k => k % 2 == 0 ? BrassDark : Brass);
        }
        return m.ToBody(header);
    }

    // ---- the longcase clock (its front +z): plinth, trunk with its window on the bob, hood with its arched dial and painted moon
    public static Body BuildLongcase(byte[] header)
    {
        var m = new CarMesh("the longcase clock", new[] { -1 }) { Limit = 2000 };
        Box(m, V(0, 160, 0), V(520, 320, 300), 14, Walnut);
        Box(m, V(0, 330, 0), V(560, 30, 330), 8, Walnut, OakDark);
        Box(m, V(0, 900, 0), V(430, 1120, 250), 12, Walnut);
        Box(m, V(0, 1470, 0), V(500, 40, 300), 8, Walnut, OakDark);
        // the trunk's door, its window and the bob behind it
        Box(m, V(0, 880, 128), V(300, 900, 14), 6, OakDark, OakDark);
        HotelKit.Lathe(m, V(0, 640, 120), Z, X, Y, new[] { (0f, 0f), (60f, 2f), (90f, 8f), (60f, 14f), (0f, 16f) }, 10, _ => Brass);
        m.Pane(0, Glass, V(-90, 480, 138), V(90, 480, 138), V(90, 820, 138), V(-90, 820, 138));
        HotelKit.Orb(m, V(110, 1000, 140), 12, Brass, 5, 2);
        // the hood: its case, columns either side of the dial, the arch over it, the cresting and three finials
        Box(m, V(0, 1760, 0), V(500, 540, 290), 12, Walnut);
        foreach (var sx in new[] { -1f, 1f })
            HotelKit.Post(m, V(sx * 215, 1500, 150), 500, 14, 2, Brass, 6);
        Dial(m, V(0, 1720, 152), 160, Z, Y, 10.1f, 1.9f, 16);
        // (the arch over the dial: the moon's painted blue sky in a half disc, the moon on it)
        m.Light = Blue.Light;
        var archMid = V(0, 1900, 150);
        var arch = Enumerable.Range(0, 9).Select(k => m.P(0, archMid + V(150 * MathF.Cos(MathF.PI * k / 8), 120 * MathF.Sin(MathF.PI * k / 8), 0))).ToArray();
        var archC = m.P(0, archMid);
        for (var k = 0; k < 8; k++) m.In(new[] { archC, arch[k], arch[k + 1] }, Blue.Colour, archMid + Z * 1000);
        HotelKit.Orb(m, archMid + V(-40, 64, 6), 34, Cream, 8, 3, 0.25f);
        var crest = new List<Vector2> { new(-260, 0), new(260, 0), new(240, 70), new(150, 120), new(60, 80), new(0, 150), new(-60, 80), new(-150, 120), new(-240, 70) };
        crest.Reverse();
        crest.Reverse();
        ModelKit.Plate(m, crest, V(0, 2030, 100), X, Y, 0, 40, 8, Walnut, OakDark, smooth: false);
        foreach (var x in new[] { -220f, 0f, 220f }) HotelKit.Orb(m, V(x, x == 0 ? 2200 : 2120, 130), 24, Brass, 6, 3, 1.4f);
        return m.ToBody(header);
    }

    // ---- the gallery high on the west wall (made as it stands, unturned: the wall at x 0, the deck out along +x, its length along z), the
    // ladder up to it from the room
    public const float GalleryY = 3000;
    public static Body BuildGallery(byte[] header)
    {
        var m = new CarMesh("the gallery and its ladder", new[] { -1 }) { Limit = 2000 };
        // its deck: five planks out from the wall, a joist under its edge
        for (var k = 0; k < 5; k++)
            Box(m, V(450, GalleryY - 30, -560 + k * 280), V(900, 60, 274), 8, k % 2 == 0 ? Oak : OakDark, OakPale);
        ModelKit.Beam(m, V(860, GalleryY - 110, -700), V(860, GalleryY - 110, 700), Y, 100, 120, 14, OakDark);
        // (its brackets: braces down to the wall)
        foreach (var z in new[] { -560f, 560f })
            ModelKit.Beam(m, V(30, GalleryY - 900, z), V(820, GalleryY - 120, z), Z, 80, 80, 12, OakDark);
        // its rail along its edge, posts and a top rail
        foreach (var z in new[] { -660f, 0f, 660f })
            Box(m, V(860, GalleryY + 400, z), V(60, 800, 60), 10, Oak);
        ModelKit.Beam(m, V(860, GalleryY + 790, -700), V(860, GalleryY + 790, 700), Y, 70, 60, 12, Oak);
        ModelKit.Beam(m, V(860, GalleryY + 400, -680), V(860, GalleryY + 400, 680), Y, 40, 40, 8, OakDark);
        // the ladder: two rails from the floor up to the deck's edge, rungs between
        const float footX = 1500;
        foreach (var sz in new[] { -230f, 230f })
            ModelKit.Beam(m, V(footX, 0, sz), V(900, GalleryY + 250, sz), Z, 70, 50, 10, Oak);
        for (var k = 1; k <= 11; k++)
        {
            var t = k / 12f;
            var y = (GalleryY + 250) * t;
            var x = footX + (900 - footX) * t;
            HotelKit.Rod(m, V(x, y, -230), V(x, y, 230), 18, OakPale, 6);
        }
        return m.ToBody(header);
    }

    // ---- the cabinet of parts (its front +z): seven rows of five little drawers, each a label holder and a knob
    public static Body BuildCabinet(byte[] header)
    {
        var m = new CarMesh("the cabinet of parts", new[] { -1 }) { Limit = 2000 };
        Box(m, V(0, 760, 0), V(900, 1520, 420), 14, Walnut, OakDark);
        Box(m, V(0, 1535, 10), V(960, 40, 460), 10, OakDark, Oak);
        Box(m, V(0, 40, 10), V(940, 80, 440), 10, OakDark);
        const int cols = 5, rows = 7;
        float dw = 160, dh = 180, x0 = -(cols - 1) * 170 / 2f, y0 = 200;
        for (var r = 0; r < rows; r++)
            for (var c = 0; c < cols; c++)
            {
                var at = V(x0 + c * 170, y0 + r * 190, 212);
                float hw = dw / 2, hh = dh / 2;
                // (its front, its lit top edge and left edge, the label holder and the knob)
                F(m, (r + c) % 3 == 0 ? OakDark : Oak, Z, at + V(-hw + 6, -hh, 12), at + V(hw, -hh, 12), at + V(hw, hh - 6, 12), at + V(-hw + 6, hh - 6, 12));
                F(m, OakPale, V(0, 1, 1), at + V(-hw, hh, 0), at + V(hw, hh, 0), at + V(hw, hh - 6, 12), at + V(-hw + 6, hh - 6, 12));
                F(m, Oak, V(-1, 0, 1), at + V(-hw, -hh, 0), at + V(-hw, hh, 0), at + V(-hw + 6, hh - 6, 12), at + V(-hw + 6, -hh, 12));
                F(m, Brass, Z, at + V(-40, 20, 14), at + V(40, 20, 14), at + V(40, 56, 14), at + V(-40, 56, 14));
                HotelKit.Orb(m, at + V(0, -30, 22), 14, Brass, 4, 2);
            }
        return m.ToBody(header);
    }

    // ---- his tool board (its back on z 0): a pale board on two battens, his tools hung on it
    public static Body BuildPegboard(byte[] header)
    {
        var m = new CarMesh("Tock's tool board", new[] { -1 }) { Limit = 2000 };
        Box(m, V(0, 1550, 30), V(1500, 900, 40), 10, Pine, Pine);
        foreach (var y in new[] { 1200f, 1900f }) Box(m, V(0, y, 8), V(1560, 70, 16), 4, PineDark);
        // hammers
        foreach (var (x, s) in new[] { (-620f, 1f), (-500f, 0.75f) })
        {
            ModelKit.Beam(m, V(x, 1820, 64), V(x, 1820 - 380 * s, 64), Z, 30 * s, 24 * s, 6 * s, Oak);
            Box(m, V(x, 1840, 64), V(140 * s, 50 * s, 46 * s), 8 * s, Iron);
        }
        // a saw: its blade (steel, its teeth's edge darker) and its handle
        ModelKit.Plate(m, new List<Vector2> { new(0, 0), new(560, 30), new(560, 110), new(0, 150) }, V(-320, 1260, 56), X, Y, 0, 4, 1, Steel, Iron, smooth: false);
        ModelKit.Plate(m, new List<Vector2> { new(0, -20), new(140, -10), new(170, 90), new(120, 170), new(0, 170) }, V(-470, 1250, 54), X, Y, 0, 26, 6, Oak, OakDark, smooth: false);
        // pliers, files, a row of screwdrivers
        foreach (var sx in new[] { -1f, 1f })
            HotelKit.Rod(m, V(380, 1820, 62), V(380 + sx * 60, 1560, 62), 10, sx < 0 ? Red : Steel, 5);
        foreach (var k in Enumerable.Range(0, 3))
            Box(m, V(520 + k * 60, 1640, 58), V(24, 330 - k * 40, 10), 3, Steel);
        foreach (var k in Enumerable.Range(0, 5))
        {
            var x = -80 + k * 80;
            HotelKit.Rod(m, V(x, 1880, 66), V(x, 1760, 66), 16, k % 2 == 0 ? Red : Green, 6);
            HotelKit.Rod(m, V(x, 1760, 66), V(x, 1560 + k * 20, 66), 6, Steel, 4);
        }
        // the hand drill: its frame, its wheel, its handle
        HotelKit.Rod(m, V(-120, 1380, 70), V(160, 1380, 70), 10, Iron, 5);
        TowerKit.Gear(m, 0, V(60, 1380, 84), Z, X, 70, 84, 18, 10, Iron, Iron, inner: 56, spokes: 3, hub: 12);
        HotelKit.Rod(m, V(-120, 1380, 70), V(-200, 1380, 70), 20, Oak, 6);
        // a coil of brass wire on a peg
        var coil = Enumerable.Range(0, 25).Select(k => { var a = k * MathF.Tau / 12; return V(560 + 70 * MathF.Cos(a), 1300 + 70 * MathF.Sin(a), 64 + k * 1.2f); }).ToList();
        ModelKit.Tube(m, coil, 7, 3, Brass, false, false);
        return m.ToBody(header);
    }

    // ---- crates and the oil barrel (on the floor, round its origin)
    public static Body BuildCrates(byte[] header)
    {
        var m = new CarMesh("crates and the oil barrel", new[] { -1 }) { Limit = 2000 };
        void Crate(Vector3 c, Vector3 size, bool open)
        {
            Box(m, c, size, 14, CrateWood, open ? CrateDark : CrateWood);
            var h = size / 2;
            // (its slats' battens: across each face seen from the room)
            foreach (var y in new[] { -h.Y + 40, h.Y - 40 })
            {
                HotelKit.HardBox(m, c + V(0, y, h.Z + 6), V(size.X - 20, 50, 12), CrateDark);
                HotelKit.HardBox(m, c + V(h.X + 6, y, 0), V(12, 50, size.Z - 20), CrateDark);
            }
            HotelKit.HardBox(m, c + V(-h.X + 40, 0, h.Z + 8), V(50, size.Y - 20, 10), CrateDark);
            HotelKit.HardBox(m, c + V(h.X - 40, 0, h.Z + 8), V(50, size.Y - 20, 10), CrateDark);
            if (open) U(m, 1 * 16 + 2, Y, c + V(-h.X + 20, h.Y + 2, -h.Z + 20), c + V(h.X - 20, h.Y + 2, -h.Z + 20), c + V(h.X - 20, h.Y + 2, h.Z - 20), c + V(-h.X + 20, h.Y + 2, h.Z - 20));
        }
        Crate(V(-250, 230, -200), V(560, 460, 520), false);
        Crate(V(-230, 460 + 190, -210), V(440, 380, 420), true);
        // spare wheels standing in the open one
        TowerKit.Gear(m, 0, V(-260, 920, -150), Z, X, 170, 196, 18, 16, Brass, BrassDark, inner: 140, spokes: 4, hub: 26);
        TowerKit.Gear(m, 0, V(-120, 880, -260), Vector3.Normalize(V(0.4f, 0, 1)), X, 110, 128, 14, 14, BrassDark, BrassDark, hub: 20);
        // the oil barrel, its hoops, a funnel on its head
        HotelKit.Turned(m, V(330, 0, 220), new[] { (0f, 0f), (210f, 0f), (220f, 14f), (236f, 120f), (244f, 330f), (236f, 540f), (220f, 646f), (210f, 660f), (0f, 660f) }, 14, Green);
        foreach (var y in new[] { 100f, 560f })
            HotelKit.Lathe(m, V(330, y - 16, 220), Y, X, Z, new[] { (236f, 0f), (246f, 6f), (246f, 26f), (236f, 32f) }, 14, _ => Iron);
        HotelKit.Turned(m, V(380, 660, 200), new[] { (0f, 0f), (20f, 0f), (20f, 60f), (90f, 150f), (96f, 160f) }, 10, Brass);
        return m.ToBody(header);
    }
}

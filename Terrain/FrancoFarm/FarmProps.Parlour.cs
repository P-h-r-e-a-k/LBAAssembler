using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Palace;
using static LBAAssembler.Terrain.FrancoFarm.AntKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The ant floor's bodies (40-79, 200-219): the parlour, the dairy and the holding pen here (ParlourModels); the barn, the muck and the
// nursery in FarmProps.Ants*.cs. The dairy ants themselves: FarmAnimals.Ant; their places: FarmRoom.Ants.cs.
internal static partial class FarmProps
{
    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> ParlourBodies =>
        ParlourModels.Bodies.Concat(AntBarn.Bodies).Concat(AntMuck.Bodies).Concat(AntNursery.Bodies);
    private static short[]? ParlourBox(int generic) => ParlourModels.Box(generic) ?? AntBarn.Box(generic) ?? AntMuck.Box(generic) ?? AntNursery.Box(generic);
}

// The parlour, after a real herringbone: the milking pit sunk two layers into the floor (the floor's cells: FarmRoom.Ants.cs -- its walls
// white tiles, its floor concrete either side of a drain grating), the ants standing on the main level either side of it at 45 degrees,
// their honeypot gasters over the pit's edge -- the udders at the milker's chest, as a cow's are in a real pit; their heads out to the
// feeders; over the pit's edges the rump rails, the stainless milk line, a recorder jar and a pulsator a stall, the clusters' tubes down to
// the ants; lamps hung over the pit. Its front (north): the exit gates across the rows' ends and the pit's steps' gate under the parlour's
// sign. The dairy along the north wall north of it (its tiled wall: the wash troughs, the vacuum pump, the receiving jar and milk pump, the
// plate cooler, the cooling unit; the bulk tank on its plinth; the bench and churns); the holding pen south of it, where the ants wait.
// The camera looks from the south-east: the tall things north and west, both rows' ants along the north-west to south-east line (the west
// row facing north-west, its back to the camera; the east row the west row turned half round the pit's middle, facing south-east) -- so
// every divider between two ants is seen end on, and no ant is drawn over a rail that stands in front of it (the engine sorts a scene's
// actors by their boxes alone: each row's pieces are apart along x -- the dividers' platform flat, the milk line at the pit's edge, the
// ants, the feeders out past their heads).
internal static class ParlourModels
{
    // ---- the bodies
    public const int PlatformWest = 40, PlatformEast = 41, HeadsWest = 42, HeadsEast = 43, LineWest = 44, LineEast = 45, DairyWall = 46,
        BulkTank = 47, DairyBench = 48, YieldBoard = 49, PenNorth = 50, PenWest = 51, PenSouth = 52, PenEast = 53, DairyWallEast = 54, PitFloor = 55, DairyEnd = 204, PitRail = 205,
        Front = 56;

    // ---- the plan (the room's units; heights from the main level). The pit: cells x 32-34, z 18-31 (FarmRoom.Ants: Pit)
    public const int PitDepth = 512;
    public const int PitWest = 32 * 512, PitEast = 35 * 512, PitMid = (PitWest + PitEast) / 2, RowMid = 18 * 512 + RowHalf;
    public const int RowHalf = 3584, RowDepth = 2048;
    public const int FrontZ = RowMid - RowHalf;                     // the pit's north edge: the front gates' line
    // the stalls along a row (v: its own axis along the pit, see RowAt), the ants' distance out from the pit's edge, their heading
    public static readonly int[] StallV = { 2410, 618, -1174, -2966 };
    public const int AntOut = 610, WestBeta = 2560, EastBeta = 512;
    // a divider between two stalls: from the pit's edge, this far ahead of the ant behind it, this long, at 45 degrees
    private const float DividerAhead = 342, DividerLength = 1100;
    // the milk line's height, the pulse line's, the jars' (bottom, top): the jars at the milker's eyes in the pit
    private const float MilkLineH = 1906, PulseLineH = 2106, JarBottom = 470, JarTop = 900;
    // the dairy: its wall's face, the receiving jar; where the dairy's things stand
    public const int DairyZ = FarmRoom.NorthFace, ReceiverX = 17400, ReceiverZ = 5500;
    // (the dairy's low west wall's middle; the pit's handrail's, its steps' east side: each a body of its own, FarmRoom.Ants.cs)
    public static readonly (int X, int Z) DairyEndAt = (13380, DairyZ + 1350), PitRailAt = (PitWest + 740, FrontZ + 500);
    public static readonly (int X, int Z) DairyWallAt = (17600, DairyZ), TankAt = (20660, 6380), BenchAt = (14500, 7350), BoardAt = (15850, 7650);
    public const int BoardBeta = 0;
    // the holding pen: its fences' lines (cells x 28-38, z 32-41)
    public const int PenX0 = 28 * 512, PenX1 = 39 * 512, PenZ0 = 32 * 512, PenZ1 = 42 * 512;
    public const int PenMidX = (PenX0 + PenX1) / 2, PenMidZ = (PenZ0 + PenZ1) / 2;
    // the sugar lick on the pen's east rails (its z)
    public const int LickZ = 18600;
    // the lamps over the pit (x is the pit's middle; z), and the pools of light under them
    private static readonly float[] LampV = { 1500f, -1700f };
    public static IEnumerable<FarmRoom.Glow> Glows => LampV.Select(v => new FarmRoom.Glow(PitMid, (int)(RowMid - v), 2400, 2));

    // An ant's place: row east or west, stall 0-3 (0 the row's v end: the north stall west, the south stall east), facing
    public static (int X, int Z, int Beta) AntAt(bool east, int stall) =>
        east ? (PitEast + AntOut, RowMid + StallV[stall], EastBeta) : (PitWest - AntOut, RowMid - StallV[stall], WestBeta);
    // whose cluster is parked (the ant eating, not being milked): west stall 2, east stall 3 (the north one)
    public static bool Parked(bool east, int stall) => east ? stall == 3 : stall == 2;
    // the stall's number on its plate: west 1-4 north to south, east 5-8 north to south
    private static int StallNumber(bool east, int stall) => east ? 8 - stall : stall + 1;

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies => new (int, string, Func<byte[], Body>)[]
    {
        (PlatformWest, "the parlour's west stalls", h => BuildPlatform(h, false)),
        (PlatformEast, "the parlour's east stalls", h => BuildPlatform(h, true)),
        (HeadsWest, "the parlour's west feeders", h => BuildHeads(h, false)),
        (HeadsEast, "the parlour's east feeders", h => BuildHeads(h, true)),
        (LineWest, "the parlour's west milk line", h => BuildLine(h, false)),
        (LineEast, "the parlour's east milk line", h => BuildLine(h, true)),
        (DairyWall, "the dairy's wall, west", h => BuildDairyWall(h, false)),
        (DairyWallEast, "the dairy's wall, east", h => BuildDairyWall(h, true)),
        (DairyEnd, "the dairy's low wall, its west end", BuildDairyEnd),
        (BulkTank, "the dairy's bulk milk tank", BuildTank),
        (DairyBench, "the dairy's bench and churns", BuildBench),
        (YieldBoard, "the parlour's yield board", BuildBoard),
        (PenNorth, "the holding pen's gates", BuildPenNorth),
        (PitFloor, "the milking pit's floor and steps", BuildPitFloor),
        (PitRail, "the milking pit's handrail by its steps", BuildPitRail),
        (PenWest, "the holding pen's west rails and water trough", BuildPenWest),
        (PenSouth, "the holding pen's south rails", BuildPenSouth),
        (PenEast, "the holding pen's east rails and sugar lick", BuildPenEast),
        (Front, "the parlour's front: its exit gates, the pit's gate and the sign", BuildFront),
    };

    // The boxes (the room's axes, at the bodies' origins): each row's pieces apart along x -- the dividers' platform flat (walked over: the
    // ants come after it), the milk line from the platform to its units hanging over the pit (the west one from the pit's steps on: its
    // north end is a stop, FarmProps.Stops.cs, the steps' width under the units kept; and short of the bearded Franco in the pit by them, so
    // he is still drawn over it), the feeders out past the ants' heads; the fences thin, each to what it carries inside the pen: the
    // trough, the sugar lick, the south rails' gate latch (the user, 2026-12-10: "Check all farm scenes please")
    public static short[]? Box(int generic) => generic switch
    {
        PlatformWest => new short[] { -2816, 0, -3584, -768, 16, 3584 },
        PlatformEast => new short[] { 768, 0, -3584, 2816, 16, 3584 },
        HeadsWest => new short[] { -2816, 0, -4400, -1868, 2900, 3584 },
        HeadsEast => new short[] { 1868, 0, -4400, 2816, 1600, 3584 },
        LineWest => new short[] { -930, 0, -2640, -472, 2400, 3584 },
        LineEast => new short[] { 460, 0, -3584, 930, 2400, 3584 },
        Front => new short[] { -2816, 0, -70, 2816, 1300, 50 },
        DairyWall => new short[] { -4200, 0, 0, -350, 2700, 700 },
        DairyWallEast => new short[] { -450, 0, 0, 4800, 2700, 700 },
        PitFloor => new short[] { PitWest - PitMid, -16, -RowHalf, PitEast - PitMid, 0, RowHalf },
        // (the low wall's last 400 south left walked through: the way round it into the muck yard, between it and the channel's rails, is no
        // wider than that)
        DairyEnd => new short[] { -72, 0, -1250, 72, 2750, 950 },
        PitRail => new short[] { -54, 0, -302, 45, 1240, 616 },
        BulkTank => new short[] { -1300, 0, -650, 1450, 2300, 700 },
        DairyBench => new short[] { -850, 0, -400, 850, 1300, 400 },
        YieldBoard => new short[] { -560, 0, -120, 560, 2000, 120 },
        PenNorth => new short[] { (short)(PenX0 - PenMidX), 0, -40, (short)(PenX1 - PenMidX), 1200, 40 },
        PenSouth => new short[] { (short)(PenX0 - PenMidX), 0, -266, (short)(PenX1 - PenMidX), 1200, 40 },
        PenWest => new short[] { -40, 0, (short)(PenZ0 - PenMidZ), 476, 1200, (short)(PenZ1 - PenMidZ) },
        PenEast => new short[] { -428, 0, (short)(PenZ0 - PenMidZ), 40, 1200, (short)(PenZ1 - PenMidZ) },
        _ => null,
    };

    // ================================================================================================================================
    // A row's own axes: u out from the pit's edge, h up from the main level, v along the pit (the ants head +u +v); in a row body's (the
    // pit's middle its origin). The west row: u west, v north. The east row: the west turned half round the pit's middle (u east, v south).
    private static Func<float, float, float, Vector3> RowAt(bool east) => east
        ? (u, h, v) => new Vector3(PitEast - PitMid + u, h, v)
        : (u, h, v) => new Vector3(PitWest - PitMid - u, h, -v);
    private static Func<float, float, float, Vector3> RowDir(bool east) => east
        ? (u, h, v) => Vector3.Normalize(new Vector3(u, h, v))
        : (u, h, v) => Vector3.Normalize(new Vector3(-u, h, -v));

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

    // a milking cluster's teat cup hanging from its short tube (its mouth up at `top`)
    private static void Cup(CarMesh m, Vector3 top, float len = 150)
        => HotelKit.Turned(m, top - Y * len, new[] { (0f, 0f), (16f, 0f), (26f, 30f), (28f, len - 20), (22f, len) }, 6, SteelBright);

    // ================================================================================================================================
    // A row's stalls on the main level: the steel kerb along the pit's edge (a capping over the tiled wall, its nose rounded); the dividers
    // between the stalls (two galvanised rails from the stanchion at the pit's edge out at 45 degrees to a post, a stay between); the
    // stanchions at the pit's edge (they carry the milk line), each with its stall's number on an enamel plate; the entry gate across the
    // row's rear (south) end, by the holding pen
    private static Body BuildPlatform(byte[] header, bool east)
    {
        var name = east ? "the parlour's east stalls" : "the parlour's west stalls";
        var m = Mesh(name);
        var P = RowAt(east);
        var N = RowDir(east);
        float rearV = east ? RowHalf : -RowHalf;
        // the kerb: a steel capping along the pit's edge, its lip over the tiles, its rounded nose
        Bar(m, P(40, -24, -RowHalf), P(40, -24, RowHalf), N(1, 0, 0), 90, 52, 14, Steel);
        Pipe(m, 20, SteelBright, 6, 0, 0, P(-6, -6, -RowHalf), P(-6, -6, RowHalf));
        // a yellow line painted along the edge, a stall's width in from it: where the ants' hind feet stop
        for (var k = 0; k < StallV.Length; k++)
        {
            var sv = StallV[k];
            Face(m, Yellow, Y, P(150, 3, sv - 520), P(190, 3, sv - 520), P(190, 3, sv + 420), P(150, 3, sv + 420));
        }
        // the dividers, and the stanchions at the pit's edge (one a divider and one at each end) with the stalls' numbers
        var dividers = StallV.Select(sv => sv + DividerAhead).ToArray();
        var reach = DividerLength * 0.7071f;
        foreach (var dv in dividers)
        {
            Pipe(m, 26, Galv, 8, 0, 10, P(60, 420, dv), P(60 + reach, 420, dv + reach));
            Pipe(m, 26, Galv, 8, 0, 10, P(60, 800, dv), P(60 + reach, 800, dv + reach));
            Pipe(m, 16, Galv, 6, 0, -1, P(60 + reach * 0.3f, 420, dv + reach * 0.3f), P(60 + reach * 0.6f, 800, dv + reach * 0.6f));
            Post(m, P(60 + reach, 0, dv + reach), 880, 30, Galv, 6);
        }
        foreach (var sv in dividers.Append(RowHalf - 90).Append(-RowHalf + 90))
            Post(m, P(60, 0, sv), PulseLineH + 160, 32, Steel, 6);
        for (var k = 0; k < StallV.Length; k++)
        {
            // (the plate on the stanchion's south side, facing the camera's way whichever row: its letters read from the south)
            var at = P(60, 1250, dividers[k]) + Z * 40;
            var label = StallNumber(east, k).ToString();
            Hard(m, at, new Vector3(170, 230, 20), 6, Enamel);
            Hard(m, at - Z * 8, new Vector3(190, 250, 14), 6, BluePaint);
            Text(m, label, at + new Vector3(-TextWidth(label, 30) / 2, 75, 12), X, -Y, 30, Z, Ink, 0.4f);
        }
        // the entry gate across the rear end (open towards the pen: the ants come in by it)
        var gv = rearV + MathF.Sign(rearV) * -60;
        Post(m, P(D - 60, 0, gv), 1000, 34, Galv, 6);
        foreach (var gh in new[] { 260f, 620f, 980f })
            Pipe(m, 22, Galv, 6, 0, 10, P(110, gh, gv), P(D - 110, gh, gv));
        foreach (var gu in new[] { 700f, 1350f })
            Pipe(m, 16, Galv, 6, 0, -1, P(gu, 260, gv), P(gu, 980, gv));
        return Done(m, header, name);
    }
    private const float D = RowDepth;

    // ================================================================================================================================
    // The feeders at the stalls' heads: a steel bowl on a pedestal before each ant's head, a mound of aphid honeydew in it and a sugar lump;
    // the breast rail in front of the heads on its posts. The west row (its back to the camera): the overhead feed auger on posts, a drop
    // pipe and a dispenser over each bowl, the feed hopper at its north end. The east row (facing the camera: nothing tall in front of the
    // faces): a feed trolley at its north end
    private static Body BuildHeads(byte[] header, bool east)
    {
        var name = east ? "the parlour's east feeders" : "the parlour's west feeders";
        var m = Mesh(name);
        var P = RowAt(east);
        var N = RowDir(east);
        // the breast rail and its posts
        Pipe(m, 28, Galv, 8, 0, 12, P(1130, 660, -RowHalf + 80), P(1130, 660, RowHalf - 80));
        Pipe(m, 20, Galv, 6, 0, 8, P(1130, 300, -RowHalf + 80), P(1130, 300, RowHalf - 80));
        foreach (var sv in new[] { -RowHalf + 120f, -2070, -280, 1510, RowHalf - 120f })
            Post(m, P(1130, 0, sv), 680, 26, Galv, 6);
        // the bowls: a pedestal, the bowl with its rolled rim, honeydew heaped in it, a sugar lump
        var bowl = new[] { (0f, 0f), (90f, 0f), (44f, 46f), (40f, 230f), (230f, 370f), (244f, 390f), (0f, 340f) };
        for (var k = 0; k < StallV.Length; k++)
        {
            var c = P(1340, 0, StallV[k] + 700);
            HotelKit.Lathe(m, c, Y, X, Z, bowl, 8, i => i >= 4 ? SteelBright : Steel);
            HotelKit.Cushion(m, c + Y * 356, new Vector3(160, 50, 160), 2.4f, Honey, 8, 3);
            if (east) Hard(m, c + new Vector3(70, 410, -40), new Vector3(80, 64, 80), 4, Sugar);
        }
        if (!east)
        {
            // the auger overhead, on posts; its motor at the south end; a drop pipe and a dispenser over each bowl
            const float AugerU = 1720, AugerH = 2260;
            Pipe(m, 66, Galv, 8, 0, 0, P(AugerU, AugerH, -RowHalf + 150), P(AugerU, AugerH, RowHalf + 330));
            HotelKit.Lathe(m, P(AugerU, AugerH, -RowHalf + 150), N(0, 0, -1), Y, X, new[] { (0f, 0f), (80f, 0f), (100f, 30f), (100f, 260f), (80f, 290f), (0f, 300f) }, 8, i => i == 0 ? SteelDark : BluePaint);
            foreach (var sv in new[] { -RowHalf + 400f, 0, RowHalf - 300f })
                Pipe(m, 32, Galv, 6, 0, -1, P(AugerU, 0, sv), P(AugerU, AugerH - 60, sv));
            for (var k = 0; k < StallV.Length; k++)
            {
                var sv = StallV[k] + 700;
                Pipe(m, 30, Galv, 6, 0, -1, P(AugerU, AugerH - 50, sv), P(AugerU, 1700, sv), P(1340, 1260, sv), P(1340, 1040, sv));
                Hard(m, P(1340, 940, sv), new Vector3(160, 200, 160), 6, BluePaint, Steel);
                Pipe(m, 22, Steel, 6, 0, 0, P(1340, 840, sv), P(1330, 560, sv));
            }
            // the hopper: a tall bin on four legs past the row's north end, its foot a funnel down into the auger's end
            var hv = RowHalf + 420;
            var hc = P(AugerU - 120, 0, hv);
            const float Top = 1350;
            Hard(m, hc + Y * 1900, new Vector3(760, 1100, 760), 50, Galv);
            var funnel = new[] { new Vector3(-380, Top, -380), new Vector3(380, Top, -380), new Vector3(380, Top, 380), new Vector3(-380, Top, 380) };
            for (var s = 0; s < 4; s++)
            {
                Vector3 a = funnel[s], b = funnel[(s + 1) % 4];
                var mid = (a + b) / 2;
                Face(m, Galv, Vector3.Normalize(new Vector3(mid.X, -400, mid.Z)), hc + a, hc + b, hc + b * new Vector3(0.15f, 1, 0.15f) - Y * 600, hc + a * new Vector3(0.15f, 1, 0.15f) - Y * 600);
            }
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                Pipe(m, 34, Galv, 6, 0, 0, hc + new Vector3(sx * 370, 0, sz * 370), hc + new Vector3(sx * 370, Top + 40, sz * 370));
            Pipe(m, 50, Galv, 6, 80, -1, hc + Y * (Top - 620), P(AugerU, Top - 700, hv), P(AugerU, AugerH, hv - 120));
            Sign(m, hc + new Vector3(0, 1950, 392), Z, 520, 300, Enamel, "FEED", 26, 4 * 16 + 4, BlueDark);
        }
        else
        {
            // the feed trolley at the north end: a bin of sugar lumps and honeydew on four wheels, a scoop in it, its handle
            var tc = P(1500, 0, -RowHalf - 330);
            Hard(m, tc + Y * 230, new Vector3(900, 60, 520), 16, BluePaint);
            Hard(m, tc + Y * 520, new Vector3(860, 520, 480), 36, Galv);
            Face(m, Sugar, Y, tc + new Vector3(-400, 772, -210), tc + new Vector3(400, 772, -210), tc + new Vector3(400, 772, 210), tc + new Vector3(-400, 772, 210));
            for (var k = 0; k < 6; k++) Hard(m, tc + new Vector3(-300 + k * 120, 800, (k * 73 % 200) - 100), new Vector3(80, 60, 80), 4, k % 3 == 0 ? Honey : Sugar);
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                Wheel(m, tc + new Vector3(sx * 340, 110, sz * 230), Z, 110, 80, Rubber, Steel);
            Pipe(m, 20, Steel, 6, 60, 0, tc + new Vector3(430, 700, -200), tc + new Vector3(650, 900, -200), tc + new Vector3(650, 900, 200), tc + new Vector3(430, 700, 200));
            Pipe(m, 16, Timber, 6, 0, 0, tc + new Vector3(-150, 780, 0), tc + new Vector3(-320, 1050, 60));
            HotelKit.Lathe(m, tc + new Vector3(-120, 760, -10), Vector3.Normalize(new Vector3(-0.4f, 0.6f, 0.1f)), Vector3.Normalize(new Vector3(0, 0.2f, -1)), Vector3.Normalize(new Vector3(0.8f, 0.5f, 0)), new[] { (0f, 0f), (70f, 0f), (80f, 90f) }, 6, _ => Steel);
        }
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The milk line along a row's pit edge: the rump rail and the kick rail; the stainless milk line on the stanchions, high over the pit's
    // edge, and on north to the dairy's receiving jar; the pulsation line over it; at each stall, hung over the pit at the milker's eyes, a
    // glass recorder jar (the ant's milk in it), its pulsator, and the cluster's long milk tube and pulse tube down to the claw under the
    // ant -- or, where the ant is only eating, the cluster parked on its hook; two lamps hung over the pit
    private static Body BuildLine(byte[] header, bool east)
    {
        var name = east ? "the parlour's east milk line" : "the parlour's west milk line";
        var m = Mesh(name);
        var P = RowAt(east);
        float north = east ? -1 : 1;           // v's sign towards the dairy
        // the rump rail and the kick rail
        foreach (var rh in new[] { 620f, 400f })
            Pipe(m, 28, Galv, 6, 0, 12, P(40, rh, -RowHalf + 90), P(40, rh, RowHalf - 90));
        // the milk line: along the row, on to the dairy, across to the receiving jar and down into its top
        var dairyV = (float)(RowMid - ReceiverZ);
        var jarU = east ? -(PitEast - (ReceiverX + 110)) : -((ReceiverX - 110) - PitWest);
        Pipe(m, 38, Steel, 8, 220, 0, P(-70, MilkLineH, -north * (RowHalf - 90)), P(-70, MilkLineH, north * dairyV), P(jarU, MilkLineH, north * dairyV), P(jarU, 1720, north * dairyV));
        // the pulsation line over it (galvanised), along the row only
        Pipe(m, 24, Galv, 6, 0, 10, P(-20, PulseLineH, -RowHalf + 90), P(-20, PulseLineH, RowHalf - 90));
        for (var k = 0; k < StallV.Length; k++)
        {
            var sv = StallV[k];
            var parked = Parked(east, k);
            // the recorder jar: glass, graduated, the ant's milk in it; its lid, its outlet up into the milk line, its tap; its bracket
            var jar = P(-200, 0, sv - 200);
            GlassLathe(m, jar, Y, X, Z, new[] { (0f, JarBottom), (70f, JarBottom), (104f, JarBottom + 34), (104f, JarTop - 30), (96f, JarTop) }, 6, Glass);
            var fill = parked ? JarBottom + 70 : JarBottom + 140 + (k * 97 + (east ? 40 : 0)) % 200;
            HotelKit.Lathe(m, jar, Y, X, Z, new[] { (0f, JarBottom + 4), (66f, JarBottom + 6), (96f, JarBottom + 36), (96f, fill), (0f, fill) }, 6, _ => Milk);
            HotelKit.Lathe(m, jar, Y, X, Z, new[] { (98f, JarTop - 4), (110f, JarTop + 8), (110f, JarTop + 40), (50f, JarTop + 62), (0f, JarTop + 66) }, 6, _ => SteelBright);
            HotelKit.Lathe(m, jar, Y, X, Z, new[] { (0f, JarBottom - 130), (18f, JarBottom - 130), (18f, JarBottom - 60), (54f, JarBottom - 4), (0f, JarBottom) }, 6, _ => Steel);
            Pipe(m, 20, Steel, 6, 0, -1, jar + Y * (JarTop + 60), jar + Y * (MilkLineH - 120), P(-90, MilkLineH - 30, sv - 200));
            // the pulsator on the pulse line
            Hard(m, P(-20, PulseLineH - 70, sv - 330), new Vector3(70, 90, 70), 4, Rubber, Steel);
            if (!parked)
            {
                // the long milk tube from the claw under the ant (DairyAnt.ClawLocal, turned with the ant: straight back along its heading)
                // up into the jar's lid; the long pulse tube beside it up to the pulsator
                var back = -DairyAnt.ClawLocal.Z * 0.7071f;
                float cu = AntOut - back, cv = sv - back, ch = DairyAnt.ClawLocal.Y;
                Pipe(m, 17, MilkTube, 6, 0, -1, P(cu - 40, ch, cv - 40), P(40, ch - 60, cv - 50), P(-80, JarTop - 200, sv - 340), P(-150, JarTop + 120, sv - 260), P(-170, JarTop + 66, sv - 220));
                Pipe(m, 12, Rubber, 5, 0, -1, P(cu - 30, ch + 20, cv - 10), P(30, ch - 20, cv - 20), P(-40, 900, sv - 360), P(-30, 1600, sv - 340), P(-20, PulseLineH - 115, sv - 330));
            }
            else
            {
                // the cluster parked on its hook at the pit's edge, its tubes looped up to the jar and the pulsator
                var hook = P(-110, 380, sv - 380);
                Pipe(m, 10, Steel, 4, 0, -1, P(40, 400, sv - 380), P(-40, 420, sv - 380), hook + Y * 40);
                DairyAnt.Ellipsoid(m, 0, hook - Y * 60, X * 62, Y * 48, Z * 62, 8, 3, i => i == 2 ? SteelBright.Colour : Steel.Colour, Steel.Light);
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                    Cup(m, hook + new Vector3(sx * 46, -96, sz * 46), 140);
                Pipe(m, 17, MilkTube, 6, 60, -1, hook - Y * 40, P(-160, 200, sv - 330), P(-170, JarTop + 66, sv - 220));
                Pipe(m, 12, Rubber, 5, 0, -1, hook - Y * 30 + X * 20, P(-60, 900, sv - 340), P(-20, PulseLineH - 115, sv - 330));
            }
        }
        // two lamps hung over the pit: long fittings, an enamel reflector (its two slopes and its ends), the glowing tube under it, two
        // chains up
        foreach (var lv in LampV)
        {
            var lc = P(-480, 2620, lv * north);
            const float Len = 1100;
            Vector3 L(float dx, float dy, float dz) => lc + new Vector3(dx, dy, dz);
            Face(m, Enamel, Vector3.Normalize(new Vector3(-1, 1.2f, 0)), L(-130, -50, -Len / 2), L(-130, -50, Len / 2), L(0, 50, Len / 2), L(0, 50, -Len / 2));
            Face(m, Enamel, Vector3.Normalize(new Vector3(1, 1.2f, 0)), L(130, -50, -Len / 2), L(130, -50, Len / 2), L(0, 50, Len / 2), L(0, 50, -Len / 2));
            Face(m, Housing, Z, L(-130, -50, Len / 2), L(130, -50, Len / 2), L(0, 50, Len / 2));
            Face(m, Housing, -Z, L(-130, -50, -Len / 2), L(130, -50, -Len / 2), L(0, 50, -Len / 2));
            Pipe(m, 14, Steel, 6, 0, 0, L(-130, -52, -Len / 2), L(-130, -52, Len / 2));
            Pipe(m, 14, Steel, 6, 0, 0, L(130, -52, -Len / 2), L(130, -52, Len / 2));
            Lit(m, Glow, -Y, L(-50, -40, -Len / 2 + 40), L(50, -40, -Len / 2 + 40), L(50, -40, Len / 2 - 40), L(-50, -40, Len / 2 - 40));
            Lit(m, GlowWarm, X, L(50, -40, -Len / 2 + 40), L(50, -40, Len / 2 - 40), L(50, -8, Len / 2 - 40), L(50, -8, -Len / 2 + 40));
            Lit(m, GlowWarm, -X, L(-50, -40, -Len / 2 + 40), L(-50, -40, Len / 2 - 40), L(-50, -8, Len / 2 - 40), L(-50, -8, -Len / 2 + 40));
            foreach (var cz in new[] { -Len / 2 + 120, Len / 2 - 120 })
                Pipe(m, 8, SteelDark, 4, 0, -1, L(0, 50, cz), L(0, 900, cz));
        }
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The dairy's wall (drawn into the background: nobody walks behind it): white tiles with a blue band along the rock, a steel trim and
    // a skirting; on the west half the hose reel, the wash troughs (deep steel, two taps, water in them, a cluster on the jetter rack), the
    // vacuum pump on its plinth (its motor, the pump, the belt guard, the interceptor vessel and its gauge, the vacuum pipe up the wall, the
    // regulator on it); on the east half the receiving jar (a glass globe, the milk
    // in it, the two milk lines into its top) over the milk pump, the plate cooler and the pipe on to the bulk tank, the tank's cooling unit
    // on the wall over it, the wash unit (a water heater, the detergent drums, its pump and dosing lines)
    // (in two bodies, each within the engine's 1,100 points)
    private const float Split = 17240, TileWidth = 406.67f, WallWest = 13400, WallEast = 22460;
    private static Body BuildDairyWall(byte[] header, bool east)
    {
        var name = east ? "the dairy's wall, east" : "the dairy's wall, west";
        var m = Mesh(name);
        var (ox, oz) = DairyWallAt;
        Vector3 W(float x, float h, float z) => new(x - ox, h, z - oz);
        // the tiles: white, two greys alternating, a blue band, a grey skirting
        const float WallZ = DairyZ + 8, Top = 2700;
        float X0 = east ? Split : WallWest, X1 = east ? WallEast : Split;
        var columns = (int)MathF.Round((X1 - X0) / TileWidth);
        var first = (int)MathF.Round((X0 - WallWest) / TileWidth);
        HotelKit.Tiles(m, Tile, Z, W(X0, 0, WallZ), W(X1, 0, WallZ), W(X1, Top, WallZ), W(X0, Top, WallZ), columns, 6,
            (i, j) => j == 0 ? 3 * 16 + 3 : j == 2 ? 12 * 16 + 4 : ((i + first + j) % 2 == 0 ? 3 * 16 + 6 : 3 * 16 + 5));
        // The wall's own depth (the user, 2026-12-11: "A lot of the farm models look flat and need revisiting" -- it was one sheet of
        // checks): tiled piers stand out of it on plinths, the blue band carried round them, each with a steel cap; a bullnose course over
        // and under the band; a cove of tiles leaning out under a chamfered steel coping; a chamfered kerb along its foot. All of it
        // within the 120 the wall's pipes stand off it.
        var blue = new Finish(12 * 16 + 4, 1f);
        var plinth = new Finish(3 * 16 + 3, 1f);
        var tileW = (X1 - X0) / columns;
        foreach (var px in east ? new[] { X0 + 80, X0 + 4 * tileW, X0 + 9 * tileW, X1 - 80 } : new[] { X0 + 3 * tileW, X0 + 6 * tileW })
        {
            Bar(m, W(px, 0, WallZ + 52), W(px, 450, WallZ + 52), X, 230, 104, 26, plinth);
            Bar(m, W(px, 450, WallZ + 44), W(px, 900, WallZ + 44), X, 184, 88, 30, Tile);
            Bar(m, W(px, 900, WallZ + 44), W(px, 1350, WallZ + 44), X, 184, 88, 30, blue);
            Bar(m, W(px, 1350, WallZ + 44), W(px, Top - 150, WallZ + 44), X, 184, 88, 30, Tile);
            HotelKit.BevelBox(m, W(px, Top - 105, WallZ + 46), new Vector3(220, 90, 104), 20, Steel, SteelBright);
        }
        Bar(m, W(X0, 1350, WallZ + 22), W(X1, 1350, WallZ + 22), Z, 44, 56, 16, Tile);
        Bar(m, W(X0, 900, WallZ + 18), W(X1, 900, WallZ + 18), Z, 36, 44, 12, Tile);
        Face(m, Tile, new Vector3(0, -1, 1), W(X0, Top - 110, WallZ + 2), W(X1, Top - 110, WallZ + 2), W(X1, Top - 10, WallZ + 84), W(X0, Top - 10, WallZ + 84));
        Bar(m, W(X0, Top + 20, WallZ + 48), W(X1, Top + 20, WallZ + 48), Z, 104, 60, 18, Steel);
        Bar(m, W(X0, 50, WallZ + 40), W(X1, 50, WallZ + 40), Z, 80, 100, 30, SteelDark);
        if (east) { DairyEast(m, W, WallZ); return Done(m, header, name); }

        // the hose reel: a bracket, the drum's flanges, the green hose wound on it and hanging down to its nozzle on the floor
        var reel = W(13780, 1500, WallZ);
        Hard(m, reel + Z * 12, new Vector3(260, 340, 24), 6, RedPaint);
        HotelKit.Lathe(m, reel, Z, X, Y, new[] { (0f, 24f), (240f, 24f), (240f, 50f), (150f, 56f), (150f, 290f), (240f, 296f), (240f, 322f), (0f, 322f) }, 8, i => i is 0 or 1 or 5 or 6 ? RedPaint : Galv);
        HotelKit.Lathe(m, reel, Z, X, Y, new[] { (186f, 62f), (204f, 90f), (206f, 250f), (186f, 284f) }, 8, _ => Hose);
        Pipe(m, 20, Hose, 6, 120, -1, reel + new Vector3(0, -200, 170), reel + new Vector3(60, -700, 260), reel + new Vector3(160, -1480, 520), reel + new Vector3(460, -1480, 600));
        HotelKit.Lathe(m, reel + new Vector3(460, -1480, 600), X, Y, Z, new[] { (22f, 0f), (34f, 40f), (34f, 180f), (0f, 244f) }, 6, _ => Yellow);

        // the wash troughs: two deep steel sinks on legs, their backs on the wall; water in them; taps over each; the jetter rack with a
        // cluster on it over the first
        foreach (var (t0, t1) in new[] { (14080f, 14760f), (14820f, 15500f) })
        {
            const float TTop = 900, TBottom = 420, TFront = DairyZ + 640;
            // (a sink is hollow: its rolled rim, its walls down inside to the water; a splashback up the wall behind it, a pressed rib
            // round its apron)
            Basin(m, W(t0, TBottom, WallZ + 40), W(t1, TTop, TFront), 46, 150, 16, Steel, SteelDark, Water, SteelBright);
            Hard(m, W((t0 + t1) / 2, TTop + 90, WallZ + 24), new Vector3(t1 - t0, 180, 40), 12, Steel, SteelBright);
            Bar(m, W(t0 + 30, TTop - 190, TFront + 6), W(t1 - 30, TTop - 190, TFront + 6), Z, 24, 50, 10, SteelBright);
            Bar(m, W(t1 + 6, TTop - 190, WallZ + 70), W(t1 + 6, TTop - 190, TFront - 30), X, 24, 50, 10, SteelBright);
            Lit(m, Glint, Y, W(t0 + 160, TTop - 148, WallZ + 290), W(t0 + 420, TTop - 148, WallZ + 240), W(t0 + 440, TTop - 148, WallZ + 280), W(t0 + 180, TTop - 148, WallZ + 330));
            foreach (var lx in new[] { t0 + 60, t1 - 60 })
                Pipe(m, 26, Steel, 6, 0, 0, W(lx, 0, TFront - 60), W(lx, TBottom, TFront - 60));
            var tx = (t0 + t1) / 2;
            Pipe(m, 20, SteelBright, 6, 60, 0, W(tx, TTop + 420, WallZ), W(tx, TTop + 420, WallZ + 200), W(tx, TTop + 300, WallZ + 240));
            Hard(m, W(tx, TTop + 470, WallZ + 50), new Vector3(200, 40, 40), 4, t0 < 14500 ? BluePaint : RedPaint);
        }

        // the vacuum pump on its plinth: the motor (blue, its axis along x), the pump, the belt guard; the interceptor vessel beside it with
        // its gauge; the vacuum pipe up the wall and along it, the regulator on it
        const float VacX = 16000, IntX = 16560, IntZ = DairyZ + 300;
        Hard(m, W(VacX, 60, DairyZ + 360), new Vector3(760, 120, 540), 20, Concrete, new Finish(14 * 16 + 5, 0.9f));
        HotelKit.Lathe(m, W(VacX - 330, 330, DairyZ + 380), X, Y, Z, new[] { (0f, 0f), (110f, 0f), (150f, 30f), (160f, 70f), (160f, 300f), (150f, 340f), (60f, 360f), (0f, 370f) }, 8, i => i is 0 or 6 ? SteelDark : BluePaint);
        // (the motor's cooling fins)
        Hard(m, W(VacX - 145, 200, DairyZ + 380), new Vector3(60, 160, 200), 10, BluePaint);
        Hard(m, W(VacX + 170, 340, DairyZ + 380), new Vector3(240, 300, 280), 30, new Finish(3 * 16 + 3, 1f));
        Hard(m, W(VacX + 60, 330, DairyZ + 570), new Vector3(560, 260, 40), 12, Yellow);
        HotelKit.Turned(m, W(IntX, 120, IntZ), new[] { (0f, 0f), (110f, 10f), (150f, 60f), (160f, 120f), (160f, 640f), (150f, 700f), (110f, 750f), (0f, 770f) }, 8, Steel);
        Pipe(m, 26, Steel, 6, 0, -1, W(VacX + 170, 490, DairyZ + 380), W(VacX + 170, 600, DairyZ + 380), W(IntX - 120, 700, IntZ + 20));
        Pipe(m, 34, Galv, 6, 160, -1, W(IntX, 880, IntZ), W(IntX, 1500, IntZ), W(IntX, 1700, WallZ + 120), W(IntX, 2450, WallZ + 120), W(14250, 2450, WallZ + 120));
        Dial(m, W(IntX, 1260, IntZ + 40), Z, Y, 80, -0.9f);
        HotelKit.Turned(m, W(15400, 2450 + 30, WallZ + 120), new[] { (0f, 0f), (22f, 0f), (22f, 140f), (60f, 150f), (60f, 220f), (0f, 230f) }, 6, Copper);
        return Done(m, header, name);
    }

    // The low tiled wall at the dairy's west end (between it and the muck yard; its middle the origin): a wall a tile thick, a kerb along its
    // foot, a chamfered steel capping, a capped pier at its end. A body of its own, sorted with whoever is about it: he walks behind it, in
    // the muck yard, and in the dairy wall's body, drawn into the background, he was drawn over it (2026-12-31)
    private static Body BuildDairyEnd(byte[] header)
    {
        const string name = "the dairy's low wall, its west end";
        var m = Mesh(name);
        var (ox, oz) = DairyEndAt;
        Vector3 W(float x, float h, float z) => new(x - ox, h, z - oz);
        const float WallZ = DairyZ + 8, EndX = 13380;
        HotelKit.Tiles(m, Tile, X, W(EndX + 60, 0, WallZ), W(EndX + 60, 0, DairyZ + 2700), W(EndX + 60, 900, DairyZ + 2700), W(EndX + 60, 900, WallZ), 7, 2,
            (i, j) => j == 0 ? 3 * 16 + 3 : (i + j) % 2 == 0 ? 3 * 16 + 6 : 3 * 16 + 5);
        Bar(m, W(EndX + 76, 40, WallZ + 90), W(EndX + 76, 40, DairyZ + 2610), X, 40, 80, 22, SteelDark);
        Bar(m, W(EndX + 4, 936, WallZ), W(EndX + 4, 936, DairyZ + 2620), X, 152, 72, 20, Steel);
        HotelKit.BevelBox(m, W(EndX + 4, 480, DairyZ + 2700 - 80), new Vector3(152, 960, 160), 22, Tile);
        HotelKit.BevelBox(m, W(EndX + 4, 985, DairyZ + 2700 - 80), new Vector3(176, 50, 184), 14, Steel, SteelBright);
        return Done(m, header, name);
    }

    private static void DairyEast(CarMesh m, Func<float, float, float, Vector3> W, float WallZ)
    {
        // the receiving jar: a glass globe on a steel frame, the milk in it; the two milk lines come down into its top; the milk pump under
        // it, its pipe on along the wall to the plate cooler and up over to the tank
        var rc = W(ReceiverX, 1180, ReceiverZ);
        GlassLathe(m, rc, Y, X, Z, new[] { (0f, 0f), (140f, 30f), (226f, 140f), (250f, 290f), (226f, 440f), (140f, 550f), (0f, 580f) }, 8, Glass);
        HotelKit.Lathe(m, rc, Y, X, Z, new[] { (0f, 6f), (134f, 36f), (220f, 146f), (240f, 260f), (0f, 260f) }, 8, _ => Milk);
        HotelKit.Turned(m, rc + Y * 540, new[] { (160f, 0f), (160f, 30f), (110f, 60f), (0f, 70f) }, 8, SteelBright);
        HotelKit.Turned(m, rc - Y * 90, new[] { (0f, 0f), (40f, 0f), (40f, 60f), (90f, 96f) }, 8, Steel);
        foreach (var a in new[] { 0.5f, 2.6f, 4.7f })
        {
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            Pipe(m, 20, Steel, 6, 0, 0, rc + d * 250 + Y * 290, rc + d * 300, rc + d * 320 - Y * 1180);
        }
        HotelKit.Lathe(m, W(ReceiverX - 180, 300, ReceiverZ), X, Y, Z, new[] { (0f, 0f), (120f, 0f), (130f, 20f), (130f, 260f), (110f, 290f), (0f, 300f) }, 8, i => i == 0 ? SteelDark : BluePaint);
        HotelKit.Lathe(m, W(ReceiverX + 120, 300, ReceiverZ), X, Y, Z, new[] { (0f, 0f), (110f, 0f), (110f, 80f), (60f, 120f), (0f, 130f) }, 8, _ => Steel);
        Pipe(m, 26, Steel, 6, 0, -1, rc - Y * 90, W(ReceiverX + 120, 420, ReceiverZ));
        Pipe(m, 24, Steel, 6, 140, 0, W(ReceiverX + 250, 300, ReceiverZ), W(18000, 300, ReceiverZ), W(18000, 300, WallZ + 140), W(18060, 300, WallZ + 140), W(18060, 1000, WallZ + 140));
        // the plate cooler: a stack of plates between two steel frames on the wall, the bolts along it, its water pipes
        var pc = W(18060, 1350, WallZ + 140);
        Hard(m, pc + Y * 360, new Vector3(300, 40, 220), 10, SteelBright);
        Hard(m, pc - Y * 360, new Vector3(300, 40, 220), 10, SteelBright);
        for (var k = 0; k < 9; k++)
            Hard(m, pc + new Vector3(0, -300 + k * 75, 0), new Vector3(240, 44, 190), 4, k % 2 == 0 ? Steel : SteelDark);
        foreach (var bx in new[] { -130f, 130f }) Pipe(m, 12, SteelBright, 6, 0, 8, pc + new Vector3(bx, -380, 100), pc + new Vector3(bx, 380, 100));
        Pipe(m, 16, BluePaint, 6, 60, -1, pc + new Vector3(140, -240, 60), pc + new Vector3(320, -240, 60), pc + new Vector3(320, -1350, 60));
        Pipe(m, 24, Steel, 6, 120, -1, pc + Y * 380, W(18060, 2050, WallZ + 140), W(18250, 2050, WallZ + 140), W(18250, 2050, DairyZ + 260));

        // the wash unit between the cooler and the tank: a water heater (a tall white cylinder), two detergent drums (acid red, alkali
        // blue) on a bund, the wash pump and its dosing lines
        var wh = W(18900, 0, WallZ + 320);
        HotelKit.Turned(m, wh, new[] { (0f, 0f), (230f, 0f), (260f, 40f), (260f, 1500f), (230f, 1580f), (120f, 1620f), (0f, 1630f) }, 8, Tile);
        Hard(m, wh + new Vector3(0, 900, 262), new Vector3(220, 160, 20), 6, Housing);
        Lit(m, LedGreen, Z, wh + new Vector3(-60, 930, 274), wh + new Vector3(-20, 930, 274), wh + new Vector3(-20, 960, 274), wh + new Vector3(-60, 960, 274));
        Pipe(m, 22, Copper, 6, 80, -1, wh + new Vector3(-120, 1630, 0), wh + new Vector3(-120, 1900, 0), wh + new Vector3(-700, 1900, -140));
        var bund = W(19500, 0, WallZ + 380);
        Hard(m, bund + Y * 50, new Vector3(860, 100, 640), 20, Yellow);
        foreach (var (dx, f) in new[] { (-200f, RedPaint), (220f, BluePaint) })
        {
            HotelKit.Turned(m, bund + new Vector3(dx, 100, 0), new[] { (0f, 0f), (170f, 0f), (180f, 20f), (180f, 200f), (186f, 230f), (180f, 520f), (186f, 540f), (180f, 740f), (0f, 760f) }, 8, f);
            Pipe(m, 10, RubberLight, 5, 80, -1, bund + new Vector3(dx, 860, 0), bund + new Vector3(dx, 1000, -120), bund + new Vector3(-600, 1300, -300));
        }
    }

    // ================================================================================================================================
    // The bulk milk tank (on its tiled plinth): a stainless cylinder lying along x with domed ends on four legs; its manway (lid, handle,
    // hinge) and agitator (gearbox and blue motor) on top; a ladder up its east end; the outlet valve at its west end; the control panel on
    // a stand; a thermometer dial; the enamel plate "MILK"; the milk's inlet pipe from the plate cooler over and down into its top
    private static Body BuildTank(byte[] header)
    {
        const string name = "the dairy's bulk milk tank";
        var m = Mesh(name);
        const float Cy = 1080, R = 600, Half = 1000;
        // the shell: its weld seams a band of their own
        HotelKit.Lathe(m, new Vector3(0, Cy, 0), X, Y, Z, new[]
        {
            (0f, -Half), (280f, -Half + 25), (460f, -Half + 80), (565f, -Half + 150), (R, -Half + 240), (R + 6, -Half + 260), (R, -Half + 280),
            (R, Half - 280), (R + 6, Half - 260), (R, Half - 240), (565f, Half - 150), (460f, Half - 80), (280f, Half - 25), (0f, Half),
        }, 14, i => i is 4 or 5 or 7 or 8 ? SteelBright : Steel, 0.5f);
        // the legs and their braces
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
        {
            var foot = new Vector3(sx * 680, 0, sz * 340);
            Pipe(m, 40, Steel, 8, 0, -1, foot + Y * 60, new Vector3(sx * 680, Cy - 470, sz * 340));
            HotelKit.Turned(m, foot, new[] { (0f, 0f), (76f, 0f), (76f, 20f), (42f, 60f), (0f, 64f) }, 6, SteelDark);
        }
        foreach (var sz in new[] { -1, 1 })
            Pipe(m, 20, Steel, 6, 0, -1, new Vector3(-680, 260, sz * 340), new Vector3(680, 260, sz * 340));
        // the manway
        var top = new Vector3(-420, Cy + R - 46, 0);
        HotelKit.Turned(m, top, new[] { (210f, 0f), (210f, 140f), (230f, 150f), (230f, 176f), (176f, 190f), (0f, 196f) }, 12, SteelBright);
        Pipe(m, 13, SteelDark, 5, 30, 0, top + new Vector3(-80, 196, 110), top + new Vector3(-80, 270, 110), top + new Vector3(80, 270, 110), top + new Vector3(80, 196, 110));
        Hard(m, top + new Vector3(0, 160, -232), new Vector3(130, 46, 56), 10, SteelDark);
        // the agitator: its gearbox on a plate, the motor upright on it
        var ag = new Vector3(240, Cy + R - 18, 0);
        Hard(m, ag + Y * 20, new Vector3(340, 40, 340), 10, Steel);
        Hard(m, ag + Y * 150, new Vector3(240, 220, 240), 30, new Finish(3 * 16 + 3, 1f));
        HotelKit.Turned(m, ag + Y * 260, new[] { (0f, 0f), (110f, 0f), (120f, 20f), (120f, 280f), (100f, 310f), (0f, 320f) }, 10, BluePaint);
        // the ladder up the east end: two rails from the floor over the dome onto the top, rungs
        foreach (var lz in new[] { -150f, 150f })
            Pipe(m, 20, Steel, 6, 120, 0, new Vector3(Half + 300, 0, lz), new Vector3(Half + 60, Cy + 200, lz), new Vector3(Half - 180, Cy + R + 70, lz), new Vector3(Half - 360, Cy + R + 20, lz));
        for (var k = 1; k <= 5; k++)
        {
            var p = Vector3.Lerp(new Vector3(Half + 300, 0, 0), new Vector3(Half + 60, Cy + 200, 0), k / 6f);
            Pipe(m, 13, Steel, 5, 0, -1, new Vector3(p.X, p.Y, -150), new Vector3(p.X, p.Y, 150));
        }
        // the outlet at the west end: a short pipe, the valve and its lever, the dust cap
        var outlet = new Vector3(-Half + 40, 640, 0);
        Pipe(m, 44, Steel, 8, 0, -1, outlet, outlet - X * 140);
        HotelKit.Lathe(m, outlet - X * 140, -X, Y, Z, new[] { (58f, 0f), (68f, 16f), (68f, 70f), (58f, 86f), (40f, 94f), (40f, 150f), (54f, 158f), (54f, 196f), (0f, 200f) }, 8, i => i >= 5 ? SteelBright : SteelDark);
        Pipe(m, 12, RedPaint, 6, 0, 0, outlet - X * 180 + Y * 64, outlet - X * 180 + Y * 100 + Z * 210);
        // the control panel on its stand at the tank's south-west: a grey box, a green display, buttons
        var cp = new Vector3(-900, 0, 560);
        Pipe(m, 28, Steel, 6, 0, -1, cp, cp + Y * 1000);
        Hard(m, cp + Y * 1230, new Vector3(360, 440, 140), 26, Housing);
        Lit(m, Display, Z, cp + new Vector3(-120, 1300, 71), cp + new Vector3(120, 1300, 71), cp + new Vector3(120, 1390, 71), cp + new Vector3(-120, 1390, 71));
        Text(m, "4", cp + new Vector3(-20, 1378, 74), X, -Y, 13, Z, 9 * 16 + 1);
        foreach (var (bx, colour) in new[] { (-100f, LedGreen), (0f, LedRed), (100f, 15 * 16 + 4) })
            Lit(m, colour, Z, cp + new Vector3(bx - 28, 1120, 71), cp + new Vector3(bx + 28, 1120, 71), cp + new Vector3(bx + 28, 1168, 71), cp + new Vector3(bx - 28, 1168, 71));
        // the plate on the tank's south side
        var pz = MathF.Sqrt(R * R - 150 * 150) + 14;
        var pn = Vector3.Normalize(new Vector3(0, 0.15f, 1));
        Face(m, Enamel, pn, new Vector3(-520, Cy - 150, pz), new Vector3(-60, Cy - 150, pz), new Vector3(-60, Cy + 40, pz - 28), new Vector3(-520, Cy + 40, pz - 28));
        Text(m, "MILK", new Vector3(-290 - TextWidth("MILK", 26) / 2, Cy + 10, pz - 18), X, Vector3.Normalize(new Vector3(0, -1, 0.15f)), 26, pn, 12 * 16 + 3, 0.4f);
        // the thermometer dial
        Dial(m, new Vector3(140, Cy - 40, MathF.Sqrt(R * R - 40 * 40) + 4), Z, Y, 70, 0.7f);
        // the inlet from the plate cooler on the wall, over and down into the top
        var (tx, tz) = TankAt;
        Pipe(m, 24, Steel, 6, 140, -1, new Vector3(18250 - tx, 2050 - 256, DairyZ + 260 - tz), new Vector3(-700, 2050 - 256, DairyZ + 260 - tz), new Vector3(-700, 2050 - 256, -150), new Vector3(-700, Cy + R - 80, -150));
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The dairy's bench and churns: a steel bench, a rack of milk sample bottles and a box of filter socks on it, a stack of buckets under
    // it; three churns beside it (two with their lids on, one open, the milk in it)
    private static Body BuildBench(byte[] header)
    {
        const string name = "the dairy's bench and churns";
        var m = Mesh(name);
        var b = new Vector3(300, 0, 0);
        Hard(m, b + Y * 860, new Vector3(900, 50, 600), 16, SteelBright);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            Pipe(m, 24, Steel, 6, 0, 0, b + new Vector3(sx * 410, 0, sz * 250), b + new Vector3(sx * 410, 835, sz * 250));
        Hard(m, b + Y * 250, new Vector3(860, 24, 540), 8, SteelDark, Steel);
        // the sample rack: a wire crate of bottles (milk, blue caps)
        var rack = b + new Vector3(-200, 885, -60);
        Hard(m, rack + Y * 40, new Vector3(380, 80, 200), 12, Galv);
        for (var k = 0; k < 4; k++)
            HotelKit.Lathe(m, rack + new Vector3(-135 + k * 90, 20, 0), Y, X, Z, new[] { (0f, 0f), (36f, 0f), (36f, 150f), (16f, 186f), (16f, 206f), (0f, 210f) }, 6, i => i >= 3 ? BluePaint : Milk);
        // a box of filter socks and one lying out
        Hard(m, b + new Vector3(220, 885 + 110, 40), new Vector3(300, 220, 220), 16, Cardboard);
        Pipe(m, 30, Enamel, 6, 0, 0, b + new Vector3(40, 910, 210), b + new Vector3(330, 910, 240));
        // the buckets stacked on the shelf
        HotelKit.Lathe(m, b + new Vector3(180, 262, 0), Y, X, Z, new[] { (0f, 0f), (150f, 0f), (158f, 40f), (196f, 420f), (206f, 440f), (186f, 440f), (140f, 70f), (0f, 70f) }, 8, i => i >= 5 ? SteelDark : Galv);
        Pipe(m, 8, Steel, 4, 80, -1, b + new Vector3(-20, 640, 0), b + new Vector3(20, 760, 0), b + new Vector3(340, 760, 0), b + new Vector3(380, 640, 0));
        // the churns
        void Churn(Vector3 at, bool lid)
        {
            HotelKit.Lathe(m, at, Y, X, Z, lid
                ? new[] { (0f, 0f), (140f, 0f), (150f, 20f), (150f, 150f), (158f, 170f), (150f, 190f), (150f, 380f), (110f, 450f), (70f, 500f), (72f, 560f), (0f, 560f) }
                : new[] { (0f, 0f), (140f, 0f), (150f, 20f), (150f, 150f), (158f, 170f), (150f, 190f), (150f, 380f), (110f, 450f), (70f, 500f), (72f, 560f), (64f, 560f), (64f, 520f), (0f, 520f) }, 10,
                i => !lid && i >= 11 ? Milk : i == 10 ? SteelDark : i is 3 or 4 ? SteelBright : Steel);
            foreach (var s in new[] { -1f, 1f })
                Pipe(m, 13, Steel, 5, 40, 0, at + new Vector3(s * 118, 430, 0), at + new Vector3(s * 176, 420, 0), at + new Vector3(s * 170, 370, 0));
            if (lid) HotelKit.Turned(m, at + Y * 556, new[] { (90f, 0f), (90f, 30f), (60f, 55f), (25f, 60f), (25f, 90f), (0f, 95f) }, 8, Brass);
        }
        Churn(new Vector3(-420, 0, 200), true);
        Churn(new Vector3(-660, 0, -100), true);
        Churn(new Vector3(-340, 0, -220), false);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The yield board: a chalkboard in a timber frame on two legs, today's yields chalked on it (the ants' names and their measures), the
    // chalk and a rag on its ledge
    private static Body BuildBoard(byte[] header)
    {
        const string name = "the parlour's yield board";
        var m = Mesh(name);
        const float W = 1100, B0 = 860, B1 = 1900, Fz = 40;
        foreach (var s in new[] { -1f, 1f })
            Upright(m, new Vector3(s * (W / 2 + 30), 0, Fz), B1 + 60, 70, Timber);
        Bar(m, new Vector3(-W / 2 - 80, B0 - 40, Fz + 50), new Vector3(W / 2 + 80, B0 - 40, Fz + 50), Z, 120, 40, 10, Board);
        // the frame and the slate: the slate set back in it, the frame's rebate sloping in to it all round (its top in shade, its foot
        // and its west side lit), a cornice over the top rail, the legs on cross feet with a brace up each
        Face(m, Slate, Z, new Vector3(-W / 2 + 36, B0 + 36, Fz), new Vector3(W / 2 - 36, B0 + 36, Fz), new Vector3(W / 2 - 36, B1 - 36, Fz), new Vector3(-W / 2 + 36, B1 - 36, Fz));
        {
            Vector3 O(float sx, float sy) => new(sx * (W / 2), sy > 0 ? B1 : B0, Fz + 34);
            Vector3 I(float sx, float sy) => new(sx * (W / 2 - 36), sy > 0 ? B1 - 36 : B0 + 36, Fz);
            Face(m, TimberDark, new Vector3(0, -1, 1), O(-1, 1), O(1, 1), I(1, 1), I(-1, 1));
            Face(m, Board, new Vector3(0, 1, 1), O(-1, -1), O(1, -1), I(1, -1), I(-1, -1));
            Face(m, Timber, new Vector3(1, 0, 1), O(-1, -1), O(-1, 1), I(-1, 1), I(-1, -1));
            Face(m, TimberDark, new Vector3(-1, 0, 1), O(1, -1), O(1, 1), I(1, 1), I(1, -1));
        }
        Bar(m, new Vector3(-W / 2 - 60, B1 + 30, Fz), new Vector3(W / 2 + 60, B1 + 30, Fz), Z, 70, 60, 16, TimberDark);
        Bar(m, new Vector3(-W / 2 - 90, B1 + 74, Fz + 6), new Vector3(W / 2 + 90, B1 + 74, Fz + 6), Z, 110, 30, 10, Board);
        Bar(m, new Vector3(-W / 2 - 60, B0 - 10, Fz), new Vector3(W / 2 + 60, B0 - 10, Fz), Z, 70, 40, 12, TimberDark);
        Bar(m, new Vector3(-W / 2 - 80, B0 - 12, Fz + 104), new Vector3(W / 2 + 80, B0 - 12, Fz + 104), Z, 16, 30, 5, TimberDark);
        foreach (var s in new[] { -1f, 1f })
        {
            Bar(m, new Vector3(s * (W / 2 + 30), 28, -110), new Vector3(s * (W / 2 + 30), 28, 120), X, 96, 56, 14, TimberDark);
            Bar(m, new Vector3(s * (W / 2 + 30), 60, 100), new Vector3(s * (W / 2 + 30), 420, Fz + 30), X, 44, 44, 10, Timber);
            HotelKit.BevelBox(m, new Vector3(s * (W / 2 + 30), B1 + 84, Fz), new Vector3(96, 48, 96), 18, Timber);
        }
        // the chalk and the rag on the ledge
        Pipe(m, 12, Sugar, 5, 0, 0, new Vector3(-300, B0 - 8, Fz + 60), new Vector3(-180, B0 - 8, Fz + 80));
        Pipe(m, 12, Yellow, 5, 0, 0, new Vector3(-120, B0 - 8, Fz + 50), new Vector3(-30, B0 - 8, Fz + 64));
        HotelKit.Cushion(m, new Vector3(280, B0 + 10, Fz + 60), new Vector3(110, 30, 50), 3, RedPaint, 6, 3);
        // the chalk: "YIELD" underlined, then each ant's name and her measure
        const float Cz = Fz + 6;
        Text(m, "YIELD", new Vector3(-TextWidth("YIELD", 40) / 2, B1 - 70, Cz), X, -Y, 40, Z, Chalk);
        Lit(m, Chalk, Z, new Vector3(-420, B1 - 302, Cz), new Vector3(420, B1 - 308, Cz), new Vector3(420, B1 - 292, Cz), new Vector3(-420, B1 - 286, Cz));
        var rows = new[] { "MIMI 42", "LULU 38", "FIFI 45", "COCO 40" };
        for (var r = 0; r < rows.Length; r++)
            Text(m, rows[r], new Vector3(-TextWidth(rows[0], 26) / 2 + (r % 2) * 6, B1 - 345 - r * 165, Cz), X, -Y, 26, Z, Chalk);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The parlour's front, across the pit's north end (its box blocks the rows' lanes and the pit): each row's exit gate (a frame of tube,
    // its bars, a latch) across its lane, the pit's own gate at the head of its steps (a chain across between two posts, a sign), the
    // parlour's sign board high on two posts at the pit's corners
    private static Body BuildFront(byte[] header)
    {
        const string name = "the parlour's front";
        var m = Mesh(name);
        float w0 = PitWest - PitMid, e0 = PitEast - PitMid;
        // the exit gates: posts at each lane's ends, a gate hung between
        foreach (var (a, b) in new[] { (w0 - RowDepth, w0), (e0, e0 + RowDepth) })
        {
            foreach (var px in new[] { a + 40, b - 40 }) Post(m, new Vector3(px, 0, 0), 1150, 36, Galv, 6);
            Pipe(m, 24, Galv, 8, 90, 10, new Vector3(a + 110, 150, 0), new Vector3(a + 110, 1040, 0), new Vector3(b - 110, 1040, 0), new Vector3(b - 110, 150, 0), new Vector3(a + 120, 150, 0));
            foreach (var rh in new[] { 450f, 750f }) Pipe(m, 17, Galv, 6, 0, -1, new Vector3(a + 110, rh, 0), new Vector3(b - 110, rh, 0));
            Pipe(m, 14, Galv, 6, 0, -1, new Vector3(a + 130, 170, 0), new Vector3((a + b) / 2, 1020, 0));
            Hard(m, new Vector3(b - 150, 830, 0), new Vector3(70, 100, 80), 12, RedPaint);
        }
        // the pit's gate: two stout posts at its corners, a hinged steel gate across the head of the steps (chained), a yellow
        // and black hazard band on its posts
        foreach (var px in new[] { w0 + 60, e0 - 60 })
        {
            Post(m, new Vector3(px, 0, 0), 2500, 46, Steel, 6);
            for (var k = 0; k < 4; k++)
                HotelKit.Lathe(m, new Vector3(px, 900 + k * 90, 0), Y, X, Z, new[] { (52f, 0f), (52f, 45f) }, 8, _ => k % 2 == 0 ? Yellow : Rubber);
        }
        Pipe(m, 24, Steel, 8, 80, 10, new Vector3(w0 + 130, 120, 0), new Vector3(w0 + 130, 980, 0), new Vector3(e0 - 130, 980, 0), new Vector3(e0 - 130, 120, 0), new Vector3(w0 + 140, 120, 0));
        foreach (var gx in new[] { -400f, 0f, 400f }) Pipe(m, 14, Steel, 6, 0, -1, new Vector3(gx, 120, 0), new Vector3(gx, 980, 0));
        Pipe(m, 16, SteelBright, 6, 0, -1, new Vector3(w0 + 130, 560, 0), new Vector3(e0 - 130, 560, 0));
        Sign(m, new Vector3(0, 760, 34), Z, 520, 200, Enamel, "STAFF", 24, 4 * 16 + 4, RedDark);
        // the parlour's sign board over the pit, on the two posts: PARLOUR, painted, in a timber frame
        Bar(m, new Vector3(w0 - 40, 2380, 0), new Vector3(e0 + 40, 2380, 0), Z, 60, 80, 16, TimberDark);
        // (a board of some thickness set in a moulded frame: four chamfered timbers standing proud of it, brass bolts at their
        // corners, a weather cap over it, an iron strap to each post)
        HotelKit.HardBox(m, new Vector3(0, 2140, 26), new Vector3(1500, 360, 44), Board);
        foreach (var sy in new[] { -1f, 1f })
            Bar(m, new Vector3(-800, 2140 + sy * 200, 44), new Vector3(800, 2140 + sy * 200, 44), Z, 84, 64, 18, TimberDark);
        foreach (var sx in new[] { -1f, 1f })
        {
            Bar(m, new Vector3(sx * 768, 2140 - 232, 44), new Vector3(sx * 768, 2140 + 232, 44), X, 64, 84, 18, TimberDark);
            foreach (var sy in new[] { -1f, 1f }) Bolt(m, new Vector3(sx * 768, 2140 + sy * 200, 86), Z, 17, Brass);
            HotelKit.HardBox(m, new Vector3(sx * 708, 2140, -6), new Vector3(150, 90, 30), SteelDark);
        }
        Face(m, RedPaint, new Vector3(0, 1, 0.5f), new Vector3(-850, 2420, -10), new Vector3(850, 2420, -10), new Vector3(850, 2372, 110), new Vector3(-850, 2372, 110));
        Face(m, RedDark, Z, new Vector3(-850, 2372, 110), new Vector3(850, 2372, 110), new Vector3(850, 2348, 110), new Vector3(-850, 2348, 110));
        Face(m, RedDark, X, new Vector3(850, 2420, -10), new Vector3(850, 2372, 110), new Vector3(850, 2348, 110), new Vector3(850, 2396, -10));
        Text(m, "PARLOUR", new Vector3(-TextWidth("PARLOUR", 34) / 2, 2230, 51), X, -Y, 34, Z, 4 * 16 + 3, 0.6f);
        foreach (var px in new[] { -650f, 650f })
            Pipe(m, 8, SteelDark, 4, 0, -1, new Vector3(px, 2320, 30), new Vector3(px, 2380, 0));
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The holding pen's north side (a thin box: the waiting ants before it, whoever is in the lanes past its ends behind it): the gates at the rows' rear
    // ends (the ants go in to be milked by them) and across the pit's south end, galvanised posts and rails between
    private static Body BuildPenNorth(byte[] header)
    {
        const string name = "the holding pen's gates";
        var m = Mesh(name);
        Vector3 W(float x, float h, float z) => new(x - PenMidX, h, z - PenZ0);
        var posts = new[] { PenX0, PitWest - RowDepth, PitWest, PitEast, PitEast + RowDepth, PenX1 };
        foreach (var px in posts) Post(m, W(px, 0, PenZ0), 1180, 38, Galv, 6);
        // the gates: two leaves at each row's rear end, one across the pit's end -- frames of tube, two bars, a stay
        void Leaf(float x0, float x1)
        {
            float a = x0 + 50, b = x1 - 20;
            Pipe(m, 24, Galv, 8, 80, 10, W(a, 140, PenZ0), W(a, 1040, PenZ0), W(b, 1040, PenZ0), W(b, 140, PenZ0), W(a + 10, 140, PenZ0));
            foreach (var rh in new[] { 440f, 740f }) Pipe(m, 17, Galv, 6, 0, -1, W(a, rh, PenZ0), W(b, rh, PenZ0));
            Pipe(m, 14, Galv, 6, 0, -1, W(a + 20, 160, PenZ0), W((a + b) / 2, 1020, PenZ0));
        }
        var wm = (PitWest - RowDepth + PitWest) / 2f;
        var em = (PitEast + PitEast + RowDepth) / 2f;
        Leaf(PitWest - RowDepth, wm); Leaf(wm, PitWest);
        Leaf(PitWest, PitEast);
        Leaf(PitEast, em); Leaf(em, PitEast + RowDepth);
        return Done(m, header, name);
    }

    // The pit's floor (drawn into the background, its box flat: placed on the pit's floor): the steps down into it at its north end (in its
    // west half: treads with steel nosings; their handrail is BuildPitRail's), the yellow lines along its walls' feet, the drain's puddle, a coiled hose by its
    // south end, a bucket and the teat dip's drum by its west wall, the milker's stool
    private static Body BuildPitFloor(byte[] header)
    {
        const string name = "the milking pit's floor";
        var m = Mesh(name);
        Vector3 W(float x, float h, float z) => new(x - PitMid, h, z - RowMid);
        float Pz0 = FrontZ, Pz1 = RowMid + RowHalf;
        // the steps: four treads down from the main level, in the pit's west half
        const float StepX0 = PitWest + 20, StepX1 = PitWest + 700;
        for (var k = 0; k < 4; k++)
        {
            float h = PitDepth - (k + 1) * 128, z0 = Pz0 + k * 230, z1 = z0 + 230;
            Hard(m, W((StepX0 + StepX1) / 2, h / 2, (z0 + Pz1 * 0 + z1) / 2 + 0), new Vector3(StepX1 - StepX0, h, z1 - z0), 10, Concrete);
            Bar(m, W(StepX0, h + 4, z1 - 10), W(StepX1, h + 4, z1 - 10), Z, 30, 16, 4, Yellow);
        }
        // the yellow lines at the walls' feet, the puddle by the drain
        // (kerbs, not paint: a chamfered yellow strip along each wall's foot, its slope catching the light)
        foreach (var lx in new[] { PitWest + 40f, PitEast - 70f })
            Bar(m, W(lx + 15, 13, Pz0 + 900), W(lx + 15, 13, Pz1 - 60), X, 44, 26, 10, Yellow);
        // the steps' steel string along their open side, under the handrail
        Bar(m, W(StepX1 + 10, PitDepth - 70, Pz0 + 10), W(StepX1 + 10, 40, Pz0 + 900), X, 22, 150, 6, SteelDark);
        Lit(m, Glint, Y, W(PitMid - 150, 5, 13400), W(PitMid + 210, 5, 13320), W(PitMid + 260, 5, 13600), W(PitMid - 60, 5, 13740));
        // the hose coiled by the pit's south end
        var hc = W(PitWest + 420, 0, Pz1 - 500);
        HotelKit.Lathe(m, hc, Y, X, Z, new[] { (200f, 0f), (240f, 20f), (240f, 48f), (200f, 64f), (170f, 48f), (170f, 20f), (200f, 0f) }, 12, _ => Hose);
        // (a second turn lying on the first, its end run out along the floor to the brass nozzle)
        HotelKit.Lathe(m, hc + Y * 50, Y, X, Z, new[] { (190f, 0f), (222f, 18f), (222f, 42f), (190f, 58f), (164f, 42f), (164f, 18f), (190f, 0f) }, 10, _ => new Finish(8 * 16 + 4, 1f), 0.5f);
        Pipe(m, 22, Hose, 6, 60, -1, hc + new Vector3(210, 24, 60), hc + new Vector3(330, 24, -200), hc + new Vector3(300, 24, -520));
        HotelKit.Lathe(m, hc + new Vector3(300, 24, -520), -Z, X, Y, new[] { (24f, 0f), (30f, 30f), (30f, 110f), (14f, 170f), (0f, 172f) }, 6, _ => Brass);
        // the milker's stool by the dip drum: a turned seat on three splayed legs
        var st = W(PitWest + 250, 0, 13860);
        HotelKit.Turned(m, st + Y * 300, new[] { (0f, 0f), (116f, 0f), (130f, 16f), (130f, 40f), (112f, 56f), (0f, 60f) }, 8, Board);
        foreach (var a in new[] { 0.6f, 2.7f, 4.8f })
            Pipe(m, 15, Timber, 5, 0, 0, st + new Vector3(MathF.Cos(a) * 130, 0, MathF.Sin(a) * 130), st + new Vector3(MathF.Cos(a) * 70, 304, MathF.Sin(a) * 70));
        // the bucket and the dip drum by the pit's west wall; the milker's stool
        var bk = W(PitWest + 230, 0, 12600);
        HotelKit.Lathe(m, bk, Y, X, Z, new[] { (0f, 0f), (120f, 0f), (126f, 30f), (160f, 330f), (168f, 344f), (152f, 344f), (0f, 250f) }, 8, i => i == 6 ? Milk : i >= 4 ? SteelDark : Galv);
        Pipe(m, 7, Steel, 4, 80, -1, bk + new Vector3(-158, 320, 0), bk + new Vector3(-120, 470, 0), bk + new Vector3(120, 470, 0), bk + new Vector3(158, 320, 0));
        var drum = W(PitWest + 230, 0, 13300);
        HotelKit.Lathe(m, drum, Y, X, Z, new[] { (0f, 0f), (170f, 0f), (180f, 20f), (180f, 200f), (186f, 220f), (180f, 240f), (180f, 640f), (166f, 660f), (0f, 660f) }, 10, _ => BluePaint);
        Pipe(m, 16, SteelDark, 5, 0, 0, drum + new Vector3(60, 660, 0), drum + new Vector3(60, 900, 0));
        Pipe(m, 12, SteelDark, 4, 30, 0, drum + new Vector3(60, 880, 0), drum + new Vector3(140, 880, 0), drum + new Vector3(170, 830, 0));
        return Done(m, header, name);
    }

    // The steps' handrail, on their open side (its place PitRailAt on the pit's floor): the rail down from the main level, its two posts. A
    // body of its own, sorted with whoever is about it (in the background until 2026-12-31: he was drawn over it from behind the pit's end)
    private static Body BuildPitRail(byte[] header)
    {
        const string name = "the milking pit's handrail";
        var m = Mesh(name);
        const float Z0 = -500;      // (the steps' head: FrontZ)
        Pipe(m, 20, Steel, 8, 120, 10, new Vector3(0, PitDepth + 900, Z0 - 40), new Vector3(0, PitDepth + 900, Z0 + 40), new Vector3(0, 900, Z0 + 900), new Vector3(0, 900, Z0 + 1100));
        foreach (var (sz, sh) in new[] { (380f, 384f), (1080f, 0f) })
            Post(m, new Vector3(0, sh, Z0 + sz), PitDepth + 900 - sh - sz * 0.6f + 20, 24, Steel, 6);
        return Done(m, header, name);
    }

    // The pen's west side: rails between its north and south corner posts, posts between; the galvanised water trough inside it (its
    // rolled rim, the water, the float valve's cover and its pipe from the post); an enamel sign facing into the pen
    private static Body BuildPenWest(byte[] header)
    {
        const string name = "the holding pen's west rails and water trough";
        var m = Mesh(name);
        float z0 = PenZ0 - PenMidZ, z1 = PenZ1 - PenMidZ;
        foreach (var pz in new[] { z0 + 40, -1280f, 0, 1280f, z1 - 40 }) Post(m, new Vector3(0, 0, pz), 1180, 38, Galv, 6);
        foreach (var rh in new[] { 330f, 660f, 1000f }) Pipe(m, 24, Galv, 8, 0, -1, new Vector3(0, rh, z0 + 30), new Vector3(0, rh, z1 - 30));
        // the trough
        const float Tx0 = 70, Tx1 = 470, Tz = 640, Th = 540;
        // (hollow: its rim, its walls down inside to the water; pressed ribs up its side and its end)
        Basin(m, new Vector3(Tx0, 60, -Tz), new Vector3(Tx1, Th, Tz), 38, 90, 16, Galv, GalvDark, Water, Steel);
        Lit(m, Glint, Y, new Vector3(Tx0 + 120, Th - 88, -200), new Vector3(Tx0 + 260, Th - 88, -280), new Vector3(Tx0 + 280, Th - 88, -230), new Vector3(Tx0 + 140, Th - 88, -150));
        foreach (var rz in new[] { -430f, -145f, 145f, 430f })
            Bar(m, new Vector3(Tx1 + 5, 80, rz), new Vector3(Tx1 + 5, Th - 30, rz), Z, 44, 22, 9, Galv);
        Bar(m, new Vector3((Tx0 + Tx1) / 2, 80, Tz + 5), new Vector3((Tx0 + Tx1) / 2, Th - 30, Tz + 5), X, 44, 22, 9, Galv);
        foreach (var fz in new[] { -Tz + 80, Tz - 80 })
            Hard(m, new Vector3((Tx0 + Tx1) / 2, 30, fz), new Vector3(Tx1 - Tx0 - 40, 60, 80), 10, SteelDark);
        // the float valve's cover at the north end and its pipe from the post
        Hard(m, new Vector3((Tx0 + Tx1) / 2, Th + 70, -Tz + 140), new Vector3(Tx1 - Tx0 - 60, 120, 220), 20, Galv, Steel);
        Pipe(m, 16, Copper, 6, 60, -1, new Vector3(30, 0, -1280 + 60), new Vector3(30, 800, -1280 + 60), new Vector3(150, 800, -Tz + 140), new Vector3(150, Th + 130, -Tz + 140));
        // the sign: "WAIT HERE"
        var s = new Vector3(40, 900, 900);
        Hard(m, s, new Vector3(24, 260, 680), 8, Enamel);
        Hard(m, s - X * 8, new Vector3(16, 280, 700), 6, BlueDark);
        Text(m, "WAIT", s + new Vector3(14, 96, -TextWidth("WAIT", 22) / 2), Z, -Y, 22, X, 12 * 16 + 3, 0.4f);
        Text(m, "HERE", s + new Vector3(14, -10, -TextWidth("HERE", 22) / 2), Z, -Y, 22, X, 12 * 16 + 3, 0.4f);
        return Done(m, header, name);
    }

    // The pen's south side (towards the camera: kept low): its posts, three rails, a walk-through gate in its middle, a bucket on a post
    private static Body BuildPenSouth(byte[] header)
    {
        const string name = "the holding pen's south rails";
        var m = Mesh(name);
        float x0 = PenX0 - PenMidX, x1 = PenX1 - PenMidX;
        const float GateHalf = 420;
        foreach (var p in new[] { x0 + 40, -2000f, -1000f, -GateHalf - 40, GateHalf + 40, 1000f, 2000f, x1 - 40 }) Post(m, new Vector3(p, 0, 0), 1100, 38, Galv, 6);
        foreach (var rh in new[] { 330f, 660f, 960f })
        {
            Pipe(m, 24, Galv, 8, 0, -1, new Vector3(x0 + 30, rh, 0), new Vector3(-GateHalf - 70, rh, 0));
            Pipe(m, 24, Galv, 8, 0, -1, new Vector3(GateHalf + 70, rh, 0), new Vector3(x1 - 30, rh, 0));
        }
        Pipe(m, 20, Galv, 8, 60, 8, new Vector3(-GateHalf + 10, 120, 0), new Vector3(-GateHalf + 10, 980, 0), new Vector3(GateHalf - 10, 980, 0), new Vector3(GateHalf - 10, 120, 0), new Vector3(-GateHalf + 20, 120, 0));
        foreach (var rh in new[] { 400f, 690f }) Pipe(m, 15, Galv, 6, 0, -1, new Vector3(-GateHalf + 10, rh, 0), new Vector3(GateHalf - 10, rh, 0));
        Hard(m, new Vector3(GateHalf - 20, 820, 0), new Vector3(60, 90, 70), 12, RedPaint);
        // a bucket hung on a post inside the pen, honeydew in it
        var bk = new Vector3(1000, 560, -120);
        HotelKit.Lathe(m, bk, Y, X, Z, new[] { (0f, 0f), (100f, 0f), (104f, 20f), (132f, 260f), (140f, 272f), (126f, 272f), (0f, 200f) }, 8, i => i == 6 ? Honey : i >= 4 ? RedDark : RedPaint);
        Pipe(m, 7, Steel, 4, 60, -1, bk + new Vector3(-130, 260, 0), bk + new Vector3(-80, 440, 60), bk + new Vector3(0, 460, 110), bk + new Vector3(60, 420, 120));
        return Done(m, header, name);
    }

    // The pen's east side: posts and rails; the sugar lick inside it, an amber block of honeydew in a steel holder on the rails, and a rack
    // of sugar cane
    private static Body BuildPenEast(byte[] header)
    {
        const string name = "the holding pen's east rails and sugar lick";
        var m = Mesh(name);
        float z0 = PenZ0 - PenMidZ, z1 = PenZ1 - PenMidZ;
        foreach (var pz in new[] { z0 + 40, -1280f, 0, 1280f, z1 - 40 }) Post(m, new Vector3(0, 0, pz), 1100, 38, Galv, 6);
        foreach (var rh in new[] { 330f, 660f, 960f }) Pipe(m, 24, Galv, 8, 0, -1, new Vector3(0, rh, z0 + 30), new Vector3(0, rh, z1 - 30));
        // the lick: a holder (a back plate, a wire basket) and the block in it
        var lk = new Vector3(-150, 520, LickZ - PenMidZ);
        Hard(m, lk + new Vector3(110, 0, 0), new Vector3(20, 380, 420), 6, Galv);
        Hard(m, lk + new Vector3(-10, -20, 0), new Vector3(220, 300, 340), 50, Honey);
        foreach (var dz in new[] { -170f, 0, 170f })
            Pipe(m, 9, Galv, 4, 40, -1, lk + new Vector3(110, -190, dz), lk + new Vector3(-130, -190, dz), lk + new Vector3(-130, 150, dz));
        Pipe(m, 9, Galv, 4, 0, -1, lk + new Vector3(-130, -60, -180), lk + new Vector3(-130, -60, 180));
        // the rack of sugar cane: a V of bars, the canes leaning in it
        var rk = new Vector3(-180, 760, LickZ - PenMidZ + 1100);
        foreach (var dz in new[] { -300f, 300f })
            Pipe(m, 14, Galv, 5, 0, -1, rk + new Vector3(170, 240, dz), rk + new Vector3(-40, -260, dz), rk + new Vector3(-230, 240, dz));
        Pipe(m, 14, Galv, 5, 0, -1, rk + new Vector3(-230, 240, -300), rk + new Vector3(-230, 240, 300));
        for (var k = 0; k < 6; k++)
        {
            float dz = -260 + k * 104, lean = (k % 2 == 0 ? 1 : -1) * 60;
            var a = rk + new Vector3(-30 + lean, -200, dz);
            var b = rk + new Vector3(-160 + lean, 420, dz + 30);
            Pipe(m, 22, new Finish(8 * 16 + 4, 1f), 6, 0, 0, a, b);
            // (the cane's joints)
            foreach (var t in new[] { 0.3f, 0.65f }) HotelKit.Lathe(m, Vector3.Lerp(a, b, t), Vector3.Normalize(b - a), X, Z, new[] { (0f, -12f), (27f, -8f), (27f, 8f), (0f, 12f) }, 6, _ => new Finish(7 * 16 + 4, 1f));
        }
        return Done(m, header, name);
    }
}

using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The Dean's oil on the Desert's road by the School of Magic (the user, 2026-11-17: "the dean currently has closed the race track, but
// there's nothing stopping us driving on it. Let's update the story line so there's a massive stretch of oil on the track around the school
// of magic making it unsafe to drive, the dean has put it there after he got angry his pages were lost. Speaking to the Dean has him
// begrudgingly say he'll remove it if his papers are returned"): while Q_PAGES is under the diploma's 6, the road DeanOilReach either way
// along the lap from the School's door is under oil -- a black, glossy spill over it (bodies of its own entity, DeanOilBody on, built
// along the lap's centre line on the ground there: scenes 61 and 201, cube (8, 9)), and the engine's oil_patch= over the same stretch of
// the racing line, where Twinsen's car skids, and skids again. Gone with the diploma (its actors' suicide()).
//   - 2026-12-25, the user: "On desert island the oil on the track by the school of magic isn't drawing correctly again, and it keeps
//     flickering also". It was one strip 14,000 long, each cross-piece flat at the height of the road's middle: OpenGL and Direct3D test
//     each pixel's depth, and the road, wherever it leans, came through it; and the engine leaves an actor out whose middle is behind the
//     camera, so that the whole of it went and came as the car drove along it. Now a mesh of small squares, each point on the ground where
//     it is, in DeanOilPieces pieces along the road, each an actor with its own middle; and a spill to look at, not a band with bars: its
//     edge uneven, its ends rounded, the sheen running along it in the colours' own light, splashes about it.
internal static partial class RaceTrackStory
{
    private const double SchoolDoorWX = 8 * 32768 + 9472, SchoolDoorWZ = 9 * 32768 + 10752, DeanOilReach = 7000;
    private const int DeanOilBody = 177, DeanOilHalf = 1250, DeanOilPatchHalf = 1400, DeanOilLift = 20, DeanOilCubeX = 8, DeanOilCubeZ = 9;
    // (the pieces along the road; a piece's squares along it and across it: 309 points with its splashes', 530 triangles, under the engine's 550)
    private const int DeanOilPieces = 7, DeanOilAlong = 16, DeanOilAcross = 16;
    // (the palette's near-black ramp, a warm grey further up, and its purple-grey one: the sheen is the light on them, up the ramp a little -- black
    // with grey streaks, every other one with some purple in it. In the navy ramp it was water: seen in two trials, 2026-12-25)
    private const int OilBlack = 224, OilPurple = 208;

    // The stretch of a line of world points nearest the School's door: from DeanOilReach before it to DeanOilReach after, along the line
    private static List<(double X, double Z, double Y)> DeanOilStretch(IReadOnlyList<(double X, double Z, double Y)> line)
    {
        var stretch = new List<(double, double, double)>();
        if (line.Count < 3) return stretch;
        var nearest = Enumerable.Range(0, line.Count).OrderBy(i => (line[i].X - SchoolDoorWX) * (line[i].X - SchoolDoorWX) + (line[i].Z - SchoolDoorWZ) * (line[i].Z - SchoolDoorWZ)).First();
        int from = nearest, to = nearest;
        double back = 0, ahead = 0;
        while (back < DeanOilReach && from > 0) { back += Dist(line[from - 1], line[from]); from--; }
        while (ahead < DeanOilReach && to < line.Count - 1) { ahead += Dist(line[to], line[to + 1]); to++; }
        for (var i = from; i <= to; i++) stretch.Add(line[i]);
        return stretch;
        static double Dist((double X, double Z, double Y) a, (double X, double Z, double Y) b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
    }

    // The race file's oil_patch= (the Desert's, in the story): the racing line's stretch, every other point at most 60
    internal static string? DeanOilLine(RaceTrackService.TrackInfo info)
    {
        if (RaceTrackIsland.ByName(info.Island) != RaceTrackIsland.Desert || info.Path is not { Count: > 3 } path) return null;
        var stretch = DeanOilStretch(path.Where(p => p.Length >= 3).Select(p => ((double)p[0], (double)p[1], (double)p[2])).ToList());
        if (stretch.Count < 2) return null;
        var step = Math.Max(1, (stretch.Count + 59) / 60);
        var points = stretch.Where((_, i) => i % step == 0 || i == stretch.Count - 1).Select(p => $"{p.X:0} {p.Z:0} {p.Y:0}");
        return $"oil_patch={QPages} {PagesDiploma} {DeanOilPatchHalf} {string.Join(' ', points)}\n";
    }

    private static void DeanOil(string gameDirectory, IslandBeatsA b, RaceTrackReport report, List<string> log)
    {
        if (report.LapX.Length < 10 || report.GroundAfter is not { } ground) { log.Add("the Dean's oil left out: no lap"); return; }
        var lap = Enumerable.Range(0, report.LapX.Length).Select(i => (report.LapX[i] * 512, report.LapZ[i] * 512, ground(report.LapX[i], report.LapZ[i]))).ToList();
        var stretch = DeanOilStretch(lap);
        if (stretch.Count < 2) { log.Add("the Dean's oil left out: no stretch of the lap by the School"); return; }
        double ox = DeanOilCubeX * 32768.0, oz = DeanOilCubeZ * 32768.0;
        var spill = new OilSpill(stretch.Select(p => (p.Item1, p.Item2)).ToList(), (x, z) => ground(x / 512, z / 512));
        var pieces = Enumerable.Range(0, DeanOilPieces).ToArray();
        // (on an entity of its own -- CitadelProps.InstallOwn, 2026-11-24)
        var (oilEntity, oilLog) = Citadel.CitadelProps.InstallOwn(gameDirectory, "the Dean's oil", pieces.Select(k =>
            (DeanOilBody + k, $"the Dean's oil over the road, piece {k + 1} of {DeanOilPieces}", (Func<byte[], Body>)(header => spill.Build(header, k)), (short[]?)null)).ToArray());
        log.Add(oilLog);
        foreach (var scene in new[] { SchoolOutside, SchoolOutsideToo })
            if (b.Store.SceneExists(scene))
                foreach (var k in pieces)
                    b.Edit(scene, $"the Dean's oil over the road by the School, piece {k + 1} of {DeanOilPieces}, while Q_PAGES is under {PagesDiploma}", model =>
                    {
                        var mid = spill.Middle(k);
                        var oil = Citadel.CitadelProps.Actor(DeanOilBody + k, (int)(mid.X - ox), (int)mid.Y + DeanOilLift, (int)(mid.Z - oz), 0);
                        if (oilEntity >= 0) oil.Entity = oilEntity;
                        // (walked and driven over -- and, its armour the walk-over one, drawn before every other actor outside, SORT.CPP
                        // SortFloorFirst: by its box alone, the strip's, it came after the car on it and was drawn over it -- the user, 2026-11-18,
                        // "It also draws over the top of the car". In the Z-buffer instead, OBJ_ZBUFFER, it cut through the car's wheels.)
                        oil.Armor = WalkOverArmour;
                        // (seen from the cubes beside the School's as well -- Neighbours: the user, 2026-12-27, "The oil slick by the school of
                        // magic doesn't seem to be visible from it's neighbouring cubes")
                        if (scene == SchoolOutside) WantStandIn(scene, oil, $"{PagesDiploma} > var_game({QPages})", $"the Dean's oil, piece {k + 1} of {DeanOilPieces}");
                        return IslandBeatsA.Add(model, oil, $"void comportement_0()\n{{\n    if ({PagesDiploma} <= var_game({QPages}))\n    {{\n        suicide();\n    }}\n}}\n");
                    });
        log.Add($"the Dean's oil: {stretch.Count} points of the lap by the School, from ({stretch[0].X / 512:0.#}, {stretch[0].Z / 512:0.#}) to ({stretch[^1].X / 512:0.#}, {stretch[^1].Z / 512:0.#})");
    }

    // The spill: the road's line measured along its length (u) and across it (v, -1 to 1), its edges uneven and its ends rounded, every point
    // of it on the ground there
    private sealed class OilSpill
    {
        private readonly List<(double X, double Z)> line;
        private readonly double[] at;
        private readonly Func<double, double, double> ground;
        private double Length => at[^1];

        public OilSpill(List<(double X, double Z)> line, Func<double, double, double> ground)
        {
            this.line = line; this.ground = ground;
            at = new double[line.Count];
            for (var i = 1; i < line.Count; i++) at[i] = at[i - 1] + Math.Sqrt(Sq(line[i].X - line[i - 1].X) + Sq(line[i].Z - line[i - 1].Z));
        }
        private static double Sq(double v) => v * v;

        // The line's place u along it, and the way across the road there, over 600 of its length so that no corner of the line folds the mesh
        private (double X, double Z, double Nx, double Nz) On(double u)
        {
            (double X, double Z) P(double w)
            {
                w = Math.Clamp(w, 0, Length);
                var i = Math.Clamp(Array.BinarySearch(at, w) is var k && k >= 0 ? k : ~k - 1, 0, line.Count - 2);
                var t = at[i + 1] > at[i] ? (w - at[i]) / (at[i + 1] - at[i]) : 0;
                return (line[i].X + (line[i + 1].X - line[i].X) * t, line[i].Z + (line[i + 1].Z - line[i].Z) * t);
            }
            var p = P(u); var a = P(u - 300); var c = P(u + 300);
            double dx = c.X - a.X, dz = c.Z - a.Z, len = Math.Max(1e-6, Math.Sqrt(dx * dx + dz * dz));
            return (p.X, p.Z, -dz / len, dx / len);
        }

        // How far the spill reaches from the line at u, on the side `side` (-1, 1): uneven, drawn in to a round end over the last 1,500
        private double Reach(double u, int side)
        {
            var s = side * 1.3;
            var uneven = 0.95 + 0.09 * Math.Sin(u / 610 + s) + 0.06 * Math.Sin(u / 233 + 2.1 * s + 1) + 0.04 * Math.Sin(u / 97 + s * 3);
            var end = Math.Clamp(Math.Min(u, Length - u) / 1500, 0, 1);
            return DeanOilHalf * uneven * Math.Sqrt(Math.Max(0, 1 - Sq(1 - end)));
        }

        // The sheen at a place of it, 0 to 0.6: a few long streaks winding along the road, broken here and there, none by the edge
        private static double Winding(double u, double v) => (v * 2.6 + 0.55 * Math.Sin(u / 1150) + 0.25 * Math.Sin(u / 430 + 1.7)) * 2.4 + 0.8 * Math.Sin(u / 2300);
        private static double Sheen(double u, double v)
        {
            var streak = Math.Pow(0.5 + 0.5 * Math.Sin(Winding(u, v)), 6);
            var broken = 0.25 + 0.75 * Math.Pow(0.5 + 0.5 * Math.Sin(u / 780 + 3 * v), 1.5);
            return (Purplish(u, v) ? 0.45 : 0.6) * streak * broken * Math.Clamp((1 - Math.Abs(v)) * 4, 0, 1);
        }
        // (whether the streak nearest a place is a purple one: every other of them, the change in the black halfway between two)
        private static bool Purplish(double u, double v) => ((int)Math.Floor((Winding(u, v) + Math.PI / 2) / (2 * Math.PI)) & 1) != 0;

        private (double From, double To) Span(int piece) => (Length * piece / DeanOilPieces, Length * (piece + 1) / DeanOilPieces);

        // The piece's middle, its actor's place (world units, whole ones: the pieces' shared points fall on each other)
        public (double X, double Y, double Z) Middle(int piece)
        {
            var (from, to) = Span(piece);
            var p = On((from + to) / 2);
            return (Math.Round(p.X), Math.Round(ground(p.X, p.Z)), Math.Round(p.Z));
        }

        public Body Build(byte[] header, int piece)
        {
            var m = new CarMesh("the Dean's oil", new[] { -1 });
            var mid = Middle(piece);
            var (from, to) = Span(piece);
            int Point(double x, double z, double sheen)
            {
                m.Light = (float)sheen;
                return m.P(0, new Vector3((float)(Math.Round(x) - mid.X), (float)(Math.Round(ground(x, z)) - mid.Y), (float)(Math.Round(z) - mid.Z)));
            }
            var rows = new int[DeanOilAlong + 1][];
            for (var i = 0; i <= DeanOilAlong; i++)
            {
                var u = from + (to - from) * i / DeanOilAlong;
                var (x, z, nx, nz) = On(u);
                double left = Reach(u, -1), right = Reach(u, 1);
                rows[i] = Enumerable.Range(0, DeanOilAcross + 1).Select(k =>
                {
                    var v = 2.0 * k / DeanOilAcross - 1;
                    var off = v < 0 ? v * left : v * right;
                    return Point(x + nx * off, z + nz * off, Sheen(u, v));
                }).ToArray();
            }
            for (var i = 0; i < DeanOilAlong; i++)
                for (var k = 0; k < DeanOilAcross; k++)
                {
                    int a = rows[i][k], b = rows[i + 1][k], c = rows[i + 1][k + 1], d = rows[i][k + 1];
                    var colour = Purplish(from + (to - from) * (i + 0.5) / DeanOilAlong, 2 * (k + 0.5) / DeanOilAcross - 1) ? OilPurple : OilBlack;
                    if (Apart(m, a, b, c)) m.Up(new[] { a, b, c }, colour);
                    if (Apart(m, a, c, d)) m.Up(new[] { a, c, d }, colour);
                }
            // (two splashes of it by the edge, one a side)
            for (var side = -1; side <= 1; side += 2)
            {
                var chance = new Random(4000 + 10 * piece + side);
                double u = from + (to - from) * (0.2 + 0.6 * chance.NextDouble()), wide = 100 + 80 * chance.NextDouble(), turn = chance.NextDouble();
                var (x, z, nx, nz) = On(u);
                var off = side * (Reach(u, side) + wide + 60 + 140 * chance.NextDouble());
                double cx = x + nx * off, cz = z + nz * off;
                var middle = Point(cx, cz, 0.12);
                var round = Enumerable.Range(0, 9).Select(q =>
                {
                    double way = 2 * Math.PI * (q + turn) / 9, reach = wide * (0.75 + 0.4 * chance.NextDouble());
                    return Point(cx + reach * Math.Cos(way), cz + reach * Math.Sin(way), 0);
                }).ToArray();
                for (var q = 0; q < 9; q++) m.Up(new[] { middle, round[q], round[(q + 1) % 9] }, OilBlack);
            }
            return m.ToBody(header);
        }
        // (the spill's very ends, a point: no triangle of two points the same)
        private static bool Apart(CarMesh m, int a, int b, int c) => Vector3.Cross(m.At(b) - m.At(a), m.At(c) - m.At(a)).LengthSquared() > 1;
    }
}

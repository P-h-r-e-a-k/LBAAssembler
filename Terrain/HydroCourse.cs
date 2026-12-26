using System.IO;
using System.Numerics;
using LBAAssembler.Terrain.Harvest;
using LBAAssembler.Terrain.Palace;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain;

// The hydroglider man's buoy course on the sea off the White Leaf Desert's hire beach (the user, 2026-12-14: "For Twinsen's racing helmet
// let's have a water based time trial using the hydroglider and if Twinsen sets a new fastest time on the time trial the hydroglider owner
// tells him about the cave and that there's the helmet in there"). A loop of gates, each two buoys, from the hire scene's cube (10, 8)
// out over the open sea east of the island: out through the first pair off the beach, round through each gate in turn and in through the
// first pair again. The record to beat is Kash's own; beaten, the man tells where his tomb and helmet are (RaceTrackStory.Hovercraft). The
// engine runs the clock, counts the gates and shows them (RACEMOD.CPP hydro_trial=, hydro_gate=; the run starts in the hire's scene and
// goes on from cube to cube); the buoys stand on the water as the island's own decors, there for anyone to see.
//   - the sea it runs on (2026-12-19, the user: "The hydroglider course still feels too cramped, are we able to make it bigger, even if we
//     need to add in an extra cube to the map and edit the engine to allow this"): the island ended at the hire's cube's east edge, the
//     sea beyond no cube's (a hydroglider was held there), and the course had the strip of water between that edge and the shore. Three
//     cubes of open sea are added east of the island's -- (11, 7), (11, 8), (11, 9) -- each its own scene (Grow, SeaCubes);
//   - the gates' flags (2026-12-26, the user: "Let's also see if we can remodel the posts we're using, perhaps taller flag style gates similar
//     to the ones in this picture but keeping them in red", the picture a ski race's start between two tall leaf-shaped flags): each buoy
//     the red and white float it was with a mast on it 4,200 high, bent over at its top, and a red leaf of a sail down it (Flag); drawn
//     only, no box: a hydroglider that clips one goes on;
//   - the trial is free: the man wants to see Kash's record fall, and a story step never waits on money. The hydroglider stays Twinsen's
//     after a run, as a hire does -- the way to the sea cave once the record is beaten.
internal static class HydroCourse
{
    // TRIAL (a wide game variable, 2026-12-14): 1 asked (the man's script, the hire asked with it), 2 the run on (the engine: Twinsen in the
    // hydroglider, the clock from the start line), 3 over, the record not beaten, 4 Kash's record beaten (the first time), 5 Twinsen's own
    // beaten, 6 told (the man's script; 3 goes back to 1, the next run straight on). The engine puts 2 back to 1 when he gets out of the
    // hydroglider or leaves the hire's scene mid-run (the clock gone), and 1 or 2 to 0 when the hydroglider is given back. BestVar: Twinsen's
    // best time in hundredths of a second (0: none, Kash's record still stands) -- the engine's.
    public const int TrialVar = 362, BestVar = 363;
    // (1 once the man has asked Twinsen to test the course -- the first time he's spoken to; after it, a word and straight out again)
    public const int TestAskedVar = 375;
    public const int Asked = 1, On = 2, Slow = 3, KashBeaten = 4, OwnBeaten = 5, Told = 6;
    // Kash's record round the course, in milliseconds: about a fifth over a steering test pilot's lap, flat out in the hydroglider (the car's
    // handling on the Desert), 44.8 to 45.6 s round the course of 2026-12-26. A clean run beats it with some seconds to spare; a gate missed and
    // come round for again does not. (The courses before it, the same way: 20 s, 19.5 s, 48.5 s)
    public const int KashRecordMs = 54000;
    // The gates in the hire cube's own units (past 32,768 east: the new sea's, (11, 8); below 0 the cube north's, (10, 7) and (11, 7); past
    // 32,768 south the cube south's): each its two buoys and the way it is crossed. The first is the start line, crossed out to sea; the last
    // the same two buoys crossed back in, the finish.
    // Laid out again on 2026-12-26 (the user: "We should rework the hydroglider course, the first couple of gates especially feel too close
    // together" -- the second was 4,800 from the first, a second away, and most of the rest stood on one long oval): nine gates between the
    // start and the finish where there were eleven, 16,000 to 26,000 apart, three to five seconds each, and wider, 6,000 between the buoys out
    // at sea. Out of the bay in a long curve to the south, a swing in and out down the island's east side, round the south end, the same
    // swing back up the far side, round the north end and home; no turn tighter than 9,400 round. 223,000 round its line, which keeps 9,000
    // or more off the shore out at sea and 5,500 inside the island's edges, past which a hydroglider is held.
    public static readonly (int X0, int Z0, int X1, int Z1, double Dx, double Dz)[] Gates =
    {
        Gate(13500, 6300, 0, 3800),            // the start, out in the bay north-east of the hire point
        Gate(32600, 12000, 32, 5500),          // out of the bay, bending south
        Gate(40500, 25000, 90, 6000),          // down the island's east side: out ...
        Gate(33500, 45000, 90, 6000),          // ... and in, nearer the shore
        Gate(46500, 58500, 0, 6000),           // round the south end
        Gate(59500, 45000, -90, 6000),
        Gate(52500, 22000, -90, 6000),         // north up the far side: in ...
        Gate(60000, -3000, -90, 6000),         // ... and out
        Gate(46000, -22500, 180, 6000),        // round the north end
        Gate(32500, -8500, 90, 6000),          // south again, and west into the bay
        Gate(13500, 6300, 180, 3800),          // the finish: the start's two buoys, crossed back in
    };
    // (a gate by its middle, the way it is crossed -- in degrees, 0 east, 90 south -- and the water between its buoys)
    private static (int X0, int Z0, int X1, int Z1, double Dx, double Dz) Gate(int x, int z, double way, double wide)
    {
        double a = way * Math.PI / 180, dx = Math.Round(Math.Cos(a), 3), dz = Math.Round(Math.Sin(a), 3);
        return ((int)Math.Round(x + dz * wide / 2), (int)Math.Round(z - dx * wide / 2), (int)Math.Round(x - dz * wide / 2), (int)Math.Round(z + dx * wide / 2), dx, dz);
    }
    // The open sea the course runs out on: three cubes east of the island's -- of the hire's, (10, 8), and those north and south of it --
    // each its own scene (RaceTrackIsland.NewCubes, IslandScaler.AddCubeScenes: a copy of the hire's scene, none of its people in it, its
    // cube changes to and from its neighbours). Sea, every cell: water (the game's own code 1), not drawn (the sea shows through), flat at
    // 0 -- as the hire cube's own east edge is.
    internal const int HireScene = 70, HireCubeX = 10, HireCubeZ = 8;
    public static readonly (int CubeX, int CubeZ, int Scene, int Template)[] SeaCubes =
        { (11, 7, 411, HireScene), (11, 8, 412, HireScene), (11, 9, 413, HireScene) };
    // (the hire cube's cell of open sea the new cubes' cells are copies of, and its vertex whose light -- and shallow water's depth -- theirs
    // take: on its east edge)
    private const int SeaCellX = 63, SeaCellZ = 32;

    // The island with its new sea (RaceTrackIsland.MoreGround: the game's own island, before anything of the build's). Lines for the log.
    public static IslandFile Grow(IslandFile island, List<string> log)
    {
        if (island.CubeAt(HireCubeX, HireCubeZ) is not { } hire) { log.Add($"the hydroglider course's sea left out: no cube ({HireCubeX}, {HireCubeZ})"); return island; }
        const int V = IslandCube.Vertices;
        uint seaA = hire.Polygons[SeaCellZ * 128 + SeaCellX * 2], seaB = hire.Polygons[SeaCellZ * 128 + SeaCellX * 2 + 1];
        var light = hire.Intensity[SeaCellZ * V + 64];
        var like = hire.Id;
        var made = new List<string>();
        foreach (var (cx, cz, _, _) in SeaCubes)
        {
            if (island.CubeIdAt(cx, cz) != 0) { log.Add($"the hydroglider course's sea: the island has a cube at ({cx}, {cz}) already -- left as it is"); continue; }
            island = IslandFile.WithNewCube(island, cx, cz, like);
            var cube = island.CubeAt(cx, cz)!;
            for (var i = 0; i < cube.Polygons.Length; i += 2) { cube.Polygons[i] = seaA; cube.Polygons[i + 1] = seaB; }
            // (the sea plane drawn in all of its 4 x 4 squares: the hire cube's info, copied, has none in its beach's four, and through those
            // the sky's colour showed, flat light blue -- the user, 2026-12-20: "The new cube we've added in desert island appears to have
            // weird blue sections that don't match the rest of the sea")
            cube.BitField = 0xFFFF;
            Array.Fill(cube.Heights, (short)0);
            Array.Fill(cube.Intensity, light);
            // (its west edge as the island's cube west of it has its east one: their vertices are the same ones)
            if (island.CubeAt(cx - 1, cz) is { } west)
                for (var z = 0; z < V; z++) { cube.Heights[z * V] = west.Heights[z * V + 64]; cube.Intensity[z * V] = west.Intensity[z * V + 64]; }
            made.Add($"({cx}, {cz}) cube {cube.Id}");
        }
        log.Add($"the hydroglider course's open sea: {made.Count} cubes added east of the island ({string.Join(", ", made)}), each cell sea");
        return island;
    }
    // (copies in the cubes this near, so the buoys near the cube's edge are seen from the next cube)
    private const double BuoyReach = 8000;

    // The story file's lines (RACEMOD.CPP): the trial's variables, the record, the island and the hire's scene; then each gate's two buoys in
    // island units and the way it is crossed
    public static string Lines(int islandByte, int scene, int cubeX, int cubeZ) =>
        $"hydro_trial={TrialVar} {BestVar} {KashRecordMs} {islandByte} {scene}\n" +
        string.Concat(Gates.Select(g => FormattableString.Invariant($"hydro_gate={cubeX * IslandFile.CubeSize + g.X0} {cubeZ * IslandFile.CubeSize + g.Z0} ") +
                                         FormattableString.Invariant($"{cubeX * IslandFile.CubeSize + g.X1} {cubeZ * IslandFile.CubeSize + g.Z1} {g.Dx} {g.Dz}\n")));

    // The flags on the water, one on each gate's two buoys (the finish's are the start's), as the island's own decors of the cube each is in:
    // each along its gate's line, so its whole sail is seen from the way it is come at, and all of a gate's trailing the one way, as in a
    // wind from the north-west. A body for each way a gate's line lies -- the sun on it is the Desert's, baked in.
    public static void PlaceBuoys(IslandFile island, int cubeX, int cubeZ, RaceTrackOptions o, RaceTrackReport report)
    {
        if (island.CubeAt(cubeX, cubeZ) is not { } cube || o.NewBodyBase < 0 || o.SceneryObl is not { } obl) { report.Notes.Add("the hydroglider course's flags left out: no cube, no new bodies' base or no island objects"); return; }
        var palette = IslandMapRenderer.LoadPalette(Path.GetDirectoryName(obl) ?? ".", Path.GetFileNameWithoutExtension(obl));
        var sun = BakeOptions.For(cube);
        var shading = new SnowShading(palette, sun.Azimuth, sun.Elevation);
        var bodies = new Dictionary<int, (int Body, Vector3 Lo, Vector3 Hi)>();
        var stood = new HashSet<(int, int)>();
        int placed = 0, full = 0;
        foreach (var g in Gates)
        {
            // (the way the gate's line lies, whichever of its two ways has the wind behind it: whole degrees, as Matrix4x4 turns about y)
            double lx = g.X1 - g.X0, lz = g.Z1 - g.Z0;
            if (lx + lz < 0) { lx = -lx; lz = -lz; }
            var turn = (int)Math.Round(Math.Atan2(-lz, lx) * 180 / Math.PI);
            if (!bodies.TryGetValue(turn, out var flag))
            {
                var mesh = new SnowMesh(shading);
                mesh.Turn(turn * Math.PI / 180);
                Flag(mesh);
                report.NewBodies.Add(mesh.Write("a flag of the hydroglider course"));
                var (lo, hi) = mesh.Bounds();
                bodies[turn] = flag = (o.NewBodyBase + report.NewBodies.Count - 1, lo, hi);
            }
            foreach (var (x, z) in new[] { (g.X0, g.Z0), (g.X1, g.Z1) })
            {
                if (!stood.Add((x, z))) continue;
                double wx = cubeX * (double)IslandFile.CubeSize + x, wz = cubeZ * (double)IslandFile.CubeSize + z;
                var (p, f) = BrickBuilding.AddToCubes(island, flag.Body, 0, wx, 0, wz, wx + flag.Lo.X, wx + flag.Hi.X, (int)Math.Floor(flag.Lo.Y), BrickBuilding.NoBoxTop, wz + flag.Lo.Z, wz + flag.Hi.Z,
                    IslandDecors.MaxPerCubeOwnEngine, BuoyReach);
                placed += p; full += f;
            }
        }
        report.Notes.Add($"the hydroglider course: {Gates.Length - 1} gates, {stood.Count} flags on their buoys (bodies {string.Join(", ", bodies.Values.Select(b => b.Body))}; {placed} decors with their copies{(full > 0 ? $", {full} left out, their cubes full" : "")}) in cube ({cubeX},{cubeZ})");
    }

    // A flag on its buoy, along x: the float, red with a white cap as the buoys were; a dark mast up out of it, straight to 2,600 and bent over
    // towards +x above, 4,200 high; and down the mast a red sail the shape of a long leaf, pointed at both ends, 1,150 across at its widest,
    // a darker sleeve round the mast and a little billow in the rest, a white leaf on it for the island's name.
    private static void Flag(SnowMesh m)
    {
        Rgb red = new(255, 50, 48), sleeve = new(150, 22, 30), white = new(240, 236, 226), mast = new(58, 54, 58);
        m.Cylinder(new Vector3(0, -130, 0), new Vector3(0, 420, 0), 400, 280, 8, red, white);
        m.Cylinder(new Vector3(0, 420, 0), new Vector3(0, 560, 0), 110, 80, 6, white, white, capA: false);
        const double Foot = 540, Bend = 2600, Top = 4200, Lean = 560;
        Vector3 Mast(double y)
        {
            var t = Math.Max(0, (y - Bend) / (Top - Bend));
            return new Vector3((float)(Lean * t * t), (float)y, 0);
        }
        for (var k = 0; k < 6; k++)
        {
            double y0 = k == 0 ? Foot : Bend + (Top - Bend) * (k - 1) / 5, y1 = Bend + (Top - Bend) * k / 5;
            m.Cylinder(Mast(y0), Mast(y1), 42 - 4 * k, 38 - 4 * k, 5, mast, capA: false, capB: k == 5);
        }
        // the sail: `v` up it, 0 its foot to 1 its tip, `u` across it from the mast
        const int Rows = 16, Columns = 4;
        const double SailFoot = 700, Wide = 1150;
        double[] across = { 0, 0.14, 0.42, 0.7, 1 };
        Vector3 At(double v, double u)
        {
            var on = Mast(SailFoot + (Top - SailFoot) * v);
            var wide = Wide * Math.Pow(Math.Sin(Math.PI * Math.Pow(v, 0.85)), 0.75);
            // (it hangs back from the mast's bend: the sail's edge a little lower than the mast beside it)
            return on + new Vector3((float)(wide * u), (float)(-150 * u * v * wide / Wide), (float)(170 * u * wide / Wide * Math.Sin(2 * Math.PI * (1.15 * v + 0.35 * u))));
        }
        for (var i = 0; i < Rows; i++)
            for (var j = 0; j < Columns; j++)
            {
                double v0 = (double)i / Rows, v1 = (double)(i + 1) / Rows;
                if (i is 9 or 10 && j is 1 or 2) continue;      // (the leaf's place, below)
                Vector3 a = At(v0, across[j]), b = At(v0, across[j + 1]), c = At(v1, across[j + 1]), d = At(v1, across[j]);
                var colour = j == 0 ? sleeve : red;
                if (i == 0) m.TwoSided(colour, a, c, d);
                else if (i == Rows - 1) m.TwoSided(colour, a, b, c);
                else m.TwoSided(colour, a, b, c, d);
            }
        // (the white leaf, two of the sail's squares by two: its own shape cut in the cloth, so nothing lies over anything)
        double w0 = 9.0 / Rows, w1 = 10.0 / Rows, w2 = 11.0 / Rows, m0 = across[1], m1 = across[2], m2 = across[3];
        var edge = new[] { At(w0, m0), At(w0, m1), At(w0, m2), At(w1, m2), At(w2, m2), At(w2, m1), At(w2, m0), At(w1, m0) };
        Vector3 low = At(w0 + 0.1 * (w1 - w0), m1), high = At(w2 - 0.1 * (w2 - w1), m1), right = At(w1, m1 + 0.62 * (m2 - m1)), left = At(w1, m1 - 0.62 * (m1 - m0));
        var leaf = new[] { low, right, high, left };
        for (var q = 0; q < 4; q++)
        {
            Vector3 e0 = edge[(2 * q + 1) & 7], corner = edge[(2 * q + 2) & 7], e1 = edge[(2 * q + 3) & 7], i0 = leaf[q], i1 = leaf[(q + 1) & 3];
            m.TwoSided(red, e0, corner, i0); m.TwoSided(red, corner, i1, i0); m.TwoSided(red, corner, e1, i1);
        }
        m.TwoSided(white, low, right, high); m.TwoSided(white, low, high, left);
    }
}

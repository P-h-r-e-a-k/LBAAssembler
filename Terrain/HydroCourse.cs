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
//   - the buoys: the Long Table's regatta buoy (HarvestBodies "buoy", red and white), in the Desert's palette and a little bigger -- no new
//     model; drawn only, no box: a hydroglider that clips one goes on;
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
    // Kash's record round the course, in milliseconds. Measured 2026-12-18 on the big course with a steering test pilot in the hydroglider
    // (the car's handling on the Desert), flat out all the way round: 15.9 s on the tightest line, 16.2 s steering late and loose, 16.0 s
    // off the throttle a little -- the record 19.5 s, a fifth more. A clean run beats it with three seconds or so to spare, as on the small
    // course (16.5 s to its 20); a gate missed and come round for again does not. The course made bigger on 2026-12-19 (the thirteen gates
    // over the sea cubes, Grow): the same pilot round it in 40.25 s, so the record a fifth more again, 48.5 s
    public const int KashRecordMs = 48500;
    // The gates in the hire cube's own units (past 32,768 east: the new sea's, (11, 8); below 0 the cube north's, (10, 7) and (11, 7); past
    // 32,768 south the cube south's): each its two buoys and the way it is crossed (a diagonal one's (1, 1) and the like). The first is the
    // start line, crossed out to sea; the last the same two buoys crossed back in, the finish. One big loop out on the open sea (2026-12-19,
    // laid out by its line: E:\dump\TEMP\dec19\scripts\hydro_gen.py): out of the bay east along the beach, a quarter turn 13,000 round
    // to the south, down the island's east side, round the bottom in a half turn 13,000 round, north up the far side of the new sea -- a
    // straight of 44,000 -- round the top in another, down again and a quarter turn west into the bay, in along its north side. 201,000
    // round its line where the last course was 80,000 (its turns 7,000 round: 2,000 to 3,000 before that); each gate 4,500 between its buoys
    // out at sea, 3,200 to 3,500 in the bay. Its line kept 7,500 or more off the shore out at sea (the bay's its own way in and out) and
    // 5,000 inside the island's edges -- the new sea's east, north and south, past which a hydroglider is held.
    public static readonly (int X0, int Z0, int X1, int Z1, int Dx, int Dz)[] Gates =
    {
        (10200, 6000, 10200, 8600, 1, 0),      // the start, off the beach north-east of the hire point
        (15000, 6600, 15000, 9800, 1, 0),      // east along the beach, out of the bay
        (26601, 13599, 29783, 10417, 1, 1),    // turned south
        (29750, 27600, 34250, 27600, 0, 1),    // down the island's east side
        (37399, 41601, 34217, 44783, 1, 1),    // round the bottom
        (52601, 41601, 55783, 44783, 1, -1),
        (55750, 19317, 60250, 19317, 0, -1),   // north up the far side
        (55750, 4633, 60250, 4633, 0, -1),
        (52601, -17651, 55783, -20833, -1, -1), // round the top
        (37399, -17651, 34217, -20833, -1, 1),
        (26601, -2449, 29783, 733, -1, 1),     // turned west, into the bay
        (19000, 1200, 19000, 4700, -1, 0),     // in along its north side
        (10200, 6000, 10200, 8600, -1, 0),     // the finish: the start's two buoys, crossed back in
    };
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
    // (the buoy a little bigger than the regatta's, to be seen across the bay: 830 across, its top 610 over the water)
    private const float BuoyScale = 1.6f;
    // (copies in the cubes this near, so the buoys near the cube's edge are seen from the next cube)
    private const double BuoyReach = 8000;

    // The story file's lines (RACEMOD.CPP): the trial's variables, the record, the island and the hire's scene; then each gate's two buoys in
    // island units and the way it is crossed
    public static string Lines(int islandByte, int scene, int cubeX, int cubeZ) =>
        $"hydro_trial={TrialVar} {BestVar} {KashRecordMs} {islandByte} {scene}\n" +
        string.Concat(Gates.Select(g => $"hydro_gate={cubeX * IslandFile.CubeSize + g.X0} {cubeZ * IslandFile.CubeSize + g.Z0} " +
                                         $"{cubeX * IslandFile.CubeSize + g.X1} {cubeZ * IslandFile.CubeSize + g.Z1} {g.Dx} {g.Dz}\n"));

    // The buoys on the water: each gate's two (the finish's are the start's), as the island's own decors of the cube each is in
    public static void PlaceBuoys(IslandFile island, int cubeX, int cubeZ, RaceTrackOptions o, RaceTrackReport report)
    {
        if (island.CubeAt(cubeX, cubeZ) is not { } cube || o.NewBodyBase < 0 || o.SceneryObl is not { } obl) { report.Notes.Add("the hydroglider course's buoys left out: no cube, no new bodies' base or no island objects"); return; }
        var palette = IslandMapRenderer.LoadPalette(Path.GetDirectoryName(obl) ?? ".", Path.GetFileNameWithoutExtension(obl));
        var sun = BakeOptions.For(cube);
        var mesh = HarvestBodies.Make("buoy", new SnowShading(palette, sun.Azimuth, sun.Elevation));
        if (mesh is null) { report.Notes.Add("the hydroglider course's buoys left out: no buoy"); return; }
        for (var k = 0; k < mesh.Points.Count; k++) mesh.Points[k] *= BuoyScale;
        report.NewBodies.Add(mesh.Write("a buoy of the hydroglider course"));
        var body = o.NewBodyBase + report.NewBodies.Count - 1;
        var (lo, hi) = mesh.Bounds();
        int placed = 0, full = 0;
        foreach (var (x, z) in Gates.SelectMany(g => new[] { (g.X0, g.Z0), (g.X1, g.Z1) }).Distinct())
        {
            double wx = cubeX * (double)IslandFile.CubeSize + x, wz = cubeZ * (double)IslandFile.CubeSize + z;
            var (p, f) = BrickBuilding.AddToCubes(island, body, 0, wx, 0, wz, wx + lo.X, wx + hi.X, (int)Math.Floor(lo.Y), BrickBuilding.NoBoxTop, wz + lo.Z, wz + hi.Z,
                IslandDecors.MaxPerCubeOwnEngine, BuoyReach);
            placed += p; full += f;
        }
        report.Notes.Add($"the hydroglider course: {Gates.Length - 1} gates, {Gates.SelectMany(g => new[] { (g.X0, g.Z0), (g.X1, g.Z1) }).Distinct().Count()} buoys (body {body}, {placed} decors with their copies{(full > 0 ? $", {full} left out, their cubes full" : "")}) in cube ({cubeX},{cubeZ})");
    }
}

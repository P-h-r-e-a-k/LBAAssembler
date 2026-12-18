using System.IO;
using System.Numerics;
using LBAAssembler.Terrain.Harvest;
using LBAAssembler.Terrain.Palace;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain;

// The hydroglider man's buoy course on the sea off the White Leaf Desert's hire beach (the user, 2026-12-14: "For Twinsen's racing helmet
// let's have a water based time trial using the hydroglider and if Twinsen sets a new fastest time on the time trial the hydroglider owner
// tells him about the cave and that there's the helmet in there"). A loop of gates, each two buoys, in the hire scene's cube (10, 8):
// out through the first pair off the beach, round the bay through each gate in turn -- north-east along the shore, down the island's
// east side, back up and west -- and in through the first pair again. The record to beat is Kash's own; beaten, the man tells where his
// tomb and helmet are (RaceTrackStory.Hovercraft). The engine runs the clock, counts the gates and shows them (RACEMOD.CPP hydro_trial=,
// hydro_gate=); the buoys stand on the water as the island's own decors, there for anyone to see.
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
    // off the throttle a little. A clean run beats it with three seconds or so to spare, as on the small course (16.5 s to its 20); a gate
    // missed and come round for again does not.
    public const int KashRecordMs = 19500;
    // The gates in the cube's own units: each its two buoys and the way it is crossed. The first is the start line, crossed out to sea; the
    // last the same two buoys crossed back in, the finish. One big loop round the bay (2026-12-18, the user: "We need to change the
    // hydroglider course, it's too small meaning the user has to drive slowly to make the tight corners"): east along the beach, a wide
    // sweep south into the sea off the island's east side, down its west half, round the bottom -- the whole width of the water, 9,600 --
    // up its east half, a wide sweep west along the north of the bay and back in. Its turns 7,000 round, or more, where the old course's
    // were 2,000 to 3,000; each gate 3,200 to 3,400 between its buoys (2,200 to 2,400 before). Kept 1,500 or more off the shore -- the
    // sweep south rounds the land's corner at (19,968, 12,288) about 2,900 clear on its line -- and 2,500 inside the island's east edge
    // (the sea beyond is no cube's: the hydroglider is held there), 2,000 inside the cube's north edge and 2,500 inside its south one (the
    // run is the hire scene's: out of it, the clock is gone).
    public static readonly (int X0, int Z0, int X1, int Z1, int Dx, int Dz)[] Gates =
    {
        (10200, 6000, 10200, 8600, 1, 0),      // the start, off the beach north-east of the hire point
        (15000, 6600, 15000, 9800, 1, 0),      // east along the beach
        (21800, 14500, 25200, 14500, 0, 1),    // swept round to the south, off the island's east side
        (20600, 22000, 23800, 22000, 0, 1),
        (25400, 26800, 25400, 30200, 1, 0),    // round the bottom
        (27000, 21000, 30200, 21000, 0, -1),   // back north up the east half
        (27000, 11000, 30200, 11000, 0, -1),
        (22000, 2000, 22000, 5400, -1, 0),     // swept round to the west along the north of the bay
        (17000, 2000, 17000, 5400, -1, 0),
        (10200, 6000, 10200, 8600, -1, 0),     // the finish: the start's two buoys, crossed back in
    };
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

    // The buoys on the water: each gate's two (the finish's are the start's), as the island's own decors of the hire's cube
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

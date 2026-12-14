using System.IO;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The game's sewer lift by the storm track's start line (scene 42, the Tavern's square: its grate over a hollow of the ground between four
// thin walls, RaceTrackBuilder.GameShaft), raised with the ground round it in the town circuit's file (CITABAU.ILE). The town circuit's
// road runs there on a bank some 1,600 up, and the build raised the ground between it and the coast to meet it -- all but the lift's own
// ground, kept at the game's 250 round its door (the way down into the sewers, scene 17): the grate lay at the bottom of a pit eight
// cells by ten, its walls sheer rock up to the grass round it. The user, 2026-12-14, a picture of it: "This sewer grate by the track on
// Citabau.ile let's lift it up to the level of the nieghbouring ground".
// So (Raise, the build): the pit's ground filled from the ground round it -- each point of it the mean of its neighbours', the ground
// round it kept, a smooth surface from the road's bank down to the coast -- the lift's own sixteen points set as the game has them, its
// rim level and the four under the grate's opening 250 under it, and its five decors (walls and grate) as far up as the rim went. And
// (Keys, the race file) the scene's lift with them while this file is shown: the plate that carries Twinsen down (actor_at=), the point
// the scene stands him on when he comes in on it (actor_at= p25), and the scene's two zones at the lift -- the place to press Action, and
// the way down under the plate -- as far up (zone_dy=, RACEMOD.CPP). The storm's file keeps the lift where the game has it, the ground
// there as flat as ever.
internal static class RaceTrackSewerLift
{
    public const int Scene = 42;
    // (the scene's plate: entity 104 at the shaft's middle, at the grate's top -- the point its scene stands Twinsen on is that place too)
    public const int PlateEntity = 104, PlatePoint = 25;
    // (how far round the shaft's middle, in cells, the pit is looked for; the game's own ground's height band in it -- the town's 250 and
    // the stone steps and kerbs on it, to 750; the coast under it is the pit's edge, kept)
    private const int Reach = 8, LowFrom = 150, LowTo = 850;
    // (the ground round it at least this far over the game's 250 on the whole: a pit, not the storm's flat square)
    private const int PitDepth = 400;
    // (the hollow under the grate, as the game's: its four points this far under the rim)
    private const int Hollow = 250;
    // (the scene's zones at the lift: those lying within this far of its middle, x and z)
    private const int ZoneReach = 560 + 512;

    // The build's step, on the town circuit's file after its lift shafts: the rise, 0 when there was no pit
    public static int Raise(IslandFile island, RaceTrackReport report)
    {
        var (sx, sz, rim) = RaceTrackBuilder.GameShaft;
        var pieces = Pieces(island);
        if (pieces.Count < 5) { report.Notes.Add($"the sewer lift by the start line left as it is: its shaft has {pieces.Count} decors, not its walls and grate"); return 0; }
        int gx0 = (int)Math.Floor(sx) - 1, gz0 = (int)Math.Floor(sz) - 1;
        // the pit: the game's ground joined to the shaft's
        var pit = new HashSet<(int X, int Z)>();
        var todo = new Queue<(int X, int Z)>();
        for (var gz = gz0; gz <= gz0 + 3; gz++)
            for (var gx = gx0; gx <= gx0 + 3; gx++)
                if (island.HasVertex(gx, gz) && pit.Add((gx, gz))) todo.Enqueue((gx, gz));
        while (todo.Count > 0)
        {
            var (x, z) = todo.Dequeue();
            foreach (var (nx, nz) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
            {
                if (Math.Abs(nx - sx) > Reach || Math.Abs(nz - sz) > Reach || pit.Contains((nx, nz))) continue;
                if (island.HeightAt(nx, nz) is not { } h || h < LowFrom || h > LowTo) continue;
                pit.Add((nx, nz));
                todo.Enqueue((nx, nz));
            }
        }
        var edge = pit.SelectMany(p => new[] { (p.X + 1, p.Z), (p.X - 1, p.Z), (p.X, p.Z + 1), (p.X, p.Z - 1) })
                      .Where(p => !pit.Contains(p) && island.HasVertex(p.Item1, p.Item2)).Distinct().ToList();
        var round = edge.Count == 0 ? 0 : edge.Average(p => (double)island.HeightAt(p.Item1, p.Item2)!.Value);
        if (round < rim + PitDepth) { report.Notes.Add($"the sewer lift by the start line left as it is: the ground round it averages {round:0}, no pit"); return 0; }
        // filled: each point the mean of its four neighbours', over and over, the ground round it as it is
        var h0 = pit.ToDictionary(p => p, p => (double)island.HeightAt(p.X, p.Z)!.Value);
        double At((int X, int Z) p) => h0.TryGetValue(p, out var v) ? v : island.HeightAt(p.X, p.Z) ?? 0;
        for (var pass = 0; pass < 4000; pass++)
        {
            var most = 0.0;
            foreach (var p in pit)
            {
                var n = new[] { (p.X + 1, p.Z), (p.X - 1, p.Z), (p.X, p.Z + 1), (p.X, p.Z - 1) }.Where(q => island.HasVertex(q.Item1, q.Item2)).ToList();
                var v = n.Average(q => At(q));
                most = Math.Max(most, Math.Abs(v - h0[p]));
                h0[p] = v;
            }
            if (most < 0.5) break;
        }
        // the lift's own: the rim level at the mean of its twelve points as filled, the four under the grate the game's hollow under it
        var ring = new List<double>();
        for (var gz = gz0; gz <= gz0 + 3; gz++)
            for (var gx = gx0; gx <= gx0 + 3; gx++)
                if (!Inner(gx, gz) && h0.TryGetValue((gx, gz), out var v)) ring.Add(v);
        var top = (int)Math.Round(ring.Average() / 25) * 25;
        var dy = top - rim;
        foreach (var p in pit) island.SetHeight(p.X, p.Z, (int)Math.Round(h0[p]));
        for (var gz = gz0; gz <= gz0 + 3; gz++)
            for (var gx = gx0; gx <= gx0 + 3; gx++)
                island.SetHeight(gx, gz, Inner(gx, gz) ? top - Hollow : top);
        // its light, the ground's new slopes'
        var field = new IslandHeightField(island);
        var bake = BakeOptions.For(island.Cubes.Values.First());
        foreach (var p in pit)
            if (island.LightAt(p.X, p.Z) is not null)
                island.SetLight(p.X, p.Z, (int)Math.Round(IslandBake.Compute(field, new List<(double, double, double, double, double, double)>(), p.X, p.Z, bake)));
        // its walls and grate as far up
        foreach (var d in pieces) d.MoveTo(d.X, d.Y + dy, d.Z);
        report.Notes.Add($"the sewer lift by the start line raised out of the pit the build left it in: {pit.Count} points of the game's ground there filled from the " +
                         $"ground round them (averaging {round:0}), the lift's rim at {top} ({dy:+0;-0} on the game's), its {pieces.Count} decors with it");
        return dy;

        bool Inner(int gx, int gz) => gx > gx0 && gx < gx0 + 3 && gz > gz0 && gz < gz0 + 3;
    }

    // The game's shaft's decors in an island's file: every one whose box lies within its 3 x 3 cells round its middle (as LiftShafts finds
    // them), at whatever height
    private static List<IslandDecor> Pieces(IslandFile island)
    {
        var (sx, sz, _) = RaceTrackBuilder.GameShaft;
        return IslandOps.CubeCells(island).SelectMany(c => c.Cube.Decors.Select(d => (c.X, c.Z, D: d))).Where(t =>
        {
            double x0 = (t.X * 32768.0 + t.D.XMin) / 512, x1 = (t.X * 32768.0 + t.D.XMax) / 512, z0 = (t.Z * 32768.0 + t.D.ZMin) / 512, z1 = (t.Z * 32768.0 + t.D.ZMax) / 512;
            return x0 >= sx - 1.6 && x1 <= sx + 1.6 && z0 >= sz - 1.6 && z1 <= sz + 1.6 && t.D.YMax - t.D.YMin < 1000;
        }).Select(t => t.D).ToList();
    }

    // The race file's lines for the raised lift (RACEMOD.CPP actor_at=, zone_dy=) in a built folder: its rise read from the file's grate
    // (the game's at 294), the plate the scene's actor of entity 104 at the shaft's middle. Null when the folder's file has the lift where
    // the game has it.
    internal static string? Keys(string gameDirectory)
    {
        var island = RaceTrackIsland.Citadel;
        // (the town circuit's file: the twin of the storm's)
        var ileFile = island.TwinIleFile ?? island.IleFile;
        var ilePath = Path.Combine(gameDirectory, ileFile);
        if (!File.Exists(ilePath)) return null;
        try
        {
            var (sx, sz, rim) = RaceTrackBuilder.GameShaft;
            var file = IslandFile.Load(ilePath);
            var grate = Pieces(file).Where(d => d.YMax - d.YMin < 300).OrderBy(d => d.YMin).FirstOrDefault();
            if (grate is null) return null;
            var dy = grate.YMax - (rim + RaceTrackBuilder.GrateTop);
            if (dy <= 0) return null;
            var model = new SceneStore(SceneGame.Lba2, gameDirectory).Load(Scene);
            int x = RaceTrackScenes.CubeLocal(sx, model.CubeX), z = RaceTrackScenes.CubeLocal(sz, model.CubeY);
            var plate = Enumerable.Range(1, model.Actors.Count - 1).FirstOrDefault(i => model.Actors[i].Entity == PlateEntity
                && Math.Abs(model.Actors[i].X - x) <= 256 && Math.Abs(model.Actors[i].Z - z) <= 256);
            if (plate <= 0) return null;
            var a = model.Actors[plate];
            var name = Path.GetFileNameWithoutExtension(ileFile).ToLowerInvariant();
            var lines = $"actor_at={name} {Scene} {plate} {a.X} {a.Y + dy} {a.Z}\n";
            if (PlatePoint < model.TrackPoints.Count)
            {
                var p = model.TrackPoints[PlatePoint];
                lines += $"actor_at={name} {Scene} p{PlatePoint} {p.X} {p.Y + dy} {p.Z}\n";
            }
            return lines + $"zone_dy={name} {Scene} {x - ZoneReach} {z - ZoneReach} {x + ZoneReach} {z + ZoneReach} {dy}\n";
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { return null; }
    }
}

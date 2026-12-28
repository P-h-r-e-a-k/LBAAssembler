using System.IO;
using System.Numerics;

namespace LBAAssembler.Terrain.Citadel;

// Where the Esmers landed on Citadel (the user, 2026-12-28: "When Zoe wakes Twinsen up the second time she mentioned "A big ship, right by the
// harbour road" but I think we've removed it, we need to log this and look to see if we can add it back"). The game's own fine-weather
// island has it: a saucer on its legs, its ramp down, CITABAU.OBL's body 101, a decor in cube (8, 9) at the foot of the town's east road,
// shown until the game's later chapters move it (its record's game variable 83). The town circuit's hairpin was laid over the spot, and
// the build cleared it with everything else on the road; the Esmer and the islanders who talk of the landing stood by an empty verge.
//
// It stands now in the crook of the circuit north of there (cube (8, 8), scene 48), the place the user found for it: "I think if we flatten
// this area of terrain out so it's more level with the track this could be a candidate location to add the spaceship back in, either way we
// should level out the dipped terrain". The lap goes round three sides of that ground on banks of 2,000 to 2,900, and it lay in the middle
// at the game's 250, a hollow a car dropped into. So (Level) the ground between the road's verges and the coast is filled: flat under the ship
// and round it at Ground, a smooth surface from there up or down to the verges, and a cliff to the sea in the last two cells, which
// RaceTrackCliffs draws as rock. In the fine weather's file only: the storm's has the game's own ground there, no road by it.
//
// The ship is the game's, Scale times its size -- a big one, as Zoe says, beside a car -- with a box in three parts, its hull being round (a
// decor has one box: the second and third are those of two small bodies hidden inside it).
internal static class CitadelLanding
{
    // the scene there (cube (8, 8)), and the ship's middle (island cells) and the ground's height round it
    public const int Scene = 48;
    private const int CubeX = 8, CubeZ = 8;
    private const double ShipX = 561, ShipZ = 554.5, Flat = 7.5;
    private const int Ground = 2150;
    // the ship: the game's body, its turn (its ramp to the south-west, where the road comes from), its size on the game's, its hull's radius
    private const int ShipBody = 101, ShipTurn = 2048;
    private const double Scale = 1.4, Hull = 1800 * Scale;
    // the ground filled: these points, off the road's verge by OffVerge cells, the last CliffWide cells before the sea the cliff
    private const int X0 = 545, Z0 = 535, X1 = 573, Z1 = 569, Sea = 60;
    private const double OffVerge = 0.75, CliffWide = 1.9;
    // the park's hillock was here, rock on its two steep sides: rows of cells that are lawn now, each with the row of the grass it is given
    private static readonly (int Row, int From)[] Lawn = { (546, 550), (547, 551), (548, 552), (555, 551), (556, 552), (557, 553) };
    // (its columns, and those the grass is grass all along)
    private const int LawnX0 = 547, LawnX1 = 559, GrassX0 = 552, GrassX1 = 559;
    // the park's lamp post, the game's, where the ship stands now: to the ground north of it
    private const int LampBody = 34;
    private const double LampX = 554.5, LampZ = 547.8;

    // Where the Esmer stands, by the foot of the ship's ramp, and the three islanders who came to look (island cells; each faces the ship or him)
    public static readonly (double X, double Z) Esmer = (556.6, 559.0);
    public static readonly (double X, double Z)[] Onlookers = { (552.8, 558.6), (557.8, 562.2), (561.2, 562.3) };
    public static readonly (double X, double Z) Ship = (ShipX, ShipZ);

    public static void Place(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (island.CubeAt(CubeX, CubeZ) is not { HasPolygons: true } cube || o.NewBodyBase < 0 || o.SceneryObl is not { } obl)
        { report.Notes.Add("the Esmers' ship left out: no cube, no object file or no new bodies' base"); return; }
        Level(island, report);
        // (its bytes as they are but for its points: the game's own light on it stays)
        try { report.NewBodies.Add(RaceTrackDriveThrough.Scaled(HqrArchive.Open(obl).Read(ShipBody), Scale)); }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or IndexOutOfRangeException)
        { report.Notes.Add($"the Esmers' ship left out: {e.Message}"); return; }
        var ship = o.NewBodyBase + report.NewBodies.Count - 1;
        // (a speck in the hull's middle: what carries the round hull's other two boxes)
        var speck = new CarMesh("the ship's box", new[] { -1 });
        HotelKit.HardBox(speck, new Vector3(0, 0, 0), new Vector3(8, 8, 8), new Finish(3 * 16 + 2, 0));
        var dot = speck.ToBody(new byte[96]); dot.Static = true;
        report.NewBodies.Add(dot.Write());
        var box = o.NewBodyBase + report.NewBodies.Count - 1;
        int x = (int)Math.Round((ShipX - CubeX * IslandCube.Cells) * 512), z = (int)Math.Round((ShipZ - CubeZ * IslandCube.Cells) * 512);
        void Put(int what, int y, int turn, double wide, double deep)
        {
            var d = IslandDecors.Blank(what, x, y, z, turn);
            d.XMin = (int)(x - wide); d.XMax = (int)(x + wide); d.ZMin = (int)(z - deep); d.ZMax = (int)(z + deep);
            d.YMin = Ground - 20; d.YMax = Ground + (int)(2218 * Scale);
            cube.Decors.Add(d);
        }
        Put(ship, Ground, ShipTurn, Hull * 0.72, Hull * 0.72);
        Put(box, Ground + (int)(1300 * Scale), 0, Hull, Hull * 0.42);
        Put(box, Ground + (int)(1300 * Scale), 0, Hull * 0.42, Hull);
        // the lamp post out of its way
        var lamps = 0;
        foreach (var d in cube.Decors.Where(d => (d.Body & 0xFFFF) == LampBody && Math.Abs(d.X - x) < 5000 && Math.Abs(d.Z - z) < 5000).ToList())
        {
            var at = IslandOps.Altitude(island, LampX * 512, LampZ * 512) ?? Ground;
            d.MoveTo((int)Math.Round((LampX - CubeX * IslandCube.Cells) * 512), (int)Math.Round(at), (int)Math.Round((LampZ - CubeZ * IslandCube.Cells) * 512));
            lamps++;
        }
        report.Notes.Add($"the Esmers' ship (the game's body {ShipBody}, {Scale:0.##} times its size) landed at cell ({ShipX}, {ShipZ}), {Ground} high; " +
                         $"{lamps} lamp post moved out of its way");
    }

    // The hollow filled (above)
    private static void Level(IslandFile island, RaceTrackReport report)
    {
        // the sea round it, and each land point's distance from it; the points off the road's verge
        var sea = new List<(int X, int Z)>();
        for (var z = Z0 - 3; z <= Z1 + 3; z++)
            for (var x = X0; x <= X1 + 4; x++)
                if (island.HeightAt(x, z) is { } h && h <= Sea) sea.Add((x, z));
        double ToSea((int X, int Z) p) => sea.Count == 0 ? 99 : Math.Sqrt(sea.Min(s => (double)(s.X - p.X) * (s.X - p.X) + (s.Z - p.Z) * (s.Z - p.Z)));
        var plain = new Dictionary<(int X, int Z), double>();
        var coast = new List<((int X, int Z) P, double From)>();
        for (var z = Z0; z <= Z1; z++)
            for (var x = X0; x <= X1; x++)
            {
                if (island.HeightAt(x, z) is not { } h || h <= Sea || RaceTrackStory.OffRoads(report, x, z) < OffVerge) continue;
                var from = ToSea((x, z));
                if (from < CliffWide) coast.Add(((x, z), from)); else plain[(x, z)] = h;
            }
        // (only what is joined to the ground round the ship: not the outside of the road's bends)
        var joined = new HashSet<(int X, int Z)> { ((int)ShipX, (int)ShipZ) };
        var todo = new Queue<(int X, int Z)>(joined);
        while (todo.Count > 0)
        {
            var p = todo.Dequeue();
            foreach (var n in Round(p)) if (plain.ContainsKey(n) && joined.Add(n)) todo.Enqueue(n);
        }
        foreach (var p in plain.Keys.Where(p => !joined.Contains(p)).ToList()) plain.Remove(p);
        coast.RemoveAll(c => !Round(c.P).Concat(Round(c.P).SelectMany(Round)).Any(joined.Contains));
        // each point the mean of its neighbours', the road's verge as it is and the flat round the ship: the sea's side is left out of it, so
        // the ground runs level to the cliff's edge
        bool Fixed((int X, int Z) p) => (p.X - ShipX) * (p.X - ShipX) + (p.Z - ShipZ) * (p.Z - ShipZ) <= Flat * Flat;
        var shore = coast.Select(c => c.P).ToHashSet(); shore.UnionWith(sea);
        foreach (var p in plain.Keys.ToList()) plain[p] = Ground;
        for (var pass = 0; pass < 4000; pass++)
        {
            var most = 0.0;
            foreach (var p in joined)
            {
                if (Fixed(p)) continue;
                double sum = 0; var n = 0;
                foreach (var q in Round(p))
                    if (plain.TryGetValue(q, out var v)) { sum += v; n++; }
                    else if (!shore.Contains(q) && island.HeightAt(q.X, q.Z) is { } h) { sum += h; n++; }
                if (n == 0) continue;
                most = Math.Max(most, Math.Abs(sum / n - plain[p]));
                plain[p] = sum / n;
            }
            if (most < 0.5) break;
        }
        foreach (var (p, h) in plain) island.SetHeight(p.X, p.Z, (int)Math.Round(h));
        // the cliff: down from the ground behind it, by how near the sea is
        foreach (var (p, from) in coast.OrderByDescending(c => c.From))
        {
            var near = plain.OrderBy(q => (q.Key.X - p.X) * (q.Key.X - p.X) + (q.Key.Z - p.Z) * (q.Key.Z - p.Z)).First().Value;
            island.SetHeight(p.X, p.Z, Math.Max(island.HeightAt(p.X, p.Z) ?? 0, (int)Math.Round(near * Math.Min(0.9, 0.35 + 0.25 * from))));
        }
        // its light, the ship's shadow in it; and its cells: open where they are level now, a steep one a wall to the cars, as every bank by the road
        var changed = plain.Keys.Concat(coast.Select(c => c.P)).ToHashSet();
        var field = new IslandHeightField(island);
        var bake = BakeOptions.For(island.Cubes.Values.First());
        foreach (var p in changed.SelectMany(p => Round(p).Append(p)).Distinct())
        {
            if (island.LightAt(p.X, p.Z) is null || RaceTrackStory.OffRoads(report, p.X, p.Z) < 0) continue;
            var light = IslandBake.Compute(field, new List<(double, double, double, double, double, double)>(), p.X, p.Z, bake);
            var r = Math.Sqrt((p.X - ShipX) * (p.X - ShipX) + (p.Z - ShipZ) * (p.Z - ShipZ)) * 512 / Hull;
            if (r < 1.15) light = Math.Max(2, light - 6 * Math.Clamp((1.15 - r) / 0.4, 0, 1));
            island.SetLight(p.X, p.Z, (int)Math.Round(light));
        }
        int walled = 0, opened = 0;
        foreach (var (gx, gz) in changed)
        {
            if (!changed.Contains((gx + 1, gz)) && !sea.Contains((gx + 1, gz)) || !changed.Contains((gx, gz + 1)) && !sea.Contains((gx, gz + 1))) continue;
            if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
            var h = new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Select(c => (double)(island.HeightAt(gx + c.Item1, gz + c.Item2) ?? 0)).ToArray();
            var steep = Math.Max(Math.Max(Math.Abs(h[1] - h[0]), Math.Abs(h[3] - h[2])), Math.Max(Math.Abs(h[2] - h[0]), Math.Abs(h[3] - h[1]))) >= 512;
            for (var half = 0; half < 2; half++)
            {
                var cell = new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, half));
                if (steep && !cell.Col) { cube.SetPolygon(gx % IslandCube.Cells, gz % IslandCube.Cells, half, cell.With(col: true, codeJeu: RaceTrackBuilder.CarWall).Raw); walled++; }
                else if (!steep && cell.Col) { cube.SetPolygon(gx % IslandCube.Cells, gz % IslandCube.Cells, half, cell.With(col: false, codeJeu: cell.CodeJeu == RaceTrackBuilder.CarWall ? 0 : cell.CodeJeu).Raw); opened++; }
            }
        }
        var grass = 0;
        foreach (var (row, from) in Lawn)
            for (var gx = LawnX0; gx <= LawnX1; gx++)
            {
                if (RaceTrackStory.OffRoads(report, gx + 0.5, row + 0.5) < 0) continue;
                if (island.CubeAt(gx / IslandCube.Cells, row / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                for (var half = 0; half < 2; half++)
                {
                    if (IslandGround.Pick(island, Math.Clamp(gx, GrassX0, GrassX1), from, half) is not { } sample) continue;
                    var cell = new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, row % IslandCube.Cells, half)).With(bank: sample.Polygon.Bank, texFlag: sample.Polygon.TexFlag,
                        polyFlag: sample.Polygon.PolyFlag, sampleStep: sample.Polygon.SampleStep, diagonal: sample.Polygon.Diagonal);
                    if (sample.Texture is not null)
                        cell = island.WithGroundTexture(cell, island.GroundTextureOf(sample.Polygon).Page, IslandGround.TextureIndexFor(cube, sample.Texture));
                    cube.SetPolygon(gx % IslandCube.Cells, row % IslandCube.Cells, half, cell.Raw);
                    grass++;
                }
            }
        report.Notes.Add($"the hollow in the road's crook round cell ({ShipX}, {ShipZ}) filled level with the road: {plain.Count} points at {plain.Values.Min():0} to {plain.Values.Max():0} ({Ground} round the ship), " +
                         $"{coast.Count} down the cliff to the sea; {walled} triangles walled for the cars, {opened} opened, {grass} of the old hillock's rock made grass");

        static IEnumerable<(int X, int Z)> Round((int X, int Z) p) => new[] { (p.X + 1, p.Z), (p.X - 1, p.Z), (p.X, p.Z + 1), (p.X, p.Z - 1) };
    }
}

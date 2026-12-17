namespace LBAAssembler.Terrain.Beacon;

// Beacon Head's cube made in MOSQUIBE.ILE (BeaconDesign): a cube added at (7, 7) of the island's map, its heights from the plan, its cells
// painted with the island's own ground as its other cubes use it -- found by where it lies on them (ScriptRoundTrip `beacon tiles`): the
// sea; the yellow sand of its beaches; the grass of its slopes; the light rock of its heights; the rock of its banks and the cliff rock of its
// sheer faces (each a 128-pixel picture of the atlas, laid four cells by four so it runs on unbroken) -- and its light baked from the
// mountain's sun, with the ground's shadows. Its sheer faces block, as the game's cliffs do.
internal static class BeaconTerrain
{
    // cells of the island's own ground to take each kind's bank and flags from (island cells, the game's MOSQUIBE.ILE)
    private static readonly (int Gx, int Gz) SeaCell = (512, 448), SandCell = (568, 515), GrassCell = (546, 514), TopCell = (478, 534),
        BankCell = (479, 524), CliffCell = (472, 515);
    private enum Kind { Sea, Sand, Grass, Top, Bank, Cliff }
    // steeper than this, a cliff (and a wall to walking); than BankSlope, a rocky bank
    private const double CliffSlope = 48, BankSlope = 33, WallSlope = 50;
    // the beach: a cell no higher than this anywhere, touching the sand's level; the heights from TopFrom
    private const int BeachTop = 560, TopFrom = 2600;

    // The island with Beacon Head: its cube added and shaped (`island` the game's own, before anything of the build's). Lines for the log.
    public static IslandFile Grow(IslandFile island, List<string> log)
    {
        if (island.CubeIdAt(BeaconDesign.CubeX, BeaconDesign.CubeZ) != 0) { log.Add($"Beacon Head: the island has a cube at ({BeaconDesign.CubeX}, {BeaconDesign.CubeZ}) already -- left as it is"); return island; }
        var samples = new Dictionary<Kind, IslandGround.Sample?>
        {
            [Kind.Sea] = IslandGround.Pick(island, SeaCell.Gx, SeaCell.Gz, 0), [Kind.Sand] = IslandGround.Pick(island, SandCell.Gx, SandCell.Gz, 0),
            [Kind.Grass] = IslandGround.Pick(island, GrassCell.Gx, GrassCell.Gz, 0), [Kind.Top] = IslandGround.Pick(island, TopCell.Gx, TopCell.Gz, 0),
            [Kind.Bank] = IslandGround.Pick(island, BankCell.Gx, BankCell.Gz, 0), [Kind.Cliff] = IslandGround.Pick(island, CliffCell.Gx, CliffCell.Gz, 0),
        };
        island = IslandFile.WithNewCube(island, BeaconDesign.CubeX, BeaconDesign.CubeZ, BeaconDesign.LikeCube);
        var cube = island.CubeAt(BeaconDesign.CubeX, BeaconDesign.CubeZ)!;
        // (none of the mountain's walls, its cells' blocking bits, kept)
        for (var i = 0; i < cube.Polygons.Length; i++) cube.Polygons[i] = new IslandPolygon(cube.Polygons[i]).With(col: false).Raw;
        const int V = IslandCube.Vertices;
        var heights = BeaconDesign.Heights();
        for (var z = 0; z < V; z++)
            for (var x = 0; x < V; x++)
                cube.Heights[z * V + x] = (short)heights[x, z];
        // (its edges as its neighbours have theirs: the plateau's west, the mountain's north -- all sea, as the plan keeps its own)
        if (island.CubeAt(BeaconDesign.CubeX + 1, BeaconDesign.CubeZ) is { } east)
            for (var z = 0; z < V; z++) cube.Heights[z * V + 64] = east.Heights[z * V];
        if (island.CubeAt(BeaconDesign.CubeX, BeaconDesign.CubeZ + 1) is { } south)
            for (var x = 0; x < V; x++) cube.Heights[64 * V + x] = south.Heights[x];
        if (island.CubeAt(BeaconDesign.CubeX - 1, BeaconDesign.CubeZ) is { } west)
            for (var z = 0; z < V; z++) cube.Heights[z * V] = west.Heights[z * V + 64];
        if (island.CubeAt(BeaconDesign.CubeX, BeaconDesign.CubeZ - 1) is { } north)
            for (var x = 0; x < V; x++) cube.Heights[x] = north.Heights[64 * V + x];

        var gx0 = BeaconDesign.CubeX * IslandCube.Cells; var gz0 = BeaconDesign.CubeZ * IslandCube.Cells;
        var all = new List<(int, int)>();
        for (var z = 0; z < 64; z++) for (var x = 0; x < 64; x++) all.Add((gx0 + x, gz0 + z));
        var land = all.Where(c => Corners(cube, c.Item1 - gx0, c.Item2 - gz0).Any(h => h != 0)).ToList();
        IslandGround.OptimiseDiagonals(island, new Cells(land));
        if (samples[Kind.Sea] is { } sea) IslandGround.Paint(island, new Cells(all.Except(land)), sea, PolygonFields.All);
        var kinds = new Dictionary<Kind, List<(int, int)>>();
        foreach (var (gx, gz) in land)
        {
            var k = KindOf(cube, gx - gx0, gz - gz0);
            if (!kinds.TryGetValue(k, out var list)) kinds[k] = list = new();
            list.Add((gx, gz));
        }
        foreach (var (kind, cells) in kinds)
        {
            if (samples[kind] is { } sample) IslandGround.Paint(island, new Cells(cells), sample, PolygonFields.Texture | PolygonFields.GameCode);
            foreach (var (gx, gz) in cells)
            {
                var (tx, ty) = Tile(kind, gx, gz);
                IslandGround.PaintTile(island, new Cells(new[] { (gx, gz) }), tx, ty, 32, 32);
            }
            log.Add($"Beacon Head: {cells.Count,5} cells of {kind}");
        }
        var walls = IslandGround.SetSteepCollision(island, new Cells(land), WallSlope);
        var bake = BakeOptions.For(cube);
        bake.TerrainShadows = true;
        var vertices = new List<(int, int)>();
        for (var z = 0; z <= 64; z++) for (var x = 0; x <= 64; x++) vertices.Add((gx0 + x, gz0 + z));
        IslandBake.Bake(island, new Cells(vertices), bake);
        log.Add($"Beacon Head: cube {cube.Id} of MOSQUIBE.ILE at ({BeaconDesign.CubeX}, {BeaconDesign.CubeZ}), {land.Count} cells of land, {walls} steep enough to block");
        return island;
    }

    private static short[] Corners(IslandCube c, int x, int z) => new[] { c.Height(x, z), c.Height(x + 1, z), c.Height(x, z + 1), c.Height(x + 1, z + 1) };

    private static Kind KindOf(IslandCube c, int x, int z)
    {
        var hs = Corners(c, x, z);
        var rise = Math.Max(Math.Abs(hs[0] - hs[3]), Math.Abs(hs[1] - hs[2])) / (512.0 * Math.Sqrt(2));
        var across = Math.Max(Math.Max(Math.Abs(hs[0] - hs[1]), Math.Abs(hs[2] - hs[3])), Math.Max(Math.Abs(hs[0] - hs[2]), Math.Abs(hs[1] - hs[3]))) / 512.0;
        var slope = Math.Atan(Math.Max(rise, across)) * 180 / Math.PI;
        if (slope > CliffSlope) return Kind.Cliff;
        if (hs.Max() <= BeachTop) return Kind.Sand;
        if (slope > BankSlope) return Kind.Bank;
        return hs.Average(h => (double)h) >= TopFrom ? Kind.Top : Kind.Grass;
    }

    // The atlas tile a cell of a kind takes (its top-left pixel): the sand's 64-pixel picture two cells by two, the rocks' 128-pixel ones
    // four by four, the grass and the heights' rock a tile each.
    private static (int X, int Y) Tile(Kind kind, int gx, int gz) => kind switch
    {
        Kind.Sand => (64 + 32 * (gx & 1), 32 * (gz & 1)),
        Kind.Grass => (96, 64),
        Kind.Top => (224, 64 + 32 * (gz & 1)),
        Kind.Bank => (128 + 32 * (gx & 3), 128 + 32 * (gz & 3)),
        Kind.Cliff => (32 * (gx & 3), 128 + 32 * (gz & 3)),
        _ => (128, 128),
    };

    // A region of whole cells (their top-left vertices, weight 1).
    private sealed class Cells(IEnumerable<(int Gx, int Gz)> cells) : IslandRegion
    {
        private readonly List<(int Gx, int Gz)> list = cells.ToList();
        public override IEnumerable<(int Gx, int Gz, double Weight)> Vertices(IslandFile island) => list.Select(c => (c.Gx, c.Gz, 1.0));
        public override (double Gx, double Gz) Center => list.Count == 0 ? (0, 0) : (list.Average(c => c.Gx), list.Average(c => c.Gz));
    }
}

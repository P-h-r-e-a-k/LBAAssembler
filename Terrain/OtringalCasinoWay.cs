namespace LBAAssembler.Terrain;

// Otringal's way down from beside the casino to the harbour path -- the user, 2026-12-11, at island cell (447, 540.5) by the casino's west
// side: "We need to make this slope slightly more gentle down to the path to allow Twinsen do drive by the side of the casino and then down
// to the ship area. We'll also need to remove whatever is currently blocking twinsen from walking at this point, it formally had a fence
// here but Twinsen is still blocked. Related to this, we need to leave a wind enough gap to allow the car to use this new path easily, but
// then restore the rest of the fence".
//   The game's: a ramp (cells x 443-445 of cube (6,8)) from the street at z 526, level with the plateau to z 531, down south to the path
// (3,900) at z 559, a fence along the cube edge between it and the casino's lane (cube (7,8)'s x 256: FenceBody pieces 993 apart, z
// 522-566). The build's raised road crosses the ramp's top (z 528-536.6), the ground under it cut, and its loop over the casino took the
// fence's middle (the pieces under the loop, then the rest of the run as the structure's leftovers): the ramp's lower part a dead end under
// a 900-1,200 drop from the plateau, and no crossing of the cube edge there (scene 87's into 89 ends at z 540.2 -- he stood at 540.5).
//   Now: a gap in the fence beside the casino (GapZ0-GapZ1: three pieces left out, from the deck's edge to the next piece); a landing level
// with the plateau inside it (vertices x 442-447, z 537-541, Plateau); the ramp a cell wider, x 442-446 (2,048 across, the car 1,266), from
// the landing straight down to the path's height at z 562 -- about 19 degrees: the path ends at z 563, hills and the sea past it, no room
// for a longer one -- the lamps on it carried with the ground; the ground's blocking set from its slopes, and a wall along the deck's edge
// (nobody walks in under the road); the fence's pieces south of the gap put back; and the crossings both ways over the gap
// (RaceTrackIsland.EdgeWays).
internal static class OtringalCasinoWay
{
    private const int CubeX = 6, CubeZ = 8, FenceCubeX = 7;
    private const int Plateau = 7600, Path = 3900;
    // the ramp's vertex columns (island cells), the landing's (to the cube's edge), and the rows: landing, the ramp's foot
    private const int RampX0 = 442, RampX1 = 446, LandingX1 = 447, LandingZ0 = 537, LandingZ1 = 541, FootZ = 562;
    // (a cliff the widened ramp moves a cell west: its face's cells copied there, the ramp's onto the old face)
    private const int FaceX = 441;
    // the fence: its body, the pieces' x in cube (7,8), and the z of each the build took (cube-local), the gap's three left out
    private const int FenceBody = 5, FenceX = 256;
    private static readonly int[] FenceZ = { 16609, 17602, 18595, 19588, 20581, 21574, 22567 };
    // the gap (cube-local z: the kept piece north of it ends at 12,749, the first put back starts at 15,718) and the crossing's heights
    public const int GapZ0 = 12750, GapZ1 = 15718, CrossY0 = 6600, CrossY1 = 10000;
    // (the scenes' own crossings at the plateau's height, 87 into 89 and back, end at z 14,426: the new ones from there to the gap's end)
    public const int CrossZ0 = 14427;
    // the walking slope past which a ground triangle blocks (as the Polar dream's and the snow island's)
    private const double SteepestWalk = 40;

    private static double RampHeight(int gz) =>
        gz <= LandingZ1 ? Plateau : gz >= FootZ ? Path : Plateau - (Plateau - Path) * (gz - LandingZ1) / (double)(FootZ - LandingZ1);

    public static void Apply(IslandFile island, RaceTrackReport report)
    {
        if (island.CubeAt(CubeX, CubeZ) is not { HasPolygons: true } cube || island.CubeAt(FenceCubeX, CubeZ) is not { } fenceCube)
        {
            report.Notes.Add("Otringal's way down beside the casino left out: no cubes (6,8) and (7,8)");
            return;
        }
        int ox = CubeX * IslandCube.Cells, oz = CubeZ * IslandCube.Cells;
        // the decors standing on the ramp (its lamps): their height over the ground as it is, to keep over the new
        var riders = cube.Decors.Where(d => d.X / 512.0 + ox >= FaceX + 0.5 && d.X / 512.0 + ox <= LandingX1 + 0.5
                                            && d.Z / 512.0 + oz >= LandingZ0 - 0.5 && d.Z / 512.0 + oz <= FootZ + 0.5)
            .Select(d => (D: d, Over: d.Y - (IslandOps.Altitude(island, CubeX * IslandFile.CubeSize + d.X, CubeZ * IslandFile.CubeSize + d.Z) ?? d.Y)))
            .ToList();
        // the cliff a cell west: the face's cells and light onto the path's edge, the ramp's onto the old face (all in cube (6,8))
        for (var gz = LandingZ0; gz <= FootZ; gz++)
        {
            if (island.LightAt(FaceX + 1, gz) is { } face) island.SetLight(FaceX, gz, face);
            if (island.LightAt(FaceX + 2, gz) is { } ramp) island.SetLight(FaceX + 1, gz, ramp);
            if (gz == FootZ) continue;
            int z = gz - oz, from = FaceX + 1 - ox, to = FaceX - ox;
            for (var half = 0; half < 2; half++)
            {
                cube.SetPolygon(to, z, half, cube.Polygon(from, z, half));
                cube.SetPolygon(from, z, half, cube.Polygon(from + 1, z, half));
            }
        }
        // the landing and the ramp
        var set = 0;
        for (var gz = LandingZ0; gz <= FootZ; gz++)
            for (var gx = RampX0; gx <= (gz <= LandingZ1 ? LandingX1 : RampX1); gx++)
            {
                island.SetHeight(gx, gz, (int)Math.Round(RampHeight(gz)));
                set++;
            }
        foreach (var (d, over) in riders)
        {
            var ground = IslandOps.Altitude(island, CubeX * IslandFile.CubeSize + d.X, CubeZ * IslandFile.CubeSize + d.Z) ?? d.Y - over;
            d.MoveTo(d.X, (int)Math.Round(ground + over), d.Z);
        }
        // its blocking from the slopes; then a wall along the deck's edge, the cells between the landing and the cut ground under the road
        var blocked = IslandGround.SetSteepCollision(island, new RectRegion(FaceX, LandingZ0, LandingX1, FootZ), SteepestWalk);
        for (var gx = RampX0; gx <= LandingX1; gx++)
            for (var half = 0; half < 2; half++)
            {
                int x = gx - ox, z = LandingZ0 - 1 - oz;
                cube.SetPolygon(x, z, half, new IslandPolygon(cube.Polygon(x, z, half)).With(col: true).Raw);
            }
        // the fence put back south of the gap: copies of a piece the build kept, along the same line
        var piece = fenceCube.Decors.FirstOrDefault(d => (d.Body & 0xFFFF) == FenceBody && d.X == FenceX && (d.Beta & 0xFFFF) == 1024);
        var put = 0;
        if (piece is not null)
            foreach (var z in FenceZ)
            {
                if (fenceCube.Decors.Any(d => (d.Body & 0xFFFF) == FenceBody && d.X == FenceX && d.Z == z)) continue;
                if (fenceCube.Decors.Count >= IslandDecors.MaxPerCube) break;
                var copy = piece.Clone();
                // (at the kept piece's height: the game's pieces all stand at 7,600 along here, whatever the ground under their middles)
                copy.MoveTo(FenceX, piece.Y, z);
                fenceCube.Decors.Add(copy);
                put++;
            }
        report.Notes.Add($"Otringal's way down beside the casino: a landing at {Plateau} (x {RampX0}-{LandingX1}, z {LandingZ0}-{LandingZ1}) and the ramp " +
                         $"x {RampX0}-{RampX1} down to {Path} at z {FootZ} ({set} ground points), {riders.Count} lamps carried with it, {blocked} triangles' " +
                         $"blocking set from their slopes, the deck's edge walled; {put} fence pieces put back south of the gap (z {GapZ0}-{GapZ1} of cube (7,8) open)" +
                         (piece is null ? " -- no fence piece left to copy" : ""));
    }
}

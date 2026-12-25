namespace LBAAssembler.Terrain;

// The path into Citadel Island's port, under the bridge by the start line -- the user, 2026-12-25: "The path into the port area on Citadel
// island seems to have a noticeable terrain difference with a hard slope. I haven't noticed this before, is this somehow new? We should
// remove it, either make the slope more gradual so it's not noticeable of find what caused it".
//   The game's own since 1997: the port's path lies at 750 and the park's at 250, and all 500 of it is one cell's fall, 512 long, just
// past the edge between cubes (7,9) and (8,9), in the black shadow painted under the bridge. In the fine weather's file the town circuit's
// road runs through there and its ground is eased down already, some 3 degrees: only the storm's, which Twinsen drives about in first, has
// the step.
//   Now: the fall spread over the path's first twelve cells in the park, up to where it meets the path to the south (Fall: 5 degrees at
// most, gentler at either end), the ground beside it eased back to the park's over six cells, only ever raised, so the bridge's own ramp
// beside it stays as it is; the shadow under the bridge as dark as a shadow and no blacker.
//   And the baggage hall beside it whole again: its nine pieces share one origin, whose ground the build raised by 66, and all but the one
// with the door (which stays at its inside scene's height) went up with it -- a step along its roof and at the bridge's end.
internal static class CitadelPortWay
{
    private const int CubeX = 8, CubeZ = 9, Port = 750, Park = 250;
    // the edge's vertex column and the path's rows (island cells), the cells beside it the ground is eased over
    private const int EdgeX = 512, PathZ0 = 612, PathZ1 = 616, Beside = 6;
    // how much the path falls over each cell from the edge on
    private static readonly int[] Fall = { 20, 40, 46, 48, 48, 48, 48, 48, 48, 46, 40, 20 };
    // the bridge's painted shadow, and the light of the path round it
    private const int BridgeX1 = 517, Shadow = 3, Open = 7;
    // the hall's pieces: their origin in the cube
    private const int HallX = 2304, HallY = 250, HallZ = 16000;

    public static void Apply(IslandFile island, RaceTrackReport report)
    {
        // (the game's step as it is in the storm's file: not in the other, the road's ground there)
        for (var gz = PathZ0; gz <= PathZ1; gz++)
            if (island.HeightAt(EdgeX, gz) is not Port || island.HeightAt(EdgeX + 1, gz) is not Park) return;
        if (island.CubeAt(CubeX, CubeZ) is not { HasPolygons: true } cube) return;
        var raised = 0;
        double height = Port;
        for (var k = 0; k < Fall.Length; k++)
        {
            height -= Fall[k];
            var gx = EdgeX + 1 + k;
            for (var gz = PathZ0 - Beside; gz <= PathZ1 + Beside; gz++)
            {
                var away = gz < PathZ0 ? PathZ0 - gz : gz > PathZ1 ? gz - PathZ1 : 0;
                var share = 1 - away / (double)Beside;
                share = share * share * (3 - 2 * share);
                var to = (int)Math.Round(Park + (height - Park) * share);
                if (island.HeightAt(gx, gz) is not { } was || was >= to) continue;
                island.SetHeight(gx, gz, to);
                raised++;
            }
        }
        // (the light: the step's bright face as the path it now is, the bridge's black a shadow -- the water's depth in the high bits kept)
        for (var gz = PathZ0; gz <= PathZ1; gz++)
        {
            if (gz < PathZ1 && island.LightAt(EdgeX, gz) is { } face && (face & 15) > Open) island.SetLight(EdgeX, gz, face & 0xF0 | Open);
            for (var gx = EdgeX + 1; gx <= BridgeX1; gx++)
                if (island.LightAt(gx, gz) is { } dark && (dark & 15) < Shadow) island.SetLight(gx, gz, dark & 0xF0 | Shadow);
        }
        var hall = cube.Decors.Where(d => d.X == HallX && d.Z == HallZ && d.Y != HallY && Math.Abs(d.Y - HallY) < 200).ToList();
        foreach (var d in hall) d.MoveTo(d.X, HallY, d.Z);
        report.Notes.Add($"the path into Citadel's port: its fall of {Port - Park} eased over {Fall.Length} cells ({raised} ground points raised); " +
                         $"{hall.Count} pieces of the baggage hall back at {HallY}");
    }
}

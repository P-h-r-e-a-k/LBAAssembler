namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's door and the Francos' tunnels' (FrancoTunnels, scene 394) -- where each side's door zone puts Twinsen in the other:
//   - into the farm: FarmRoom.DoorArrival, the corner his offset in the tunnels' door zone is added to (the tunnels' zone into scene
//     FarmRoom.Scene takes it as its info);
//   - back into the tunnels: TunnelSide, the corner his offset in the farm's door zone (FarmRoom.DoorZone: 1024 across, x, by 512, z) is
//     added to, and the quarter turns he's given (the farm's door faces south into the farm: he walks out of it north).
internal static class FarmLinks
{
    // (a stand-in until the tunnels have the farm's branch: the refinery tunnel's foot)
    public static readonly (int X, int Y, int Z) TunnelSide = (29 * 512 - 512, FrancoTunnels.FloorY + 20, 27 * 512);
    public const int TunnelTurns = 0;
}

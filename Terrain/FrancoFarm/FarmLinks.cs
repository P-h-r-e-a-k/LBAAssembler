namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's door and the Francos' tunnels' (FrancoTunnels, scene 394) -- where each side's door zone puts Twinsen in the other:
//   - into the farm: FarmRoom.DoorArrival, the corner his offset in the tunnels' door zone is added to (the tunnels' zone into scene
//     FarmRoom.Scene takes it as its info, turned: the gate is in the west wall of the tunnels' farm branch, FrancoTunnels.FarmDoor, 1,024
//     along z -- he walks into it west and comes into the farm walking south);
//   - back into the tunnels: TunnelSide, the corner his offset in the farm's door zone (FarmRoom.DoorZone: 1024 across, x, by 512, z) is
//     added to once turned, and the quarter turns he's given (one: he walks out of the farm's north wall north, and comes out in front of
//     the gate walking east, away from it).
internal static class FarmLinks
{
    public static readonly (int X, int Y, int Z) TunnelSide = FrancoTunnels.FarmSide;
    public const int TunnelTurns = 1;
}

namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift (the user, 2026-12-09: "an elevator perhaps similar to the one in the wannies mines (122: Wannies Island, the mine, 1st
// room (room #72)) that carries the manure from the animals back up to the top room where it's used to help fertilise the hydroponics"):
// a paternoster up through all three floors in their north-west corner (LiftArea, the same cells on each), its bodies FarmProps.Lift.
//   - the ant floor: its foot -- the boot, where the muck is loaded;
//   - the owl floor: its shaft passing through;
//   - the grow floor: its head, where the buckets tip into the fertiliser plant's hopper.
internal static partial class FarmRoom
{
    // Where the lift hands over (agreed with the floors -- the lift's bodies reach these, the floors' meet them, at LiftArea's east edge):
    //   - the grow floor: the head's discharge chute's mouth, out over the floor east of the lift's corner (x, its height over the floor
    //     y, z), where the fertiliser plant's receiving hopper stands under it;
    //   - the ant floor: the boot's loading hopper's lip, at the lift's corner's east edge (x, z: its middle, a cell and a half wide along
    //     z), where the muck is tipped in (the mucker by it, the floor's muck brought to it).
    public static readonly (int X, int Y, int Z) LiftDischarge = (7300, 1500, 6900);
    public static readonly (int X, int Z) LiftLoading = (7200, 7200);

    // the lift's cells' ground on each floor (null: the floor's own)
    private static Cell? LiftGround(Level level, int x, int z) => null;
    // its lamps' pools of light
    private static IEnumerable<Glow> LiftGlows(Level level) => Array.Empty<Glow>();

    private static IEnumerable<Placement> LiftPlacements(Context c)
    {
        yield break;
    }
}

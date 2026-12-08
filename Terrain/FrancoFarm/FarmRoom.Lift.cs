namespace LBAAssembler.Terrain.FrancoFarm;

// The manure lift (the user, 2026-12-09: "an elevator perhaps similar to the one in the wannies mines (122: Wannies Island, the mine, 1st
// room (room #72)) that carries the manure from the animals back up to the top room where it's used to help fertilise the hydroponics"):
// a paternoster up through all three floors in their north-west corner (LiftArea, the same cells on each), its bodies FarmProps.Lift.
//   - the ant floor: its foot -- the boot, where the muck is loaded;
//   - the owl floor: its shaft passing through;
//   - the grow floor: its head, where the buckets tip into the fertiliser plant's hopper.
internal static partial class FarmRoom
{
    // the lift's cells' ground on each floor (null: the floor's own)
    private static Cell? LiftGround(Level level, int x, int z) => null;
    // its lamps' pools of light
    private static IEnumerable<Glow> LiftGlows(Level level) => Array.Empty<Glow>();

    private static IEnumerable<Placement> LiftPlacements(Context c)
    {
        yield break;
    }
}

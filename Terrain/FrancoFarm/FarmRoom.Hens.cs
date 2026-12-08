namespace LBAAssembler.Terrain.FrancoFarm;

// The egg-laying house's things (HenHouse: cells x 6-20, z 10-39 -- the west of the farm): its props (FarmProps.Eggs) and its clockwork
// hens (FarmAnimals.Hen), placed.
internal static partial class FarmRoom
{
    private static IEnumerable<Placement> HenPlacements(Context c) => Array.Empty<Placement>();
}

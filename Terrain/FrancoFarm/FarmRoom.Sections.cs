namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's walls' and farmyard's things (FarmProps.Walls, FarmProps.Dressing): the door's frame in the north wall's gap, the sections'
// walls before the rock, the yard's dressing. The sections' own: FarmRoom.Hens.cs, FarmRoom.Parlour.cs, FarmRoom.Crops.cs.
internal static partial class FarmRoom
{
    private static IEnumerable<Placement> WallPlacements(Context c) => Array.Empty<Placement>();
    private static IEnumerable<Placement> YardPlacements(Context c) => Array.Empty<Placement>();
}

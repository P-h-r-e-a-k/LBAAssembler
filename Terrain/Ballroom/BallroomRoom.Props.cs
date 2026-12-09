namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's things placed (BallroomProps' bodies): its walls' dressing, its lights, the bandstand's, the furniture round the floor, the
// plants. Each family's own file says where its things go; here they're gathered.
internal static partial class BallroomRoom
{
    private static IEnumerable<Placement> PropPlacements(Context c)
    {
        // the walls' dressing: each of its bodies once, on its wall (BallroomProps.Walls.cs)
        foreach (var p in BallroomProps.WallPlacements()) yield return p;
        // the chandeliers over the dance floor (BallroomProps.Lights.cs)
        foreach (var p in BallroomProps.LightPlacements()) yield return p;
        // the bandstand: the musicians' chairs and stands, the podium, the harp, the piano, the balustrade (BallroomProps.Band*.cs)
        foreach (var p in BallroomProps.BandPlacements()) yield return p;
        // the furniture round the floor: the settees, the gilt chairs and their tables, the refreshment table (BallroomProps.Furniture*.cs)
        foreach (var p in BallroomProps.FurniturePlacements()) yield return p;
        // the palms in their urns, the roses by the doors (BallroomProps.Plants.cs)
        foreach (var p in BallroomProps.PlantPlacements()) yield return p;
    }
}

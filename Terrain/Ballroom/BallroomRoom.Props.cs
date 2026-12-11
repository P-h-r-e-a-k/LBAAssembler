namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's things placed (BallroomProps' bodies): its walls' dressing, the musicians' gallery over the doors, its lights, the
// bandstand's, the furniture round the floor, the plants. Each family's own file says where its things go; here they're gathered.
internal static partial class BallroomRoom
{
    private static IEnumerable<Placement> PropPlacements(Context c)
    {
        // the walls' dressing: each of its bodies once, on its wall (BallroomProps.Walls.cs)
        foreach (var p in BallroomProps.WallPlacements()) yield return p;
        // the musicians' gallery over the doors, after the walls' (its floor is drawn over the doorcase's columns, with a box the same as
        // theirs: the actors' order decides) (BallroomProps.Gallery.cs)
        foreach (var p in BallroomProps.GalleryPlacements()) yield return p;
        // the chandeliers over the dance floor (BallroomProps.Lights.cs)
        foreach (var p in BallroomProps.LightPlacements()) yield return p;
        // the bandstand: the musicians' chairs and stands, the podium, the harp, the piano, the balustrade (BallroomProps.Band*.cs)
        foreach (var p in BallroomProps.BandPlacements()) yield return p;
        // the furniture round the floor: the settees, the gilt chairs and their tables, the refreshment table (BallroomProps.Furniture*.cs)
        foreach (var p in BallroomProps.FurniturePlacements()) yield return p;
        // the palms in their urns, the roses by the doors (BallroomProps.Plants.cs)
        foreach (var p in BallroomProps.PlantPlacements()) yield return p;
        // the stops: boxes with nothing drawn where a wall piece or the bandstand's chairs and stands can't stop him (BallroomProps.Stops.cs)
        foreach (var p in BallroomProps.StopPlacements()) yield return p;
    }
}

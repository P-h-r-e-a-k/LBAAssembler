namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's things placed (BallroomProps' bodies): its walls' dressing, its lights, the bandstand's, the furniture round the floor, the
// plants. A placeholder (the props' modeller's to fill): nothing yet.
internal static partial class BallroomRoom
{
    private static IEnumerable<Placement> PropPlacements(Context c)
    {
        // the walls' dressing: each of its bodies once, on its wall (BallroomProps.Walls.cs)
        foreach (var p in BallroomProps.WallPlacements()) yield return p;
    }
}

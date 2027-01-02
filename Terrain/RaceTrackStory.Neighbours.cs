using System.IO;

namespace LBAAssembler.Terrain;

// What stands in the next cube, seen from this one, is the engine's work (NEXTDOOR.CPP): every outside scene round the one Twinsen is in is
// read, its scripts run on a copy, and whoever they leave standing there is drawn where they stand (the user, 2027-01-01: "Instead of
// individual patches, let's look at how we can make sure all actors are always viewable from their neighbouring cubes"). Nothing is asked of
// a scene for it. Before, each one wanted had a stand-in of its own in every scene beside its own, listed in the game folder's
// NEIGHBOURS.TXT: a folder built then loses the list as it is built again.
internal static partial class RaceTrackStory
{
    public const string NeighboursFile = "NEIGHBOURS.TXT";

    internal static void ClearStandIns(string gameDirectory)
    {
        var file = Path.Combine(gameDirectory, NeighboursFile);
        if (File.Exists(file)) File.Delete(file);
    }
}

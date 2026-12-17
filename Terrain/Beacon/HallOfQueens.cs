namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens (scene 409): a long, dim corridor from the shrine on the plateau's sand (scene 102) to its doorway on Beacon Head
// (scene 408), its glass cases each with a queen's head that turns to watch Twinsen go by and whispers as he passes. (Being built.)
internal static class HallOfQueens
{
    public const int Scene = BeaconDesign.HallScene;
    // where Twinsen comes in: from the shrine on the plateau (scene 102's door zone), from Beacon Head's doorway (scene 408's) -- x, y, z
    // and beta (0 south, 1024 east, 2048 north, 3072 west)
    public static readonly (int X, int Y, int Z, int Beta) FromShrine = (0, 0, 0, 0), FromBeacon = (0, 0, 0, 0);
    public static bool Built(string gameDirectory) => false;

    public static List<string> Install(string gameDirectory) => new() { $"The Hall of Queens (scene {Scene}): not built yet" };
}

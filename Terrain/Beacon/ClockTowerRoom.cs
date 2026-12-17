namespace LBAAssembler.Terrain.Beacon;

// Old Tock's clock tower (scene 410): inside the tower on Beacon Head's rise, his workshop under the clock's works, where he makes the
// clockwork wings. (Being built.)
internal static class ClockTowerRoom
{
    public const int Scene = BeaconDesign.TowerScene;
    // where Twinsen comes in from Beacon Head (scene 408's door zone at the tower's north door) -- x, y, z, beta
    public static readonly (int X, int Y, int Z, int Beta) FromOutside = (0, 0, 0, 0);
    public static bool Built(string gameDirectory) => false;

    public static List<string> Install(string gameDirectory) => new() { $"Old Tock's clock tower (scene {Scene}): not built yet" };
}

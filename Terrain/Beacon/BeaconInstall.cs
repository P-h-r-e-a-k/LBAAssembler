namespace LBAAssembler.Terrain.Beacon;

// Beacon Head's scenes, once the island of the Mosquibees' track has made its file and its new cube's scene (408, IslandScaler.AddCubeScenes):
// the Hall of Queens (409, HallOfQueens), Old Tock's clock tower (410, ClockTowerRoom), then Beacon Head's own people and doors and the
// plateau's door into the hall (BeaconScene). The story's only (RaceTrackService, after the tracks).
internal static class BeaconInstall
{
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        log.AddRange(HallOfQueens.Install(gameDirectory));
        log.AddRange(ClockTowerRoom.Install(gameDirectory));
        log.AddRange(BeaconScene.Install(gameDirectory));
        return log;
    }
}

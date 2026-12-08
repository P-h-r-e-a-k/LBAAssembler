namespace LBAAssembler.Terrain.FrancoFarm;

// The clockwork hens of the egg-laying house (inspired by the game's "Mechanic owl", BODY.HQR 375, entity 262 -- a wind-up toy, its key in
// its back): an entity of their own. (-1 until made: the house stands empty of hens.)
internal static partial class FarmAnimals
{
    public static (int Entity, string Log) InstallHen(string gameDirectory) => (-1, "the farm's clockwork hens: not made yet");
}

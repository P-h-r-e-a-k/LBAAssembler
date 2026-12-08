namespace LBAAssembler.Terrain.FrancoFarm;

// The owl floor's layers (the user, 2026-12-09: "I asked you to use the mechanical owls that alraedy existed in-game to produce the
// mechanical eggs"): the game's own mechanic owl (BODY.HQR 375, entity OwlEntity, as the Francos' platform's owl is).
internal static partial class FarmAnimals
{
    public static (int Entity, string Log) InstallOwl(string gameDirectory) => (OwlEntity, $"The farm's owls: the game's mechanic owl (entity {OwlEntity})");
}

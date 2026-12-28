using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The trail of chapter 7 on the Island of the Francos, from the start line to De La Fontaine's office (the user, 2026-12-27: "Maybe with
// Franco's instead of Twinsen talking to De La Fontaine right at the start he has to follow bread crumbs in order to locate him", "Perhaps we
// relocate De La Fontaine into an office in the gazogem refinery", "Perhaps Twinsen completing the farm quest could give him a key to access the
// refinery area that's fenced off. There's a large gate that in retail doesn't open, it'd be nice if we could make that into a real gate that
// opens once Twinsen has the key"; the plan approved 2026-12-28). The people and their lines are RaceTrackStory.Francos.cs's; here the refinery's
// south gate and its yard. The six rooms of the refinery are RaceTrackStory.Refinery.cs's, the office RaceTrackStory.FrancoOffice.cs's.
internal static partial class RaceTrackStory
{
    // The refinery's yard key: 1 in Twinsen's hand (the farm's manager's), 2 the south gate opened with it, for good
    public const int YardKeyVar = 400, YardKeyHeld = 1, YardGateOpen = 2;
    // How far through the plant he is: 1 to 4 its halls passed, 5 the Nose rung (the halls' own scripts), 6 De La Fontaine met in his office
    public const int PlantVar = 401, PlantHallFour = 4, PlantNose = 5, PlantBossMet = 6;

    // The south gate: the game's own two leaves of blue lattice, object 67 of the island, each standing on its lamp post's foot -- its hinge --
    // in cube (9, 8) of the island built twice its size: the left leaf from x 10,752, the right one from x 16,896, both along z 13,824, the
    // post between them (object 45) at 13,824. Swung open they stand a quarter turned into the yard.
    private const int GateCubeX = 9, GateCubeZ = 8, GateLeafBody = 67, GateLine = 13824, GateLeft = 10752, GateRight = 16896, GateGround = 3200;
    private const int GateSwingMs = 2000;

    // The race file's lines for it (RACEMOD.CPP swing_gate=): the leaves turned by the game itself once the variable says so, so the gate is seen
    // as it stands from every scene round it and in the race, with nobody standing in for it. Null when the built island hasn't the two leaves
    // there.
    internal static string? SouthGateKeys(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, RaceTrackIsland.Knartas.IleFile);
        if (!File.Exists(path)) return null;
        try
        {
            var island = IslandFile.Load(path);
            if (island.CubeAt(GateCubeX, GateCubeZ) is not { } cube) return null;
            bool Leaf(int x, int turn) => cube.Decors.Any(d => (d.Body & 0xFFFF) == GateLeafBody && d.X == x && d.Z == GateLine && (d.Beta & 0xFFF) == turn);
            if (!Leaf(GateLeft, 0) || !Leaf(GateRight, 2048)) return null;
            var file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            string Key(int x, int shut) => $"swing_gate={file} {GateCubeX} {GateCubeZ} {x} {GateLine} {GateLeafBody} 294 2794 90 {shut} 1024 {YardKeyVar} {YardGateOpen} {GateSwingMs}\n";
            return Key(GateLeft, 0) + Key(GateRight, 2048);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { return null; }
    }
}

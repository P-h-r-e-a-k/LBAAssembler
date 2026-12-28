using LBAAssembler.Terrain.Crowd;
using static LBAAssembler.Terrain.Crowd.Spectators;

namespace LBAAssembler.Terrain.Moon;

// The six in the Gallery's seats (the plan of 2026-12-28: "Six spectators inside without suits: two there when HAL wakes, all six for the
// race, cheering after the win"): people the Moon's saucers brought and couldn't take home while HAL was down -- two of a saucer's own crew,
// the first in, and four who were on their way somewhere else. They come as the station comes on again (RaceTrackStory.ApronVar) and stay,
// their heads after Twinsen on foot as after the cars (RACEMOD.CPP DrawCrowd).
internal static class GalleryPeople
{
    public const string File = "MOONCROWD.TXT";

    // the seat's shape (ApronThings.GallerySeat), the counter's posts before their toes
    public static readonly Chair Chair = new(Top: 312, Back: 30, Room: 560);

    // (the flag's: the race's own red and white)
    private const int Red = 4 * 16 + 5, White = 3 * 16 + 11;

    public static readonly Fan[] Fans =
    {
        new("the saucer's steward", 143, Rest.Folded, Cheer.Clap),
        new("the saucer's stewardess", 144, Rest.Lap, Cheer.Wave),
        new("a giraffe with a camera", 256, Rest.Knees, Cheer.Wave),
        new("a Quetch on his way home", 58, Rest.Knees, Cheer.Flag, FlagA: Red, FlagB: White),
        new("a Grobo from the baggage hall", 54, Rest.Lap, Cheer.Clap),
        new("an ant in a red cap", 257, Rest.Lap, Cheer.Wave),
    };

    // Who sits where along the glass, north to south, and from which stage of the station's coming on
    private static readonly (int Fan, int From)[] Plan = { (2, RaceTrackStory.ApronSeen), (3, RaceTrackStory.ApronSeen), (0, RaceTrackStory.ApronLamps), (1, RaceTrackStory.ApronLamps), (4, RaceTrackStory.ApronSeen), (5, RaceTrackStory.ApronSeen) };

    public static IEnumerable<Taken> Seats()
    {
        var island = RaceTrackIsland.Emerald;
        for (var n = 0; n < Plan.Length; n++)
            // (looking east over the pit lane, each a little askew; scene 229 is the island's cube 7,7)
            yield return new Taken(Plan[n].Fan, 7 * IslandFile.CubeSize + ApronThings.GalleryX + ApronThings.SeatX, ApronThings.GalleryY + 6, 7 * IslandFile.CubeSize + ApronThings.GalleryZ + ApronThings.SeatZ[n],
                1024 + (n * 3 % 5 - 2) * 30, (RaceTrackStory.ApronVar, Plan[n].From, 99));
    }

    // (no crowd_sound=: they are behind glass, with nothing but the Moon outside it)
    public static List<string> Install(string gameDirectory) =>
        Spectators.Install(gameDirectory, "The Moon's Gallery's people", File, Fans, Chair, Seats().ToList(), $"crowd_foot={RaceTrackStory.ApronVar} {RaceTrackStory.ApronWon} 99");
}

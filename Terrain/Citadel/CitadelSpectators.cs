using LBAAssembler.Terrain.Crowd;
using static LBAAssembler.Terrain.Crowd.Spectators;

namespace LBAAssembler.Terrain.Citadel;

// The people on the town circuit's grandstand (the user, 2026-12-28: "Yes the grandstand needs spectators for the race"): Citadel Island's
// own kinds -- Quetches, Rabbibunnies, Grobos, Spheros -- thirty-two of its forty-five seats taken (CitadelGrandstand.Seat), each body in
// two of them, far apart, a Grobo's ears with an empty seat beside them. There from the day the race can be driven until it is won and
// Twinsen goes elsewhere (RACEMOD.CPP DrawCrowd).
internal static class CitadelSpectators
{
    public const string File = "STANDCROWD.TXT";
    public const string Sound = "STANDCHEER.WAV";

    // (the flags' colours: the stand's red and white, a blue and a yellow -- the island's palette, a ramp's low entries)
    private const int Red = 4 * 16 + 5, White = 3 * 16 + 11, Blue = 12 * 16 + 5, Yellow = 6 * 16 + 10;

    public static readonly Fan[] Fans =
    {
        new("a Quetch in a red jumper", 37, Rest.Knees, Cheer.Clap),
        new("a Quetch lady with a plait", 44, Rest.Lap, Cheer.Wave),
        new("a Quetch in a green shirt, a red flag", 61, Rest.Lap, Cheer.Flag, FlagA: Red, FlagB: White),
        new("a Quetch in a green jacket, a yellow flag", 102, Rest.Lap, Cheer.Flag, FlagA: Yellow, FlagB: Red),
        new("a Quetch in a dark jumper", 180, Rest.Folded, Cheer.Clap),
        new("a moustached Quetch in dungarees", 229, Rest.Knees, Cheer.Wave),
        new("a Rabbibunny with the race's programme", 56, Rest.Lap, Cheer.Wave),
        new("a red Rabbibunny in shorts", 68, Rest.Knees, Cheer.Wave),
        new("a Rabbibunny in a cap, a blue flag", 133, Rest.Lap, Cheer.Flag, Drop: new[] { 22 }, FlagA: Blue, FlagB: White),
        new("a Rabbibunny in green", 172, Rest.Lap, Cheer.Clap, Drop: new[] { 21 }),
        new("a Grobo with a pencil behind his ear", 99, Rest.Lap, Cheer.Clap),
        new("a Grobo lady with a necklace", 104, Rest.Lap, Cheer.Wave),
        new("a Grobo in brown", 128, Rest.Lap, Cheer.Wave),
        new("a Grobo with a quiff", 142, Rest.Lap, Cheer.Clap),
        new("a Sphero in green", 42, Rest.Lap, Cheer.Wave),
        new("a Sphero in a striped jersey", 228, Rest.Lap, Cheer.Clap),
        new("a Sphero lady in red", 243, Rest.Lap, Cheer.Wave),
    };

    // Who sits where: a row's five seats, by the body (0: empty) -- section, row (the front one first), seat
    private static readonly int[,,] Plan =
    {
        { { 44, 61, 0, 99, 0 }, { 68, 0, 229, 42, 102 }, { 0, 142, 0, 180, 56 } },
        { { 133, 37, 172, 0, 243 }, { 0, 104, 0, 44, 61 }, { 228, 180, 68, 0, 128 } },
        { { 102, 0, 56, 229, 133 }, { 128, 0, 243, 37, 172 }, { 42, 0, 142, 0, 228 } },
    };

    public static IEnumerable<Taken> Seats()
    {
        for (var s = 0; s < Plan.GetLength(0); s++)
            for (var r = 0; r < Plan.GetLength(1); r++)
                for (var n = 0; n < Plan.GetLength(2); n++)
                    if (Plan[s, r, n] is var body and > 0)
                    {
                        var at = CitadelGrandstand.SeatFoot(s, r, n);
                        // (looking out over the road, north; each a little askew, their own way)
                        yield return new Taken(Array.FindIndex(Fans, f => f.Source == body), at.X, at.Y, at.Z, 2048 + ((s * 7 + r * 5 + n * 3) % 5 - 2) * 28);
                    }
    }

    public static List<string> Install(string gameDirectory) =>
        Spectators.Install(gameDirectory, "The town circuit's grandstand's people", File, Fans, CitadelGrandstand.Chair, Seats().ToList(), $"crowd_sound={Sound}");
}

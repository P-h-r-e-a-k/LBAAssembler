using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// The Dome of the Slate's velodrome (Terrain/DomeVelodrome): velodrome <game> builds it into a game folder's files.
internal static class VelodromeCommand
{
    public static int Install(string[] args)
    {
        foreach (var line in DomeVelodrome.Install(args[1])) Console.WriteLine(line);
        return 0;
    }
}

using LBAAssembler;

namespace ScriptRoundTrip;

// Applies Lba2ScriptFixes against a game directory (normally a sandbox copy of SCENE.HQR) and prints the
// result, so the fix can be exercised and its output inspected without going through the WPF UI.
//   fixscripts <game dir> [build|story]
// build: as the race-track mod's build applies them (Lba2ScriptFixes.ApplyToBuild); story: that build with the story.
internal static class FixScriptsTest
{
    public static int Run(string[] args)
    {
        var dir = args.Length > 1 ? args[1] : throw new ArgumentException("usage: fixscripts <game dir> [build|story]");
        if (args.Length > 2)
        {
            var lines = Lba2ScriptFixes.ApplyToBuild(dir, args[2] == "story");
            Console.WriteLine($"{lines.Count} line(s)");
            foreach (var line in lines) Console.WriteLine(line);
            return 0;
        }
        var session = new ScriptSession(() => dir);
        var result = Lba2ScriptFixes.Apply(session);
        Console.WriteLine($"Changed={result.Changed}");
        Console.WriteLine($"TouchedScenes=[{string.Join(",", result.TouchedScenes)}]");
        Console.WriteLine(result.Message);
        return 0;
    }
}

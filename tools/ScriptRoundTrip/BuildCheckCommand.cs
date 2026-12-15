using LBAAssembler;
using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// buildcheck <game> [--no-mend] [<race file or folder>...]: the build's check (BuildCheck) of a built game folder, as a build ends with
// it -- the islands of its RACETRACK.JSON, each taken as built with the story -- then the race files' check of the files and folders given
// (each folder's *.txt); every line said. Exit code: the problems left unmended.
internal static class BuildCheckCommand
{
    public static int Run(string[] args)
    {
        var game = args[1];
        // (--entity <n>: an entity's records only, each body and animation as the check sees it)
        var at = Array.IndexOf(args, "--entity");
        if (at > 0 && at + 1 < args.Length) return Entity(game, int.Parse(args[at + 1]));
        var mend = !args.Contains("--no-mend");
        var islands = RaceTrackService.Tracks(RaceTrackService.ReadInfo(game)).Select(t => RaceTrackIsland.ByName(t.Island)).ToHashSet();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var check = BuildCheck.Run(game, islands, islands, mend);
        foreach (var line in check.Log) Console.WriteLine(line);
        Console.WriteLine($"({watch.Elapsed.TotalSeconds:0.0} s)");
        var files = args.Skip(2).Where(a => !a.StartsWith("--"))
            .SelectMany(a => Directory.Exists(a) ? Directory.GetFiles(a, "*.txt") : new[] { a }).ToList();
        var left = check.Left;
        if (files.Count > 0)
        {
            var race = BuildCheck.RaceFiles(game, files);
            foreach (var line in race.Log) Console.WriteLine(line);
            left += race.Left;
        }
        return left;
    }

    private static int Entity(string game, int id)
    {
        var table = Lba2EntityTable.Load(game);
        if (table is null || id < 0 || id >= table.Entities.Count) { Console.WriteLine($"entity {id}: not in the table ({table?.Entities.Count ?? 0} entities)"); return 1; }
        var e = table.Entities[id];
        Console.WriteLine($"entity {id} of {table.Entities.Count}: bodies {string.Join(", ", e.Bodies.Select(b => $"{b.Generic}=BODY {b.Body}"))}");
        Console.WriteLine($"  animations {string.Join(", ", e.Anims.Select(a => $"{a.Generic}=ANIM {a.Anim}"))}");
        Console.WriteLine($"  generic 0: {(table.BodyOf(id, 0) is { } b ? $"BODY {b}" : "none -- drawn as nothing")}");
        return 0;
    }
}

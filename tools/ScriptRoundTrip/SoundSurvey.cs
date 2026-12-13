using LBAAssembler;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace ScriptRoundTrip;

// The sounds of a game folder, to look over them all (the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or
// new sounds we can add"):
//   soundsurvey scenes <game folder> [retail folder]: each scene's island, mode, music, its four ambient samples (sample x repeat, round,
//     frequency, volume) and the seconds between them, and the samples its actors' scripts play -- with a retail folder, only the scenes
//     that folder hasn't, or has otherwise ("new", "changed": what the build made)
//   soundsurvey samples <game folder> <out folder> [first]: SAMPLES.HQR's entries from `first` (0) written as <number>.wav, as they are
//   soundsurvey users <game folder> <sample>...: the scenes whose header or scripts play each sample
internal static class SoundSurvey
{
    private static readonly string[] SampleOps = { "SAMPLE", "SAMPLE_RND", "SAMPLE_ALWAYS", "SAMPLE_STOP", "REPEAT_SAMPLE", "SIMPLE_SAMPLE", "NEW_SAMPLE" };

    public static int Run(string[] args)
    {
        if (args.Length < 3) { Console.WriteLine("soundsurvey scenes <game> [retail] | samples <game> <out> [first] | users <game> <sample>..."); return 1; }
        return args[1] switch
        {
            "scenes" => Scenes(args[2], args.Length > 3 ? args[3] : null),
            "samples" => Samples(args[2], args[3], args.Length > 4 ? int.Parse(args[4]) : 0),
            "users" => Users(args[2], args.Skip(3).Select(int.Parse).ToHashSet()),
            _ => 1,
        };
    }

    // The samples a scene's scripts play: number -> the ways it is played (SAMPLE, SAMPLE_ALWAYS...), each with how many times
    private static SortedDictionary<int, SortedDictionary<string, int>> Played(SceneModel m)
    {
        var played = new SortedDictionary<int, SortedDictionary<string, int>>();
        void Note(List<Instr> code, Func<byte, string?> name)
        {
            foreach (var ins in code)
            {
                if (name(ins.Op) is not { } op || !SampleOps.Contains(op) || op == "SAMPLE_STOP" || ins.A.Length == 0) continue;
                if (!played.TryGetValue((int)ins.A[0], out var ways)) played[(int)ins.A[0]] = ways = new SortedDictionary<string, int>();
                ways[op] = ways.GetValueOrDefault(op) + 1;
            }
        }
        foreach (var a in m.Actors)
        {
            if (a.Life.Length > 0) Note(Bytecode.DecodeLife(a.Life, out _), op => Opcodes.Life(op)?.Name);
            if (a.Track.Length > 0) Note(Bytecode.DecodeTrack(a.Track, out _), op => Opcodes.Track(op)?.Name);
        }
        return played;
    }

    private static string Ambience(SceneModel m) =>
        string.Join(" ", m.Ambient.Select(a => a.Sample < 0 ? "-" : $"{a.Sample}x{a.Repeat}(r{a.Round} f{a.Frequency} v{a.Volume})")) + $" every {m.SecondMin}+{m.SecondEcart} s";

    private static int Scenes(string game, string? retail)
    {
        var store = new SceneStore(SceneGame.Lba2, game);
        var old = retail is null ? null : new SceneStore(SceneGame.Lba2, retail);
        var oldCount = old?.SceneCount ?? 0;
        for (var scene = 0; scene < store.SceneCount; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            SceneModel m;
            try { m = store.Load(scene); } catch (Exception e) { Console.WriteLine($"{scene}: {e.Message}"); continue; }
            var what = "";
            if (old is not null)
            {
                if (scene >= oldCount || !old.SceneExists(scene)) what = "new";
                else if (!old.LoadRecord(scene).AsSpan().SequenceEqual(store.LoadRecord(scene))) what = "changed";
                else continue;
            }
            var played = string.Join(" ", Played(m).Select(p => $"{p.Key}[{string.Join(",", p.Value.Select(w => $"{w.Key.ToLowerInvariant()}{(w.Value > 1 ? "x" + w.Value : "")}"))}]"));
            Console.WriteLine($"{scene,3} {what,-7} island {m.Island,2} {(m.CubeMode == 1 ? "outside" : "inside "),-7} music {m.Music,3} actors {m.Actors.Count,3} | {Ambience(m)} | {played}");
        }
        return 0;
    }

    private static int Samples(string game, string folder, int first)
    {
        var path = Path.Combine(game, "SAMPLES.HQR");
        var count = HqrArchive.CountEntries(path);
        var samples = HqrArchive.Open(path);
        Directory.CreateDirectory(folder);
        var written = 0;
        for (var k = first; k < count; k++)
        {
            if (!samples.IsValid(k)) continue;
            File.WriteAllBytes(Path.Combine(folder, $"{k:000}.wav"), samples.Read(k));
            written++;
        }
        Console.WriteLine($"{path}: {count} entries, {written} written from {first} into {folder}");
        return 0;
    }

    private static int Users(string game, HashSet<int> wanted)
    {
        var store = new SceneStore(SceneGame.Lba2, game);
        for (var scene = 0; scene < store.SceneCount; scene++)
        {
            if (!store.SceneExists(scene)) continue;
            SceneModel m;
            try { m = store.Load(scene); } catch { continue; }
            var header = m.Ambient.Where(a => wanted.Contains(a.Sample)).Select(a => $"{a.Sample} ambient x{a.Repeat} v{a.Volume} f{a.Frequency}").ToList();
            var scripts = Played(m).Where(p => wanted.Contains(p.Key)).Select(p => $"{p.Key} {string.Join(",", p.Value.Keys).ToLowerInvariant()}").ToList();
            if (header.Count + scripts.Count > 0) Console.WriteLine($"{scene,3} island {m.Island,2} {(m.CubeMode == 1 ? "outside" : "inside ")}: {string.Join("; ", header.Concat(scripts))}");
        }
        return 0;
    }
}

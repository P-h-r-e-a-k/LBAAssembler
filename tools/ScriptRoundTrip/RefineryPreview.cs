using LBAAssembler;
using LBAAssembler.Terrain.FrancoRefinery;

namespace ScriptRoundTrip;

// refinerybodies <game folder> <out folder> [generic...] [scale=<s>]: the refinery's moving things (RefineryProps) as they are built, each
// from four sides in the interiors' palette -- body_<n>.png, their numbers those they are given at the end of a copy of BODY.HQR
internal static class RefineryPreview
{
    public static int Run(string[] args)
    {
        var game = args[1]; var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var only = args.Skip(3).Where(a => !a.Contains('=')).Select(int.Parse).ToHashSet();
        var copy = Path.Combine(outDir, "game");
        Directory.CreateDirectory(copy);
        File.Copy(Path.Combine(game, "RESS.HQR"), Path.Combine(copy, "RESS.HQR"), true);
        var file = File.ReadAllBytes(Path.Combine(game, "BODY.HQR"));
        var next = HqrArchive.CountEntries(Path.Combine(game, "BODY.HQR"));
        var header = LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(game, "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var numbers = new List<string>();
        foreach (var (generic, name, build, _) in RefineryProps.Bodies())
        {
            if (only.Count > 0 && !only.Contains(generic)) continue;
            file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(build(header).Write()));
            Console.WriteLine($"{generic} {name}: body_{next}.png");
            numbers.Add((next++).ToString());
        }
        File.WriteAllBytes(Path.Combine(copy, "BODY.HQR"), file);
        return BodyShot.Run(new[] { "bodyshot", copy, outDir }.Concat(numbers).Concat(args.Where(a => a.StartsWith("scale="))).ToArray());
    }
}

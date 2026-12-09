using System.Numerics;
using System.Security.Cryptography;
using LBAAssembler;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// qualitysweep obl <retail game folder> <built game folder> <out folder> [nopics]: the islands' own objects (each island's .OBL: the bodies
// its decors stand as) that a build adds to the retail game -- an entry whose bytes no entry of the retail island's file has --
//   obl_bodies.csv: the island, the entry, its points and polygons (how many unlit, flat lit, smooth lit, textured), lines, spheres, its
//     size, how many of the island's decors stand as it, the first other entry of the same bytes if there is one, and where the first
//     decor that stands as it is (its cube, its place in it);
//   obl/<ISLAND>/<entry>.png: each one that a decor stands as (and is not another's copy), from the front and the back as the game's
//     camera sees it, with its own texture page (a decor's page: IslandFile.ObjectPageOf) in the island's palette.
internal static class QualitySweepObl
{
    public static int Run(string[] args)
    {
        if (args.Length < 5) { Console.WriteLine("qualitysweep obl <retail game folder> <built game folder> <out folder> [nopics]"); return 1; }
        string retail = args[2], built = args[3], outDir = args[4];
        var pics = !args.Contains("nopics");
        Directory.CreateDirectory(outDir);
        var rows = new List<string> { "island,entry,points,polygons,unlit,flat,smooth,textured,lines,spheres,size_x,size_y,size_z,uses,same_as,first_cube_x,first_cube_z,first_x,first_y,first_z" };
        foreach (var path in Directory.GetFiles(built, "*.OBL").OrderBy(p => p))
        {
            var stem = Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
            var ilePath = Path.Combine(built, stem + ".ILE");
            if (!File.Exists(ilePath)) continue;
            int count = HqrArchive.CountEntries(path);
            var now = HqrArchive.Open(path);
            var known = new HashSet<string>();
            var other = Path.Combine(retail, stem + ".OBL");
            if (File.Exists(other))
            {
                var old = HqrArchive.Open(other);
                for (var i = 0; i < HqrArchive.CountEntries(other); i++)
                    if (Entry(old, i) is { Length: > 0 } bytes) known.Add(Convert.ToHexString(SHA1.HashData(bytes)));
            }
            var island = IslandFile.Load(ilePath);
            var uses = new Dictionary<int, int>(); var pageOf = new Dictionary<int, int>(); var where = new Dictionary<int, string>();
            foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
                foreach (var d in cube.Decors)
                {
                    var b = d.Body & 0xFFFF;
                    uses[b] = uses.GetValueOrDefault(b) + 1;
                    pageOf[b] = IslandFile.ObjectPageOf(d);
                    where.TryAdd(b, $"{cx},{cz},{d.X},{d.Y},{d.Z}");
                }
            var raw = IslandMapRenderer.LoadPalette(built, stem);
            var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
            var first = new Dictionary<string, int>();
            int added = 0, drawn = 0, used = 0;
            for (var i = 0; i < count; i++)
            {
                if (Entry(now, i) is not { Length: > 0 } bytes) continue;
                var hash = Convert.ToHexString(SHA1.HashData(bytes));
                if (known.Contains(hash)) continue;
                Body body;
                try { body = Body.Read(bytes, 2, allowStatic: true); }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { continue; }
                if (body.Vertices.Count == 0) continue;
                added++;
                var w = body.World();
                var size = new Vector3(w.Max(v => v.X) - w.Min(v => v.X), w.Max(v => v.Y) - w.Min(v => v.Y), w.Max(v => v.Z) - w.Min(v => v.Z));
                var faces = body.Faces;
                int Count(Func<Face, bool> f) => faces.Count(f);
                var same = first.TryGetValue(hash, out var f0) ? f0.ToString() : "";
                first.TryAdd(hash, i);
                var n = uses.GetValueOrDefault(i);
                if (n > 0) used++;
                rows.Add($"{stem},{i},{body.Vertices.Count},{faces.Count},{Count(f => f.Material is 0 or 2 or 3)},{Count(f => f.Material == 1)},{Count(f => f.Material is >= 4 and <= 7)},{Count(f => f.Material >= 8)}," +
                         $"{body.Lines.Count},{body.Spheres.Count},{size.X:0},{size.Y:0},{size.Z:0},{n},{same},{where.GetValueOrDefault(i, ",,,,")}");
                if (!pics || n == 0 || same != "") continue;
                body.TexturePage = island.ObjectPage(pageOf.GetValueOrDefault(i));
                try
                {
                    Directory.CreateDirectory(Path.Combine(outDir, "obl", stem));
                    var reach = MathF.Max(size.X + size.Z, 1.25f * size.Y + 0.5f * (size.X + size.Z));
                    HotelPreview.Draw(body, palette, Path.Combine(outDir, "obl", stem, $"{i}.png"), 170f / MathF.Max(1, reach), new[] { 0, 2048 });
                    drawn++;
                }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or InvalidOperationException) { Console.WriteLine($"{stem} {i}: not drawn ({e.Message})"); }
            }
            Console.WriteLine($"{stem}: {count} objects, {added} the build's own, {used} of them stood as by a decor{(pics ? $", {drawn} drawn" : "")}");
        }
        File.WriteAllLines(Path.Combine(outDir, "obl_bodies.csv"), rows);
        Console.WriteLine($"-> {Path.Combine(outDir, "obl_bodies.csv")}{(pics ? ", obl/<ISLAND>/<entry>.png" : "")}");
        return 0;
    }

    private static byte[]? Entry(HqrArchive archive, int index)
    {
        try { return archive.Read(index); }
        catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or EndOfStreamException) { return null; }
    }
}

using System.Numerics;
using LBAAssembler;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// qualitysweep <retail game folder> <built game folder> <out folder> [nopics]: everything a build adds to the retail game or changes in it,
// listed for a look at how well each thing is modelled --
//   bodies.csv: every BODY.HQR entry that is new or changed: its name, its points, bones, polygons (how many unlit, flat lit, smooth lit,
//     textured), lines and spheres, its size, the scenes whose actors wear it; with the retail bodies' own figures at the foot of the
//     console's list for comparison (the middle one, the quarter marks);
//   bodies/<n>.png: each of them from the front and the back as the game's camera sees it, fitted to the same cell;
//   scenes.csv: every scene that is new or changed: its island, its actors, which of the build's own bodies they wear;
//   obl.csv: the island object files (.OBL) that are new or changed, with their sizes.
internal static class QualitySweep
{
    public static int Run(string[] args)
    {
        if (args.Length > 1 && args[1] == "obl") return QualitySweepObl.Run(args);
        string retail = args[1], built = args[2], outDir = args[3];
        var pics = !args.Contains("nopics");
        Directory.CreateDirectory(Path.Combine(outDir, "bodies"));
        var palette = BallroomPeoplePreview.Palette(built);
        var names = Lba2BodyNames.For(built).Names;
        var old = HqrArchive.Open(Path.Combine(retail, "BODY.HQR"));
        var now = HqrArchive.Open(Path.Combine(built, "BODY.HQR"));
        int oldCount = HqrArchive.CountEntries(Path.Combine(retail, "BODY.HQR")), nowCount = HqrArchive.CountEntries(Path.Combine(built, "BODY.HQR"));

        // ---- which scenes wear which bodies
        var table = Lba2EntityTable.Load(built);
        var bodyOf = new Dictionary<(int Entity, int Generic), int>();
        if (table is not null)
            foreach (var e in table.Entities)
                foreach (var (generic, body) in e.Bodies) bodyOf.TryAdd((e.Id, generic), body);
        var entityBodies = table?.Entities.ToDictionary(e => e.Id, e => e.Bodies.Select(b => b.Body).Distinct().ToArray()) ?? new();
        var oldScenes = HqrArchive.Open(Path.Combine(retail, "SCENE.HQR"));
        var nowScenes = HqrArchive.Open(Path.Combine(built, "SCENE.HQR"));
        int oldSceneCount = HqrArchive.CountEntries(Path.Combine(retail, "SCENE.HQR")) - 1, nowSceneCount = HqrArchive.CountEntries(Path.Combine(built, "SCENE.HQR")) - 1;
        var store = new SceneStore(SceneGame.Lba2, built);
        var scenesOf = new Dictionary<int, SortedSet<int>>();
        var sceneRows = new List<string> { "scene,status,island,actors,own_bodies_worn,entities" };
        var changedBodies = new HashSet<int>();
        byte[]? Entry(HqrArchive a, int i) { try { return a.Read(i); } catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or IOException) { return null; } }
        for (var i = 0; i < nowCount; i++)
        {
            var bytes = Entry(now, i);
            if (bytes is null || bytes.Length == 0) continue;
            if (i >= oldCount || Entry(old, i) is not { } was || !was.AsSpan().SequenceEqual(bytes)) changedBodies.Add(i);
        }
        int newScenes = 0, changedScenes = 0;
        for (var s = 0; s < nowSceneCount; s++)
        {
            var bytes = Entry(nowScenes, s + 1);
            if (bytes is null || bytes.Length == 0) continue;
            var status = s >= oldSceneCount || Entry(oldScenes, s + 1) is not { } was || was.Length == 0 ? "new" : was.AsSpan().SequenceEqual(bytes) ? "same" : "changed";
            SceneModel scene;
            try { scene = store.Load(s); }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or IOException) { continue; }
            var worn = new SortedSet<int>();
            foreach (var a in scene.Actors)
            {
                // (the body it starts in, and its kind's other bodies -- a script may change it to any of them)
                if (bodyOf.TryGetValue((a.Entity, a.Body & 0xFF), out var b)) { worn.Add(b); if (!scenesOf.TryGetValue(b, out var set)) scenesOf[b] = set = new(); set.Add(s); }
                if (entityBodies.TryGetValue(a.Entity, out var all))
                    foreach (var o in all) { if (!scenesOf.TryGetValue(o, out var set)) scenesOf[o] = set = new(); set.Add(s); }
            }
            if (status == "same") continue;
            if (status == "new") newScenes++; else changedScenes++;
            sceneRows.Add($"{s},{status},{scene.Island},{scene.Actors.Count},{string.Join(" ", worn.Where(changedBodies.Contains))},{string.Join(" ", scene.Actors.Select(a => a.Entity).Distinct().OrderBy(e => e))}");
        }
        File.WriteAllLines(Path.Combine(outDir, "scenes.csv"), sceneRows);
        Console.WriteLine($"scenes: {nowSceneCount} ({oldSceneCount} retail), {newScenes} new, {changedScenes} changed -> scenes.csv");

        // ---- the bodies
        (int Points, int Bones, int Faces, int Unlit, int Flat, int Smooth, int Textured, int Lines, int Spheres, Vector3 Size, int SeeThrough)? Measure(byte[] bytes, out Body? body)
        {
            body = null;
            try { body = Body.Read(bytes, 2, allowStatic: true); }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { return null; }
            if (body.Vertices.Count == 0) return null;
            var w = body.World();
            var size = new Vector3(w.Max(v => v.X) - w.Min(v => v.X), w.Max(v => v.Y) - w.Min(v => v.Y), w.Max(v => v.Z) - w.Min(v => v.Z));
            var faces = body.Faces;
            int Count(Func<Face, bool> f) => faces.Count(f);
            return (body.Vertices.Count, body.Bones.Count, body.Faces.Count, Count(f => f.Material is 0 or 2 or 3), Count(f => f.Material == 1), Count(f => f.Material is >= 4 and <= 7),
                Count(f => f.Material >= 8), body.Lines.Count, body.Spheres.Count, size, Count(f => f.Material is 2 or 3));
        }
        var rows = new List<string> { "body,status,name,points,bones,polygons,unlit,flat,smooth,textured,lines,spheres,size_x,size_y,size_z,see_through,scenes" };
        var retailPoints = new List<int>(); var retailFaces = new List<int>(); var retailSmooth = new List<float>();
        for (var i = 0; i < oldCount; i++)
            if (Entry(old, i) is { Length: > 0 } bytes && Measure(bytes, out _) is { } m && m.Bones > 1)
            { retailPoints.Add(m.Points); retailFaces.Add(m.Faces); retailSmooth.Add(m.Faces > 0 ? (m.Smooth + m.Textured) / (float)m.Faces : 0); }
        int added = 0, changed = 0, unread = 0;
        foreach (var i in changedBodies.OrderBy(b => b))
        {
            var bytes = Entry(now, i)!;
            var status = i >= oldCount ? "new" : "changed";
            if (Measure(bytes, out var body) is not { } m) { unread++; rows.Add($"{i},{status},\"{names.ElementAtOrDefault(i)}\",,,,,,,,,,,,,,"); continue; }
            if (status == "new") added++; else changed++;
            var where = scenesOf.TryGetValue(i, out var set) ? string.Join(" ", set.Take(12)) + (set.Count > 12 ? $" +{set.Count - 12}" : "") : "";
            rows.Add($"{i},{status},\"{(names.ElementAtOrDefault(i) ?? "").Replace('"', '\'')}\",{m.Points},{m.Bones},{m.Faces},{m.Unlit},{m.Flat},{m.Smooth},{m.Textured},{m.Lines},{m.Spheres},{m.Size.X:0},{m.Size.Y:0},{m.Size.Z:0},{m.SeeThrough},{where}");
            if (!pics || body is null) continue;
            body.Lit = true;
            try
            {
                var reach = MathF.Max(m.Size.X + m.Size.Z, 1.25f * m.Size.Y + 0.5f * (m.Size.X + m.Size.Z));
                HotelPreview.Draw(body, palette, Path.Combine(outDir, "bodies", $"{i}.png"), 170f / MathF.Max(1, reach), new[] { 0, 2048 });
            }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or InvalidOperationException) { Console.WriteLine($"body {i}: not drawn ({e.Message})"); }
        }
        File.WriteAllLines(Path.Combine(outDir, "bodies.csv"), rows);
        Console.WriteLine($"bodies: {nowCount} ({oldCount} retail), {added} new, {changed} changed, {unread} not read -> bodies.csv{(pics ? ", bodies/<n>.png" : "")}");
        string Marks(IEnumerable<float> values)
        {
            var v = values.OrderBy(x => x).ToArray();
            return v.Length == 0 ? "-" : $"{v[v.Length / 4]:0.##} / {v[v.Length / 2]:0.##} / {v[v.Length * 3 / 4]:0.##}";
        }
        Console.WriteLine($"the retail game's own animated bodies ({retailPoints.Count}): points {Marks(retailPoints.Select(x => (float)x))}, polygons {Marks(retailFaces.Select(x => (float)x))}, " +
                          $"share smooth lit or textured {Marks(retailSmooth)} (lower quarter / middle / upper quarter)");

        // ---- the islands' object files
        var obl = new List<string> { "file,status,bytes,retail_bytes" };
        foreach (var path in Directory.GetFiles(built, "*.OBL").OrderBy(p => p))
        {
            var name = Path.GetFileName(path);
            var other = Path.Combine(retail, name);
            var size = new FileInfo(path).Length;
            if (!File.Exists(other)) obl.Add($"{name},new,{size},");
            else if (new FileInfo(other).Length != size || !File.ReadAllBytes(other).AsSpan().SequenceEqual(File.ReadAllBytes(path))) obl.Add($"{name},changed,{size},{new FileInfo(other).Length}");
        }
        File.WriteAllLines(Path.Combine(outDir, "obl.csv"), obl);
        Console.WriteLine($"island object files: {obl.Count - 1} new or changed -> obl.csv");
        return 0;
    }
}

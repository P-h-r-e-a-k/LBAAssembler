using System.Numerics;
using LBAAssembler;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// twinbody <retail game folder> <built game folder> <first> <last>: for each BODY.HQR entry of the built game in that range, the retail
// game's own bodies that are the same model -- as many points, bones and polygons, the points in the same places -- with how each one's
// polygons are lit (unlit / flat / see-through / smooth / textured), so that a body the build brought in from another version of the game
// (the 1996 demo's) can be told from one of the build's own making: a body that is the retail game's own is at the retail game's standard.
internal static class TwinBodyCommand
{
    public static int Run(string[] args)
    {
        string retail = args[1], built = args[2];
        int first = int.Parse(args[3]), last = int.Parse(args[4]);
        var old = HqrArchive.Open(Path.Combine(retail, "BODY.HQR"));
        var now = HqrArchive.Open(Path.Combine(built, "BODY.HQR"));
        var oldCount = HqrArchive.CountEntries(Path.Combine(retail, "BODY.HQR"));
        var names = Lba2BodyNames.For(retail).Names;
        Body? Read(HqrArchive a, int i)
        {
            try { var b = a.Read(i); return b.Length == 0 ? null : Body.Read(b, 2, allowStatic: true); }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or IOException) { return null; }
        }
        static string Lighting(Body b) =>
            $"{b.Faces.Count(f => f.Material == 0)} unlit, {b.Faces.Count(f => f.Material == 1)} flat, {b.Faces.Count(f => f.Material is 2 or 3)} see-through, " +
            $"{b.Faces.Count(f => f.Material is >= 4 and <= 7)} smooth, {b.Faces.Count(f => f.Material >= 8)} textured, {b.Lines.Count} lines, {b.Spheres.Count} spheres";
        var retailBodies = Enumerable.Range(0, oldCount).Select(i => (I: i, B: Read(old, i))).Where(x => x.B is not null).ToList();
        for (var n = first; n <= last; n++)
        {
            if (Read(now, n) is not { } body) { Console.WriteLine($"{n}: not read"); continue; }
            var w = body.World();
            Console.WriteLine($"{n}: {body.Vertices.Count} points, {body.Bones.Count} bones, {body.Faces.Count} polygons: {Lighting(body)}");
            var any = false;
            foreach (var (i, other) in retailBodies)
            {
                if (other!.Vertices.Count != body.Vertices.Count || other.Bones.Count != body.Bones.Count) continue;
                var ow = other.World();
                var far = Enumerable.Range(0, w.Length).Max(k => Vector3.Distance(w[k], ow[k]));
                if (far > 40) continue;
                any = true;
                Console.WriteLine($"    = retail {i} \"{names.ElementAtOrDefault(i)}\": {other.Faces.Count} polygons: {Lighting(other)}; points apart at most {far:0.#}");
            }
            if (!any) Console.WriteLine("    no retail body is the same model");
        }
        return 0;
    }
}

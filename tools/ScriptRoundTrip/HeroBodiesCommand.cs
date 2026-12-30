using LBAAssembler;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// herobodies <game folder>: every body of BODY.HQR with Twinsen in it -- his eyes (two faces of 197) and his hair (218), or Sendell's Medallion
// (eight lines end to end, hung on a cord) -- with the entities that use it, whether the medallion is on it and
// how many faces of the tunic's blue it has. The console's last line: how many have the medallion.
internal static class HeroBodiesCommand
{
    public static int Run(string[] args)
    {
        var path = Path.Combine(args[1], "BODY.HQR");
        var hqr = HqrArchive.Open(path);
        var table = Lba2EntityTable.Load(args[1]) ?? throw new InvalidDataException("no entity table");
        var with = new List<int>();
        for (var i = 0; i < HqrArchive.CountEntries(path); i++)
        {
            Body body;
            try { var bytes = hqr.Read(i); if (bytes.Length == 0) continue; body = Body.Read(bytes, 2, allowStatic: true); }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or IOException) { continue; }
            var eyes = body.Faces.Count(f => f.Colour == 197);
            var ring = Ring(body);
            // (his hair: 16 faces of 218)
            var hair = body.Faces.Count(f => f.Colour == 218);
            if (!ring && !(eyes == 2 && hair >= 16)) continue;
            if (ring) with.Add(i);
            var users = table.Entities.SelectMany(e => e.Bodies.Where(x => x.Body == i).Select(x => $"{e.Id}:{x.Generic}"));
            Console.WriteLine($"{i,5} {(ring ? "MEDALLION" : "         ")} eyes {eyes} hair {hair,2} blue {body.Faces.Count(f => f.Colour is >= 192 and < 208),4} faces {body.Faces.Count,4} lines {body.Lines.Count,3} bones {body.Bones.Count,3}  entity:body {string.Join(" ", users)}");
        }
        Console.WriteLine($"with the medallion: {with.Count}: {string.Join(" ", with)}");
        return 0;
    }

    // herobones <BODY.HQR> <model body> <body>...: which bones of each body are the model's (the hero's in his tunic, 1): as many points, as
    // far from the bone's pivot -- the game's combined bodies are made of the same parts
    public static int Bones(string[] args)
    {
        var hqr = HqrArchive.Open(args[1]);
        var model = Body.Read(hqr.Read(int.Parse(args[2])), 2);
        var mw = model.World();
        foreach (var n in args.Skip(3).Select(int.Parse))
        {
            var body = Body.Read(hqr.Read(n), 2, allowStatic: true); var w = body.World();
            Console.WriteLine($"body {n}: {body.Bones.Count} bones, {body.Vertices.Count} points");
            for (var b = 0; b < body.Bones.Count; b++)
            {
                var x = body.Bones[b];
                var like = Enumerable.Range(0, model.Bones.Count).Select(m =>
                {
                    var y = model.Bones[m];
                    if (y.Count != x.Count) return (m, float.MaxValue, 0);
                    // (turned in the pose: the points' distances from the pivot only)
                    var d = Enumerable.Range(0, x.Count).Sum(k => MathF.Abs(System.Numerics.Vector3.Distance(w[x.Start + k], w[x.Pivot]) - System.Numerics.Vector3.Distance(mw[y.Start + k], mw[y.Pivot]))) / Math.Max(1, x.Count);
                    return (m, d, 0);
                }).OrderBy(t => t.Item2).First();
                var cols = string.Join(" ", body.Faces.Where(f => f.Points.All(p => p >= x.Start && p < x.Start + x.Count)).GroupBy(f => f.Colour).OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Key}x{g.Count()}"));
                var mid = Enumerable.Range(x.Start, x.Count).Aggregate(System.Numerics.Vector3.Zero, (s, p) => s + w[p]) / Math.Max(1, x.Count);
                Console.WriteLine($"  {b,2} parent {x.Parent,2} points {x.Count,3} at ({w[x.Pivot].X:0},{w[x.Pivot].Y:0},{w[x.Pivot].Z:0}) middle ({mid.X:0},{mid.Y:0},{mid.Z:0}) {(like.Item2 < 40 ? $"= {like.m} ({like.Item2:0.#})" : "")}  {cols}");
            }
        }
        return 0;
    }

    // herodress <game folder>: Twinsen's racing overalls made into the folder's bodies again (CitadelOveralls.Install: a pass of its own,
    // for looking at the bodies without a whole build)
    public static int Dress(string[] args)
    {
        foreach (var line in LBAAssembler.Terrain.Citadel.CitadelOveralls.Install(args[1])) Console.WriteLine(line);
        return 0;
    }

    // herotypes <BODY.HQR> <body>...: each body's polygon blocks as stored (type with its flags, how many), its normals' count beside its points'
    public static int Types(string[] args)
    {
        var hqr = HqrArchive.Open(args[1]);
        foreach (var n in args.Skip(2).Select(int.Parse))
        {
            var b = hqr.Read(n);
            int p = BitConverter.ToInt32(b, 68), end = BitConverter.ToInt32(b, 76);
            var blocks = new List<string>(); var maxNormal = 0;
            while (p < end)
            {
                int type = BitConverter.ToUInt16(b, p), count = BitConverter.ToUInt16(b, p + 2); p += 8;
                bool quad = (type & 32768) != 0, env = (type & 16384) != 0, texture = (type & 255) > 7;
                var stride = env ? 16 : texture ? (quad ? 32 : 24) : 12;
                for (var i = 0; i < count; i++, p += stride) maxNormal = Math.Max(maxNormal, BitConverter.ToUInt16(b, p + 10));
                blocks.Add($"{type & 255}{(quad ? "q" : "t")}{(env ? "E" : "")}{((type & 0x3F00) != 0 ? $"[{type >> 8 & 63:x}]" : "")}x{count}");
            }
            int groups = BitConverter.ToInt32(b, 32), go = BitConverter.ToInt32(b, 36);
            var odd = Enumerable.Range(0, groups).Count(g => BitConverter.ToUInt16(b, go + g * 8 + 6) != 0);
            { int np = BitConverter.ToInt32(b, 40), pa = BitConverter.ToInt32(b, 44), na = BitConverter.ToInt32(b, 52); Console.WriteLine($"      normals' fourth words that are not their points' bones: {Enumerable.Range(0, np).Count(i => BitConverter.ToUInt16(b, na + i * 8 + 6) != BitConverter.ToUInt16(b, pa + i * 8 + 6))} of {np}: {string.Join(" ", Enumerable.Range(0, Math.Min(np, 24)).Select(i => $"{BitConverter.ToUInt16(b, pa + i * 8 + 6)}/{BitConverter.ToUInt16(b, na + i * 8 + 6)}"))}"); }
            Console.WriteLine($"{n,5}: flags {BitConverter.ToInt32(b, 0):x} points {BitConverter.ToInt32(b, 40)} normals {BitConverter.ToInt32(b, 48)} h56 {BitConverter.ToInt32(b, 56)} h60 {BitConverter.ToInt32(b, 60)} max face normal {maxNormal} bones' 4th word set {odd}: {string.Join(" ", blocks)}");
        }
        return 0;
    }

    // herocopy <from BODY.HQR> <to BODY.HQR> <body>...: those bodies of the first file into the second, under the same numbers (a built
    // folder's bodies as the game had them, to make the overalls from again)
    public static int Copy(string[] args)
    {
        var from = HqrArchive.Open(args[1]);
        var file = File.ReadAllBytes(args[2]);
        foreach (var n in args.Skip(3).Select(int.Parse)) file = HqrWriter.ReplaceEntry(file, n, HqrWriter.StoredEntry(from.Read(n)));
        File.WriteAllBytes(args[2], file);
        return 0;
    }

    // heroraw <BODY.HQR>: every body read as the file has it and written again (Terrain.Citadel.RawBody): how many come back byte for byte
    public static int Raw(string[] args)
    {
        var hqr = HqrArchive.Open(args[1]);
        int same = 0, other = 0, unread = 0;
        for (var i = 0; i < HqrArchive.CountEntries(args[1]); i++)
        {
            byte[] bytes;
            try { bytes = hqr.Read(i); } catch (Exception e) when (e is InvalidDataException or ArgumentException) { continue; }
            if (bytes.Length == 0) continue;
            try
            {
                var again = LBAAssembler.Terrain.Citadel.RawBody.Parse(bytes).Write();
                if (again.AsSpan().SequenceEqual(bytes)) same++; else { other++; Console.WriteLine($"{i}: written differently ({bytes.Length} -> {again.Length} bytes, first at {Enumerable.Range(0, Math.Min(bytes.Length, again.Length)).FirstOrDefault(k => bytes[k] != again[k], -1)})"); }
            }
            catch (InvalidDataException e) { unread++; Console.WriteLine($"{i}: {e.Message}"); }
        }
        Console.WriteLine($"{same} the same, {other} not, {unread} not read");
        return 0;
    }

    // (Sendell's Medallion among a body's lines: Terrain.Citadel.CitadelDress.MedallionLines)
    private static bool Ring(Body body) => LBAAssembler.Terrain.Citadel.CitadelDress.HasMedallion(body);
}

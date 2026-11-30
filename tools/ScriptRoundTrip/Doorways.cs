using System.Numerics;
using LBAAssembler;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// The island's door openings (the user, 2026-11-30: "Island of the franco's. Accessible door openings that Twinsen can walk into should all
// work"): read only.
//   doorways <game folder> <island .ILE> <island .OBL> <island number> colours <body>...   each body's polygons by colour: how many, their box (which colour
//                                                                          is a door's opening)
//   doorways <game folder> <island .ILE> <island .OBL> <island number> find <colour>...    every decor with polygons of those colours: where they are (the
//                                                                          scene, its own coordinates), which way they face, and the nearest
//                                                                          scene change (type 0) zone of that scene
internal static class Doorways
{
    public static int Run(string[] args)
    {
        var dir = args[1];
        var island = IslandFile.Load(Path.Combine(dir, args[2]));
        var obl = HqrArchive.Open(Path.Combine(dir, args[3]));
        var read = new Dictionary<int, Body?>();
        Body? BodyOf(int index)
        {
            if (read.TryGetValue(index, out var b)) return b;
            try { b = Body.Read(obl.Read(index), 2, allowStatic: true); } catch (Exception) { b = null; }
            return read[index] = b;
        }
        var islandNumber = int.Parse(args[4]);
        if (args[5] == "colours")
        {
            foreach (var index in args.Skip(6).Select(int.Parse))
            {
                var body = BodyOf(index);
                if (body is null) { Console.WriteLine($"{index}: unreadable"); continue; }
                Console.WriteLine($"body {index}:");
                foreach (var g in body.Faces.GroupBy(f => f.Colour).OrderBy(g => g.Key))
                {
                    var pts = g.SelectMany(f => f.Points).Select(p => body.Vertices[p]).ToList();
                    Console.WriteLine($"  colour {g.Key}: {g.Count()} polygons, x {pts.Min(p => p.X):0}..{pts.Max(p => p.X):0} y {pts.Min(p => p.Y):0}..{pts.Max(p => p.Y):0} z {pts.Min(p => p.Z):0}..{pts.Max(p => p.Z):0}");
                }
            }
            return 0;
        }
        var colours = args.Skip(6).Select(int.Parse).ToHashSet();
        // the island's outside scenes, by their cube
        var store = new SceneStore(SceneGame.Lba2, dir);
        var scenes = new List<(int Number, SceneModel Model)>();
        for (var n = 0; n < 400; n++)
        {
            if (!store.SceneExists(n)) continue;
            SceneModel model;
            try { model = store.Load(n); } catch (Exception) { continue; }
            if (model.CubeMode != 1 || model.Island != islandNumber) continue;
            scenes.Add((n, model));
        }
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                var index = d.Body & 0xFFFF;
                var body = BodyOf(index);
                if (body is null) continue;
                var door = body.Faces.Where(f => colours.Contains(f.Colour)).ToList();
                if (door.Count == 0) continue;
                var angle = (float)((d.Beta & 0xFFFF) * 2 * Math.PI / 4096);
                var turn = Matrix4x4.CreateRotationY(angle);
                var local = new Vector3(d.X, d.Y, d.Z);
                var pts = door.SelectMany(f => f.Points).Select(p => Vector3.Transform(body.Vertices[p], turn) + local).ToList();
                var mid = pts.Aggregate(Vector3.Zero, (s, p) => s + p) / pts.Count;
                // (which way it faces: from the body's middle out through the opening)
                var centre = Vector3.Transform(body.Vertices.Aggregate(Vector3.Zero, (s, p) => s + p) / body.Vertices.Count, turn) + local;
                var facing = mid - centre; facing.Y = 0;
                // (the opening's own cube: a decor's place may run past its cube's edge)
                var size = IslandFile.CubeSize;
                int ox = cx + (int)MathF.Floor(mid.X / size), oz = cz + (int)MathF.Floor(mid.Z / size);
                var shift = new Vector3((ox - cx) * size, 0, (oz - cz) * size);
                mid -= shift; pts = pts.Select(p => p - shift).ToList();
                var found = scenes.Where(sc => sc.Model.CubeX == ox && sc.Model.CubeY == oz).ToList();
                var where = found.Count == 0 ? "no scene" : $"scene {found[0].Number}";
                var zone = "";
                if (found.Count > 0)
                {
                    var nearest = found[0].Model.Zones.Where(z => z.Type == 0 && !(z.X0 <= 0 && z.X1 >= 32767) && !(z.Z0 <= 0 && z.Z1 >= 32767) && z.X1 - z.X0 < 20000 && z.Z1 - z.Z0 < 20000)
                        .Select(z => (z, dist: Math.Max(0, Math.Max(z.X0 - mid.X, mid.X - z.X1)) + Math.Max(0, Math.Max(z.Z0 - mid.Z, mid.Z - z.Z1))))
                        .OrderBy(t => t.dist).FirstOrDefault();
                    zone = nearest.z is null ? "no door zone in the scene" : $"nearest door zone: to {nearest.z.Num}, {nearest.dist:0} off (x {nearest.z.X0}..{nearest.z.X1} y {nearest.z.Y0}..{nearest.z.Y1} z {nearest.z.Z0}..{nearest.z.Z1})";
                }
                Console.WriteLine($"cube ({ox},{oz}) {where}: body {index} beta {d.Beta & 0xFFFF}: opening at ({mid.X:0}, {pts.Min(p => p.Y):0}..{pts.Max(p => p.Y):0}, {mid.Z:0}), x {pts.Min(p => p.X):0}..{pts.Max(p => p.X):0} z {pts.Min(p => p.Z):0}..{pts.Max(p => p.Z):0}, facing ({facing.X:0}, {facing.Z:0}); {zone}");
            }
        return 0;
    }
}

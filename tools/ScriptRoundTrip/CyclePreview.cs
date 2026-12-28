using System.Numerics;
using LBAAssembler;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// cyclepreview <game folder> <palette.bin> <out folder> [generic...]: each of Citadel Cycles' bodies (CitadelProps.CycleShopBodies) drawn as
// the game's iso camera sees it from four sides (HotelPreview.Draw), into <out>/<generic>.png -- a look at a prop before a build
internal static class CyclePreview
{
    public static int Run(string[] args)
    {
        var header = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        var only = args.Skip(4).Select(int.Parse).ToHashSet();
        foreach (var (generic, name, build) in LBAAssembler.Terrain.Citadel.CitadelProps.CycleShopBodies().Append(LBAAssembler.Terrain.CoffeeHuntProps.PhotoBody))
        {
            if (only.Count > 0 && !only.Contains(generic)) continue;
            var body = build(header);
            var path = Path.Combine(args[3], $"{generic}.png");
            HotelPreview.Draw(body, palette, path, scale: generic == LBAAssembler.Terrain.CoffeeHuntProps.Photo ? 0.5f : 4 * 24f / 512, betas: generic == LBAAssembler.Terrain.CoffeeHuntProps.Photo ? new[] { 0 } : null);
            File.WriteAllBytes(Path.ChangeExtension(path, ".body"), body.Write());   // (to try in a build's BODY.HQR without making the story again)
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {body.Lines.Count} lines -> {path}");
        }
        return 0;
    }

    // buprops <built game folder> <palette.bin> <out folder> [generic...]: the Temple of Bù's moving things drawn the same way
    public static int Temple(string[] args)
    {
        var header = Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        var only = args.Skip(4).Select(int.Parse).ToHashSet();
        foreach (var (generic, name, build, _) in LBAAssembler.Terrain.BuTemple.BuProps.Bodies(args[1]))
        {
            if (only.Count > 0 && !only.Contains(generic)) continue;
            var body = build(header);
            var bytes = body.Write();   // (its limits looked at)
            var path = Path.Combine(args[3], $"{generic}.png");
            HotelPreview.Draw(body, palette, path, scale: 0.25f, betas: new[] { 0, 2048 });
            File.WriteAllBytes(Path.ChangeExtension(path, ".body"), bytes);
            Console.WriteLine($"{generic} {name}: {body.Vertices.Count} points, {body.Faces.Count} polygons -> {path}");
        }
        return 0;
    }

    // grandstand <game folder> <out folder>: the town circuit's grandstand's bodies, drawn from the front and the back in CITABAU's palette
    public static int Grandstand(string[] args)
    {
        var raw = LBAAssembler.Terrain.IslandMapRenderer.LoadPalette(args[1], "CITABAU");
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var k = 0;
        foreach (var (name, make) in LBAAssembler.Terrain.Citadel.CitadelGrandstand.Bodies)
        {
            var body = make().ToBody(new byte[96]);
            var bytes = body.Write();
            var path = Path.Combine(args[2], $"stand{k++}.png");
            HotelPreview.Draw(body, palette, path, scale: 0.25f, betas: new[] { 0, 2048 });
            Console.WriteLine($"{name}: {body.Vertices.Count} points, {body.Faces.Count} polygons, {bytes.Length} bytes -> {path}");
        }
        return 0;
    }

    // spectators <game> <out folder> [scale] [fan...] [moon]: each of the grandstand's people (CitadelSpectators.Fans) five times on a row of its
    // seats -- sitting, sitting half a turn on, cheering twice, up -- from its front, and how each one's body fits the seat (moon: the Moon's
    // Gallery's six, GalleryPeople.Fans, on the same row)
    public static int Spectators(string[] args)
    {
        var moon = args.Contains("moon"); args = args.Where(a => a != "moon").ToArray();
        var raw = LBAAssembler.Terrain.IslandMapRenderer.LoadPalette(args[1], "CITABAU");
        var palette = moon ? MiscPreview.Palette(args[1], 30) : Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[2]);
        var scale = args.Length > 3 ? float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 0.25f;
        var only = args.Skip(4).Select(int.Parse).ToHashSet();
        var bodies = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        var fans = moon ? LBAAssembler.Terrain.Moon.GalleryPeople.Fans : LBAAssembler.Terrain.Citadel.CitadelSpectators.Fans;
        var chair = moon ? LBAAssembler.Terrain.Moon.GalleryPeople.Chair : LBAAssembler.Terrain.Citadel.CitadelGrandstand.Chair;
        var row = LBAAssembler.Terrain.Citadel.CitadelGrandstand.Bodies[0].Make().ToBody(new byte[96]);
        var middle = LBAAssembler.Terrain.Citadel.CitadelGrandstand.SeatFoot(1, 0, 0);
        for (var f = 0; f < fans.Length; f++)
        {
            if (only.Count > 0 && !only.Contains(fans[f].Source)) continue;
            var made = LBAAssembler.Terrain.Crowd.Spectators.Make(bodies, fans[f], chair);
            var poses = new[] { (0, 0), (1, 3), (2, 2), (2, 5), (3, 2) };
            var people = poses.Select((p, n) =>
            {
                var at = LBAAssembler.Terrain.Citadel.CitadelGrandstand.SeatFoot(1, 0, n);
                return (made.Shown, (List<(int Type, Vector3 Value)>?)made.Anims[p.Item1].Keys[p.Item2].Bones, new Vector3(at.X - 8 * 32768 - 15204, at.Y - 250, at.Z - 9 * 32768 - 26190), MathF.PI);
            });
            var all = BallroomPeoplePreview.Merge(people);
            var first = all.Vertices.Count;
            var stand = row.World();
            all.Vertices.AddRange(stand);
            all.Faces.AddRange(row.Faces.Select(q => q with { Points = q.Points.Select(i => i + first).ToArray(), PointNormals = null, Texture = null }));
            all.LightScale = all.LightScale!.Concat(Enumerable.Repeat(1f, stand.Length)).ToArray();
            all.Bones[0] = new Bone(0, all.Vertices.Count, 0, -1, new byte[38]);
            var path = Path.Combine(args[2], $"fan{fans[f].Source}.png");
            HotelPreview.Draw(all, palette, path, scale, new[] { 1650, 2500 });
            var k = new LBAAssembler.Terrain.Ballroom.BallroomDancers.Skeleton(LBAAssembler.Terrain.Palace.PalaceTorturers.Parts.Read(made.Shown));
            var sit = k.All(k.Pose(made.Anims[0].Keys[0].Bones)); var up = k.All(k.Pose(made.Anims[3].Keys[1].Bones));
            Console.WriteLine($"{fans[f].Name} (BODY {fans[f].Source}): {k.Rest.Length} points, {k.Bones} bones, head {made.Head}{(made.Body is null ? "" : ", a new body")}; sitting x {sit.Min(v => v.X):0}..{sit.Max(v => v.X):0} y {sit.Min(v => v.Y):0}..{sit.Max(v => v.Y):0} z {sit.Min(v => v.Z):0}..{sit.Max(v => v.Z):0}; up y {up.Min(v => v.Y):0}..{up.Max(v => v.Y):0} z {up.Min(v => v.Z):0}..{up.Max(v => v.Z):0} -> {path}");
        }
        return 0;
    }

    // oblpreview <island's .OBL> <palette.bin> <out folder> <body>...: an island's bodies (its huts, its buildings) drawn the same way, into
    // <out>/obl<body>.png -- where a building's door opening is, and which way it faces
    public static int Obl(string[] args)
    {
        var obl = HqrArchive.Open(args[1]);
        var raw = File.ReadAllBytes(args[2]);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(args[3]);
        foreach (var index in args.Skip(4).Select(int.Parse))
        {
            var body = Body.Read(obl.Read(index), 2, allowStatic: true);
            var path = Path.Combine(args[3], $"obl{index}.png");
            HotelPreview.Draw(body, palette, path);
            var xs = body.Vertices.Select(v => v.X).ToList(); var ys = body.Vertices.Select(v => v.Y).ToList(); var zs = body.Vertices.Select(v => v.Z).ToList();
            Console.WriteLine($"{index}: {body.Vertices.Count} points, {body.Faces.Count} polygons, x {xs.Min()}..{xs.Max()} y {ys.Min()}..{ys.Max()} z {zs.Min()}..{zs.Max()} -> {path}");
        }
        return 0;
    }
}

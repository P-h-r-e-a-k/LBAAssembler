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

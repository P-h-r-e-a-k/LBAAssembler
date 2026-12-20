using System.Numerics;
using LBAAssembler;
using LBAAssembler.Export;
using LBAAssembler.Terrain;

// ferryfilm-export island <game folder> <NAME.ILE> <out.tri> [--no-objects]
// ferryfilm-export ferry <game folder> <out.tri>
// ferryfilm-export body <game folder> <FILE.HQR> <entry> <palette: an entry of RESS.HQR, or an island's name> <out.tri>
// ferryfilm-export bodies <game folder> <entity>      (lists the entity's bodies: generic number, BODY.HQR entry)
//
// A .tri file: "TRI1", material count, then per material r g b (bytes), texture width and height (ints; 0 0 for none) and its RGBA;
// triangle count, then per triangle its material (int) and three corners, each x y z u v r g b (floats; r g b the baked light, 1 for none).
// Game coordinates: x, y up, z.
internal static class Program
{
    private static int Main(string[] args)
    {
        if (Directory.Exists(@"E:\dump\TEMP")) { Environment.SetEnvironmentVariable("TMP", @"E:\dump\TEMP"); Environment.SetEnvironmentVariable("TEMP", @"E:\dump\TEMP"); }
        switch (args.Length > 0 ? args[0] : "")
        {
            case "island":
            {
                var scene = IslandMesher.Build(Path.Combine(args[1], args[2]), args[1], terrain: true, objects: !args.Contains("--no-objects"), log: Console.WriteLine);
                Write(scene, args[3], IslandMapRenderer.LoadPalette(args[1], Path.GetFileNameWithoutExtension(args[2])));
                return 0;
            }
            case "bodies":
            {
                foreach (var e in Lba2EntityTable.Load(args[1])!.Entities.Where(e => e.Id == int.Parse(args[2])))
                    foreach (var (generic, body) in e.Bodies) Console.WriteLine($"entity {e.Id}: generic body {generic} = BODY.HQR {body}");
                return 0;
            }
            case "ferry":
            {
                var header = LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(args[1], "BODY.HQR")).Read(30), 2, allowStatic: true).Header;
                var body = LBAAssembler.Terrain.Citadel.CitadelProps.BuildCarFerry(header);
                var scene = new ExportScene { Name = "ferry" };
                var mesh = BodyMesher.Build(scene, body, IslandMapRenderer.LoadPalette(args[1], "CITADEL"), "ferry");
                scene.Nodes.Add(new ExportNode { Name = "ferry", Mesh = mesh });
                Write(scene, args[2]);
                return 0;
            }
            case "body":
            {
                var body = LbaBodyStudio.Body.Read(HqrArchive.Open(Path.Combine(args[1], args[2])).Read(int.Parse(args[3])), 2, allowStatic: true);
                var scene = new ExportScene { Name = "body" };
                var mesh = BodyMesher.Build(scene, body, Palette(args[1], args[4]), "body");
                scene.Nodes.Add(new ExportNode { Name = "body", Mesh = mesh });
                Write(scene, args[5], Palette(args[1], args[4]));
                return 0;
            }
        }
        Console.Error.WriteLine("ferryfilm-export island|ferry|body ... (see Program.cs)");
        return 2;
    }

    // A body's face names the dark end of its colour's ramp in the palette: the engine adds the face's light to it (0..15), and
    // the editor's export keeps the bare number. Written so, an island's trees and houses come out near black; with `palette`
    // given, a plain-coloured material ("palette<n>") is written at a lit step of its ramp instead.
    private const int LitStep = 10;

    // A palette by its entry of RESS.HQR, or by an island's name (CITADEL: the game's own, the one Twinsen and his car are drawn in there).
    private static byte[] Palette(string game, string which) =>
        int.TryParse(which, out var entry) ? IslandMapRenderer.LoadPaletteEntry(game, entry) : IslandMapRenderer.LoadPalette(game, which);

    private static void Write(ExportScene scene, string path, byte[]? palette = null)
    {

        using var w = new BinaryWriter(File.Create(path));
        w.Write("TRI1"u8.ToArray());
        w.Write(scene.Materials.Count);
        foreach (var m in scene.Materials)
        {
            var (r, g, b) = (m.R, m.G, m.B);
            if (palette is not null && m.Texture is null && m.Name.StartsWith("palette") && int.TryParse(m.Name[7..], out var index) && (index & 15) < LitStep)
                (r, g, b) = Palettes.Colour(palette, (index & ~15) + LitStep);
            w.Write(r); w.Write(g); w.Write(b);
            w.Write(m.Texture?.Width ?? 0); w.Write(m.Texture?.Height ?? 0);
            if (m.Texture is { } t) w.Write(t.Rgba);
        }
        w.Write(scene.TriangleCount);
        var n = 0;
        foreach (var node in scene.Nodes)
        {
            var mesh = node.Mesh;
            foreach (var p in mesh.Primitives)
                for (var i = 0; i < p.Indices.Count; i++)
                {
                    if (i % 3 == 0) { w.Write(p.Material); n++; }
                    var k = p.Indices[i];
                    var v = Vector3.Transform(mesh.Positions[k], node.Transform);
                    var c = mesh.Colors is { } colours ? colours[k] : Vector3.One;
                    w.Write(v.X); w.Write(v.Y); w.Write(v.Z); w.Write(mesh.Uvs[k].X); w.Write(mesh.Uvs[k].Y); w.Write(c.X); w.Write(c.Y); w.Write(c.Z);
                }
        }
        Console.WriteLine($"{path}: {scene.Materials.Count} materials, {n} triangles");
    }
}

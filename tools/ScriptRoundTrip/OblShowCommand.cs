using System.IO;
using LbaBodyStudio;
using LBAAssembler;
using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// oblshow <game folder> <island stem> <obl entry> <RESS palette entry> <out prefix>: an island's object drawn with the island's own object
// atlas from several sides (<out>_yNNN.png), the atlas's regions its faces read (<out>_atlas.png, 4x), and its make-up in <out>.txt --
// every point, every face (its type, colour, texture and corners' texels). To copy a retail object's shape and dressing (the giant taxi from
// Otringal's port boat, 2026-12-02).
internal static class OblShowCommand
{
    public static int Run(string[] args)
    {
        if (args.Length < 6) { Console.WriteLine("oblshow <game folder> <island stem> <obl entry> <RESS palette entry> <out prefix>"); return 1; }
        string dir = args[1], stem = args[2], outPrefix = args[5];
        int entry = int.Parse(args[3]), paletteEntry = int.Parse(args[4]);
        // ("BODY": an actor's body, BODY.HQR's entry, its texture page RESS.HQR 6's -- the retail taxi under its balloon)
        Body body;
        byte[] page;
        if (stem == "BODY")
        {
            body = Body.Read(HqrArchive.Open(Path.Combine(dir, "BODY.HQR")).Read(entry), 2, allowStatic: true);
            page = HqrArchive.Open(Path.Combine(dir, "RESS.HQR")).Read(6);
        }
        else
        {
            body = Body.Read(HqrArchive.Open(Path.Combine(dir, stem + ".OBL")).Read(entry), 2, allowStatic: true);
            page = IslandFile.Load(Path.Combine(dir, stem + ".ILE")).ObjectTexture;
        }
        body.TexturePage = page;
        var raw = IslandMapRenderer.LoadPaletteEntry(dir, paletteEntry);
        var palette = Enumerable.Range(0, 256).Select(i => (raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2])).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPrefix))!);

        var w = new StringWriter();
        var v = body.Vertices;
        w.WriteLine($"{stem}.OBL {entry}: {v.Count} points, {body.Faces.Count} faces, {body.Lines.Count} lines, {body.Spheres.Count} spheres, lit {body.Lit}, {body.Textures.Length} textures, {body.Bones.Count} bones");
        w.WriteLine($"  box x {v.Min(p => p.X)}..{v.Max(p => p.X)} y {v.Min(p => p.Y)}..{v.Max(p => p.Y)} z {v.Min(p => p.Z)}..{v.Max(p => p.Z)}");
        for (var t = 0; t < body.Textures.Length; t++)
        {
            var info = body.Textures[t];
            int off = (int)(info & 0xFFFF), mask = (int)(info >> 16);
            w.WriteLine($"  texture {t}: at ({off % 256}, {off / 256}) mask u {mask & 0xFF} v {(mask >> 8) & 0xFF}");
        }
        foreach (var g in body.Faces.GroupBy(f => (f.Material, f.Texture is not null)).OrderBy(g => g.Key.Material))
            w.WriteLine($"  type {g.Key.Material}{(g.Key.Item2 ? " textured" : "")}: {g.Count()} faces, colours {string.Join(" ", g.Select(f => f.Colour).Distinct().OrderBy(c => c))}");
        w.WriteLine("points (as placed: the bones' offsets added):");
        var world = body.World();
        for (var i = 0; i < v.Count; i++) w.WriteLine($"  {i}: {world[i].X} {world[i].Y} {world[i].Z}");
        w.WriteLine("faces:");
        foreach (var f in body.Faces)
        {
            var uv = f.Texture is { } tx ? " tex " + tx.Handle + " uv " + string.Join(" ", Enumerable.Range(0, f.Points.Length).Select(i => $"({tx.UV[i * 2] / 256.0:0.#},{tx.UV[i * 2 + 1] / 256.0:0.#})")) : "";
            w.WriteLine($"  type {f.Material} col {f.Colour} pts {string.Join(" ", f.Points)}{uv}");
        }
        File.WriteAllText(outPrefix + ".txt", w.ToString());

        // (as the game's iso camera sees it, turned by four betas: HotelPreview, textures drawn)
        HotelPreview.Draw(body, palette, outPrefix + "_views.png");

        // the atlas's regions its textures read, 4x
        var used = body.Textures.Select(t => ((int)(t & 0xFFFF) % 256, (int)(t & 0xFFFF) / 256, (int)((t >> 16) & 0xFF) + 1, (int)((t >> 24) & 0xFF) + 1)).Distinct().ToList();
        var px = new byte[1024 * 1024 * 4];
        for (var y = 0; y < 256; y++)
            for (var x = 0; x < 256; x++)
            {
                var (r, g, b) = palette[page[y * 256 + x]];
                if (!used.Any(u => x >= u.Item1 && x < u.Item1 + u.Item3 && y >= u.Item2 && y < u.Item2 + u.Item4)) { r /= 4; g /= 4; b /= 4; }
                for (var j = 0; j < 4; j++)
                    for (var i = 0; i < 4; i++) { var k = ((y * 4 + j) * 1024 + x * 4 + i) * 4; px[k] = b; px[k + 1] = g; px[k + 2] = r; px[k + 3] = 255; }
            }
        PngWriter.Write(outPrefix + "_atlas.png", px, 1024, 1024);
        Console.WriteLine(w.ToString().Split('\n').Take(14).Aggregate((a, b) => a + "\n" + b));
        return 0;
    }

    // texfree <game folder>: RESS.HQR 6 (the bodies' texture page) -- which of its 32 x 32 blocks no body's texture reaches (each body's
    // texture entries: an offset and a mask, the region it reads), for a new body's texture to go in
    public static int TexFree(string[] args)
    {
        var bodies = HqrArchive.Open(Path.Combine(args[1], "BODY.HQR"));
        var used = new bool[256, 256];
        int read = 0, entries = 0;
        for (var i = 0; i < bodies.Count; i++)
        {
            Body b;
            try { b = Body.Read(bodies.Read(i), 2, allowStatic: true); } catch (Exception) { continue; }
            read++;
            // (the texels each textured face's corners reach -- their box, wrapped by its entry's mask: what it can read)
            foreach (var f in b.Faces)
            {
                if (f.Texture is not { } tx || tx.Handle >= b.Textures.Length) continue;
                entries++;
                var t = b.Textures[tx.Handle];
                int off = (int)(t & 0xFFFF), mu = (int)((t >> 16) & 0xFF), mv = (int)((t >> 24) & 0xFF);
                int x0 = off % 256, y0 = off / 256;
                var us = Enumerable.Range(0, f.Points.Length).Select(i => tx.UV[i * 2] >> 8).ToList();
                var vs = Enumerable.Range(0, f.Points.Length).Select(i => tx.UV[i * 2 + 1] >> 8).ToList();
                for (var v = vs.Min(); v <= vs.Max(); v++)
                    for (var u = us.Min(); u <= us.Max(); u++) used[(y0 + (v & mv)) & 255, (x0 + (u & mu)) & 255] = true;
            }
        }
        Console.WriteLine($"{read} bodies, {entries} textured faces");
        var page = HqrArchive.Open(Path.Combine(args[1], "RESS.HQR")).Read(6);
        for (var by = 0; by < 256; by += 16)
        {
            var row = "";
            for (var bx = 0; bx < 256; bx += 16)
            {
                var any = false; var blank = true;
                for (var y = 0; y < 16; y++) for (var x = 0; x < 16; x++) { any |= used[by + y, bx + x]; blank &= page[(by + y) * 256 + bx + x] == 0; }
                row += any ? "#" : blank ? "." : "o";
            }
            Console.WriteLine($"{by,3} {row}");
        }
        Console.WriteLine("(# read by a body, o unread but drawn on, . unread and empty -- 16 x 16 blocks)");
        return 0;
    }
}

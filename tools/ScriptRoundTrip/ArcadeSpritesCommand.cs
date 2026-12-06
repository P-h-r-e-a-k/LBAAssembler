using System.Text;
using LBAAssembler.Terrain;

namespace ScriptRoundTrip;

// arcadesprites <game folder> <retail folder> <out folder> [<native header folder>] [sheet...]: the arcade's own games' sprites
// (LBAAssembler.Terrain.ArcadeSprites, which the install draws into the game's ARCADE folder) drawn for a look: each sheet <out>/<sheet>.SPR,
// a picture of it beside it (<sheet>.SPR.png, four times the size, each sprite numbered and named) and, when the native folder is given,
// the sprites' numbers for the game's code (ARCSPR_<prefix>.H). ARCSPR_ZOOM=<n>: every group n times as big, a closer look at a model.
internal static class ArcadeSpritesCommand
{
    public static int Run(string[] args)
    {
        var game = args[1]; var retail = args[2]; var outDir = args[3];
        var native = args.Length > 4 && Directory.Exists(args[4]) ? args[4] : null;
        var only = args.Skip(native != null ? 5 : 4).Select(a => a.ToUpperInvariant()).ToHashSet();
        Directory.CreateDirectory(outDir);
        var pal = ArcadeSprites.Palette(game);
        var ctx = new ArcadeSprites.Context(game, retail, pal);
        var zoom = int.TryParse(Environment.GetEnvironmentVariable("ARCSPR_ZOOM"), out var zz) && zz > 1 ? zz : 1;
        foreach (var sheet in ArcadeSprites.Sheets)
        {
            if (only.Count > 0 && !only.Contains(sheet.File.ToUpperInvariant()) && !only.Contains(sheet.Prefix.ToUpperInvariant())) continue;
            var sprites = ArcadeSprites.Draw(ctx, sheet, zoom);
            var path = Path.Combine(outDir, sheet.File);
            ArcadeSprites.Write(path, pal, sprites);
            Preview(sprites.Select(s => (s.Name, s.W, s.H, s.Px)).ToList(), pal, path + ".png");
            if (native != null)
            {
                var h = new StringBuilder();
                h.AppendLine($"/* The sprites of {sheet.File} (ARCADE\\{sheet.File}), in its order -- written by LBA Assembler's ScriptRoundTrip arcadesprites. */");
                var guard = $"ARCSPR_{sheet.Prefix}_H"; h.AppendLine($"#ifndef {guard}").AppendLine($"#define {guard}");
                for (var i = 0; i < sprites.Count; i++) h.AppendLine($"#define {sheet.Prefix}_{sprites[i].Name.ToUpperInvariant()} {i}");
                h.AppendLine($"#define {sheet.Prefix}_COUNT {sprites.Count}").AppendLine("#endif");
                File.WriteAllText(Path.Combine(native, $"ARCSPR_{sheet.Prefix}.H"), h.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n"));
            }
            Console.WriteLine($"{sheet.File}: {sprites.Count} sprites -> {path}");
        }
        return 0;
    }

    // The sheet's picture: every sprite four times its size on a grey grid, its number and name under it
    private static void Preview(List<(string Name, int W, int H, byte[] Px)> sprites, byte[] pal, string path)
    {
        const int Z = 4, Cols = 8; var cellW = Math.Max(140, sprites.Max(s => s.W) * Z + 8); var cellH = sprites.Max(s => s.H) * Z + 26;
        var rows = (sprites.Count + Cols - 1) / Cols; int W = cellW * Cols, H = cellH * rows;
        var img = new byte[W * H * 4];
        for (var i = 0; i < img.Length; i += 4) { img[i] = 50; img[i + 1] = 44; img[i + 2] = 40; img[i + 3] = 255; }
        for (var n = 0; n < sprites.Count; n++)
        {
            var (name, w, h, px) = sprites[n]; int ox = (n % Cols) * cellW + 4, oy = (n / Cols) * cellH + 4;
            for (var y = 0; y < h * Z; y++) for (var x = 0; x < w * Z; x++)
            {
                var c = px[(y / Z) * w + x / Z]; var o = ((oy + y) * W + ox + x) * 4;
                if (c == 0) { var chk = ((x / 8) + (y / 8)) % 2 == 0 ? 24 : 30; img[o] = img[o + 1] = img[o + 2] = (byte)chk; continue; }
                img[o] = pal[c * 3 + 2]; img[o + 1] = pal[c * 3 + 1]; img[o + 2] = pal[c * 3];
            }
            PreviewText(img, W, ox, oy + h * Z + 6, $"{n} {name}");
        }
        PngWriter.Write(path, img, W, H);
    }

    private static void PreviewText(byte[] img, int W, int x, int y, string text)
    {
        // (in the 3 x 5 font below: the digits, the letters and _)
        const string glyphs = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ_";
        var cx = x;
        foreach (var ch in text.ToUpperInvariant())
        {
            var gi = glyphs.IndexOf(ch);
            if (gi >= 0)
                for (var yy = 0; yy < 5; yy++) for (var xx = 0; xx < 3; xx++)
                    if (Bit(gi, xx, yy)) for (var k = 0; k < 4; k++) { int px = cx + xx * 2 + (k & 1), py = y + yy * 2 + (k >> 1); var o = (py * W + px) * 4; if (o >= 0 && o + 3 < img.Length) { img[o] = 230; img[o + 1] = 230; img[o + 2] = 230; } }
            cx += 8;
        }
    }

    // (a tiny built-in 3 x 5 font: the digits, the letters and _)
    private static readonly ushort[] Font3x5 = {
        0x7B6F, 0x2C97, 0x73E7, 0x73CF, 0x5BC9, 0x79CF, 0x79EF, 0x7249, 0x7BEF, 0x7BCF,
        0x2BED, 0x6BAE, 0x7927, 0x6B6E, 0x79A7, 0x79A4, 0x796F, 0x5BED, 0x7497, 0x126A, 0x5BAD, 0x4927, 0x5FED, 0x7B6D, 0x2B6A,
        0x6BA4, 0x2B6B, 0x6BAD, 0x388E, 0x7492, 0x5B6F, 0x5B6A, 0x5BFD, 0x5AAD, 0x5A92, 0x72A7, 0x0007,
    };
    private static bool Bit(int glyph, int x, int y) => (Font3x5[glyph] >> (14 - (y * 3 + x)) & 1) != 0;
}

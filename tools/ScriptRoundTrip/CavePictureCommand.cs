using LBAAssembler;
using LBAAssembler.Assets;
using LBAAssembler.Terrain;
using LBAAssembler.Terrain.DottieCave;

namespace ScriptRoundTrip;

// cavepicture <game folder> <out folder> [grotto|camp]: Dottie's two caves as they are drawn into their bricks (DottieCaves.Rooms), the
// whole room as the camera looks at it, without the things Twinsen uses (bodies) -- grotto.png, camp.png
internal static class CavePictureCommand
{
    public static int Run(string[] args)
    {
        var outDir = args[2];
        Directory.CreateDirectory(outDir);
        var raw = IslandMapRenderer.LoadPaletteEntry(args[1], 42);
        var six = raw.Take(768).Max() <= 63;
        foreach (var (name, camp) in new[] { ("grotto", false), ("camp", true) })
        {
            if (args.Length > 3 && args[3] != name) continue;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var bricks = DottieCaves.Picture(camp, args[1]);
            int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
            foreach (var ((x, y, z), image) in bricks)
            {
                int bx = (x - z) * 24 + image.OffsetX, by = (x + z) * 12 - y * 15 + image.OffsetY;
                left = Math.Min(left, bx); top = Math.Min(top, by); right = Math.Max(right, bx + image.Width); bottom = Math.Max(bottom, by + image.Height);
            }
            int w = right - left, h = bottom - top;
            var px = new byte[w * h * 4];
            for (var i = 3; i < px.Length; i += 4) px[i] = 255;
            foreach (var ((x, y, z), image) in bricks)
                for (var q = 0; q < image.Pixels.Length; q++)
                {
                    if (!image.Opaque[q]) continue;
                    int bx = (x - z) * 24 + image.OffsetX + q % image.Width - left, by = (x + z) * 12 - y * 15 + image.OffsetY + q / image.Width - top;
                    var o = (by * w + bx) * 4;
                    int c = image.Pixels[q] * 3, up = six ? 4 : 1;
                    px[o] = (byte)(raw[c + 2] * up); px[o + 1] = (byte)(raw[c + 1] * up); px[o + 2] = (byte)(raw[c] * up);
                }
            PngWriter.Write(Path.Combine(outDir, name + ".png"), px, w, h);
            Console.WriteLine($"{name}: {bricks.Count} cells drawn, {w} by {h}, {watch.Elapsed.TotalSeconds:0.0} s");
        }
        return 0;
    }
}

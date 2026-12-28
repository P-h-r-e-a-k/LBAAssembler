using System.Diagnostics;
using LBAAssembler;
using LBAAssembler.Assets;
using LBAAssembler.Terrain.FrancoTrail;

namespace ScriptRoundTrip;

// officepreview <game folder> <out.png>: De La Fontaine's office's bricks put together as the game puts them, straight from the code (no build)
internal static class OfficePreview
{
    public static int Run(string[] args)
    {
        var watch = Stopwatch.StartNew();
        var palette = MiscPreview.Palette(args[1], 42);
        var bricks = FrancoOffice.Drawn(args[1], out var room);
        // (a brick over the floor where the room says nothing stops a walker: it would stop him all the same)
        foreach (var c in bricks.Keys.Where(c => c.X is >= FrancoOffice.X0 and <= FrancoOffice.X1 && c.Z is >= FrancoOffice.Z0 and <= FrancoOffice.Z1 && c.Y is > FrancoOffice.FloorL and < FrancoOffice.FloorL + 7 && room.Code(c.X, c.Y, c.Z) == 0).OrderBy(c => c))
            Console.WriteLine($"  a brick in the way at cell ({c.X}, {c.Y}, {c.Z})");
        int Sx(int x, int z) => (x - z) * 24;
        int Sy(int x, int y, int z) => (x + z) * 12 - y * 15;
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        foreach (var ((x, y, z), b) in bricks)
        {
            left = Math.Min(left, Sx(x, z) + b.OffsetX); top = Math.Min(top, Sy(x, y, z) + b.OffsetY);
            right = Math.Max(right, Sx(x, z) + b.OffsetX + b.Width); bottom = Math.Max(bottom, Sy(x, y, z) + b.OffsetY + b.Height);
        }
        int w = right - left, h = bottom - top;
        var bgra = new byte[w * h * 4];
        for (var i = 3; i < bgra.Length; i += 4) bgra[i] = 255;
        foreach (var ((x, y, z), b) in bricks.OrderBy(k => k.Key.Z).ThenBy(k => k.Key.X).ThenBy(k => k.Key.Y))
            for (var j = 0; j < b.Height; j++)
                for (var i = 0; i < b.Width; i++)
                {
                    if (!b.Opaque[j * b.Width + i]) continue;
                    var at = ((Sy(x, y, z) + b.OffsetY + j - top) * w + Sx(x, z) + b.OffsetX + i - left) * 4;
                    var c = palette[b.Pixels[j * b.Width + i]];
                    (bgra[at], bgra[at + 1], bgra[at + 2]) = (c.B, c.G, c.R);
                }
        PngWriter.Write(args[2], bgra, w, h);
        Console.WriteLine($"{bricks.Count} bricks, {w} x {h}, {watch.Elapsed.TotalSeconds:0.0} s");
        return 0;
    }
}

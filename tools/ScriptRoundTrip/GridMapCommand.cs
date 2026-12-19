using LBAAssembler;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.Maps;

namespace ScriptRoundTrip;

// gridmap <game folder> <scene> <layer from> <layer to> [x0 x1 z0 z1]: an interior scene's grid seen from above between two layers (a layer
// is 256 units up, a cell 512 across) -- each cell the highest layer in the range holding a brick ('0'-'9', 'a'... counted from <layer from>),
// '#' an invisible wall's (an empty cell's collision code), '.' none. Rows are z, columns x. For finding where a room's furniture of bricks
// stands (the Otringal bar's dressing screen, 2026-12-19)
internal static class GridMapCommand
{
    private const int Size = 64, Height = 25;

    public static int Run(string[] args)
    {
        if (args.Length < 5) { Console.WriteLine("gridmap <game folder> <scene> <layer from> <layer to> [x0 x1 z0 z1]"); return 1; }
        int scene = int.Parse(args[2]), y0 = int.Parse(args[3]), y1 = int.Parse(args[4]);
        int x0 = 0, x1 = Size - 1, z0 = 0, z1 = Size - 1;
        if (args.Length >= 9) { x0 = int.Parse(args[5]); x1 = int.Parse(args[6]); z0 = int.Parse(args[7]); z1 = int.Parse(args[8]); }
        var bkg = HqrFile.Parse(File.ReadAllBytes(Path.Combine(args[1], "LBA_BKG.HQR")));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var cells = Lba1GridCodec.Decode(Lba2GridBackend.ToLba1Shape(bkg.Read(header.Gri + table[scene * 2 + 1])));
        static int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        Console.WriteLine($"scene {scene}, layers {y0}-{y1}; x {x0}-{x1} across, z {z0}-{z1} down");
        Console.WriteLine("     " + string.Concat(Enumerable.Range(x0, x1 - x0 + 1).Select(x => (x % 10).ToString())));
        for (var z = z0; z <= z1; z++)
        {
            var row = new char[x1 - x0 + 1];
            for (var x = x0; x <= x1; x++)
            {
                var c = '.';
                for (var y = y0; y <= y1; y++)
                {
                    var i = At(x, y, z);
                    if (cells[i] != 0) c = (y - y0) < 10 ? (char)('0' + y - y0) : (char)('a' + y - y0 - 10);
                    else if (cells[i + 1] != 0 && c == '.') c = '#';
                }
                row[x - x0] = c;
            }
            Console.WriteLine($"{z,4} {new string(row)}");
        }
        return 0;
    }
}
